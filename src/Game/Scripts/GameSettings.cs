using Domina.Chat;
using Domina.Presentation;
using Domina.Presentation.Text;
using Godot;

namespace Domina.Game;

/// <summary>
/// The few settings the game can actually honour, kept beside the save.
/// </summary>
/// <remarks>
/// <para>
/// The design's settings sheet has four panels (design canvas → 6d). One of them — sound — has nothing
/// behind it in this build, and a switch that moves without changing anything is worse than an empty
/// shelf: it teaches the player that the sheet lies. What is here is what the build does: the window and
/// its size, whether a frame waits for the screen, how large the interface is set, whether the yard names
/// its own destinations, which key does what, and which channel's chat is read.
/// </para>
/// <para>
/// They are written into <c>user://settings.cfg</c> rather than into the term's save: they belong to
/// the person playing, not to the term being played, and a new term must not put the text size back.
/// </para>
/// </remarks>
public static class GameSettings
{
    /// <summary>Where the settings are kept.</summary>
    private const string Path = "user://settings.cfg";

    private const string Section = "domina";

    /// <summary>The keys have a section of their own: they are taken whole or not at all.</summary>
    private const string HandSection = "hands";

    private const string ChatSection = "chat";

    /// <summary>The longest channel name kept; what is longer than this was not a name.</summary>
    public const int LongestChannel = 64;

    /// <summary>The interface at its designed size.</summary>
    public const float BaseScale = 1f;

    /// <summary>One step up, for a player who cannot comfortably read the base.</summary>
    public const float LargeScale = 1.12f;

    /// <summary>
    /// What the game speaks. It is kept here and never in a term: a save and a journal are the same file in every
    /// language.
    /// </summary>
    public static Language Language
    {
        get => Speech.Now;
        set => Speech.Now = value;
    }

    /// <summary>Whether the interface is set one step larger than it is drawn.</summary>
    public static bool LargeText { get; set; }

    /// <summary>
    /// The guide: whether every place in the yard keeps its name showing, and what a new player has been told.
    /// </summary>
    public static YardGuide Guide { get; private set; } = new();

    /// <summary>
    /// No flicker, nothing that moves only for the look of it: the yard's men hold their drill and the flames
    /// stand. The fighting, the clock and the day still run.
    /// </summary>
    public static bool ReducedMotion { get; set; }

    /// <summary>How long a line of the day's report holds before the next takes its place, in seconds.</summary>
    public static double LogHold { get; set; } = 6;

    /// <summary>Whether the window is borderless and fills the screen.</summary>
    public static bool Borderless { get; set; }

    /// <summary>
    /// The window's size when one was chosen here; <c>null</c> leaves it as the game opened it.
    /// </summary>
    /// <remarks>
    /// A window dragged to a size of its own is not written down: the row that sets this says a size, and
    /// it has to be the size the player will get next time.
    /// </remarks>
    public static Vector2I? WindowSize { get; set; }

    /// <summary>Whether a frame waits for the screen before it is shown.</summary>
    public static bool VSync { get; set; } = true;

    /// <summary>
    /// Whether the paper is grained, its edges inked and the hour washed over the world.
    /// </summary>
    /// <remarks>
    /// On by default, because it is the look the game is drawn for (GDD §12). It is a switch rather
    /// than a fixture because the whole of it sits over the text: a small screen, a projector or an
    /// eye that wants the page flat is a reason to take it off, and taking it off costs nothing but
    /// the look.
    /// </remarks>
    public static bool PaperGrain { get; set; } = true;

    /// <summary>How much of what a blade does is drawn. The fight itself is the same at every level.</summary>
    public static GoreLevel Gore { get; set; } = GoreLevel.AsDrawn;

    /// <summary>The top step of a volume.</summary>
    public const int LoudestVolume = 10;

    private const int SoundAsItCame = 8;

    private const int MusicAsItCame = 6;

    /// <summary>How loud the fight and the place are, in steps from 0 to <see cref="LoudestVolume"/>.</summary>
    public static int SoundVolume { get; set; } = SoundAsItCame;

