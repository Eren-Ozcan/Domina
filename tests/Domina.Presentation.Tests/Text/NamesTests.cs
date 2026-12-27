using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Journal;
using Domina.Core.Dojo.Save;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Presentation.Text;

namespace Domina.Presentation.Tests.Text;

/// <summary>
/// The names the screen prints, and that they stay there.
/// </summary>
/// <remarks>
/// No name has its Turkish yet, so a test under Turkish would prove nothing by itself: the label and the core's
/// name would be the same string. <see cref="Abroad"/> puts a table in place whose every name differs.
/// </remarks>
[Collection(OneLanguageAtATime.Name)]
public class NamesTests
{
    private const string Mark = "ş:";

    private static readonly BountyTuning _bounties = new();

    // ---- the catalogues

    [Fact]
    public void EverythingInTheCoresCataloguesHasAName()
    {
        NameTable table = Names.Table;

        Covers(table.Weapons, EquipmentCatalogue.Weapons.Select(weapon => weapon.Name));
        Covers(table.Thrown, ThrownWeapon.Catalogue.Select(thrown => thrown.Name));
        Covers(table.Armours, EquipmentCatalogue.Armors.Select(armour => armour.Name));
        Covers(table.Pieces, EquipmentCatalogue.Pieces.Concat(Enum.GetValues<HitLocation>().SelectMany(ArmorPiece.For))
            .Select(piece => piece.Name));
        Covers(table.Charms, Omamori.All.Select(charm => charm.Name));
        Covers(table.Buildings, SchoolTree.All.Select(node => node.Name));
        Covers(table.Enemies, Adversaries.All.Append(Adversaries.KuroganeHead).Select(kind => kind.Name));
        Covers(table.Epithets, _bounties.Epithets.Append("Nameless"));
        Covers(table.Patrons, _bounties.Patrons.Append("an unknown party"));
    }

    [Fact]
    public void InEnglishAThingIsCalledWhatTheCoreCallsIt()
    {
        foreach (Weapon weapon in EquipmentCatalogue.Weapons)
        {
            Assert.Equal(weapon.Name, Names.Weapon(weapon.Name));
            Assert.Equal(Weapon.Forged(weapon).Name, Names.Weapon(Weapon.Forged(weapon).Name));
        }

        Assert.All(Names.Table.Thrown.Keys, name => Assert.Equal(name, Names.Thrown(name)));
        Assert.All(Names.Table.Armours.Keys, name => Assert.Equal(name, Names.Armour(name)));
        Assert.All(Names.Table.Pieces.Keys, name => Assert.Equal(name, Names.Piece(name)));
        Assert.All(Names.Table.Charms.Keys, name => Assert.Equal(name, Names.Charm(name)));
        Assert.All(Names.Table.Buildings.Keys, name => Assert.Equal(name, Names.Building(name)));
        Assert.All(Names.Table.Enemies.Keys, name => Assert.Equal(name, Names.Enemy(name)));
        Assert.All(Names.Table.Epithets.Keys, name => Assert.Equal(name, Names.Epithet(name)));
        Assert.All(Names.Table.Patrons.Keys, name => Assert.Equal(name, Names.Patron(name)));
        Assert.Equal("Senior Student — Two-Faced", Names.Enemy("Senior Student — Two-Faced"));
    }

    [Fact]
    public void AnUnknownNameComesBackAsItIs()
    {
        using IDisposable abroad = Abroad();

        Assert.Equal("Kusarigama", Names.Weapon("Kusarigama"));
        Assert.Equal("Forged kusarigama", Names.Weapon("Forged kusarigama"));
        Assert.Equal("Forged ", Names.Weapon("Forged "));
        Assert.Equal("Kurogane Headman", Names.Enemy("Kurogane Headman"));
        Assert.Equal("{a} — ", Names.Enemy("{a} — "));
        Assert.Equal("Dovecote", Names.Building("Dovecote"));
        Assert.Equal("2 Ashigarus", Names.Enemies("Ashigaru", 2));
    }

