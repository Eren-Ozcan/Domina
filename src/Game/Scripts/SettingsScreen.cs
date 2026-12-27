using Domina.Chat;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The settings sheet: what the build can be told to do, and what it says about what it cannot.
/// </summary>
/// <remarks>
/// <para>
/// <b>A row is a label and its reading; the sentence about it waits to be asked for.</b> The clause
/// each setting used to print under itself now goes to the chalk line at the foot of the sheet, where
/// the hand or the keyboard focus fetches it (<see cref="UiKit.Explains{T}"/>, and
/// docs/DESIGN-REFERENCES.md → "How much a line of interface may say"). What a setting is set to is
/// still on the control, because that is what the player came to read.
/// </para>
/// <para>
/// The sheet is still honest about what the build has nothing behind: the chat of Kick is
/// named and said to be unwired, rather than given a switch that moves and does nothing. A volume is offered only where the build has recordings.
/// </para>
/// </remarks>
public sealed partial class SettingsScreen : CanvasLayer
{
    /// <summary>Closed, back to whatever it opened over.</summary>
    public Action? Closed { get; set; }

    /// <summary>Called whenever a setting changes, so the yard can take up its new state at once.</summary>
    public Action? Changed { get; set; }

    /// <summary>How the chat stands, in a sentence.</summary>
    public Func<string>? ChatSaid { get; set; }

    /// <summary>What went wrong with the chat and has passed; empty when nothing did.</summary>
    public Func<string>? ChatTrouble { get; set; }

    private LineEdit _channel = null!;
    private Label _chatSaid = null!;
    private Label _chatTrouble = null!;

    private Label _line = null!;
    private Control _page = null!;
    private KeyCatch _catch = null!;

    /// <summary>Every control whose words follow a setting, so that putting one back reprints them all.</summary>
    private readonly List<Action> _reprints = [];

    public override void _Ready()
    {
        Control page = new() { AnchorRight = 1, AnchorBottom = 1, Theme = UiKit.Theme };
        AddChild(page);
        _page = page;
        page.AddChild(UiKit.Dim(0.72f));
        SheetHold.On(page, cancel: Leave);

        // After the hold, so that it is asked first (see KeyCatch).
        _catch = new KeyCatch();
        page.AddChild(_catch);

        // It opens over the title as well as over the yard, so it does not say where it goes back to.
        Button back = new() { Text = "close ×" };

        back.Pressed += Leave;

        VBoxContainer sheet = UiKit.Sheet(
            page,
            "Settings",
            back,
            "They are written down as they are changed; there is nothing to confirm.",
            snug: true);

        HBoxContainer columns = new();
        columns.AddThemeConstantOverride("separation", 12);
        sheet.AddChild(columns);

        HBoxContainer foot = new();
        sheet.AddChild(foot);
        _line = UiKit.ChalkLine(sheet);

        // The two short panels stand one over the other, or the keys had no width left for two buttons a row.
        VBoxContainer first = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        first.AddThemeConstantOverride("separation", 12);
        columns.AddChild(first);

        BuildPicture(first);
        BuildReading(first);
        BuildHands(columns);

        VBoxContainer last = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        last.AddThemeConstantOverride("separation", 12);
        columns.AddChild(last);
        BuildChat(last);
        BuildSound(last);
        BuildUnwired(last);
        BuildPutBack(foot);
        PrintChat();
    }

    /// <summary>The connection comes and goes by itself, so what is said of it is read every frame.</summary>
    public override void _Process(double delta) => PrintChat();

    /// <summary>Closes the sheet; a name still being written is taken as it stands.</summary>
    private void Leave()
    {
        TakeChannel();
        Closed?.Invoke();
    }

