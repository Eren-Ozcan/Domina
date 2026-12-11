using System.Globalization;
using System.Runtime.CompilerServices;
using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Core.Tests;
using Domina.Game.Combat;
using Domina.Presentation;

namespace Domina.Game.Tests;

/// <summary>
/// The fight the game's screens fight (<see cref="EngineFightRunner"/>): watched or not it is one fight, and a
/// journal the game wrote is walked again on it.
/// </summary>
public class PlayedFightTests
{
    /// <summary>The arena's own demo roster, without the key and with it pressed at different moments.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void AWatchedFightEndsAsTheSameFightUnwatched(int presses)
    {
        for (ulong seed = 1; seed <= 100; seed++)
        {
            ILiveFight watched = EngineFightRunner.Open(DemoRoster.Setup(), new SeededRandom(seed));
            int step = 0;
            int first = 40 + (int)(seed * 13 % 300);
            do
            {
                // The first press can come before contact and be refused; the second is then the one heard.
                if ((presses > 0 && step == first) || (presses > 1 && step == first + 120))
                {
                    watched.CommandRetreat();
                }

                step++;
                _ = watched.Snapshots();
            }
            while (watched.Step());

            BattleSetup unwatched = presses == 0
                ? DemoRoster.Setup()
                : DemoRoster.Setup() with { RetreatPolicy = new ScriptedRetreat(watched.Result!.RetreatPresses) };
            BattleResult result = EngineFightRunner.Instance.Fight(unwatched, new SeededRandom(seed));

            Assert.Equal(watched.Result!.Outcome, result.Outcome);
            Assert.Equal(watched.Result.ElapsedSeconds, result.ElapsedSeconds);
            Assert.Equal(watched.Result.Summaries, result.Summaries);
            Assert.True(watched.Events.SequenceEqual(result.Events), $"seed {seed}: the streams parted");
            Assert.Equal(watched.Result.RetreatPresses, result.RetreatPresses);
            Assert.Equal(FightResolver.Engine, result.Resolver);
        }
    }

