using System.Globalization;
using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation.Tests.Golden;

/// <summary>
/// Whole terms played by a fixed rule, with every sheet read each morning and every homecoming read each evening.
/// </summary>
internal static class GoldenTerms
{
    public static void Write(GoldenPage page)
    {
        foreach (ulong seed in new ulong[] { 3, 7, 12 })
        {
            Play(page, $"a term of seed {seed}, played", NewGame.Create(seed), days: 45, fights: true);
        }

        Play(page, "a term of seed 5, sat out", NewGame.Create(5), days: 40, fights: false);
        Play(page, "a term of seed 9 that runs dry, sat out", HardUp(), days: 25, fights: false);
        PlayTheNight(page);
    }

    /// <summary>A dojo with a physician on its payroll, and nothing left to pay him or to feed anybody with.</summary>
    private static DojoState HardUp()
    {
        DojoState dojo = NewGame.Create(9);
        dojo.SetPurse(new Resources(Gold: 1000, Food: 100, Water: 100));
        dojo.BuySchoolNode(SchoolNodeId.Infirmary);
        while (dojo.School.IsBuilding(SchoolNodeId.Infirmary))
        {
            dojo.Decline();
        }

        dojo.Hire(StaffRole.Physician);
        dojo.SetPurse(new Resources(Gold: 5, Food: 6, Water: 6));
        return dojo;
    }

    private static void Play(GoldenPage page, string heading, DojoState dojo, int days, bool fights)
    {
        page.Section(heading);
        for (int day = 0; day < days && dojo.Season.Phase == SeasonPhase.Running && dojo.Roster.Living.Any(); day++)
        {
            Morning(page, dojo);
            Keep(dojo);
            Homecoming? home = fights ? GoOut(page, dojo) : null;
            string evening = $"evening {dojo.Day}";
            page.Say(evening, home is null ? DayLog.Line(dojo.Decline()) : home.Text);
            foreach (HomecomingMan man in home?.Men ?? [])
            {
                page.Say(evening, $"{man.Name}: {man.Says}");
            }
        }

        End(page, dojo);
    }

    /// <summary>What the player can read before anything is decided.</summary>
    private static void Morning(GoldenPage page, DojoState dojo)
    {
        StripLine strip = StripModel.Describe(dojo);
        page.Say("strip", $"{strip.Day} {strip.Term}");
        page.Say("strip", strip.Stores.Select(store => store.Name));
        page.Say("season", SeasonModel.Line(SeasonModel.Describe(dojo)));

        foreach (OfferCard card in OfferModel.DescribeBoard(dojo))
        {
            page.Say("board", $"{card.Sighting}: {card.Row}");
            page.Say("board", card.Clause);
        }

        if (dojo.Board.Count > 0)
        {
            Sortie(page, SortieModel.Describe(dojo, dojo.Board[0], Party(dojo, dojo.Board[0].RequiredPartySize)));
        }

        if (OfferModel.DescribeBounty(dojo) is BountyCard bounty)
        {
            Sortie(page, SortieModel.Describe(dojo, bounty, Party(dojo, null)));
        }

        foreach (SettlementTile village in ProvinceModel.Describe(dojo).Settlements)
        {
            page.Say("village", ProvinceModel.Line(village));
            page.Say("village", ProvinceModel.Pressure(village));
        }

        foreach (PatronCard patron in OfferModel.Patrons(dojo))
        {
            page.Say("patron", $"{patron.Name}, {OfferModel.TierName(patron.Tier)}: {patron.Effect}");
        }

        HutSheet hut = TribunalModel.Describe(dojo);
        page.Say("hut", hut.Abed.Select(man => $"{man.Name}: {man.Line}"));
        if (hut.Called is string called)
        {
            page.Say("hut", [$"{called}: {hut.Record}", hut.Tally]);
        }

        if (dojo.Day == 1)
        {
            page.Say("stall", MarketModel.Describe(dojo).Select(row => $"{row.Name}: {MarketModel.NameOf(row.Band)}"));
            page.Say("roster", RosterModel.Describe(dojo).Select(row => $"{row.Name}: {row.WeaponName}, {row.ArmorName}"));
        }
    }

    private static void Sortie(GoldenPage page, SortieSheet sheet)
    {
        page.Say("sortie", [sheet.Heading, sheet.Line]);
        foreach (SortieTerm term in sheet.Pays.Concat(sheet.Costs))
        {
            page.Say("sortie", $"{term.Label}: {term.Value}");
        }
    }