    /// <summary>The chat: whether it is read, whose it is, how it stands, and what viewers can type.</summary>
    private void BuildChat(Control parent)
    {
        VBoxContainer panel = UiKit.Section(parent, "The chat");

        panel.AddChild(Toggle(
            "Twitch chat",
            () => GameSettings.Chat.Enabled ? "on" : "off",
            () => GameSettings.Chat = GameSettings.Chat with { Enabled = !GameSettings.Chat.Enabled },
            "The game listens to the channel's chat. It needs no account, and it says nothing there. "
            + "Where no viewer speaks, the game's own onlookers judge the fight."));

        _channel = new LineEdit
        {
            Text = GameSettings.Chat.Channel,
            PlaceholderText = "channel name",
            MaxLength = GameSettings.LongestChannel,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        _channel.TextSubmitted += _ => TakeChannel();
        _channel.FocusExited += TakeChannel;
        _reprints.Add(() => _channel.Text = GameSettings.Chat.Channel);
        UiKit.Explains(_channel, _line, "The last part of the channel's address on Twitch. Enter to write, and Enter again to take it.");

        // A pad has no letters on it; what was copied elsewhere can still be put in.
        Button paste = new() { Text = "paste" };
        paste.Pressed += () =>
        {
            string held = DisplayServer.ClipboardGet().Trim();
            _channel.Text = held.Length <= GameSettings.LongestChannel ? held : held[..GameSettings.LongestChannel];
            TakeChannel();
        };
        UiKit.Explains(paste, _line, "Writes what was last copied into the channel's name.");

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(UiKit.Body("Channel", UiKit.Ink, UiKit.BodySize, wrap: false));
        row.AddChild(_channel);
        row.AddChild(UiKit.WayOut(paste));
        panel.AddChild(row);

        _chatSaid = UiKit.Body(string.Empty, UiKit.Ink, UiKit.BodySize);
        panel.AddChild(_chatSaid);
        _chatTrouble = UiKit.Note(string.Empty);
        panel.AddChild(_chatTrouble);

        Button words = new();
        void Name() => words.Text = ChatWords.Title(GameSettings.Commands);
        Name();
        _reprints.Add(Name);
        words.Pressed += ShowWords;
        UiKit.Explains(words, _line, "The words the game answers to and what each of them does. Any of them but !no can be switched off.");

        Button blocked = new();
        void Count() => blocked.Text = GameSettings.BlockedNames.Count == 0
            ? "Blocked names"
            : $"Blocked names · {GameSettings.BlockedNames.Count.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        Count();
        _reprints.Add(Count);
        blocked.Pressed += () => ShowBlocked(Count);
        UiKit.Explains(blocked, _line, "Words no man is named after, whichever viewer has them in his name.");

        // With both counts on them and the large letters the two do not stand on one line.
        HFlowContainer slips = new();
        slips.AddThemeConstantOverride("h_separation", 12);
        slips.AddThemeConstantOverride("v_separation", 9);
        slips.AddChild(UiKit.WayOut(words));
        slips.AddChild(UiKit.WayOut(blocked));
        panel.AddChild(slips);
    }

    /// <summary>
    /// The streamer's own blocked words: one to write, and the ones there are, each with the act that takes it off.
    /// </summary>
    /// <remarks>
    /// The words the game came with are not printed. They are what a stream must not show, and this sheet can be
    /// opened on one.
    /// </remarks>
    /// <param name="counted">Called when the list has changed.</param>
    private void ShowBlocked(Action counted)
    {
        Control veil = new() { AnchorRight = 1, AnchorBottom = 1 };
        veil.AddChild(UiKit.Dim(0.6f));
        _page.AddChild(veil);

        void Close()
        {
            veil.GetParent()?.RemoveChild(veil);
            veil.QueueFree();
        }

        VBoxContainer slip = UiKit.Slip(veil, "names drawn from the chat", "Blocked names");
        slip.CustomMinimumSize = new Vector2(860, 0);
        slip.AddThemeConstantOverride("separation", 12);
        slip.AddChild(UiKit.Body(
            "kenji blocks a name that is that word, or has it set apart, as in the_kenji_7; *kenji* blocks it anywhere in a name.",
            UiKit.Ink,
            UiKit.BodySize));

        LineEdit typed = new()
        {
            PlaceholderText = "a word, or *a word*",
            MaxLength = UsernameFilter.LongestEntry,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        Button add = new() { Text = "Block it" };
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(typed);
        row.AddChild(UiKit.WayOut(add));
        slip.AddChild(row);

        Label said = UiKit.Body(string.Empty, UiKit.Brick, UiKit.BodySize);
        slip.AddChild(said);

        ScrollContainer scroll = new()
        {
            CustomMinimumSize = new Vector2(0, 260),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        slip.AddChild(scroll);
        VBoxContainer list = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(list);

        void Keep(IReadOnlyList<string> words)
        {
            GameSettings.BlockedNames = words;
            GameSettings.Save();
            Changed?.Invoke();
            counted();
            Print();
        }

        void Print()
        {
            foreach (Node old in list.GetChildren())
            {
                list.RemoveChild(old);
                old.QueueFree();
            }

            if (GameSettings.BlockedNames.Count == 0)
            {
                list.AddChild(UiKit.Note("None of your own yet."));
            }

            foreach (string word in GameSettings.BlockedNames)
            {
                HBoxContainer line = new();
                line.AddThemeConstantOverride("separation", 12);
                Label name = UiKit.OnPaper(word, UiKit.Ink, UiKit.BodySize + 1);
                name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                name.ClipText = true;
                line.AddChild(name);
                Button off = new() { Text = "remove" };
                off.Pressed += () => Keep([.. GameSettings.BlockedNames.Where(kept => kept != word)]);
                line.AddChild(UiKit.WayOut(off));
                list.AddChild(line);
            }
        }

        void Add()
        {
            string? refused = ChatStanding.Say(UsernameFilter.Refuses(typed.Text, out string word))
                ?? (GameSettings.BlockedNames.Contains(word) ? "It is on the list already."
                    : GameSettings.BlockedNames.Count >= UsernameFilter.MostEntries ? "The list is full. Take a word off first."
                    : null);
            said.Text = refused ?? string.Empty;

            if (refused is null)
            {
                typed.Text = string.Empty;
                Keep([.. GameSettings.BlockedNames, word]);
            }
        }

        add.Pressed += Add;
        typed.TextSubmitted += _ => Add();
        Print();

        slip.AddChild(UiKit.Note(
            "The game has a short list of its own as well, and does not print it here. A man who already goes by a "
            + "viewer's name you block gets another at once; a name you wrote yourself is left alone."));

        Button close = new() { Text = "close ×", SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd };
        close.Pressed += Close;
        slip.AddChild(UiKit.WayOut(close));
        SheetHold.On(veil, cancel: Close, first: () => typed);
    }

    /// <summary>
    /// The commands with a switch each, on a slip of their own: with the large letters the sheet has no room for them.
    /// </summary>
    private void ShowWords()
    {
        Control veil = new() { AnchorRight = 1, AnchorBottom = 1 };
        veil.AddChild(UiKit.Dim(0.6f));
        _page.AddChild(veil);

        void Close()
        {
            veil.GetParent()?.RemoveChild(veil);
            veil.QueueFree();
        }

        VBoxContainer slip = UiKit.Slip(veil, "in the channel's chat", "What viewers can type");
        slip.CustomMinimumSize = new Vector2(1180, 0);
        slip.AddThemeConstantOverride("separation", 14);

        GridContainer list = new() { Columns = 3 };
        list.AddThemeConstantOverride("h_separation", 28);
        list.AddThemeConstantOverride("v_separation", 12);
        slip.AddChild(list);

        foreach (ChatWord one in ChatWords.All)
        {
            Label word = UiKit.OnPaper(one.Typed, UiKit.Ink, UiKit.HeadSize, display: true);
            word.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            list.AddChild(word);
            Label meaning = UiKit.Body(one.Does, UiKit.Ink, UiKit.BodySize);
            meaning.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

            // As deep off as on, or the slip would move under the hand that is on its switches.
            meaning.CustomMinimumSize = new Vector2(0, 54);
            list.AddChild(meaning);

            if (one.Switch is not ChatCommands command)
            {
                // It has no switch, and the place where one would be says why there is none.
                Label always = UiKit.Body("always on", UiKit.Muted, UiKit.BodySize, wrap: false);
                always.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
                always.HorizontalAlignment = HorizontalAlignment.Center;
                list.AddChild(always);
                continue;
            }

            Button set = new() { CustomMinimumSize = new Vector2(96, 0) };
            void Print()
            {
                bool on = one.IsOn(GameSettings.Commands);
                set.Text = on ? "on" : "off";
                word.AddThemeColorOverride("font_color", on ? UiKit.Ink : UiKit.Muted);
                meaning.Text = one.Says(GameSettings.Commands);
                meaning.AddThemeColorOverride("font_color", on ? UiKit.Ink : UiKit.Muted);
            }

            set.Pressed += () =>
            {
                GameSettings.Commands ^= command;
                GameSettings.Save();
                Print();
                Reprint();
                Changed?.Invoke();
            };
            Print();
            Control place = UiKit.WayOut(set);
            place.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            list.AddChild(place);
        }

        slip.AddChild(UiKit.Note("The voices in a fight count once for each viewer. Kenji stands for the man's own name. "
            + "!no is a viewer's own way out, so it has no switch."));

        Button close = new() { Text = "close ×", SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd };
        close.Pressed += Close;
        slip.AddChild(UiKit.WayOut(close));
        SheetHold.On(veil, cancel: Close, first: () => close);
    }

    /// <summary>Takes the channel's name as it is written, if it is not the one already kept.</summary>
    private void TakeChannel()
    {
        string typed = _channel.Text.Trim();

        if (typed != GameSettings.Chat.Channel)
        {
            GameSettings.Chat = GameSettings.Chat with { Channel = typed };
            GameSettings.Save();
            Changed?.Invoke();
        }
    }

    private void PrintChat()
    {
        _chatSaid.Text = ChatSaid?.Invoke() ?? string.Empty;
        _chatTrouble.Text = ChatTrouble?.Invoke() ?? string.Empty;
        _chatTrouble.Visible = _chatTrouble.Text.Length > 0;
    }

    /// <summary>The window itself.</summary>
    private void BuildPicture(Control parent)
    {
        VBoxContainer panel = UiKit.Section(parent, "Picture");

        panel.AddChild(Toggle(
            "The window",
            () => GameSettings.Borderless ? "the whole screen" : "a window",
            () => GameSettings.Borderless = !GameSettings.Borderless,
            "Borderless over the whole screen, or a window that can be dragged and resized."));

        BuildSize(panel);

        panel.AddChild(Toggle(
            "Frames",
            () => GameSettings.VSync ? "in step with the screen" : "as fast as they come",
            () => GameSettings.VSync = !GameSettings.VSync,
            "In step, the picture never tears. Out of step, it answers a little sooner and works the machine harder."));

        panel.AddChild(Toggle(
            "The paper",
            () => GameSettings.PaperGrain ? "grained" : "flat",
            () => GameSettings.PaperGrain = !GameSettings.PaperGrain,
            "The grain and the colour the hour puts over the yard. Looks only."));

        panel.AddChild(Toggle(
            "Gore",
            () => GoreModel.NameOf(GameSettings.Gore),
            () => GameSettings.Gore = GoreModel.After(GameSettings.Gore),
            "From the next fight on: first the blood and the open wounds are left out, then the limbs that fall. "
            + "The log still says what a man loses. Looks only."));
    }

    /// <summary>Reading it — and being able to.</summary>
    private void BuildReading(Control parent)
    {
        VBoxContainer panel = UiKit.Section(parent, "Reading it");

        panel.AddChild(Toggle(
            "Text size",
            () => GameSettings.LargeText ? "one step up" : "as drawn",
            () => GameSettings.LargeText = !GameSettings.LargeText,
            "The whole stage is scaled, so every sheet still holds at the larger size."));

        panel.AddChild(Toggle(
            "The guide to the yard",
            () => GameSettings.Guide.On ? "on" : "off",
            GameSettings.Guide.Toggle,
            "On, every place keeps its name up, and your first days are explained on slips, each once. Off, a place "
            + "says its name when you reach it. It goes off by itself when your first term ends."));

        panel.AddChild(Toggle(
            "Reduced motion",
            () => GameSettings.ReducedMotion ? "on" : "off",
            () => GameSettings.ReducedMotion = !GameSettings.ReducedMotion,
            "On, the men in the yard hold still at their drill and the fires in a fight stop flickering; the fighting "
            + "is drawn as before."));

        // "The day log" is not offered: nothing reads it yet, and the sheet offers no switch it cannot
        // honour (docs/VISION.md, Never). It comes back with the code that honours it; GameSettings still
        // keeps its value.
    }

    /// <summary>
    /// How large the window is. Over the whole screen there is no size to choose, and the row says so.
    /// </summary>
    private void BuildSize(Control panel)
    {
        Button button = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };

        void Print()
        {
            Vector2I now = DisplayServer.WindowGetSize();
            button.Text = $"{now.X} × {now.Y}";
            button.Disabled = GameSettings.Borderless;
            UiKit.Explains(button, _line, GameSettings.Borderless
                ? "The whole screen is in use. Change it to a window first."
                : "The next size that fits this screen; after the largest it starts again.");
        }

        button.Pressed += () =>
        {
            Vector2I now = DisplayServer.WindowGetSize();
            Vector2I room = GameSettings.Room();
            (int width, int height) = WindowSizes.After((now.X, now.Y), WindowSizes.On(room.X, room.Y));
            GameSettings.WindowSize = new Vector2I(width, height);
            GameSettings.Save();
            GameSettings.Resize(GameSettings.WindowSize);
            Print();
        };

        Print();
        _reprints.Add(Print);

        // The window is dragged as well as chosen, and the row says the size it is.
        _page.Resized += Print;
        panel.AddChild(Row("Its size", UiKit.WayOut(button)));
    }

    /// <summary>The hands: which key does what, and which button on a pad.</summary>
    private void BuildHands(Control parent)
    {
        VBoxContainer panel = UiKit.Section(parent, "Hands", ratio: 1.15f);
        panel.AddChild(Reading("Go from thing to thing", "the arrows, or the D-pad"));

        GridContainer keys = new() { Columns = 3 };
        keys.AddThemeConstantOverride("h_separation", 10);
        keys.AddThemeConstantOverride("v_separation", 9);
        panel.AddChild(keys);

        keys.AddChild(new Control());
        keys.AddChild(UiKit.Note("key", wrap: false));
        keys.AddChild(UiKit.Note("pad", wrap: false));

        foreach (HandAct act in KeyBook.Acts)
        {
            Label label = UiKit.Body(KeyBook.NameOf(act), UiKit.Ink, UiKit.BodySize, wrap: false);
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            keys.AddChild(label);
            keys.AddChild(BuildKey(act, button: false));
            keys.AddChild(BuildKey(act, button: true));
        }

        panel.AddChild(Reading("Set the clock's speed", "the strip, on the right"));
        panel.AddChild(UiKit.Note("A left click always takes what it is on."));
    }

    /// <summary>One key, or one pad button, that can be given to an act.</summary>
    private Button BuildKey(HandAct act, bool button)
    {
        Button given = new() { CustomMinimumSize = new Vector2(button ? 92 : 168, 0) };
        string name() => button ? Hands.ButtonName(act) : Hands.KeyName(act);
        string clause = button
            ? "Press, then press the pad button that should do this. The one it takes over gets the old one."
            : "Press, then press the key that should do this. The one it takes over gets the old one.";

        void Print() => given.Text = name();

        given.Pressed += () =>
        {
            given.Text = button ? "press…" : "press a key…";
            _line.Text = $"Waiting for {(button ? "a pad button" : "a key")}. "
                + $"{Hands.KeyName(HandAct.Close)}, pad {Hands.ButtonName(HandAct.Close)} or a click leaves it as it is.";

            _catch.For(
                button,
                keepsClose: act == HandAct.Close,
                caught: what =>
                {
                    KeyAnswer answer = button
                        ? Hands.Book.AskButton(act, (int)what)
                        : Hands.Book.AskKey(act, what);
                    GameSettings.Save();
                    Hands.Apply();
                    Reprint();
                    Changed?.Invoke();
                    _line.Text = answer.Refused
                        ?? (answer.Traded is HandAct other
                            ? $"{KeyBook.NameOf(act)}: {name()}. {KeyBook.NameOf(other)} has the old one: "
                                + $"{(button ? Hands.ButtonName(other) : Hands.KeyName(other))}."
                            : $"{KeyBook.NameOf(act)}: {name()}.");
                },
                calledOff: () =>
                {
                    Print();
                    _line.Text = string.Empty;
                });
        };

        Print();
        _reprints.Add(Print);
        UiKit.Explains(given, _line, clause);
        return UiKit.WayOut(given);
    }

    /// <summary>The way back to how the game came.</summary>
    private void BuildPutBack(Control foot)
    {
        Button back = new() { Text = "Put everything back" };
        back.Pressed += () => CutConfirm.Ask(
            _page,
            "Every setting as the game came",
            "The window, the letters and the keys all go back, and the chat is off with no channel and every command on. The names you block stay blocked. "
                + "The terms you keep are not touched.",
            "Put them back",
            "Leave them",
            () =>
            {
                bool sized = GameSettings.WindowSize is not null;
                bool whole = GameSettings.Borderless;
                GameSettings.PutBack();
                GameSettings.Save();
                GameSettings.Apply(GetTree().Root);

                if (sized && !whole)
                {
                    GameSettings.Resize(null);
                }

                Reprint();
                Changed?.Invoke();
            });
        UiKit.Explains(back, _line, "The window, the letters, the keys and the chat, as the game came. It asks first.");
        foot.AddChild(UiKit.WayOut(back));
    }

    /// <summary>Prints every control over again from the settings.</summary>
    private void Reprint()
    {
        foreach (Action print in _reprints)
        {
            print();
        }
    }

    /// <summary>What the build has nothing behind, named rather than switched.</summary>
    private static void BuildUnwired(Control parent)
    {
        VBoxContainer panel = UiKit.Section(parent, "Not yet wired");

        panel.AddChild(Reading("Kick chat", "not yet"));
    }

    /// <summary>How loud it is.</summary>
    private void BuildSound(Control parent)
    {
        VBoxContainer panel = UiKit.Section(parent, "Sound");
        if (!FightSound.HasRecordings)
        {
            panel.AddChild(Reading("Sound", "none in this build"));
            return;
        }

        panel.AddChild(Volume(
            "The fight",
            () => GameSettings.SoundVolume,
            steps => GameSettings.SoundVolume = steps,
            "The blows, the wind, the fires and the people watching."));
        panel.AddChild(Volume(
            "Music",
            () => GameSettings.MusicVolume,
            steps => GameSettings.MusicVolume = steps,
            "On its own, so a stream can keep the blows and leave the music out."));
    }

    /// <summary>A volume: a step down, how loud it is, a step up.</summary>
    private HBoxContainer Volume(string what, Func<int> read, Action<int> write, string clause)
    {
        Button less = new() { Text = "−" };
        Button more = new() { Text = "+" };
        Label now = UiKit.Body(string.Empty, UiKit.Ink, UiKit.BodySize, wrap: false);
        now.HorizontalAlignment = HorizontalAlignment.Center;
        now.CustomMinimumSize = new Vector2(64, 0);

        void Print()
        {
            now.Text = read() == 0 ? "off" : $"{read()} of {GameSettings.LoudestVolume}";
        }

        void Step(int by)
        {
            // At either end the button stays: one that went dead under a pad would drop the focus.
            write(Math.Clamp(read() + by, 0, GameSettings.LoudestVolume));
            GameSettings.Save();
            GameSettings.Apply(GetTree().Root);
            Print();
            Changed?.Invoke();
        }

        less.Pressed += () => Step(-1);
        more.Pressed += () => Step(1);
        UiKit.Explains(less, _line, clause);
        UiKit.Explains(more, _line, clause);
        _reprints.Add(Print);
        Print();

        HBoxContainer hands = new();
        hands.AddThemeConstantOverride("separation", 8);
        hands.AddChild(UiKit.WayOut(less));
        hands.AddChild(now);
        hands.AddChild(UiKit.WayOut(more));
        return Row(what, hands);
    }

    /// <summary>
    /// A setting: what it is and what it is set to. The sentence about it is fetched, not printed.
    /// </summary>
    private Control Toggle(string what, Func<string> reading, Action press, string? clause = null)
    {
        VBoxContainer column = new();
        column.AddThemeConstantOverride("separation", 3);

        Button button = new() { Text = reading(), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        button.Pressed += () =>
        {
            press();
            GameSettings.Save();
            GameSettings.Apply(GetTree().Root);
            Reprint();
            Changed?.Invoke();
        };
        _reprints.Add(() => button.Text = reading());

        HBoxContainer row = Row(what, UiKit.WayOut(button));
        Label label = row.GetChild<Label>(0);
        column.AddChild(row);

        if (clause is not null)
        {
            // The label is wired as well as the control, so the clause is there for a hand that is
            // reading the row rather than already reaching for the switch.
            label.MouseFilter = Control.MouseFilterEnum.Stop;
            UiKit.Explains(button, _line, clause);
            UiKit.Explains(label, _line, clause);
        }

        return column;
    }

    /// <summary>A label with the control that sets it against the right edge.</summary>
    private static HBoxContainer Row(string what, Control control)
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 12);

        Label label = UiKit.Body(what, UiKit.Ink, UiKit.BodySize, wrap: false);
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(label);
        row.AddChild(control);
        return row;
    }

    /// <summary>A line that states a fact rather than offering a choice.</summary>
    private static Control Reading(string what, string is_)
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 12);

        Label label = UiKit.Body(what, UiKit.Ink, UiKit.BodySize, wrap: false);
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        row.AddChild(label);

        PanelContainer chip = new();
        chip.AddThemeStyleboxOverride("panel", UiKit.FlatStyle(UiKit.Pressed));
        UiKit.Padded(chip, 13, 6).AddChild(UiKit.Body(is_, UiKit.Ink, UiKit.NoteSize, wrap: false));
        row.AddChild(chip);
        return row;
    }
}