    /// <summary>
    /// A day fought in the arena, written down and walked again: faithful on the engine's fight, and refused by
    /// a replay that was not given it.
    /// </summary>
    [Fact]
    public void AJournalTheGameWroteIsWalkedOnTheEnginesFight()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            DojoState dojo = NewGame.Create(seed);
            EncounterOffer offer = dojo.Offer;
            List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(offer.RequiredPartySize ?? 2)];
            BattleSetup setup = Expedition.Prepare(dojo, offer, party, collectEvents: true);

            ILiveFight watched = EngineFightRunner.Open(setup, new SeededRandom(seed + 70));
            bool pressed = false;
            while (watched.Step())
            {
                if (watched.ContactMade && !pressed)
                {
                    pressed = true;
                    watched.CommandRetreat();
                }
            }

            // As DayScreen closes them: the posting and the seed handed in beside the fight.
            new Expedition(fighter: EngineFightRunner.Instance).Settle(dojo, setup, watched.Result!, offer, seed + 70);
            MoveJournal journal = MoveJournal.Parse(dojo.Journal.ToJsonl());

            ReplayReport report = MoveReplay.Run(journal, engine: EngineFightRunner.Instance);
            Assert.True(report.Faithful, report.Describe());
            Assert.Equal(dojo.TakenOffers, report.Dojo.TakenOffers);
            Assert.Equal(
                dojo.Roster.Entries.Select(e => (e.Name, e.Warrior.IsAlive, e.RecoveryDaysRemaining, e.Warrior.Morale)),
                report.Dojo.Roster.Entries.Select(e => (e.Name, e.Warrior.IsAlive, e.RecoveryDaysRemaining, e.Warrior.Morale)));

            Assert.Equal(MoveKind.Fight, MoveReplay.Run(journal).Skipped.Single().Move.Kind);
        }
    }

    /// <summary>
    /// Yesterday's job, chosen on the board and fought in the arena: it pays the reduced fee the card carried,
    /// leaves the board, and its journal line names the day it was posted on, so the walk finds it again.
    /// </summary>
    [Fact]
    public void YesterdaysJobIsPaidStruckOffAndWalkedAgain()
    {
        int won = 0;

        for (ulong seed = 1; seed <= 20; seed++)
        {
            DojoState dojo = NewGame.Create(seed);
            dojo.Decline();
            BoardChoice choice = new();
            choice.Pick(dojo, 1);
            EncounterOffer offer = choice.Of(dojo)!;
            Assert.Equal(1, offer.Day);
            OfferCard card = OfferModel.Describe(dojo, offer);

            List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(offer.RequiredPartySize ?? 3)];
            BattleSetup setup = Expedition.Prepare(dojo, offer, party, collectEvents: true);
            BattleResult result = EngineFightRunner.Instance.Fight(setup, new SeededRandom(seed + 70));
            ExpeditionResult home = new Expedition(fighter: EngineFightRunner.Instance)
                .Settle(dojo, setup, result, offer, seed + 70);

            if (result.Outcome == BattleOutcome.PlayerVictory)
            {
                won++;
                Assert.True(card.PromisedReward < card.FullReward);
                Assert.Equal(card.PromisedReward, home.Reward);
            }

            Assert.DoesNotContain(dojo.Board, standing => standing.Day == 1);

            MoveJournal journal = MoveJournal.Parse(dojo.Journal.ToJsonl());
            Assert.Equal(1, journal.Moves.Single(move => move.Kind == MoveKind.Fight).Number("posted"));

            ReplayReport report = MoveReplay.Run(journal, engine: EngineFightRunner.Instance);
            Assert.True(report.Faithful, report.Describe());
            Assert.Empty(report.Skipped);
        }

        Assert.True(won > 0, "no seed won the fight, so the fee was never read");
    }

    /// <summary>Him at the gate: the raid is the only job, it strikes nothing off the board, and it walks again.</summary>
    [Fact]
    public void ARaidIsFoughtAloneAndWalkedAgain()
    {
        DojoState dojo = OnTheEveOfARaid();
        while (!dojo.UnderRaid)
        {
            dojo.Decline();
        }

        int today = dojo.Day;
        EncounterOffer raid = new BoardChoice().Of(dojo)!;
        List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(EncounterOffer.MaxPartySize)];
        BattleSetup setup = Expedition.Prepare(dojo, raid, party, collectEvents: true);
        BattleResult result = EngineFightRunner.Instance.Fight(setup, new SeededRandom(9));
        new Expedition(fighter: EngineFightRunner.Instance).Settle(dojo, setup, result, raid, 9);

        // The ordinary job of the raid's own day was never taken, so it stands on the morning after.
        Assert.Contains(dojo.Board, offer => offer.Day == today);

        ReplayReport report = MoveReplay.Run(
            MoveJournal.Parse(dojo.Journal.ToJsonl()), OnTheEveOfARaid(), EngineFightRunner.Instance);
        Assert.True(report.Faithful, report.Describe());
        Assert.Empty(report.Skipped);
    }

    private static DojoState OnTheEveOfARaid()
    {
        DojoState dojo = new(
            seed: 5,
            events: new EventTuning { ChancePerDay = 0 },
            province: new ProvinceTuning { Deniability = 1, MoveEveryDays = 2 });
        for (int i = 0; i < 4; i++)
        {
            dojo.Roster.Recruit($"Man {i}");
        }

        dojo.SetPurse(new Resources(Gold: 900, Food: 200, Water: 200));
        dojo.Province.Answer(dojo.Day);
        return dojo;
    }

    /// <summary>A match our side yields reads as one, from the fight itself to the line on the HUD.</summary>
    [Fact]
    public void AMatchOurSideYieldsIsCalledAYield()
    {
        BattleSetup setup = new(
            [TestBuilders.Warrior(1, health: 40, aggression: 20)],
            [TestBuilders.Warrior(101, health: 400, accuracy: 90, strength: 60)])
        {
            Tuning = TestBuilders.PointBlank with { BasePanicChance = 1, PanicHealthShare = 0.5, WillPanicResistance = 0 },
            Match = true,
        };

        BattleResult result = EngineFightRunner.Instance.Fight(setup, new SeededRandom(7));

        Assert.Equal(BattleOutcome.PlayerWithdrawal, result.Outcome);
        Assert.True(result.PlayerYielded);
        Assert.Equal("YIELDED", HudModel.DescribeOutcome(result));
    }

    /// <summary>Loading the game's assembly settles the culture its figures are printed in.</summary>
    [Fact]
    public void TheScreensPrintInTheInvariantCulture()
    {
        RuntimeHelpers.RunModuleConstructor(typeof(EngineFightRunner).Module.ModuleHandle);

        Assert.Equal(CultureInfo.InvariantCulture, CultureInfo.DefaultThreadCurrentCulture);
    }
}