    /// <summary>The same small housekeeping every day: everybody trains, and one building goes up at a time.</summary>
    private static void Keep(DojoState dojo)
    {
        foreach (RosterEntry man in dojo.Roster.Living.ToList())
        {
            dojo.SetDrill(man.Id, Drill.Strikes);
        }

        if (dojo.Resources.Gold > 500 && dojo.School.UnderConstruction.Count == 0)
        {
            dojo.BuySchoolNode(dojo.School.Has(SchoolNodeId.Infirmary) ? SchoolNodeId.TrainingGround : SchoolNodeId.Infirmary);
        }

        if (dojo.School.Has(SchoolNodeId.Infirmary) && !dojo.Staff.Has(StaffRole.Physician))
        {
            dojo.Hire(StaffRole.Physician);
        }

        if (dojo.Bounty is not null && dojo.AcceptedBountyDay is null)
        {
            dojo.AcceptBounty();
        }
    }

    private static Homecoming? GoOut(GoldenPage page, DojoState dojo)
    {
        // Every third day is a day at home, so the board is also seen with work that has stood on it.
        if (dojo.Day % 3 == 0 && !dojo.UnderRaid)
        {
            return null;
        }

        ulong seed = (dojo.Seed * 1000) + (ulong)dojo.Day;
        List<WarriorId> men = Party(dojo, null);
        if (dojo.Bounty is BountyContract contract
            && dojo.AcceptedBountyDay == contract.PostedDay
            && men.Count >= 3
            && OfferModel.JudgeBounty(dojo, contract, men).CanSend)
        {
            BountyResult result = new Expedition().SendToBounty(dojo, contract, [.. OfferModel.Party(dojo, men)], seed);
            return Homecoming.Of(dojo, result);
        }

        if (dojo.Board.Count == 0)
        {
            return null;
        }

        EncounterOffer offer = dojo.Board[0];
        men = Party(dojo, offer.RequiredPartySize);
        if (!OfferModel.Judge(dojo, offer, men).CanSend)
        {
            return null;
        }

        Homecoming home = Homecoming.Of(dojo, new Expedition().Send(dojo, offer, [.. OfferModel.Party(dojo, men)], seed));
        page.Say("fee", home.Fee.ToString(CultureInfo.InvariantCulture));
        return home;
    }

    private static List<WarriorId> Party(DojoState dojo, int? size) =>
        [.. OfferModel.Candidates(dojo).Where(man => man.Fit).Take(size ?? EncounterOffer.MaxPartySize).Select(man => man.Id)];

    private static void End(GoldenPage page, DojoState dojo)
    {
        foreach (TurningPoint point in TurningPoints.Describe(dojo))
        {
            page.Say("turning point", $"{point.Day}: {point.Line}");
        }

        SeasonEndCard card = SeasonModel.Close(dojo);
        page.Say("end", card.Headline);
        page.Say("dead", card.Dead);
    }

    /// <summary>A short term with the gate open, and then the last night from its first bout to its end.</summary>
    private static void PlayTheNight(GoldenPage page)
    {
        foreach ((string heading, double health) in new[] { ("won", 2000.0), ("lost", 100.0) })
        {
            page.Section($"the last night, {heading}");
            SeasonTuning tuning = new() { Days = 3 };
            DojoState dojo = new(seed: 12, events: new EventTuning { ChancePerDay = 0 }, season: tuning);
            dojo.SetPurse(new Resources(Gold: 4000, Food: 600, Water: 600, Medicine: 40));
            foreach (string name in new[] { "Ayame", "Kenji", "Sora", "Ren" })
            {
                dojo.Roster.Recruit(name, WarriorStats.Recruit() with { MaxHealth = health, Strength = 90, Accuracy = 90 });
            }

            for (int head = 0; head < tuning.BountyGate; head++)
            {
                dojo.Season.RecordHead();
            }

            while (dojo.Season.Phase == SeasonPhase.Running)
            {
                dojo.Decline();
            }

            page.Say("season", SeasonModel.Line(SeasonModel.Describe(dojo)));
            page.Say("end", SeasonModel.Close(dojo).Headline);
            while (SeasonModel.DescribeNight(dojo) is FinalNightCard card)
            {
                page.Say("bout", $"{card.Round} of {card.Rounds}: {card.Sighting}");
                List<RosterEntry> party =
                    [.. dojo.Roster.Living.Where(FinalNight.CanAnswerTheBell(dojo)).Take(card.MaxPartySize)];
                FinalRoundResult result = new FinalNight().Fight(dojo, party, new Core.Rng.SeededRandom((ulong)card.Round));
                Homecoming home = Homecoming.Of(dojo, result);
                page.Say($"after bout {card.Round}", home.Text);
                page.Say($"after bout {card.Round}", home.Men.Select(man => $"{man.Name}: {man.Says}"));
            }

            End(page, dojo);
        }
    }
}
