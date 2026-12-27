using Domina.Chat;
using Domina.Presentation;
using Domina.Presentation.Text;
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
/// One thing standing in the yard: a woodblock, a name it writes in chalk, and one clause.
/// </summary>
/// <remarks>
/// <para>
/// The object is its own destination. Under the cursor it lifts one step in value — the paper
/// brightens, the steel catches the light — and the name is chalked on the ground beside its own post.
/// Nothing floats, nothing is framed, and the cursor gets no card of its own (design canvas → 7b, 8a).
/// </para>
/// <para>
/// What it looks like is <see cref="YardArt"/>'s business; the box it is pressed in is this control's own.
/// </para>
/// </remarks>
public sealed partial class YardObject : Control
{
    private bool _lit;
    private bool _alwaysNamed;
    private bool _hushed;

    /// <summary>Called when this place is reached and says what it is for.</summary>
    public Action<YardObject>? Speaks { get; set; }

    /// <summary>The block the thing is printed from, in the object's own coordinates.</summary>
    public required SceneryBlock Block { get; init; }

    /// <summary>What the thing calls itself — "the rack", "the board". Lower case: it is a thing, not a screen.</summary>
    public required Phrase ChalkName { get; init; }

    /// <summary>The single thing it does. One clause, never two.</summary>
    public required Phrase Clause { get; init; }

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

    public override void _Draw() => Block.Print(this, _lit);

