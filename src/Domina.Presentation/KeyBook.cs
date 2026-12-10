using System.Globalization;

namespace Domina.Presentation;

/// <summary>The things a hand can be told to do somewhere else.</summary>
public enum HandAct
{
    /// <summary>Press what the hand is on.</summary>
    Take,

    /// <summary>Close what is open.</summary>
    Close,

    /// <summary>Stop the world, or let it run again.</summary>
    StopTheWorld,

    /// <summary>Turn a long page up.</summary>
    PageUp,

    /// <summary>Turn a long page down.</summary>
    PageDown,
}

/// <summary>What came of asking for a key.</summary>
/// <param name="Refused">Why it was not taken, in words; <c>null</c> when it was.</param>
/// <param name="Traded">The act that had the key and was given the old one for it.</param>
public readonly record struct KeyAnswer(string? Refused, HandAct? Traded = null);

/// <summary>
/// Which key and which pad button does each thing, and what may be changed about that.
/// </summary>
/// <remarks>
/// <para>
/// Every act always has one key and one button, and no two acts share either: a key asked for by a second act
/// is <b>traded</b>, so nothing can be left without a way to be done and nothing does two things at once. The
/// arrows, Tab and the D-pad cannot be given away, because they are how the player would walk back to this
/// sheet and undo it.
/// </para>
/// <para>
/// The keys are the engine's own numbers, kept as plain numbers: this side does not know the engine, and the
/// rules are worth testing without a window.
/// </para>
/// </remarks>
public sealed class KeyBook
{
    // The engine's numbers for the keys the rules name. Printed keys carry their own character's code.
    private const long Special = 1L << 22;
    private const long Escape = Special | 1;
    private const long Tab = Special | 2;
    private const long BackTab = Special | 3;
    private const long Enter = Special | 5;
    private const long PageUpKey = Special | 0x13;
    private const long PageDownKey = Special | 0x14;
    private const long Space = 32;

    /// <summary>The Enter on the number block. It does whatever the big one does.</summary>
    public const long KeypadEnter = Special | 6;

    /// <summary>The big Enter.</summary>
    public const long MainEnter = Enter;

    private static readonly Dictionary<HandAct, (long Key, int Button)> AsBuilt = new()
    {
        [HandAct.Take] = (Enter, 0),
        [HandAct.Close] = (Escape, 1),
        [HandAct.StopTheWorld] = (Space, 6),
        [HandAct.PageUp] = (PageUpKey, 9),
        [HandAct.PageDown] = (PageDownKey, 10),
    };

    private static readonly Dictionary<int, string> Buttons = new()
    {
        [0] = "A",
        [1] = "B",
        [2] = "X",
        [3] = "Y",
        [4] = "Back",
        [6] = "Start",
        [7] = "L3",
        [8] = "R3",
        [9] = "LB",
        [10] = "RB",
    };

    private readonly Dictionary<HandAct, (long Key, int Button)> _held = new(AsBuilt);

    /// <summary>Every act there is, in the order the sheet lists them.</summary>
    public static IReadOnlyList<HandAct> Acts { get; } =
        [HandAct.Take, HandAct.Close, HandAct.StopTheWorld, HandAct.PageUp, HandAct.PageDown];

    /// <summary>Is every key and button where the game came with it?</summary>
    public bool IsAsBuilt => Acts.All(act => _held[act] == AsBuilt[act]);

    /// <summary>The key that does it.</summary>
    public long KeyOf(HandAct act) => _held[act].Key;

    /// <summary>The pad button that does it.</summary>
    public int ButtonOf(HandAct act) => _held[act].Button;

    /// <summary>Asks for a key.</summary>
    public KeyAnswer AskKey(HandAct act, long key)
    {
        key = key == KeypadEnter ? Enter : key;

        if (WhyNotKey(key) is string because)
        {
            return new KeyAnswer(because);
        }

        HandAct? had = Holder(other => other.Key == key);
        long old = _held[act].Key;
        _held[act] = _held[act] with { Key = key };

        if (had is HandAct other && other != act)
        {
            _held[other] = _held[other] with { Key = old };
            return new KeyAnswer(null, other);
        }

        return new KeyAnswer(null);
    }