    [Fact]
    public void AForgedWeaponIsNamedByTheWeaponItWas()
    {
        using IDisposable abroad = Abroad();

        Assert.Equal($"Forged {Mark}Katana", Names.Weapon(Weapon.Forged(Weapon.Katana()).Name));
        Assert.Equal($"Forged {Mark}Poisoned tantō", Names.Weapon(Weapon.Forged(Weapon.PoisonedTanto()).Name));
    }

    // ---- a wanted man

    [Fact]
    public void AWantedMansNameIsTakenApartWhereItWasPutTogether()
    {
        Assert.True(BountyName.TryRead(BountyName.Of("Duelist", "Two-Faced"), out string kind, out string epithet));
        Assert.Equal(("Duelist", "Two-Faced"), (kind, epithet));
        Assert.False(BountyName.TryRead("Senior Student", out kind, out epithet));
        Assert.Equal(("Senior Student", string.Empty), (kind, epithet));
    }

    [Fact]
    public void AWantedManIsSaidWholeOrByWhatHeIsCalled()
    {
        using IDisposable abroad = Abroad();

        const string Name = "Senior Student — Two-Faced";
        Assert.Equal($"{Mark}Senior Student — {Mark}Two-Faced", HudModel.NameThatFits(Name, _ => true));
        Assert.Equal($"{Mark}Two-Faced", HudModel.NameThatFits(Name, text => text.Length <= 12));
    }

    // ---- the sightings

    [Fact]
    public void EverySightingTheRoadOffersIsToldFromItsParts()
    {
        using IDisposable abroad = Abroad();
        EncounterGenerator road = new();
        int duels = 0;

        for (int day = 1; day <= 180; day++)
        {
            EncounterOffer offer = road.Offer(day, new SeededRandom((ulong)day));
            string men = Words.Sighting(offer.Enemies);
            Assert.StartsWith(Mark, men, StringComparison.Ordinal);

            bool duel = offer.RequiredPartySize == 1;
            duels += duel ? 1 : 0;
            Assert.Equal(duel ? $"{men} calls you to a duel" : men, Words.Sighting(offer));
        }

        Assert.True(duels > 0);
    }

    /// <summary>A raid's line is recognised, so rewording it in the core cannot leave it in English unnoticed.</summary>
    [Fact]
    public void ARaidIsToldFromItsParts()
    {
        EncounterOffer raid = new EncounterGenerator().Raid(30, new SeededRandom(3), 3);
        string line = WordsText.Raid.In(Language.English, ("n", 3));

        Assert.Equal(line, raid.Sighting);
        Assert.Equal(line, Words.Sighting(raid));
    }

    [Fact]
    public void ALineTheCoreNeverWroteIsPrintedAsItStands()
    {
        using IDisposable abroad = Abroad();
        Warrior man = Adversaries.Duelist.Spawn(new WarriorId(1), 1);

        Assert.Equal("Smoke on the ridge", Words.Sighting(new EncounterOffer(1, [man], ThreatBand.Faint, "Smoke on the ridge")));
        Assert.Equal(string.Empty, Words.Sighting(new EncounterOffer(1, [], ThreatBand.Faint, string.Empty)));
    }

    // ---- the mishaps

    [Fact]
    public void AMishapIsToldFromWhatItCarries()
    {
        DojoState dojo = NewGame.Create(5);
        foreach (DayEventKind kind in Enum.GetValues<DayEventKind>())
        {
            DayEventTable table = new(new EventTuning { ChancePerDay = 1, Weights = [(kind, 1)] });
            for (ulong seed = 1; seed <= 8; seed++)
            {
                DayEvent mishap = table.Roll(dojo, new SeededRandom(seed))!;
                Assert.Equal(mishap.Target is WarriorId id ? dojo.Roster.Find(id)!.Name : null, mishap.TargetName);

                // Without the core's sentence the same words come out, so it was not leaned on.
                Assert.Equal(mishap.Description, MishapText.Of(mishap with { Description = "unread" }));
            }
        }

        DayEvent nameless = new(DayEventKind.Illness, "The core's own.", Target: new WarriorId(1), RecoveryDays: 2);
        Assert.Equal("The core's own.", MishapText.Of(nameless));
    }

    // ---- what must not move

