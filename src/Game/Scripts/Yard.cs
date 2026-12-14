using Domina.Chat;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>A place in the yard the player can walk to.</summary>
/// <remarks>
/// There is no list of screens any more — there is a yard with things standing in it, and each of
/// these is one of those things. Nothing is in this enum that the player cannot see from where he
/// stands (design canvas → 7c, "there is one hub, and it is a place").
/// </remarks>
public enum YardPlace
{
    /// <summary>The board by the gate: the day's work, and who walks it.</summary>
    Board,

    /// <summary>The rack against the wall: what a man carries.</summary>
    Rack,

    /// <summary>The post in the middle of the ground: a day spent not earning.</summary>
    Post,

    /// <summary>The cart at the wall: what can be bought while it is here.</summary>
    Cart,

    /// <summary>The men themselves, standing where they stand.</summary>
    Men,

    /// <summary>The gate: out of the yard, into the province.</summary>
    Gate,

    /// <summary>The hut with the lit window: the infirmary, and the tribunal when one is called.</summary>
    Hut,
}

/// <summary>
/// One thing standing in the yard: a few flat shapes, a name it writes in chalk, and one clause.
/// </summary>
/// <remarks>
/// <para>
/// The object is its own destination. Under the cursor it lifts one step in value — the paper
/// brightens, the steel catches the light — and the name is chalked on the ground beside its own post.
/// Nothing floats, nothing is framed, and the cursor gets no card of its own (design canvas → 7b, 8a).
/// </para>
/// <para>
/// Every figure here is a flat cut-paper stand-in for real art. They are drawn to be read at a glance
/// for staging and for what they are, not to be shipped.
/// </para>
/// </remarks>
public sealed partial class YardObject : Control
{
    private bool _lit;
    private bool _alwaysNamed;
    private bool _hushed;

    /// <summary>Called when this place is reached and says what it is for.</summary>
    public Action<YardObject>? Speaks { get; set; }

    /// <summary>The shapes the thing is cut from, in the object's own coordinates.</summary>
    public required IReadOnlyList<(Color Fill, Vector2[] Points)> Shapes { get; init; }

    /// <summary>What the thing calls itself — "the rack", "the board". Lower case: it is a thing, not a screen.</summary>
    public required string ChalkName { get; init; }

    /// <summary>The single thing it does. One clause, never two.</summary>
    public required string Clause { get; init; }

    /// <summary>Where it goes.</summary>
    public required YardPlace Place { get; init; }

    /// <summary>Called when the player walks to it.</summary>
    public Action<YardPlace>? Walked { get; set; }

    /// <summary>Whether the chalk name is showing — under the hand, or kept up by the guide.</summary>
    public bool Named => _lit || AlwaysNamed;

    /// <summary>
    /// The guide is on: the name shows at all times. The clause under it still waits for the hand, so seven
    /// names can stand in the yard without a page of writing.
    /// </summary>
    public bool AlwaysNamed
    {
        get => _alwaysNamed;
        set
        {
            _alwaysNamed = value;
            UpdateLabel();
        }
    }

    /// <summary>The chalk beside it; the yard owns it and this only shows and hides it.</summary>
    public Control? Label { get; set; }

    /// <summary>
    /// The band laid round the thing the keys or the pad are on. The yard has one, over everything that
    /// stands in it, so that no man and no neighbour cuts it.
    /// </summary>
    public Control? Band { get; set; }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop;
        MouseEntered += () => Light(true);
        MouseExited += () => Light(false);
        GuiInput += OnInput;

