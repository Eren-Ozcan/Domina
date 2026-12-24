using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Game.Combat;
using Domina.Presentation;

namespace Domina.Game.Tests;

/// <summary>
/// Closing the game in the middle of a fight, on the resolver the game plays with (docs/GDD.md §10): what the
/// load fights is blow for blow what was on screen, whatever the men had been through before it.
/// </summary>
public class CutOffFightTests
{
    [Theory]
    [InlineData(3)]
    [InlineData(41)]
    [InlineData(1009)]
    public void AFightLoadedFromTheSaveEndsAsTheWatchedOne(ulong seed)
    {
        DojoState dojo = NewGame.Create(seed, trial: BalanceTrial.Played);
        int fought = 0;
        int pulled = 0;

        for (int day = 0; day < 60 && dojo.Season.Phase == SeasonPhase.Running; day++)
        {
            dojo.SetPurse(new Resources(Gold: 5000, Food: 500, Water: 500, Medicine: 40));
            while (dojo.Roster.Living.Count() < 4)
            {
                dojo.Roster.Recruit($"Man {day}-{dojo.Roster.Entries.Count}", weapon: Weapon.Katana(), armor: Armor.Medium());
            }

            EncounterOffer? offer = dojo.Board.Count > 0 ? dojo.Board[day % dojo.Board.Count] : null;
            WarriorId[] men = [.. dojo.Roster.Living.Where(man => man.IsFitForCampaign).Take(offer?.RequiredPartySize ?? 3).Select(man => man.Id)];
            if (offer is null || RoadFight.Of(dojo, new Departure(DepartureKind.Board, offer.Day, men, seed + (ulong)day, [])) is not RoadFight bout)
            {
                dojo.AdvanceDay();
                continue;
            }

            dojo.Depart(bout.Departure);
            ILiveFight watched = EngineFightRunner.Open(bout.Setup, new SeededRandom(bout.Seed));
            int step = 0;
            do
            {
                // Every third fight is pulled out of, once too early and once after.
                if (day % 3 == 0 && step is 5 or 260)
                {
                    dojo.PressedAway(watched.ElapsedSeconds);
                    watched.CommandRetreat();
                    pulled++;
                }

                step++;
            }
            while (watched.Step());

            // The file as it stood while the fight was still on the screen.
            DojoState again = DojoSaveFile.Load(DojoSaveFile.Write(dojo)).State!;
            RoadFight resumed = RoadFight.Of(again, again.Departed!)!;
            BattleResult result = resumed.Resolve(EngineFightRunner.Instance);

            Assert.True(watched.Events.SequenceEqual(result.Events), $"day {dojo.Day}: the streams parted");

            bout.Settle(watched.Result!, EngineFightRunner.Instance);
            resumed.Settle(result, EngineFightRunner.Instance);
            Assert.Equal(DojoSaveFile.Write(dojo), DojoSaveFile.Write(again));

            fought++;
            dojo = again;
        }

        Assert.True(fought > 15 && pulled > 5, $"only {fought} fights and {pulled} presses");
    }
}