    [Fact]
    public void ASaveOpenedInAnotherLanguageIsWrittenBackTheSame()
    {
        DojoState played = Play(11);
        string english = DojoSaveFile.Write(played);
        Assert.Contains("Forged ", english, StringComparison.Ordinal);

        using IDisposable abroad = Abroad();
        LoadResult opened = DojoSaveFile.Load(english);

        Assert.True(opened.Succeeded);
        Assert.Empty(opened.Warnings);
        Assert.Contains(Mark, ReadEverySheet(opened.State!), StringComparison.Ordinal);
        Assert.Equal(english, DojoSaveFile.Write(opened.State!));
    }

    [Fact]
    public void ATermPlayedInAnotherLanguageIsTheSameTerm()
    {
        DojoState english = Play(11);

        using IDisposable abroad = Abroad();
        DojoState turkish = Play(11);

        Assert.Equal(DojoSaveFile.Write(english), DojoSaveFile.Write(turkish));
        Assert.Equal(english.Journal.ToJsonl(), turkish.Journal.ToJsonl());
    }

    [Fact]
    public void AnOldJournalReplaysInAnotherLanguage()
    {
        DojoState played = Play(11);
        string journal = played.Journal.ToJsonl();
        Assert.Contains("Forged ", journal, StringComparison.Ordinal);

        using IDisposable abroad = Abroad();
        ReplayReport report = MoveReplay.Run(MoveJournal.Parse(journal));

        Assert.True(report.Faithful, report.Describe());
        Assert.Equal(played.Resources, report.Dojo.Resources);
        Assert.Equal(
            played.Roster.Entries.Select(man => (man.Name, man.Warrior.Weapon.Name, man.Warrior.Thrown?.Name)),
            report.Dojo.Roster.Entries.Select(man => (man.Name, man.Warrior.Weapon.Name, man.Warrior.Thrown?.Name)));
    }

    [Fact]
    public void MasteryAndTheDrawingsAreFoundInAnotherLanguage()
    {
        using IDisposable abroad = Abroad();
        DojoState dojo = NewGame.Create(11);
        Warrior man = dojo.Roster.Living.First().Warrior;

        foreach (Weapon weapon in EquipmentCatalogue.Weapons.Concat(EquipmentCatalogue.Rack.Select(plain => Weapon.Forged(plain))))
        {
            man.Weapon = weapon;
            man.GainMastery(0.5);
            RosterRow row = RosterModel.Describe(dojo).First(told => told.Id == man.Id);

            Assert.NotEqual(row.WeaponName, Names.Weapon(row.WeaponName));
            Assert.True(man.Mastery.Of(row.WeaponName) > 0, row.WeaponName);
            Assert.NotEqual(ItemArtKind.None, ItemArtKinds.OfWeapon(row.WeaponName));
        }

        Assert.DoesNotContain(man.Mastery.Learned.Keys, name => name.Contains(Mark, StringComparison.Ordinal));

        // A piece bought is known again as the piece he wears.
        dojo.SetPurse(dojo.Resources with { Gold = 5000 });
        Assert.True(dojo.Quartermaster.EquipThrown(dojo, man, ThrownWeapon.Shuriken()));
        CounterCard counter = QuartermasterModel.Describe(dojo, man.Id)!;
        Assert.Contains(counter.Thrown, offer => offer.Refusal == CounterRefusal.AlreadyCarried);
        Assert.All(
            counter.Slots.SelectMany(slot => slot.Offers),
            offer => Assert.NotEqual(ItemArtKind.None, ItemArtKinds.OfArmour(offer.Piece.Name)));
    }

    /// <summary>A man of the dojo may be called what the core calls an enemy, and it is still his own name.</summary>
    [Fact]
    public void AManOfOursKeepsHisNameInTheReport()
    {
        using IDisposable abroad = Abroad();
        WarriorId ours = new(1);
        WarriorId theirs = new(2);
        Dictionary<WarriorId, string> names = new() { [ours] = "Duelist", [theirs] = "Duelist" };

        FightLine line = FightLog.Tell(new WeaponDropped(1, ours, "Katana", theirs), names, new HashSet<WarriorId> { ours })!.Value;

        Assert.Equal($"{Mark}Duelist strikes the {Mark}Katana out of Duelist's hands.", line.Text);
    }