        // A thing standing in the yard can be walked to with the keys and the pad as well as the mouse,
        // and it speaks its chalk name when it is reached — the same name, on the same ground.
        FocusMode = FocusModeEnum.All;
        FocusEntered += () => Reach(true);
        FocusExited += () => Reach(false);
        UpdateLabel();
    }

    public override void _Draw()
    {
        foreach ((Color fill, Vector2[] points) in Shapes)
        {
            DrawColoredPolygon(points, _lit ? fill.Lightened(0.16f) : fill);
        }
    }

    private void OnInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_accept"))
        {
            Walked?.Invoke(Place);
            AcceptEvent();
            return;
        }

        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            Walked?.Invoke(Place);
            AcceptEvent();
        }
    }

    private void Reach(bool reached)
    {
        Light(reached);

        if (Band is Control band && IsInstanceValid(band))
        {
            band.Position = Position;
            band.Size = Size;
            band.Visible = reached;
        }
    }

    /// <summary>
    /// Another place has been reached. With the cursor on one and the keys on another both are lit, and only the
    /// last of them says what it is for.
    /// </summary>
    public void Hush()
    {
        _hushed = true;
        UpdateLabel();
    }

    private void Light(bool lit)
    {
        _lit = lit;
        _hushed = false;

        if (lit)
        {
            Speaks?.Invoke(this);
        }

        UpdateLabel();
        QueueRedraw();
    }

    private void UpdateLabel()
    {
        if (Label is not null && IsInstanceValid(Label))
        {
            Label.Visible = Named;

            if (Label.GetChildCount() > 1 && Label.GetChild(1) is Control clause)
            {
                clause.Visible = _lit && !_hushed;
            }
        }
    }
}

/// <summary>
/// The dojo yard: the hub, and the only screen that is not opened over something else.
/// </summary>
/// <remarks>
/// <para>
/// Everything the player can do during a day is a thing standing here. A sheet opens <b>over</b> the
/// yard and closes back onto it; the only two places that take the whole stage are the two the player
/// walks to — out through the gate, and onto the ground (design canvas → 7a, 7c).
/// </para>
/// <para>
/// The yard is drawn in flat bands and flat shapes at the design's own 1920×1080, which is the
/// viewport the project is set to; the engine's canvas stretch does the rest, and in a window of another
/// shape the set stays in the middle while the night goes on past it (<see cref="NightStage"/>). The art is a placeholder
/// in the same sense the canvas's own figures are: the staging is the part meant to survive.
/// </para>
/// </remarks>
public sealed partial class YardScreen : CanvasLayer
{
    /// <summary>
    /// How deep a chalked name and its clause are, with a little room under them. No more than that: raised any
    /// further, the board's name is written over the band round the board.
    /// </summary>
    private const float ChalkDepth = 92f;

    /// <summary>How many notices may lie at the edge of the yard at once.</summary>
    private const int Notices = 3;

    private readonly List<YardObject> _objects = [];

    private Control _chalk = null!;
    private Panel _band = null!;
    private VBoxContainer? _notices;
    private VBoxContainer? _chat;
    private PanelContainer? _vote;
    private Label _voteTitle = null!;
    private Label _voteCount = null!;
    private Label _voteLine = null!;
    private PanelContainer? _goal;
    private Label _goalTitle = null!;
    private Label _goalCount = null!;
    private Label _goalLine = null!;
    private Control _goalRun = null!;
    private float _goalFilled;
    private VBoxContainer? _spoken;
    private YardMen? _men;

    /// <summary>Called when the player walks to one of the things in the yard.</summary>
    public Action<YardPlace>? Walked { get; set; }

    /// <summary>The player ends the chat's vote.</summary>
    public Action? VoteEnded { get; set; }

    /// <summary>What Esc does with nothing open over the yard.</summary>
    public Action? Left { get; set; }

    /// <summary>The strip over the yard, which is walked together with it.</summary>
    public Func<Control?>? Beside { get; set; }

    private SheetHold _hold = null!;
    private Button? _goOn;
    private Button? _skip;
    private bool _alwaysNamed;
    private bool _offersToSkip;

    /// <summary>Called when the player wants no guide to the yard: neither the slips nor the names.</summary>
    public Action? Skipped { get; set; }

    /// <summary>Whether the way out of the guide stands in the corner of the yard.</summary>
    public bool OffersToSkip
    {
        get => _offersToSkip;
        set
        {
            _offersToSkip = value;
            ShowSkip();
        }
    }