    /// <summary>How loud the music is, apart from the rest: a streamer may want it off and the blows on.</summary>
    public static int MusicVolume { get; set; } = MusicAsItCame;

    /// <summary>
    /// The chat to read. Off until the streamer turns it on; nothing in it is secret, and it needs no account.
    /// </summary>
    public static ChatSettings Chat { get; set; } = ChatSettings.Off;

    /// <summary>The words the streamer keeps out of the men's names, beside the ones the game came with.</summary>
    public static IReadOnlyList<string> BlockedNames { get; set; } = [];

    /// <summary>The chat commands that are answered.</summary>
    public static ChatCommands Commands { get; set; } = ChatCommands.All;

    private static bool _opened;

    /// <summary>Reads the settings back, or leaves the defaults standing when there is no file yet.</summary>
    public static void Load()
    {
        ConfigFile file = new();

        if (file.Load(Path) != Error.Ok)
        {
            return;
        }

        Language = Speech.Read(
            file.GetValue(Section, "language", string.Empty) is { VariantType: Variant.Type.String } spoken ? spoken.AsString() : null);
        LargeText = (bool)file.GetValue(Section, "large_text", LargeText);
        ReadGuide(file);
        ReducedMotion = (bool)file.GetValue(Section, "reduced_motion", ReducedMotion);
        LogHold = (double)file.GetValue(Section, "log_hold", LogHold);
        Borderless = (bool)file.GetValue(Section, "borderless", Borderless);
        PaperGrain = (bool)file.GetValue(Section, "paper_grain", PaperGrain);
        VSync = (bool)file.GetValue(Section, "vsync", VSync);
        Gore = GoreModel.Read(
            file.GetValue(Section, "gore", string.Empty) is { VariantType: Variant.Type.String } gore ? gore.AsString() : null);
        SoundVolume = Volume(file, "sound_volume", SoundAsItCame);
        MusicVolume = Volume(file, "music_volume", MusicAsItCame);
        WindowSize = null;

        Variant reads = file.GetValue(ChatSection, "on", false);
        Variant channel = file.GetValue(ChatSection, "twitch_channel", string.Empty);
        Chat = new ChatSettings
        {
            Enabled = reads.VariantType == Variant.Type.Bool && reads.AsBool(),
            Channel = channel.VariantType == Variant.Type.String && channel.AsString() is { Length: <= LongestChannel } name
                ? name
                : string.Empty,
        };

        // Read one by one: a file edited by hand may hold a word that cannot be used, and the rest still count.
        Variant blocked = file.GetValue(ChatSection, "blocked_names", System.Array.Empty<string>());
        List<string> words = [];
        foreach (string typed in blocked.VariantType == Variant.Type.PackedStringArray ? blocked.AsStringArray() : [])
        {
            if (UsernameFilter.Refuses(typed, out string word) is null
                && !words.Contains(word)
                && words.Count < UsernameFilter.MostEntries)
            {
                words.Add(word);
            }
        }

        BlockedNames = words;
        Variant off = file.GetValue(ChatSection, "commands_off", System.Array.Empty<string>());
        Commands = ChatCommandSwitches.ReadOff(off.VariantType == Variant.Type.PackedStringArray ? off.AsStringArray() : []);

        // A size written on a larger screen than the one the game is on now would open a window whose way
        // out is off the edge of it.
        Vector2I size = new(Number(file, Section, "window_width"), Number(file, Section, "window_height"));
        Vector2I room = Room();

        if (WindowSizes.Sound(size.X, size.Y, room.X, room.Y))
        {
            WindowSize = size;
        }

        Hands.Book.Read(
            act => Number(file, HandSection, $"{Hands.Action(act)}_key"),
            act => Number(file, HandSection, $"{Hands.Action(act)}_button"));
    }