    /// <summary>Asks for a pad button.</summary>
    public KeyAnswer AskButton(HandAct act, int button)
    {
        if (!Buttons.ContainsKey(button))
        {
            return new KeyAnswer(button is >= 11 and <= 14
                ? "The D-pad goes from thing to thing and cannot be given away."
                : "That button has no name here. Choose another.");
        }

        HandAct? had = Holder(other => other.Button == button);
        int old = _held[act].Button;
        _held[act] = _held[act] with { Button = button };

        if (had is HandAct other && other != act)
        {
            _held[other] = _held[other] with { Button = old };
            return new KeyAnswer(null, other);
        }

        return new KeyAnswer(null);
    }

    /// <summary>Puts every key and button back where the game came with it.</summary>
    public void PutBack()
    {
        foreach (HandAct act in Acts)
        {
            _held[act] = AsBuilt[act];
        }
    }

    /// <summary>
    /// Reads a written-down set back. A set that could not have been made on the sheet is not taken at all.
    /// </summary>
    /// <remarks>
    /// The file is a text file and gets edited. Taking the good half of a broken set could leave one key
    /// doing two things, or nothing closing a sheet.
    /// </remarks>
    /// <param name="key">The key written for an act; anything out of range when there is none.</param>
    /// <param name="button">The button written for an act.</param>
    /// <returns>Whether the set was taken.</returns>
    public bool Read(Func<HandAct, long> key, Func<HandAct, long> button)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(button);

        PutBack();
        Dictionary<HandAct, (long Key, long Button)> read = Acts.ToDictionary(act => act, act => (key(act), button(act)));

        bool sound = read.Values.All(one =>
                WhyNotKey(one.Key) is null && one.Key != KeypadEnter
                && one.Button is >= 0 and <= 10 && Buttons.ContainsKey((int)one.Button))
            && read.Values.Select(one => one.Key).Distinct().Count() == Acts.Count
            && read.Values.Select(one => one.Button).Distinct().Count() == Acts.Count;

        if (sound)
        {
            foreach (HandAct act in Acts)
            {
                _held[act] = (read[act].Key, (int)read[act].Button);
            }
        }

        return sound;
    }

    /// <summary>What the act is called on the sheet.</summary>
    public static string NameOf(HandAct act) => act switch
    {
        HandAct.Take => "Take what you are on",
        HandAct.Close => "Close what is open",
        HandAct.StopTheWorld => "Stop the world",
        HandAct.PageUp => "Turn a page up",
        _ => "Turn a page down",
    };

    /// <summary>What a pad button is called.</summary>
    public static string ButtonName(int button) =>
        Buttons.GetValueOrDefault(button, button.ToString(CultureInfo.InvariantCulture));

    /// <summary>What a key is called, given the engine's own word for it.</summary>
    public static string KeyName(long key, string engine) => key switch
    {
        Escape => "Esc",
        PageUpKey => "Page Up",
        PageDownKey => "Page Down",
        _ => engine,
    };

    private static string? WhyNotKey(long key)
    {
        if (key is >= (Special | 0x0F) and <= (Special | 0x12) or Tab or BackTab)
        {
            return "The arrows and Tab go from thing to thing and cannot be given away.";
        }

        if (key is >= (Special | 0x15) and <= (Special | 0x1B))
        {
            return "Shift, Ctrl, Alt and the lock keys do nothing on their own. Choose another.";
        }

        // Every key below the engine's own block is named by the character on it, and the bundled face
        // carries only the plain ones: a prompt with a hole in it is worse than a key refused.
        bool printed = key is >= Space and < 127;
        bool named = key is >= Escape and < Special + 0x1000;
        return printed || named ? null : "That key has no name here. Choose another.";
    }

    private HandAct? Holder(Func<(long Key, int Button), bool> has)
    {
        foreach (HandAct act in Acts)
        {
            if (has(_held[act]))
            {
                return act;
            }
        }

        return null;
    }
}
