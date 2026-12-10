using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Core.Tests;

/// <summary>
/// Which resolver a journal's fights go back to, and the stalled fight's second telling. A seed gives the
/// same fight only on the resolver it was fought on, so the line names it; the core cannot fight the engine's
/// fight and must say so rather than fight another and call it a divergence.
/// </summary>
public class JournalResolverTests
{
    /// <summary>A day played out with one fight in it, by <paramref name="fighter"/>.</summary>
    private static DojoState Played(IFightRunner? fighter = null)
    {
        DojoState dojo = NewGame.Create(7);
        EncounterOffer offer = dojo.Offer;
        List<RosterEntry> party = [.. dojo.Roster.FitForCampaign.Take(offer.RequiredPartySize ?? 2)];
        new Expedition(fighter: fighter).Send(dojo, offer, party, 31ul);
        return dojo;
    }

    private static MoveJournal Filed(DojoState dojo) => MoveJournal.Parse(dojo.Journal.ToJsonl());

    /// <summary>
    /// A journal from before the line named a resolver: the key is not there at all. It was fought on the core
    /// and it replays there, whatever runner the replay was handed.
    /// </summary>
    [Fact]
    public void AnOldJournalGoesBackToTheCore()
    {
        string old = Played().Journal.ToJsonl().Replace("\"resolver\":null,", string.Empty);
        Assert.DoesNotContain("resolver", old);
        var stand = new StandIn();

        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(old), engine: stand);

        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(0, stand.Fights);
    }

    [Fact]
    public void AnEnginesFightGoesToTheRunnerHandedIn()
    {
        DojoState dojo = Played(new StandIn());
        Move fight = dojo.Journal.Moves.First(m => m.Kind == MoveKind.Fight);
        Assert.Equal(FightResolver.Engine, fight.Text(MoveReplay.ResolverArg));

        var stand = new StandIn();
        ReplayReport report = MoveReplay.Run(Filed(dojo), engine: stand);

        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(1, stand.Fights);
    }

    /// <summary>Without that runner, or with one that is not the engine's, the fight is walked past and named.</summary>
    [Fact]
    public void AnEnginesFightIsNotFoughtOnAnotherResolver()
    {
        MoveJournal journal = Filed(Played(new StandIn()));

        ReplayNote without = MoveReplay.Run(journal).Skipped.Single();
        ReplayNote wrong = MoveReplay.Run(journal, engine: CoreFightRunner.Instance).Skipped.Single();

        Assert.Equal(MoveKind.Fight, without.Move.Kind);
        Assert.Contains("engine's resolver", without.Message);
        Assert.Contains("core's", wrong.Message);
    }

    /// <summary>
    /// A stalled fight is told again as it was fought: on the resolver that fought it, with the presses it had,
    /// and by the men as they walked out rather than as the books left them.
    /// </summary>
    [Fact]
    public void AStalledFightIsToldAgainAsItWasFought()
    {
        string folder = Path.Combine(Path.GetTempPath(), $"domina-stall-{Guid.NewGuid():N}");
        try
        {
            DojoState dojo = new(seed: 5) { DiagnosticsFolder = folder };
            RosterEntry entry = dojo.Roster.Recruit(
                "Kenji", WarriorStats.Recruit() with { MaxHealth = 100_000 }, Weapon.Fists());
            BattleSetup setup = new(
                [entry.Warrior],
                [TestBuilders.Warrior(101, health: 100_000, weapon: Weapon.Fists())])
            {
                Tuning = TestBuilders.PointBlank,
            };

            var battle = new Battle(setup, new SeededRandom(15));
            battle.CommandRetreat();
            BattleResult result = battle.Run();
            Assert.Equal(BattleOutcome.Stalled, result.Outcome);

            var stand = new StandIn();
            new Expedition(fighter: stand).Settle(dojo, setup, result, taken: null, seed: 15ul);

            Assert.Equal(1, stand.Fights);
            string told = File.ReadAllText(Directory.GetFiles(folder).Single());
            Assert.Equal(BattleLog.ToJsonl(result.Events), told);
        }
        finally
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, recursive: true);
            }
        }
    }

    /// <summary>The core's fight signed with the engine's name: a stand-in the core can build.</summary>
    private sealed class StandIn : IFightRunner
    {
        public int Fights { get; private set; }

        public BattleResult Fight(BattleSetup setup, IRandomSource random)
        {
            Fights++;
            return CoreFightRunner.Instance.Fight(setup, random) with { Resolver = FightResolver.Engine };
        }
    }
}