    /// <remarks>
    /// Before the guide there was one switch, off until it was turned on, that kept the names up. A file that has
    /// it on asked for the names, so they stay up past the first term. Off, it says nothing: it was never chosen.
    /// </remarks>
    private static void ReadGuide(ConfigFile file)
    {
        bool Read(string key, bool otherwise) =>
            file.GetValue(Section, key, otherwise) is { VariantType: Variant.Type.Bool } value ? value.AsBool() : otherwise;

        bool asked = Read("name_destinations", false);
        // A file from before the slips were counted has no list, and then nothing has been told.
        Variant told = file.GetValue(Section, "guide_told", System.Array.Empty<string>());
        Guide.Restore(
            Read("yard_guide", true),
            Read("first_term_over", asked),
            told.VariantType == Variant.Type.PackedStringArray ? told.AsStringArray() : []);
    }

    /// <summary>
    /// Asks whether the guide has this to tell now, and if so writes down that it has been told.
    /// </summary>
    public static bool Tells(GuideMoment moment)
    {
        if (!Guide.IsDue(moment))
        {
            return false;
        }

        Told(moment);
        return true;
    }

    /// <summary>Writes down that it has been told.</summary>
    public static void Told(GuideMoment moment)
    {
        if (Guide.Tell(moment))
        {
            Save();
        }
    }

    /// <summary>
    /// Is the player's hand on a pad? The guide names one key, and it is the one under his thumb.
    /// </summary>
    public static bool OnPad { get; private set; }

    /// <summary>Notes what the hand is on, from anything it does.</summary>
    /// <returns>Whether it has changed over.</returns>
    public static bool Notice(InputEvent @event)
    {
        bool? pad = @event switch
        {
            InputEventJoypadButton => true,

            // A stick at rest is never quite still.
            InputEventJoypadMotion moved => Math.Abs(moved.AxisValue) > 0.5f ? true : null,
            InputEventKey or InputEventMouseButton => false,
            _ => null,
        };

        if (pad is not bool now || now == OnPad)
        {
            return false;
        }

        OnPad = now;
        return true;
    }

    /// <summary>The line of the guide, with the key it speaks of as it is set now.</summary>
    public static string Line(GuideMoment moment, GuideDay today)
    {
        HandAct act = moment == GuideMoment.Hour ? HandAct.StopTheWorld : HandAct.Take;
        return GuideWords.Line(moment, today, OnPad ? Hands.ButtonName(act) : Hands.KeyName(act));
    }

    /// <summary>Writes them down. Called whenever one of them is changed, because there is no OK button.</summary>
    public static void Save()
    {
        ConfigFile file = new();
        file.SetValue(Section, "language", Speech.Write(Language));
        file.SetValue(Section, "large_text", LargeText);
        file.SetValue(Section, "yard_guide", Guide.On);
        file.SetValue(Section, "first_term_over", Guide.FirstTermOver);
        file.SetValue(Section, "guide_told", Guide.Told.Select(moment => moment.ToString()).ToArray());
        file.SetValue(Section, "reduced_motion", ReducedMotion);
        file.SetValue(Section, "log_hold", LogHold);
        file.SetValue(Section, "borderless", Borderless);
        file.SetValue(Section, "paper_grain", PaperGrain);
        file.SetValue(Section, "vsync", VSync);
        file.SetValue(Section, "gore", GoreModel.Write(Gore));
        file.SetValue(Section, "sound_volume", SoundVolume);
        file.SetValue(Section, "music_volume", MusicVolume);

        if (WindowSize is Vector2I size)
        {
            file.SetValue(Section, "window_width", size.X);
            file.SetValue(Section, "window_height", size.Y);
        }

        file.SetValue(ChatSection, "on", Chat.Enabled);
        file.SetValue(ChatSection, "twitch_channel", Chat.Channel);
        file.SetValue(ChatSection, "blocked_names", BlockedNames.ToArray());
        file.SetValue(ChatSection, "commands_off", ChatCommandSwitches.WriteOff(Commands));

        foreach (HandAct act in KeyBook.Acts)
        {
            file.SetValue(HandSection, $"{Hands.Action(act)}_key", Hands.Book.KeyOf(act));
            file.SetValue(HandSection, $"{Hands.Action(act)}_button", Hands.Book.ButtonOf(act));
        }

        file.Save(Path);
    }