    /// <summary>Some days of a term, with a sheet read at every step the way a screen reads it.</summary>
    private static DojoState Play(ulong seed)
    {
        DojoState dojo = NewGame.Create(seed);
        dojo.SetPurse(dojo.Resources with { Gold = 9000, Food = 500, Water = 500 });
        foreach (SchoolNodeId id in new[] { SchoolNodeId.Forge, SchoolNodeId.PlateWorks, SchoolNodeId.SwordForge })
        {
            Assert.True(dojo.BuySchoolNode(id));
            while (!dojo.School.Has(id))
            {
                dojo.AdvanceDay();
            }
        }

        Assert.True(dojo.Hire(StaffRole.Smith));
        Warrior armed = dojo.Roster.FitForCampaign.First().Warrior;
        dojo.SetPurse(dojo.Resources with { Gold = 9000 });
        Assert.True(dojo.Quartermaster.EquipWeapon(dojo, armed, Weapon.Nodachi()));
        Assert.True(dojo.Quartermaster.EquipThrown(dojo, armed, ThrownWeapon.PoisonedShuriken()));
        Assert.True(dojo.Quartermaster.Equip(dojo, armed, HitLocation.Head, ArmorPiece.Kabuto));
        Assert.True(dojo.Quartermaster.Forge(dojo, armed));

        for (int day = 0; day < 8; day++)
        {
            ReadEverySheet(dojo);
            List<RosterEntry> fit = [.. dojo.Roster.FitForCampaign];
            if (dojo.Board.Count > 0 && fit.Count >= 2)
            {
                EncounterOffer offer = dojo.Board[0];
                List<RosterEntry> party = [.. fit.Take(offer.RequiredPartySize ?? 2)];
                Homecoming.Of(dojo, new Expedition().Send(dojo, offer, party, seed + (ulong)day));
            }
            else
            {
                DayLog.Lines(dojo.AdvanceDay());
            }
        }

        return dojo;
    }

    private static string ReadEverySheet(DojoState dojo)
    {
        List<string> said =
        [
            .. OfferModel.DescribeBoard(dojo).Select(card => card.Sighting),
            .. dojo.Board.Select(offer => OfferModel.Road(OfferModel.ReadOffer(dojo, offer))),
            .. dojo.Roster.Living.Select(man => QuartermasterModel.ForgeCosts(man.Warrior, 10)),
            .. dojo.Roster.Living.Select(man => QuartermasterModel.Describe(dojo, man.Id)!.WeaponName),
        ];
        if (OfferModel.DescribeBounty(dojo) is BountyCard bounty)
        {
            said.Add(SortieModel.Describe(dojo, bounty, []).Heading);
        }

        return string.Join('\n', said);
    }

    private static void Covers(IReadOnlyDictionary<string, Phrase> known, IEnumerable<string> catalogue) =>
        Assert.Equal(catalogue.Distinct().Order(StringComparer.Ordinal), known.Keys.Order(StringComparer.Ordinal));

    /// <summary>Turkish, with a name for everything that is not the core's.</summary>
    private static Away Abroad() => new();

    private sealed class Away : IDisposable
    {
        private readonly NameTable _before = Names.Table;
        private readonly IDisposable _turn = OneLanguageAtATime.Speak(Language.Turkish);

        public Away() => Names.Table = new NameTable
        {
            Weapons = Other(_before.Weapons),
            Thrown = Other(_before.Thrown),
            Armours = Other(_before.Armours),
            Pieces = Other(_before.Pieces),
            Charms = Other(_before.Charms),
            Buildings = Other(_before.Buildings),
            Enemies = Other(_before.Enemies),
            Epithets = Other(_before.Epithets),
            Patrons = Other(_before.Patrons),
        };

        public void Dispose()
        {
            Names.Table = _before;
            _turn.Dispose();
        }

        private static Dictionary<string, Phrase> Other(IReadOnlyDictionary<string, Phrase> names) =>
            names.ToDictionary(
                pair => pair.Key,
                pair => new Phrase(pair.Value.Written(Language.English), Mark + pair.Value.Written(Language.English)),
                StringComparer.OrdinalIgnoreCase);
    }
}