    /// <summary>Chalks the name and the clause over again, in the language spoken now.</summary>
    public void Rewrite()
    {
        if (Label is Control chalk && IsInstanceValid(chalk))
        {
            chalk.GetChild<Label>(0).Text = ChalkName.ToString();
            chalk.GetChild<Label>(1).Text = Clause.ToString();

            // Nothing holds the chalk to a width, and it would keep that of the longer language.
            chalk.ResetSize();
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
            // Round what is drawn and not round the box it is pressed in, which on the board is a third air.
            Rect2 drawn = Block.Drawn.Grow(6);
            band.Position = Position + drawn.Position;
            band.Size = drawn.Size;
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
/// The yard is drawn at the design's own 1920×1080, which is the viewport the project is set to; the engine's
/// canvas stretch does the rest, and in a window of another shape the set stays in the middle while the night goes
/// on past it (<see cref="NightStage"/>). The night is one block (<see cref="SceneryYard"/>) and each thing standing
/// in it is another (<see cref="YardArt"/>), all printed once.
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
    private CanvasLayer _slips = null!;

    /// <summary>Is a fight being shown over the yard? What lies on a layer of its own has to be told.</summary>
    public bool Covered
    {
        set => _slips.Visible = !value;
    }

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
    private Button _endVote = null!;

    /// <summary>Prints the slip the yard is introducing itself on over again; <c>null</c> when it is not.</summary>
    private Action? _sayAgain;
    private bool _alwaysNamed;
    private bool _offersToSkip;

    /// <summary>Called when the player wants no guide to the yard: neither the slips nor the names.</summary>
    public Action? Skipped { get; set; }

    /// <summary>The slip of the guide lying among the notices, if one is.</summary>
    private Control? _guide;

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

    /// <summary>The part of the yard nothing is done to: the night, the path, the trees, the hall and the lamp.</summary>
    /// <remarks>The screens that take the whole stage stand before it too, with the light let down.</remarks>
    internal static void Set(Control stage)
    {
        foreach ((SceneryBlock block, Vector2 at) in Ground())
        {
            NightStage.Stand(stage, block, at);
        }
    }

    /// <summary>The same, from the back to the front.</summary>
    private static (SceneryBlock Block, Vector2 At)[] Ground() =>
    [
        (SceneryBlock.Once("yard night", () => SceneryYard.Night(
            wall: 418,
            ground: 542,
            // No light lies where the board's own clause is chalked: it is the first line a new player reads.
            moon: new Vector2(1578, 196),
            lamps: [(960, 640, 520, 0.16f), (420, 640, 430, 0.24f), (420, 800, 460, 0.20f), (815, 850, 300, 0.12f), (1620, 850, 420, 0.16f)])), Vector2.Zero),
        (SceneryBlock.Once("yard path", () => SceneryYard.Path(new Vector2(962, 549), new Vector2(1104, 1130), 62, 200)), Vector2.Zero),
        (SceneryBlock.Once("yard trees", () => SceneryYard.Trees(424)), Vector2.Zero),
        (SceneryBlock.Once("Hall", YardArt.Hall), new Vector2(812, 300)),
        (SceneryBlock.Once("Lamp", YardArt.Lamp), new Vector2(372, 386)),
    ];

    /// <summary>A print of one part of the yard, for a sheet: the same scenery through a small window.</summary>
    /// <param name="least">The least room it is given; it fills whatever more there is.</param>
    /// <param name="part">What of the yard has to be seen, in the yard's own points.</param>
    /// <param name="things">What stands there, over the part nothing is done to.</param>
    internal static Control Print(Vector2 least, Rect2 part, params (SceneryBlock Block, Vector2 At)[] things) =>
        NightStage.Print(least, part, [.. Ground(), .. things]);

    /// <summary>The same print on a mount of its own, in whatever room a sheet leaves over.</summary>
    /// <param name="part">What of the yard has to be seen, in the yard's own points.</param>
    /// <param name="things">What stands there, over the part nothing is done to.</param>
    internal static Control Mounted(Rect2 part, params (SceneryBlock Block, Vector2 At)[] things)
    {
        PanelContainer mount = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        mount.AddThemeStyleboxOverride("panel", UiKit.Leaf(UiKit.Fresh, line: UiKit.Ink, shadow: 6, width: 2).Room(9, 9));
        mount.AddChild(Print(Vector2.Zero, part, things));
        return mount;
    }

    /// <summary>Draws the yard and stands everything in it.</summary>
    public void Build()
    {
        Control page = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(page);

        Control stage = NightStage.On(page);
        Set(stage);

        // Everything written stands on a sheet of its own, laid down after the men: a name with a man
        // standing on it is a name nobody reads.
        _chalk = new Control { ZIndex = 100, AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
        _band = new Panel { Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        _band.AddThemeStyleboxOverride("panel", new PaperBand { Open = true });
        _chalk.AddChild(_band);

        Stand(stage, SceneryBlock.Once("Hut", () => YardArt.Hut(abed: 0)), new Vector2(44, 352), new Vector2(300, 300),
            YardPlace.Hut, TribunalText.Title, YardText.HutClause,
            new Vector2(110, -66));

        // Each name is chalked beside its own post, and the offsets are chosen so that two things
        // standing near each other do not write over one another's names, and so that none is written where
        // the men drill: the hut's is over its roof, and the post's and the gate's are up on the wall of
        // the yard.
        Stand(stage, SceneryBlock.Once("Board", YardArt.Board), new Vector2(706, 596), new Vector2(216, 268),
            YardPlace.Board, DayText.Title, YardText.BoardClause,
            new Vector2(4, 286));

        Stand(stage, SceneryBlock.Once("Rack", YardArt.Rack), new Vector2(1128, 520), new Vector2(258, 290),
            YardPlace.Rack, ArmouryText.Title, YardText.RackClause,
            new Vector2(8, 308));

        Stand(stage, SceneryBlock.Once("Post", YardArt.Post), new Vector2(378, 470), new Vector2(176, 300),
            YardPlace.Post, SchoolText.Title, YardText.PostClause,
            new Vector2(34, -76));

        Stand(stage, SceneryBlock.Once("Cart", YardArt.Cart), new Vector2(1424, 618), new Vector2(320, 246),
            YardPlace.Cart, MarketText.Title, YardText.CartClause,
            new Vector2(-24, 264));

        // The men are the one destination that is not a thing built in the yard: it is the ground they
        // stand on, and the men standing on it are the real figures (see YardMen below).
        // The ground is drawn wider than it is taken: its edge would run through the board's own name.
        Stand(stage, SceneryBlock.Once("Ground", YardArt.Ground), new Vector2(180, 690), new Vector2(516, 184),
            YardPlace.Men, RosterText.Title, YardText.MenClause,
            new Vector2(214, 250));

        Stand(stage, SceneryBlock.Once("Gate", YardArt.Gate), new Vector2(1612, 432), new Vector2(200, 260),
            YardPlace.Gate, YardText.Gate, YardText.GateClause,
            new Vector2(-152, -56));

        // The men stand over the yard's own drawing rather than in it: they are nodes that move, and the
        // ground they are on is a control the cursor can take. A Node2D takes no mouse input, so the
        // destination underneath keeps the click even with a figure drawn on top of it.
        YardMen men = new() { Position = new Vector2(232, 700) };
        stage.AddChild(men);
        _men = men;

        // Nearest the eye, over everything that stands and under everything that is written.
        NightStage.Corner(page, SceneryBlock.Once("NearLeft", SceneryYard.NearLeft), right: false);
        NightStage.Corner(page, SceneryBlock.Once("NearRight", SceneryYard.NearRight), right: true);
        NightStage.Corner(page, SceneryBlock.Once("yard lantern", () => YardArt.StoneLantern(1.0f, lit: true)), right: true, new Vector2(-62, -46));

        // On a layer of the page and not of the stage: the corners above are the page's own.
        _chalk.Position = Vector2.Zero;
        Control written = NightStage.On(page);
        written.AddChild(_chalk);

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
            Text = YardText.SkipTheGuide.ToString(),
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
        // A slip is paper and not ground: it lies over the hour's wash and the ink at the page's edge, on a layer of
        // its own, or the one nearest the corner is greyer than every other sheet in the game.
        _slips = new CanvasLayer { Layer = 0 };
        page.AddChild(_slips);
        Control slipPage = new() { AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
        _slips.AddChild(slipPage);
        Control over = NightStage.On(slipPage);

        VBoxContainer notices = new() { Position = new Vector2(96, 92) };
        notices.AddThemeConstantOverride("separation", 10);
        notices.MouseFilter = Control.MouseFilterEnum.Ignore;
        over.AddChild(notices);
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
        over.AddChild(chat);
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
        panel.AddThemeStyleboxOverride("panel", UiKit.Leaf(UiKit.Surface, strip: UiKit.Indigo, shadow: 6));
        place.AddChild(panel);

        VBoxContainer said = UiKit.Padded(panel, 18, 14);
        said.AddThemeConstantOverride("separation", 10);
        _voteTitle = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.HeadSize, display: true);
        _voteTitle.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        said.AddChild(_voteTitle);
        _voteCount = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.HeadSize);
        said.AddChild(_voteCount);
        _voteLine = UiKit.Body(string.Empty, UiKit.Ink, UiKit.NoteSize + 1);
        said.AddChild(_voteLine);

        _endVote = new Button { Text = TribunalModel.EndVote };
        _endVote.Pressed += () => VoteEnded?.Invoke();
        said.AddChild(UiKit.Act(_endVote));
        _vote = panel;
    }

    /// <summary>The chat's shared goal: nothing at all while it is not played.</summary>
    private void BuildGoal(Control place)
    {
        PanelContainer panel = new() { CustomMinimumSize = new Vector2(520, 0), Visible = false };
        panel.AddThemeStyleboxOverride("panel", UiKit.Leaf(UiKit.Surface, strip: UiKit.Indigo, shadow: 6));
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

    /// <summary>
    /// Writes what stands in the yard over again, in the language spoken now.
    /// </summary>
    /// <remarks>
    /// The yard is not built anew: the slips on the ground, an open vote and the introduction would go with it. The
    /// vote's count and the goal are printed every frame and need nothing here. A slip that tells what happened stays
    /// as it was written.
    /// </remarks>
    public void Rewrite()
    {
        foreach (YardObject thing in _objects)
        {
            thing.Rewrite();
        }

        if (_skip is Button skip && IsInstanceValid(skip))
        {
            skip.Text = YardText.SkipTheGuide.ToString();
        }

        _endVote.Text = TribunalModel.EndVote;
        _sayAgain?.Invoke();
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
            _voteTitle.Text = YardText.VotingOn.With(("name", open.Name));
            _voteCount.Text = TribunalModel.Count(open);
            _voteLine.Text = HubLines.Vote(lost);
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
            place.AddChild(UiKit.Notice(told.Title, told.Line, YardText.FromTheChat.ToString()));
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
    /// <returns>The slip, for a caller that has to take it back; <c>null</c> when there is nowhere to lay it.</returns>
    public Control? Post(string title, string line, string hour, bool ofTheSeason = false)
    {
        if (_notices is not VBoxContainer column || !IsInstanceValid(column))
        {
            return null;
        }

        return Lay(column, UiKit.Notice(title, line, hour, ofTheSeason ? UiKit.Heading : null, ofTheSeason));
    }

    /// <summary>Lays a slip under the others, and takes the oldest up when there are too many.</summary>
    private static Control Lay(VBoxContainer column, Control slip)
    {
        column.AddChild(slip);

        while (column.GetChildCount() > Notices)
        {
            Node oldest = column.GetChild(0);
            column.RemoveChild(oldest);
            oldest.QueueFree();
        }

        return slip;
    }

    /// <summary>
    /// Lays a slip of the guide among the notices, in the place of the one before it.
    /// </summary>
    /// <remarks>
    /// It is a notice like the others: nothing waits for it, and the days' own news takes it up in time. It is
    /// printed on the night, like the slips that open the term, so that it is not read as something that happened.
    /// </remarks>
    public void PostGuide(string title, string line)
    {
        TakeUpGuide();

        if (_notices is VBoxContainer column && IsInstanceValid(column))
        {
            _guide = Lay(column, GuideSlip(title, line));
        }
    }

    /// <summary>Prints the slip again where it lies, if it still does: the key it names is another one now.</summary>
    public void RewordGuide(string title, string line)
    {
        if (LyingGuide is Control old && _notices is VBoxContainer column)
        {
            int at = old.GetIndex();
            TakeUpGuide();
            _guide = GuideSlip(title, line);
            column.AddChild(_guide);
            column.MoveChild(_guide, at);
        }
    }

    /// <summary>Takes the guide's slip up.</summary>
    public void TakeUpGuide()
    {
        if (LyingGuide is Control old)
        {
            old.GetParent().RemoveChild(old);
            old.QueueFree();
        }

        _guide = null;
    }

    private Control? LyingGuide =>
        _guide is Control slip && IsInstanceValid(slip) && !slip.IsQueuedForDeletion() && slip.GetParent() is not null
            ? slip
            : null;

    /// <summary>One slip of the guide, as every screen lays it down.</summary>
    internal static Control GuideSlip(string title, string line) =>
        UiKit.Notice(title, line, GuideWords.Mark, UiKit.NightMuted, ofTheSeason: true);

    /// <summary>
    /// A term's opening while the guide is on: the term and three things in the yard speak once, in order.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What the term asks for, then the board, the rack and the post — the three that decide whether a first term
    /// survives its own first week. The rest of the yard (the cart, the hut, the hall, the gate) is never introduced; it
    /// is found (design canvas → 8b).
    /// </para>
    /// <para>
    /// The clock does not run while they speak: the hub holds it, and lets it go when the player has
    /// heard them all or has skipped the guide. Heard to the end, the names stay up; skipped, they go too.
    /// </para>
    /// </remarks>
    /// <param name="slips">What speaks, in order.</param>
    /// <param name="says">What each of them says. Asked as its slip is laid down, so that it can be said again in another language.</param>
    /// <param name="heard">Called for each as the player goes on from it.</param>
    /// <param name="done">Called when the last has been heard, or when the player skips the guide.</param>
    public void Introduce(
        IReadOnlyList<GuideMoment> slips, Func<GuideMoment, string> says, Action<GuideMoment> heard, Action done)
    {
        ArgumentNullException.ThrowIfNull(slips);
        ArgumentNullException.ThrowIfNull(says);
        ArgumentNullException.ThrowIfNull(heard);
        ArgumentNullException.ThrowIfNull(done);

        if (_spoken is not null || _objects.Count == 0)
        {
            return;
        }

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

            if (at >= slips.Count)
            {
                _goOn = null;
                _sayAgain = null;
                _hold.StartOver();
                said.QueueFree();
                _spoken = null;
                ShowSkip();
                done();
                return;
            }

            GuideMoment moment = slips[at];

            PanelContainer panel = new();
            panel.AddThemeStyleboxOverride("panel", UiKit.NightSlip(solid: 1, shadow: 7));
            said.AddChild(panel);

            // The band round the button stands out six points each way, and must not lie on the lines above and below.
            VBoxContainer column = UiKit.Padded(panel, 22, 18);
            column.AddThemeConstantOverride("separation", 12);

            HBoxContainer head = new();
            head.AddThemeConstantOverride("separation", 12);
            column.AddChild(head);

            Label counted = UiKit.OnNight(
                at switch { 0 => "一", 1 => "二", 2 => "三", _ => "四" },
                UiKit.PaperInk,
                UiKit.HeadSize,
                display: true);
            head.AddChild(counted);
            head.AddChild(UiKit.OnNight(GuideWords.Title(moment), UiKit.PaperInk, UiKit.TitleSize, display: true));

            column.AddChild(UiKit.Body(says(moment), UiKit.PaperInk, UiKit.NoteSize + 2));

            HBoxContainer acts = new();
            acts.AddThemeConstantOverride("separation", 14);
            column.AddChild(acts);

            Button on = new() { Text = HudText.GoOn.ToString() };
            on.Pressed += () =>
            {
                at++;
                heard(moment);
                Show();
            };
            acts.AddChild(UiKit.Act(on));
            _goOn = on;

            Button known = new() { Text = YardText.SkipTheGuide.ToString() };
            known.Pressed += () =>
            {
                // Before the last slip goes: what follows the opening asks whether the guide is still on.
                Skipped?.Invoke();
                at = slips.Count;
                Show();
            };
            acts.AddChild(UiKit.WayOut(known));

            // One line and no more: with the large letters a second one laid the first slip over the name of the
            // gate. Said on its own line. Beside the two buttons it had no width left to wrap in, stood up one
            // letter to a line, and pushed the buttons off the foot of the screen.
            column.AddChild(UiKit.Body(
                YardText.GuideAt.With(("at", at + 1), ("count", slips.Count)),
                UiKit.NightMuted,
                UiKit.NoteSize));
        }

        _sayAgain = Show;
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

    /// <summary>Stands a destination in the yard, with its chalk name on the ground beside it.</summary>
    private void Stand(
        Control page,
        SceneryBlock block,
        Vector2 at,
        Vector2 size,
        YardPlace place,
        Phrase name,
        Phrase clause,
        Vector2 chalkAt)
    {
        Control chalk = UiKit.Chalk(name.ToString(), clause.ToString());
        chalk.Position = at + chalkAt;
        chalk.Visible = false;
        chalk.MouseFilter = Control.MouseFilterEnum.Ignore;
        Inked(chalk);
        _chalk.AddChild(chalk);

        YardObject thing = new()
        {
            Block = block,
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

    /// <summary>Rubs ink round a chalked name: the ground under it is no longer one flat dark.</summary>
    private static void Inked(Control chalk)
    {
        foreach (Label line in chalk.GetChildren().OfType<Label>())
        {
            line.AddThemeColorOverride("font_outline_color", new Color(SceneryInk.Sumi, 0.92f));
            line.AddThemeConstantOverride("outline_size", 9);
        }
    }
}
