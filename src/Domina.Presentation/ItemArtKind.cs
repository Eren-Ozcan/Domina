using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>The things the screens have a drawing for.</summary>
public enum ItemArtKind
{
    /// <summary>Nothing to draw.</summary>
    None,

    /// <summary>The one-handed sword, with its scabbard.</summary>
    Katana,

    /// <summary>The field sword.</summary>
    Nodachi,

    /// <summary>The spear.</summary>
    Yari,

    /// <summary>The studded club.</summary>
    Tetsubo,

    /// <summary>The iron bar with one hook.</summary>
    Jitte,

    /// <summary>The iron fork with two.</summary>
    Sai,

    /// <summary>The knife.</summary>
    Tanto,

    /// <summary>The knife with something on it.</summary>
    PoisonedTanto,

    /// <summary>Bare hands.</summary>
    Fists,

    /// <summary>The throwing star.</summary>
    Shuriken,

    /// <summary>The star with something on it.</summary>
    PoisonedShuriken,

    /// <summary>The spear short enough to throw.</summary>
    ThrowingSpear,

    /// <summary>The long bow.</summary>
    Yumi,

    /// <summary>The training robe.</summary>
    Keikogi,

    /// <summary>The laced cuirass the stall sells.</summary>
    DoMaru,

    /// <summary>The smith's great armour.</summary>
    OYoroi,

    /// <summary>The armoured sleeve.</summary>
    Kote,

    /// <summary>The smith's sleeve.</summary>
    HeavyKote,

    /// <summary>The shin guard.</summary>
    Suneate,

    /// <summary>The smith's shin guard.</summary>
    HeavySuneate,

    /// <summary>The helmet.</summary>
    Kabuto,

    /// <summary>The charm for accuracy.</summary>
    SteadyHand,

    /// <summary>The charm for defence.</summary>
    IronGate,

    /// <summary>The charm for stamina.</summary>
    LongBreath,

    /// <summary>The charm for will.</summary>
    QuietMind,

    /// <summary>The charm for evasion.</summary>
    SwiftFoot,

    /// <summary>A bale of rice.</summary>
    Rice,

    /// <summary>A bucket of water.</summary>
    Water,

    /// <summary>A jar of medicine.</summary>
    Medicine,

    /// <summary>A flask of sake and its cup.</summary>
    Sake,

    /// <summary>Gold coin.</summary>
    Gold,
}

/// <summary>Which drawing a thing in the catalogue has.</summary>
/// <remarks>
/// The catalogue knows its things by name, and a forge writes a word in front of one. The rarer name is asked
/// first (the heavy sleeve before the sleeve, the poisoned knife before the knife), and a thing nobody has drawn
/// yet gets no drawing rather than a wrong one.
/// </remarks>
public static class ItemArtKinds
{
    /// <summary>The drawing of a weapon, reforged or not.</summary>
    public static ItemArtKind Of(Weapon? weapon) => OfWeapon(weapon?.Name);

    /// <summary>The drawing of what is in the throwing slot.</summary>
    public static ItemArtKind Of(ThrownWeapon? thrown) => OfWeapon(thrown?.Name);

    /// <summary>The drawing of a weapon a screen knows only by name.</summary>
    public static ItemArtKind OfWeapon(string? name)
    {
        string plain = Plain(name);
        bool poisoned = plain.Contains("poison", StringComparison.Ordinal);
        return plain switch
        {
            _ when plain.Contains("nodachi", StringComparison.Ordinal) => ItemArtKind.Nodachi,
            _ when plain.Contains("katana", StringComparison.Ordinal) => ItemArtKind.Katana,
            _ when plain.Contains("throwing spear", StringComparison.Ordinal) => ItemArtKind.ThrowingSpear,
            _ when plain.Contains("yari", StringComparison.Ordinal) => ItemArtKind.Yari,
            _ when plain.Contains("tetsubo", StringComparison.Ordinal) => ItemArtKind.Tetsubo,
            _ when plain.Contains("jitte", StringComparison.Ordinal) => ItemArtKind.Jitte,
            _ when plain.Contains("tanto", StringComparison.Ordinal) => poisoned ? ItemArtKind.PoisonedTanto : ItemArtKind.Tanto,
            _ when plain.Contains("shuriken", StringComparison.Ordinal) => poisoned ? ItemArtKind.PoisonedShuriken : ItemArtKind.Shuriken,
            _ when plain.Contains("yumi", StringComparison.Ordinal) => ItemArtKind.Yumi,
            _ when plain.Contains("fists", StringComparison.Ordinal) => ItemArtKind.Fists,
            _ when plain.Split(' ').Contains("sai") => ItemArtKind.Sai,
            _ => ItemArtKind.None,
        };
    }

    /// <summary>The drawing of a piece of armour, or of a whole kit by the name of it.</summary>
    public static ItemArtKind OfArmour(string? name)
    {
        string plain = Plain(name);
        bool heavy = plain.Contains("heavy", StringComparison.Ordinal);
        return plain switch
        {
            _ when plain.Contains("yoroi", StringComparison.Ordinal) => ItemArtKind.OYoroi,
            _ when plain.Contains("do-maru", StringComparison.Ordinal) => ItemArtKind.DoMaru,
            _ when plain.Contains("keikogi", StringComparison.Ordinal) => ItemArtKind.Keikogi,
            _ when plain.Contains("kabuto", StringComparison.Ordinal) => ItemArtKind.Kabuto,
            _ when plain.Contains("kote", StringComparison.Ordinal) => heavy ? ItemArtKind.HeavyKote : ItemArtKind.Kote,
            _ when plain.Contains("suneate", StringComparison.Ordinal) => heavy ? ItemArtKind.HeavySuneate : ItemArtKind.Suneate,
            _ => ItemArtKind.None,
        };
    }

    /// <summary>The drawing of a temple charm.</summary>
    public static ItemArtKind Of(OmamoriKind charm) => charm switch
    {
        OmamoriKind.SteadyHand => ItemArtKind.SteadyHand,
        OmamoriKind.IronGate => ItemArtKind.IronGate,
        OmamoriKind.LongBreath => ItemArtKind.LongBreath,
        OmamoriKind.QuietMind => ItemArtKind.QuietMind,
        OmamoriKind.SwiftFoot => ItemArtKind.SwiftFoot,
        _ => ItemArtKind.None,
    };

    /// <summary>Is it a weapon a man with one arm cannot hold?</summary>
    public static bool TakesBothHands(ItemArtKind kind) => kind is ItemArtKind.Nodachi or ItemArtKind.Yari or ItemArtKind.Tetsubo;

    /// <summary>Is it long enough to be laid flat on a wide plate?</summary>
    public static bool IsLong(ItemArtKind kind) => kind is >= ItemArtKind.Katana and <= ItemArtKind.PoisonedTanto
        or ItemArtKind.ThrowingSpear;

    private static string Plain(string? name) =>
        (name ?? string.Empty).ToLowerInvariant().Replace('ō', 'o').Replace('ū', 'u');
}