    /// <summary>The guide's names, passed on to every object.</summary>
    public bool AlwaysNamed
    {
        get => _alwaysNamed;
        set
        {
            _alwaysNamed = value;

            foreach (YardObject thing in _objects)
            {
                thing.AlwaysNamed = value;
            }
        }
    }

    /// <summary>Draws the yard and stands everything in it.</summary>
    public void Build()
    {
        Control page = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(page);

        NightStage.Band(page, 0, 470, Hex(0x2A2B3A));       // the sky
        Control sky = NightStage.On(page);
        Moon(sky, new Vector2(1578, 136), 58);
        NightStage.Roofs(sky, 232);
        NightStage.Band(page, 424, 118, Hex(0x1B1713));     // the wall
        NightStage.Band(page, 542, null, Hex(0x3A3229));    // the ground
        NightStage.Band(page, 820, null, Hex(0x40372C));    // the ground nearest the eye

        Control stage = NightStage.On(page);
        Hall(stage);
        Brazier(stage);

        // Everything written stands on a sheet of its own, laid down after the men: a name with a man
        // standing on it is a name nobody reads.
        _chalk = new Control { ZIndex = 100, AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
        _band = new Panel { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _band.AddThemeStyleboxOverride("panel", UiKit.FocusStyle());
        _chalk.AddChild(_band);

        Stand(stage, YardArt.Hut(), new Vector2(44, 352), new Vector2(300, 300),
            YardPlace.Hut, "the hut", "the men on the mats, and whoever is called to stand",
            new Vector2(-20, 216));

        // Each name is chalked beside its own post, and the offsets are chosen so that two things
        // standing near each other do not write over one another's names, and so that none is written where
        // the men drill: the hut's is on its own wall, and the post's and the gate's are up on the wall of
        // the yard.
        Stand(stage, YardArt.Board(), new Vector2(706, 596), new Vector2(216, 268),
            YardPlace.Board, "the board", "take the day's work, and choose who walks it",
            new Vector2(4, 286));

        Stand(stage, YardArt.Rack(), new Vector2(1128, 520), new Vector2(258, 290),
            YardPlace.Rack, "the rack", "change what a man carries",
            new Vector2(8, 308));

        Stand(stage, YardArt.Post(), new Vector2(378, 470), new Vector2(176, 300),
            YardPlace.Post, "the post", "give a day to the drill instead of to the road",
            new Vector2(34, -76));

        Stand(stage, YardArt.Cart(), new Vector2(1424, 618), new Vector2(320, 246),
            YardPlace.Cart, "the cart", "buy a man, while the cart is still here",
            new Vector2(-24, 264));

        // The men are the one destination that is not a thing built in the yard: it is the ground they
        // stand on, and the men standing on it are the real figures (see YardMen below).
        // The ground is drawn wider than it is taken: its edge would run through the board's own name.
        Stand(stage, YardArt.Ground(), new Vector2(180, 690), new Vector2(516, 184),
            YardPlace.Men, "the men", "read one of them, and see what he has become",
            new Vector2(214, 250));

        Stand(stage, YardArt.Gate(), new Vector2(1612, 432), new Vector2(200, 260),
            YardPlace.Gate, "the gate", "walk out, and see how far the province reaches",
            new Vector2(-152, -78));

        // The men stand over the yard's own drawing rather than in it: they are nodes that move, and the
        // ground they are on is a control the cursor can take. A Node2D takes no mouse input, so the
        // destination underneath keeps the click even with a figure drawn on top of it.
        YardMen men = new() { Position = new Vector2(232, 700) };
        stage.AddChild(men);
        _men = men;

        stage.AddChild(_chalk);

        // The board is where a day begins, so it is where the hand does — unless the yard is still being
        // introduced, and then it is on the way through that.
        _hold = SheetHold.On(
            page,
            cancel: () => Left?.Invoke(),
            first: () => _goOn ?? (Control?)_objects.Find(thing => thing.Place == YardPlace.Board),
            ground: true,
            beside: Beside);

        // The corner nothing stands in. While the slips speak they carry the same act themselves.
        _skip = new Button
        {
            Text = "Skip the guide",
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetLeft = 96,
            OffsetTop = -78,
            OffsetBottom = -28,
        };
        _skip.Pressed += () => Skipped?.Invoke();
        _chalk.AddChild(UiKit.WayOut(_skip));
        ShowSkip();

        // The sky over the hut is the one part of the yard nothing stands in and nothing is walked to.
        VBoxContainer notices = new() { Position = new Vector2(96, 92) };
        notices.AddThemeConstantOverride("separation", 10);
        notices.MouseFilter = Control.MouseFilterEnum.Ignore;
        _chalk.AddChild(notices);
        _notices = notices;

        // The sky on the other side: what the chat says never pushes the day's own notices out.
        VBoxContainer chat = new()
        {
            AnchorLeft = 1,
            AnchorRight = 1,
            OffsetLeft = -616,
            OffsetRight = -96,
            OffsetTop = 92,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        chat.AddThemeConstantOverride("separation", 10);
        _chalk.AddChild(chat);
        BuildVote(chat);
        BuildGoal(chat);

        VBoxContainer slips = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        chat.AddChild(slips);
        _chat = slips;
    }

    /// <summary>
    /// The open vote: on whom, how to speak, the count, and the act that ends it. It stands until it is ended,
    /// because the day stands with it and nothing else in the yard would say why.
    /// </summary>
    private void BuildVote(Control place)
    {
        PanelContainer panel = new() { CustomMinimumSize = new Vector2(520, 0), Visible = false };
        panel.AddThemeStyleboxOverride("panel", UiKit.PaperStyle(UiKit.Raised, shadow: 5));
        place.AddChild(panel);

        VBoxContainer said = UiKit.Padded(panel, 18, 14);
        said.AddThemeConstantOverride("separation", 10);
        _voteTitle = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.HeadSize, display: true);
        _voteTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        said.AddChild(_voteTitle);
        _voteCount = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.HeadSize);
        said.AddChild(_voteCount);
        // Ink and not the muted grey: the hour's wash lies over the yard and takes the grey away.
        _voteLine = UiKit.Body(string.Empty, UiKit.Ink, UiKit.NoteSize + 1);
        said.AddChild(_voteLine);

        Button end = new() { Text = TribunalModel.EndVote };
        end.Pressed += () => VoteEnded?.Invoke();
        said.AddChild(UiKit.Act(end));
        _vote = panel;
    }

    /// <summary>The chat's shared goal: nothing at all while it is not played.</summary>
    private void BuildGoal(Control place)
    {
        PanelContainer panel = new() { CustomMinimumSize = new Vector2(520, 0), Visible = false };
        panel.AddThemeStyleboxOverride("panel", UiKit.PaperStyle(UiKit.Raised, shadow: 5));
        place.AddChild(panel);

        VBoxContainer said = UiKit.Padded(panel, 18, 12);
        said.AddThemeConstantOverride("separation", 7);

        HBoxContainer head = new();
        said.AddChild(head);
        _goalTitle = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.HeadSize - 3, display: true);
        _goalTitle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        head.AddChild(_goalTitle);
        _goalCount = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.BodySize);
        head.AddChild(_goalCount);

