using Domina.Core.Campaign;

namespace Domina.Presentation.Text;

/// <summary>
/// What the screen calls a thing the core has named.
/// </summary>
/// <remarks>
/// <para>
/// The core's names are identifiers: the save and the journal are written in them, mastery is kept under them, and
/// the drawings are found by them. So a model carries the core's name and compares the core's name, and it asks here
/// only where a sentence is printed. <b>What comes out of here goes to the screen and nowhere else.</b>
/// </para>
/// <para>
/// A name that is not known comes back as it is, so a man, a village or a thing added since is still called something.
/// The villages are not here at all: they are proper names, and keep their spelling in every language.
/// </para>
/// </remarks>
public static class Names
{
    private const string ForgedPrefix = "Forged ";

    private static readonly Phrase _forged = Phrase.Todo("Forged {weapon}");

    private static readonly Phrase _wanted = Phrase.Todo("{kind} — {epithet}");

    private static readonly Phrase _unknownKind = Phrase.Todo("{n} {kind}s");

    /// <summary>Every name there is; the tests put another in its place, to hear a language that is not written yet.</summary>
    internal static NameTable Table { get; set; } = new()
    {
        Weapons = Same(
            "Katana", "Nodachi", "Yari", "Tetsubo", "Jitte", "Sai", "Tantō", "Poisoned tantō", "Fists"),
        Thrown = Same("Shuriken", "Poisoned shuriken", "Throwing spear", "Yumi"),
        Armours = Same("None", "Light keikogi", "Dō-maru", "Ō-yoroi"),
        Pieces = Same(
            "Bare", "Keikogi", "Dō-maru cuirass", "Ō-yoroi cuirass", "Kote", "Heavy kote", "Suneate", "Heavy suneate",
            "Kabuto"),
        Charms = Same("Steady hand", "Iron gate", "Long breath", "Quiet mind", "Swift foot"),
        Buildings = Same(
            "Training ground", "Kata hall", "Inner dojo",
            "Infirmary", "Herbalist", "Bone setter",
            "Steward", "Patron", "Broker",
            "Forge", "Plate works", "Sword forge",
            "Kitchen", "Armoury", "Shrine", "Bard's hall", "Diviner's hut",
            "Barracks", "Long house",
            "Torite hall", "Poison garden", "Archery range"),
        Enemies = new Dictionary<string, Phrase>(StringComparer.OrdinalIgnoreCase)
        {
            ["Collector"] = Phrase.Todo("{n?Collector|# Collectors}"),
            ["Cutthroat"] = Phrase.Todo("{n?Cutthroat|# Cutthroats}"),
            ["Duelist"] = Phrase.Todo("{n?Duelist|# Duelists}"),

            // A Japanese word, which has no other form for a number.
            ["Kabukimono"] = Phrase.Todo("{n?Kabukimono|# Kabukimono}"),
            ["Senior Student"] = Phrase.Todo("{n?Senior Student|# Senior Students}"),
            ["Kurogane"] = Phrase.Todo("{n?Kurogane|# Kuroganes}"),
        },
        Epithets = Same(
            "Rib-Breaker", "Mouth of the Mist", "Nine Wounds", "The Red Marsh", "Bone-Gatherer", "Night-Walker",
            "Temple-Burner", "Two-Faced", "Silent Step", "Blind Fury", "Nameless"),
        Patrons = Same(
            "the clerk's office", "a temple priest", "the merchants' guild", "the regional lord", "a village headman",
            "an unknown party"),
    };

    /// <summary>A weapon held in the hand, reforged or not.</summary>
    public static string Weapon(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        // The forge's word is asked for first by the core too (Weapon.IsForged), and what stands behind it is the plain
        // name in small letters.
        return name.StartsWith(ForgedPrefix, StringComparison.Ordinal)
            && Table.Weapons.TryGetValue(name[ForgedPrefix.Length..], out Phrase? plain)
                ? _forged.With(("weapon", Small(plain.ToString())))
                : Of(Table.Weapons, name);
    }

    /// <summary>What is carried in the throwing slot.</summary>
    public static string Thrown(string name) => Of(Table.Thrown, name);

    /// <summary>A whole kit of armour.</summary>
    public static string Armour(string name) => Of(Table.Armours, name);

    /// <summary>One piece of armour.</summary>
    public static string Piece(string name) => Of(Table.Pieces, name);

    /// <summary>A temple charm.</summary>
    public static string Charm(string name) => Of(Table.Charms, name);

    /// <summary>A building of the school.</summary>
    public static string Building(string name) => Of(Table.Buildings, name);

    /// <summary>One man of the other side, with the name he is wanted by if he has one.</summary>
    /// <remarks>Never for a man of the dojo: the player may have called him "Duelist", and that is his name.</remarks>
    public static string Enemy(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        return BountyName.TryRead(name, out string kind, out string epithet)
            ? _wanted.With(("kind", Enemy(kind)), ("epithet", Epithet(epithet)))
            : Table.Enemies.TryGetValue(name, out Phrase? known) ? known.With(("n", 1)) : name;
    }

    /// <summary>The men of one kind in the number they come in: "Duelist", "2 Collectors".</summary>
    public static string Enemies(string name, int count)
    {
        ArgumentNullException.ThrowIfNull(name);

        return Table.Enemies.TryGetValue(name, out Phrase? known) ? known.With(("n", count))
            : count == 1 ? Enemy(name)
            : _unknownKind.With(("n", count), ("kind", name));
    }

    /// <summary>What a wanted man is called by.</summary>
    public static string Epithet(string name) => Of(Table.Epithets, name);

    /// <summary>Who put a contract on the board, as he is named in the middle of a sentence.</summary>
    public static string Patron(string name) => Of(Table.Patrons, name);

    private static string Of(IReadOnlyDictionary<string, Phrase> known, string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return known.TryGetValue(name, out Phrase? phrase) ? phrase.ToString() : name;
    }

    private static string Small(string text)
    {
        string first = text[..1];
        return (Speech.Now == Language.Turkish ? TurkishCase.Lower(first) : first.ToLowerInvariant()) + text[1..];
    }

    private static Dictionary<string, Phrase> Same(params string[] names) =>
        names.ToDictionary(name => name, Phrase.Todo, StringComparer.OrdinalIgnoreCase);
}

/// <summary>The names by what they are names of, each under what the core calls it.</summary>
/// <remarks>
/// An enemy's phrase counts him with <c>n</c>. The rest have no holes.
/// </remarks>
internal sealed record NameTable
{
    public required IReadOnlyDictionary<string, Phrase> Weapons { get; init; }

    public required IReadOnlyDictionary<string, Phrase> Thrown { get; init; }

    public required IReadOnlyDictionary<string, Phrase> Armours { get; init; }

    public required IReadOnlyDictionary<string, Phrase> Pieces { get; init; }

    public required IReadOnlyDictionary<string, Phrase> Charms { get; init; }

    public required IReadOnlyDictionary<string, Phrase> Buildings { get; init; }

    public required IReadOnlyDictionary<string, Phrase> Enemies { get; init; }

    public required IReadOnlyDictionary<string, Phrase> Epithets { get; init; }

    public required IReadOnlyDictionary<string, Phrase> Patrons { get; init; }
}