    /// <summary>Puts every setting back to how the game came. The terms kept are not touched.</summary>
    /// <remarks>
    /// Nor are the blocked names: they are a guard and not a taste, and a streamer who puts his window back must not
    /// find on the next stream that the guard went with it. The list has its own way to take a word off.
    /// Nor is the language: the question before this does not name it, and a game that answered in a language the
    /// player may not read would hide the way back.
    /// </remarks>
    public static void PutBack()
    {
        LargeText = false;
        Guide = new YardGuide { Today = Guide.Today };
        ReducedMotion = false;
        LogHold = 6;
        Borderless = false;
        PaperGrain = true;
        VSync = true;
        Gore = GoreLevel.AsDrawn;
        SoundVolume = SoundAsItCame;
        MusicVolume = MusicAsItCame;
        WindowSize = null;
        Chat = ChatSettings.Off;
        Commands = ChatCommands.All;
        Hands.Book.PutBack();
    }

    /// <summary>The room a window has on the screen it is on, less the taskbar.</summary>
    public static Vector2I Room() => DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen()).Size;

    /// <summary>
    /// Sets the window to a size and stands it in the middle of the screen; <c>null</c> is the size the
    /// game opens at.
    /// </summary>
    public static void Resize(Vector2I? size)
    {
        Rect2I room = DisplayServer.ScreenGetUsableRect(DisplayServer.WindowGetCurrentScreen());
        Vector2I to = size ?? new Vector2I(
            (int)ProjectSettings.GetSetting("display/window/size/window_width_override"),
            (int)ProjectSettings.GetSetting("display/window/size/window_height_override"));

        DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
        DisplayServer.WindowSetSize(to);

        // The title bar stands above the size that was asked for, so it is the whole of it that is centred,
        // and never higher than the screen.
        Vector2I frame = DisplayServer.WindowGetSizeWithDecorations();
        Vector2I bar = DisplayServer.WindowGetPosition() - DisplayServer.WindowGetPositionWithDecorations();
        Vector2I corner = room.Position + ((room.Size - frame) / 2);
        DisplayServer.WindowSetPosition(corner.Max(room.Position) + bar);
    }

    /// <summary>A volume out of the file, or the one the game came with when the file has none that is one.</summary>
    private static int Volume(ConfigFile file, string key, int otherwise) =>
        Number(file, Section, key) is >= 0 and <= LoudestVolume and int steps ? steps : otherwise;

    /// <summary>A whole number out of the file, or a number nothing takes when it is not one.</summary>
    private static int Number(ConfigFile file, string section, string key)
    {
        Variant value = file.GetValue(section, key, -1);
        return value.VariantType == Variant.Type.Int && value.AsInt64() is >= 0 and <= int.MaxValue
            ? (int)value.AsInt64()
            : -1;
    }

    /// <summary>
    /// Puts the settings into effect on the window the game is running in.
    /// </summary>
    /// <remarks>
    /// The text size is the viewport's own scale rather than a font size passed down through every
    /// label: the sheets are laid out against the design's 1920×1080 and a larger face inside the same
    /// box would push an act off the foot of the paper, while scaling the whole stage keeps every sheet
    /// holding at either size — which is what the design promises.
    /// </remarks>
    public static void Apply(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        window.ContentScaleFactor = LargeText ? LargeScale : BaseScale;
        Hands.Apply();
        FightSound.SetVolumes(SoundVolume, MusicVolume);

        DisplayServer.VSyncMode wait = VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled;

        if (DisplayServer.WindowGetVsyncMode() != wait)
        {
            DisplayServer.WindowSetVsyncMode(wait);
        }

        // The window is touched only when it is not already as it is wanted. Every other setting comes
        // through here as well, and turning the letters up must not put back a window the player had
        // dragged or maximised.
        bool whole = DisplayServer.WindowGetMode() is DisplayServer.WindowMode.Fullscreen
            or DisplayServer.WindowMode.ExclusiveFullscreen;

        if (Borderless && !whole)
        {
            DisplayServer.WindowSetMode(DisplayServer.WindowMode.Fullscreen);
        }
        else if (!Borderless && whole)
        {
            Resize(WindowSize);
        }
        else if (!Borderless && !_opened && WindowSize is Vector2I size)
        {
            Resize(size);
        }

        _opened = true;
    }
}