        PanelContainer trough = new() { CustomMinimumSize = new Vector2(0, 12) };
        trough.AddThemeStyleboxOverride("panel", UiKit.FlatStyle(UiKit.Edge));
        said.AddChild(trough);
        Control run = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        run.Draw += () => run.DrawRect(new Rect2(0, 0, run.Size.X * _goalFilled, run.Size.Y), UiKit.Indigo);
        trough.AddChild(run);
        _goalRun = run;

        _goalLine = UiKit.Body(string.Empty, UiKit.Ink, UiKit.NoteSize);
        said.AddChild(_goalLine);
        _goal = panel;
    }

    /// <summary>Prints the open vote as it stands, or takes it away. Called every frame.</summary>
    /// <param name="vote">The vote; <c>null</c> when none is open.</param>
    /// <param name="lost">Is the connection to the chat gone?</param>
    public void ShowVote(ChatVote? vote, bool lost)
    {
        if (_vote is not PanelContainer panel || !IsInstanceValid(panel))
        {
            return;
        }

        panel.Visible = vote is not null;

        if (vote is ChatVote open)
        {
            _voteTitle.Text = $"The chat is voting on {open.Name}";
            _voteCount.Text = $"{TribunalModel.Count(open.Tally)} · {TribunalModel.Ran(open.Ran)}";
            _voteLine.Text = lost
                ? "The connection to the chat is lost. The vote stays open for whoever comes back, and the day waits until you end it."
                : "!bushi lets him live, !ronin gives him the blade, one voice each. There is no time limit: the day waits until you end it.";
        }
    }

    /// <summary>Prints the chat's shared goal, or nothing.</summary>
    public void ShowGoal(GoalSheet? goal)
    {
        if (_goal is not PanelContainer panel || !IsInstanceValid(panel))
        {
            return;
        }

        panel.Visible = goal is not null;

        if (goal is GoalSheet sheet)
        {
            _goalTitle.Text = sheet.Title;
            _goalCount.Text = sheet.Count;
            _goalLine.Text = sheet.Line;

            if (!Mathf.IsEqualApprox(_goalFilled, (float)sheet.Filled))
            {
                _goalFilled = (float)sheet.Filled;
                _goalRun.QueueRedraw();
            }
        }
    }

    private void ShowSkip()
    {
        if (_skip is Button skip && IsInstanceValid(skip))
        {
            skip.Visible = _offersToSkip && _spoken is null;
        }
    }

    /// <summary>
    /// Sets down the one slip about the chat, or takes it up again.
    /// </summary>
    /// <remarks>
    /// It is not kept among the notices: it is gone after a few seconds, and a crowd that never stops talking
    /// is still one slip.
    /// </remarks>
    /// <param name="slip">What to say; <c>null</c> takes the slip away.</param>
    public void PostChat(ChatSlip? slip)
    {
        if (_chat is not VBoxContainer place || !IsInstanceValid(place))
        {
            return;
        }

        foreach (Node old in place.GetChildren())
        {
            place.RemoveChild(old);
            old.QueueFree();
        }

        if (slip is ChatSlip told)
        {
            place.AddChild(UiKit.Notice(told.Title, told.Line, "chat"));
        }
    }

    /// <summary>
    /// Sets a notice down at the edge of the yard.
    /// </summary>
    /// <remarks>
    /// Three at most are on screen and the oldest goes first. A notice never blocks the yard and never
    /// needs dismissing — it is a slip of paper laid on the ground, and the ledger keeps them all
    /// (design canvas → 7b, "nothing pops; the world reports").
    /// </remarks>
    /// <param name="ofTheSeason">
    /// Whether the thing reported changes the season rather than the day. Those are printed on ink
    /// rather than on paper, so the two are told apart at the edge of the eye without reading either.
    /// </param>
    public void Post(string title, string line, string hour, bool ofTheSeason = false)
    {
        if (_notices is not VBoxContainer column || !IsInstanceValid(column))
        {
            return;
        }

        column.AddChild(UiKit.Notice(title, line, hour, ofTheSeason ? UiKit.Heading : null, ofTheSeason));

        while (column.GetChildCount() > Notices)
        {
            Node oldest = column.GetChild(0);
            column.RemoveChild(oldest);
            oldest.QueueFree();
        }
    }

    /// <summary>
    /// A term's opening while the guide is on: three things in the yard speak once, in order.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The board, the rack and the post — the three that decide whether a first term survives its own
    /// first week. The rest of the yard (the cart, the hut, the hall, the gate) is never introduced; it
    /// is found (design canvas → 8b).
    /// </para>
    /// <para>
    /// The clock does not run while they speak: the hub holds it, and lets it go when the player has
    /// heard all three or has skipped the guide. Heard to the end, the names stay up; skipped, they go too.
    /// </para>
    /// </remarks>
    public void Introduce(Action done)
    {
        ArgumentNullException.ThrowIfNull(done);

        if (_spoken is not null || _objects.Count == 0)
        {
            return;
        }

        (YardPlace Place, string Says)[] three =
        [
            (YardPlace.Board,
                "Work is posted here each morning. Nothing else in this yard earns you anything."),
            (YardPlace.Rack,
                "What a man carries is most of what he is worth on a road."),
            (YardPlace.Post,
                "A day given to the post is a day not earning. It is also how a man stops dying."),
        ];

        int at = 0;
        VBoxContainer said = new()
        {
            Position = new Vector2(560, 112),
            CustomMinimumSize = new Vector2(800, 0),
        };
        said.AddThemeConstantOverride("separation", 7);
        _chalk.AddChild(said);
        _spoken = said;
        ShowSkip();

        void Show()
        {
            foreach (Node child in said.GetChildren())
            {
                said.RemoveChild(child);
                child.QueueFree();
            }

            if (at >= three.Length)
            {
                _goOn = null;
                _hold.StartOver();
                said.QueueFree();
                _spoken = null;
                ShowSkip();
                done();
                return;
            }

            (YardPlace place, string says) = three[at];
            YardObject? thing = _objects.Find(one => one.Place == place);

            PanelContainer panel = new();
            panel.AddThemeStyleboxOverride("panel", UiKit.FlatStyle(new Color(UiKit.Night, 0.94f)));
            said.AddChild(panel);

            VBoxContainer column = UiKit.Padded(panel, 22, 18);
            column.AddThemeConstantOverride("separation", 7);

            HBoxContainer head = new();
            head.AddThemeConstantOverride("separation", 12);
            column.AddChild(head);

            Label counted = UiKit.OnNight(
                at switch { 0 => "一", 1 => "二", _ => "三" },
                UiKit.PaperInk,
                UiKit.HeadSize,
                display: true);
            head.AddChild(counted);
            head.AddChild(UiKit.OnNight(thing?.ChalkName ?? "the yard", UiKit.PaperInk, UiKit.TitleSize, display: true));

            column.AddChild(UiKit.Body(says, UiKit.PaperInk, UiKit.NoteSize + 2));

            HBoxContainer acts = new();
            acts.AddThemeConstantOverride("separation", 14);
            column.AddChild(acts);

            Button on = new() { Text = "Go on" };
            on.Pressed += () =>
            {
                at++;
                Show();
            };
            acts.AddChild(UiKit.Act(on));
            _goOn = on;

            Button known = new() { Text = "Skip the guide" };
            known.Pressed += () =>
            {
                at = three.Length;
                Show();
                Skipped?.Invoke();
            };
            acts.AddChild(UiKit.WayOut(known));

            // Said on its own line. Beside the two buttons it had no width left to wrap in, stood up one
            // letter to a line, and pushed the buttons off the foot of the screen.
            column.AddChild(UiKit.Body(
                $"{(at + 1).ToString(System.Globalization.CultureInfo.InvariantCulture)} of "
                + $"{three.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)} — the names in the "
                + "yard stay up through your first term. Skipped, they show when you reach a place. "
                + "Settings brings them back.",
                UiKit.NightMuted,
                UiKit.NoteSize));
        }

        Show();
    }

    /// <summary>
    /// Stands the roster on the ground of the yard.
    /// </summary>
    /// <remarks>
    /// Called whenever the roster can have changed — a day closed, a man bought, a sheet shut — and not
    /// per frame: the figures are nodes, and only the pose moves between two calls of this.
    /// </remarks>
    public void StandMen(IReadOnlyList<RosterRow> roster)
    {
        if (_men is YardMen men && IsInstanceValid(men))
        {
            men.Stand(roster);
        }
    }

    /// <summary>Takes every notice off the ground — a new day, or a term that has ended.</summary>
    public void ClearNotices()
    {
        if (_notices is not VBoxContainer column || !IsInstanceValid(column))
        {
            return;
        }

        foreach (Node notice in column.GetChildren())
        {
            column.RemoveChild(notice);
            notice.QueueFree();
        }
    }

    private static void Moon(Control page, Vector2 centre, float radius)
    {
        Control moon = new()
        {
            Position = centre - new Vector2(radius, radius),
            Size = new Vector2(radius * 2, radius * 2),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };

        moon.Draw += () => moon.DrawCircle(new Vector2(radius, radius), radius, new Color(Hex(0xD9CFB4), 0.85f));
        page.AddChild(moon);
    }

    /// <summary>The hall at the back of the yard. Not a destination — the yard needs a back wall.</summary>
    private static void Hall(Control page) =>
        Cut(page, YardArt.Hall(), new Vector2(812, 300), new Vector2(300, 242));

    /// <summary>The one warm thing in the yard, and the only light that is not the moon.</summary>
    private static void Brazier(Control page)
    {
        Control fire = new()
        {
            Position = new Vector2(372, 386),
            Size = new Vector2(26, 40),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };

        fire.Draw += () =>
        {
            fire.DrawCircle(new Vector2(13, 20), 34, new Color(Hex(0xB98F4A), 0.16f));
            fire.DrawRect(new Rect2(0, 0, 26, 40), Hex(0xB98F4A));
        };

        page.AddChild(fire);
    }

    /// <summary>Draws a set of shapes at a place in the yard, with nothing to press.</summary>
    private static void Cut(Control page, IReadOnlyList<(Color Fill, Vector2[] Points)> shapes, Vector2 at, Vector2 size)
    {
        Control piece = new() { Position = at, Size = size, MouseFilter = Control.MouseFilterEnum.Ignore };
        piece.Draw += () =>
        {
            foreach ((Color fill, Vector2[] points) in shapes)
            {
                piece.DrawColoredPolygon(points, fill);
            }
        };

        page.AddChild(piece);
    }

    /// <summary>Stands a destination in the yard, with its chalk name on the ground beside it.</summary>
    private void Stand(
        Control page,
        IReadOnlyList<(Color Fill, Vector2[] Points)> shapes,
        Vector2 at,
        Vector2 size,
        YardPlace place,
        string name,
        string clause,
        Vector2 chalkAt)
    {
        Control chalk = UiKit.Chalk(name, clause);
        chalk.Position = at + chalkAt;
        chalk.Visible = false;
        chalk.MouseFilter = Control.MouseFilterEnum.Ignore;
        _chalk.AddChild(chalk);

        YardObject thing = new()
        {
            Shapes = shapes,
            ChalkName = name,
            Clause = clause,
            Place = place,
            Position = at,
            Size = size,
            Label = chalk,
            Band = _band,
            AlwaysNamed = AlwaysNamed,
            Walked = walked => Walked?.Invoke(walked),
            Speaks = one =>
            {
                foreach (YardObject other in _objects.Where(other => other != one))
                {
                    other.Hush();
                }
            },
        };

        page.AddChild(thing);
        _objects.Add(thing);

        // The large letters make the canvas narrower than the design was drawn on, and the cart and the
        // gate went over its right edge. What stands on that half of the yard comes in by what is missing.
        // They make it lower as well, so a name chalked near the foot is written a little higher up.
        void Settle()
        {
            float over = at.X > NightStage.Width / 2 ? Math.Max(0, NightStage.Width - page.Size.X) : 0;
            thing.Position = at - new Vector2(over, 0);

            Vector2 name = thing.Position + chalkAt;
            chalk.Position = new Vector2(name.X, Math.Min(name.Y, page.Size.Y - ChalkDepth));
        }

        page.Resized += Settle;
        Settle();
    }

    private static Color Hex(uint rgb) =>
        new(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f);
}
