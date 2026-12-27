using Domina.Chat;
using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Game.Combat;
using Domina.Presentation;
using Domina.Presentation.Text;
using Godot;

namespace Domina.Game;

/// <summary>The crowd as the field reads it.</summary>
/// <param name="Said">
/// What it makes of the fight's events so far, and after the fight what the books were written with.
/// </param>
/// <param name="Mark">How the connection to chat stands; <c>null</c> with chat off.</param>
/// <param name="MovesFee">Does this fight pay a fee the crowd can move?</param>
public sealed record FightCrowd(Func<IReadOnlyList<BattleEvent>, CrowdSaid> Said, Func<ChatMark?> Mark, bool MovesFee)
{
    /// <summary>Is a viewer's voice counted? With its word switched off he is not told how to speak.</summary>
    public bool CanSpeak { get; init; } = true;
}

/// <summary>
/// The fight, read across a room: the two sides, the stream the simulation emits, and one order.
/// </summary>
/// <remarks>
/// <para>
/// The ground is a place the player has walked to, so there is no sheet and no yard behind it — only
/// the strip along the top and, at the foot, the two things a fight is watched with: what is happening,
/// and the single order that may be given about it (design canvas → 5a).
/// </para>
/// <para>
/// The player may also stop the fight and let it go on (<see cref="FightPace"/>). That is not a second order:
/// nothing about the fight changes by it, and there is no key that makes it run faster.
/// </para>
/// <para>
/// Health is printed as pips rather than as a bar, because a fight is read from the far side of a room
/// and a bar at 22% and a bar at 34% are the same picture. Ten pips are a number the eye can count.
/// </para>
/// <para>
/// What the retreat key says is decided by <see cref="HudModel"/> (engine-free, tested) and what the
/// stream says by <see cref="FightLog"/>; the job here is building the nodes and printing the text.
/// </para>
/// </remarks>
public sealed partial class BattleHud : CanvasLayer
{
    /// <summary>How many pips a man's health is counted in.</summary>
    private const int Pips = 10;

    /// <summary>How many lines of the stream stand at the foot of the screen.</summary>
    private const int Told = 4;

    /// <summary>The size of the one key on the screen; its confirm is laid out around the same spot.</summary>
    private static readonly Vector2 OrderKey = new(372, 76);

    private readonly Dictionary<WarriorId, WarriorPanel> _panels = [];
    private readonly HashSet<WarriorId> _ours = [];
    private readonly Dictionary<WarriorId, string> _names = [];

    private readonly FightTelling _telling = new(Told);

    // Printed again on every frame, so each is said once, when the screen is made.
    private readonly string _untilAnswered = HudText.UntilAnswered.ToString();
    private readonly string _goOn = HudText.GoOn.ToString();
    private readonly string _standStill = HudText.StandStill.ToString();
    private readonly string _midStrike = HudText.MidStrike.ToString();
    private readonly string _notMet = HudText.NotMet.ToString();
    private readonly string _fieldClear = HudText.FieldClear.ToString();

    private VBoxContainer _stream = null!;
    private Label _place = null!;
    private Label _seedLabel = null!;
    private Label _notice = null!;
    private CrowdStrip? _crowd;
    private Label _order = null!;
    private Label _rule = null!;

    /// <summary>The term this fight is the first of, while the guide tells it; <c>null</c> in every other fight.</summary>
    private GuideDay? _first;
    private Button _retreat = null!;
    private Control _foot = null!;
    private Control? _confirm;
    private FightPace _pace = null!;
    private Button _stop = null!;
    private Label _stopKey = null!;
    private PanelContainer _still = null!;
    private Label _stillLine = null!;
    private bool _shut = true;
    private string? _refusal;
    private Control _watch = null!;
    private Control _orderPanel = null!;
    private Label _live = null!;
    private Label _oursHeading = null!;
    private Label _theirsHeading = null!;
    private long _seed;
    private FieldFeature _field;
    private bool _lastNight;
    private int _eventsTold;

    /// <summary>The last refused-press count processed — so the same press is not answered twice.</summary>
    private int _refusalsSeen;

    /// <summary>
    /// How many times the text that teaches the rule has been shown so far.
    /// </summary>
    /// <remarks>
    /// Its persistent form is the save's job; here it is kept for the session. When the save layer
    /// arrives this field should be filled from there, or the rule is explained again at every launch.
    /// </remarks>
    private int _teachingShown;

    /// <summary>Builds the interface.</summary>
    /// <param name="battle">The fight to show.</param>
    /// <param name="setup">The roster the names are read from.</param>
    /// <param name="seed">The seed shown in the strip — it makes reopening a fight possible.</param>
    /// <param name="onRetreat">Called when the "pull out" key is pressed — the whole party pulls out.</param>
    /// <param name="pace">What makes the fight stand still; the keys and the question here work it.</param>
    /// <param name="crowd">The crowd that judges it, if one does.</param>
    public void Build(
        ILiveFight battle,
        BattleSetup setup,
        long seed,
        bool lastNight,
        Action onRetreat,
        FightPace pace,
        FightCrowd? crowd = null)
    {
        ArgumentNullException.ThrowIfNull(battle);
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(onRetreat);
        ArgumentNullException.ThrowIfNull(pace);

        _pace = pace;
        _seed = seed;
        _field = setup.Field;
        _lastNight = lastNight;

        // The name comes from the roster; it must be showable before there is any fight result.
        foreach (Warrior warrior in setup.PlayerSide.Concat(setup.EnemySide))
        {
            _names[warrior.Id] = warrior.Name;
        }

        foreach (Warrior warrior in setup.PlayerSide)
        {
            _ours.Add(warrior.Id);
        }

        Control page = new() { AnchorRight = 1, AnchorBottom = 1, Theme = UiKit.Theme };
        page.MouseFilter = Control.MouseFilterEnum.Ignore;
        AddChild(page);

        page.AddChild(BuildStrip(crowd));

        // Everything read during the fight stays within the 16:9 middle of the window: on a wide screen
        // a card at the far edge is a card the eye has to leave the fight to read.
        Control safe = new()
        {
            AnchorLeft = 0.5f,
            AnchorRight = 0.5f,
            AnchorBottom = 1,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        page.AddChild(safe);
        page.Resized += () => KeepInside(page, safe);
        KeepInside(page, safe);

        BuildSides(safe, battle, setup);
        BuildFoot(safe, onRetreat);
        BuildStill(safe);

        // Esc and the pad's back button have nothing to close here, so they do what a player presses them for
        // in a fight. The other pair, Space and the pad's start button, is answered below.
        SheetHold.On(page, cancel: _pace.Toggle, first: () => _retreat);
    }

    /// <summary>The key that stops the world stops the fight, and lets it go on.</summary>
    public override void _UnhandledInput(InputEvent @event)
    {
        ArgumentNullException.ThrowIfNull(@event);

        if (@event.IsActionPressed(SheetHold.StopTheClock))
        {
            _pace.Toggle();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary>The line that says the fight stands still, and how to let it go on.</summary>
    /// <remarks>
    /// It lies on the near edge of the ground, over the two bands at the foot: a fight that has stopped with
    /// nothing said about it looks like a game that has hung, and anywhere higher it would lie over a man's name.
    /// To the side and not in the middle, because the middle is where the men stand.
    /// </remarks>
    private void BuildStill(Control page)
    {
        HBoxContainer middle = new()
        {
            OffsetLeft = 60,
            AnchorRight = 1,
            AnchorTop = 1,
            AnchorBottom = 1,
            OffsetBottom = -198,
            GrowVertical = Control.GrowDirection.Begin,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
        };
        page.AddChild(middle);
        _foot.Resized += () => middle.OffsetBottom = -(_foot.Size.Y + 28);

        _still = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _still.AddThemeStyleboxOverride("panel", UiKit.NightSlip(UiKit.OchreLit, solid: 1, shadow: 7));
        middle.AddChild(_still);

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 20);
        UiKit.Padded(_still, 22, 8).AddChild(row);
        row.AddChild(UiKit.OnNight(HudText.StandsStill.ToString(), UiKit.PaperInk, UiKit.TitleSize, display: true));

        _stillLine = UiKit.OnNight(string.Empty, UiKit.NightMuted, UiKit.BodySize + 1);
        _stillLine.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(_stillLine);
    }

    /// <summary>Prints whether the fight is moving.</summary>
    private void TellPace()
    {
        string key = HudText.KeyOrButton.With(
            ("key", Hands.KeyName(HandAct.StopTheWorld)), ("button", Hands.ButtonName(HandAct.StopTheWorld)));

        _still.GetParent<Control>().Visible = _pace.StandsStill;
        _stillLine.Text = _pace.Asking
            ? _untilAnswered
            : HudText.LetsItGoOn.With(("key", key), ("close", Hands.KeyName(HandAct.Close)));

        _stop.Text = _pace.Paused ? _goOn : _standStill;
        _stop.Disabled = _pace.Asking;
        _stopKey.Text = key;
        _stop.Visible = !_pace.Over;
        _stopKey.Visible = !_pace.Over;
    }

    /// <summary>
    /// The readable middle is 1920 wide, or the whole window when the large letters leave less than that.
    /// </summary>
    private static void KeepInside(Control page, Control safe)
    {
        float half = Mathf.Min(960, page.GetViewportRect().Size.X / 2);
        safe.OffsetLeft = -half;
        safe.OffsetRight = half;
    }

    /// <summary>
    /// The strip, as the ground carries it: where this is, and that there is no way back yet.
    /// </summary>
    /// <remarks>
    /// The stores are not on it. They are read at home, and a man watching his two remaining fighters
    /// cannot spend a coin from the field (design canvas → 7a).
    /// </remarks>
    private Control BuildStrip(FightCrowd? crowd)
    {
        PanelContainer band = new() { AnchorRight = 1 };
        band.AddThemeStyleboxOverride("panel", new PaperEave());

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 26);
        UiKit.Padded(band, 96, 18).AddChild(row);

        _place = UiKit.OnNight(HudText.TheField.ToString(), UiKit.PaperInk, UiKit.FigureSize, display: true);
        row.AddChild(_place);
        _seedLabel = UiKit.OnNight(string.Empty, UiKit.NightMuted, UiKit.NoteSize);
        row.AddChild(_seedLabel);

        _stop = new Button { CustomMinimumSize = new Vector2(150, 0), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        _stop.Pressed += _pace.Toggle;
        row.AddChild(UiKit.WayOut(_stop));
        _stopKey = UiKit.OnNight(string.Empty, UiKit.NightMuted, UiKit.NoteSize + 2);
        row.AddChild(_stopKey);
        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });

        _notice = UiKit.OnNight(
            HudText.NoWayBackYet.ToString(),
            UiKit.NightMuted,
            UiKit.NoteSize + 2);
        row.AddChild(_notice);

        // A fight that is judged has the crowd to read there instead, and what the notice says the two bands at
        // the foot say as well.
        if (crowd is not null)
        {
            _notice.Visible = false;
            _crowd = new CrowdStrip(crowd);
            row.AddChild(_crowd.Root);
        }

        return band;
    }

    /// <summary>
    /// The two sides, in a band under the strip: ours to the left, theirs to the right.
    /// </summary>
    /// <remarks>
    /// The cards used to stand in two columns down the edges, and the fight walked behind them. A band
    /// two cards deep keeps the whole of the field clear: the highest raised blade is below it.
    /// </remarks>
    private void BuildSides(Control page, ILiveFight battle, BattleSetup setup)
    {
        HBoxContainer sides = new()
        {
            AnchorRight = 1,
            OffsetLeft = 60,
            OffsetRight = -60,
            OffsetTop = 90,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        sides.AddThemeConstantOverride("separation", 60);
        page.AddChild(sides);

        (_oursHeading, GridContainer ours) = Side(sides, HudText.Ours.ToString(), UiKit.IndigoInk);
        (_theirsHeading, GridContainer theirs) = Side(sides, HudText.Theirs.ToString(), UiKit.OchreLit);

        int number = 0;
        Dictionary<WarriorId, Warrior> men = setup.PlayerSide.Concat(setup.EnemySide).ToDictionary(man => man.Id);

        IReadOnlyDictionary<WarriorId, string> ourFaces = FightArt.Faces(setup.PlayerSide, enemy: false);
        IReadOnlyDictionary<WarriorId, string> theirFaces = FightArt.Faces(setup.EnemySide, enemy: true);

        foreach (CombatantSnapshot snapshot in battle.Snapshots())
        {
            bool mine = snapshot.Team == EngineFight.PlayerTeam;
            string name = _names.GetValueOrDefault(snapshot.Id, snapshot.Id.ToString());

            WarriorPanel panel = new(name, mine, mine ? null : $"{++number}", men[snapshot.Id], (mine ? ourFaces : theirFaces)[snapshot.Id]);
            (mine ? ours : theirs).AddChild(panel.Root);
            _panels[snapshot.Id] = panel;
        }
    }

    /// <summary>One side's cards, under a line that says whose they are and how many still stand.</summary>
    private static (Label Heading, GridContainer Cards) Side(Control parent, string whose, Color colour)
    {
        VBoxContainer column = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        column.AddThemeConstantOverride("separation", 6);
        parent.AddChild(column);

        HBoxContainer line = new();
        line.AddThemeConstantOverride("separation", 16);
        column.AddChild(line);
        line.AddChild(UiKit.OnNight(
            string.Join(" ", whose.ToCharArray()), colour, UiKit.SectionSize + 2, display: true));
        Label count = UiKit.OnNight(string.Empty, UiKit.PaperInk, UiKit.HeadSize, display: true);
        line.AddChild(count);

        GridContainer cards = new() { Columns = 2, MouseFilter = Control.MouseFilterEnum.Ignore };
        cards.AddThemeConstantOverride("h_separation", 8);
        cards.AddThemeConstantOverride("v_separation", 8);
        column.AddChild(cards);
        return (count, cards);
    }

    /// <summary>The foot of the screen, under the near edge of the field: what is happening, and the order.</summary>
    private void BuildFoot(Control page, Action onRetreat)
    {
        MarginContainer foot = new()
        {
            AnchorTop = 1,
            AnchorBottom = 1,
            AnchorRight = 1,
            OffsetTop = -194,
            OffsetBottom = -24,

            // With the large letters the question is deeper than the band; it grows up and not off the screen.
            GrowVertical = Control.GrowDirection.Begin,
            OffsetLeft = 60,
            OffsetRight = -60,
        };
        page.AddChild(foot);

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 24);
        foot.AddChild(row);
        BuildStream(row);
        BuildOrder(row, onRetreat);
        _watch = row;
        _foot = foot;
    }

    /// <summary>What is happening: the last few lines of the stream the simulation emits.</summary>
    private void BuildStream(Control parent)
    {
        PanelContainer panel = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipContents = true };
        panel.AddThemeStyleboxOverride("panel", UiKit.NightSlip(new Color(UiKit.NightMuted, 0.35f)));
        parent.AddChild(panel);

        // Four lines and a heading fill the band to its edge: a point more between them and the slip grows up onto
        // the feet of the men in front.
        VBoxContainer column = UiKit.Padded(panel, 20, 10);
        column.AddThemeConstantOverride("separation", 3);
        column.AddChild(UiKit.Headed(HudText.Happening.ToString(), onNight: true));

        _stream = new VBoxContainer();
        _stream.AddThemeConstantOverride("separation", 0);
        column.AddChild(_stream);
    }

    /// <summary>The only order that may be given, with what it costs beside it.</summary>
    private void BuildOrder(Control parent, Action onRetreat)
    {
        // Wider than the stream beside it: with the large letters its two sentences would otherwise be five lines,
        // and the slip would grow up over the feet of the men in front.
        PanelContainer panel = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 1.4f };
        panel.AddThemeStyleboxOverride("panel", UiKit.NightSlip(new Color(UiKit.NightMuted, 0.35f)));
        parent.AddChild(panel);

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 20);
        UiKit.Padded(panel, 20, 12).AddChild(row);

        VBoxContainer said = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        said.AddThemeConstantOverride("separation", 4);
        said.AddChild(UiKit.Headed(GuideText.FightTitle.ToString(), onNight: true));
        // A man's first fight has the key and the price said in the same place, for as long as it lasts.
        _first = GameSettings.Tells(GuideMoment.Fight) ? GameSettings.Guide.Today : null;
        _rule = UiKit.Body(
            HudText.OrderRule.ToString(),
            UiKit.PaperInk,
            UiKit.BodySize + 1);
        said.AddChild(_rule);

        _order = UiKit.Body(string.Empty, UiKit.NightMuted, UiKit.BodySize);
        said.AddChild(_order);
        row.AddChild(said);

        _orderPanel = panel;
        _retreat = new Button { CustomMinimumSize = OrderKey, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        _retreat.Pressed += () => Confirm(onRetreat);
        row.AddChild(UiKit.Cut(_retreat));

        // The fight has one control on it, so it holds the focus from the first frame: Enter and the
        // pad's accept both mean the one thing they can mean here.
        _retreat.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>
    /// The cost of the order, stated before it is given.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Pulling out cannot be taken back, and the design's rule for an irreversible act is that the
    /// confirm says what is lost in the terms of the thing lost — never "are you sure" (design canvas →
    /// 5b, 7a). The three cards are the three things the order decides (<see cref="HudModel.PullCosts"/>).
    /// </para>
    /// <para>
    /// The fight stands still while it is open and goes on from the same moment when it is closed, either way.
    /// It still takes the place of the band it was pressed in rather than the middle of the screen: what the
    /// player is deciding about is on the field, and he has to be able to look at it.
    /// </para>
    /// <para>
    /// The order is the party's, not one man's: the single key that pulls everybody is GDD §5, and the
    /// canvas's per-man version would make the right play "pull the wounded one, fight on with the
    /// rest" — which is the decision the design deliberately does not offer.
    /// </para>
    /// </remarks>
    private void Confirm(Action onRetreat)
    {
        if (_confirm is not null)
        {
            return;
        }

        // Before the sides have met the fight refuses the order, and the refusal is what teaches the rule.
        // Asking first would put a grave question in front of an act that does nothing.
        if (_shut)
        {
            onRetreat();
            return;
        }

        PanelContainer sheet = new();
        sheet.AddThemeStyleboxOverride("panel", new PaperBox { Paper = UiKit.Night, Line = UiKit.Brick, Width = 3, Cut = 16, Fibre = 0.08f });
        _foot.AddChild(sheet);
        _confirm = sheet;
        _pace.Ask();
        _watch.Visible = false;

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 14);
        UiKit.Padded(sheet, 18, 6).AddChild(row);

        VBoxContainer asked = new() { CustomMinimumSize = new Vector2(232, 0) };
        asked.AddThemeConstantOverride("separation", 2);
        row.AddChild(asked);
        asked.AddChild(UiKit.OnNight(HudText.PullTheParty.ToString(), UiKit.PaperInk, UiKit.TitleSize, display: true));
        _live = UiKit.Body(string.Empty, UiKit.BrickLit, UiKit.BodySize + 1);
        asked.AddChild(_live);
        asked.AddChild(UiKit.Body(HudText.NoTakingBack.ToString(), UiKit.NightMuted, UiKit.BodySize));

        foreach (PullCost cost in HudModel.PullCosts(
            _lastNight, judged: BalanceTrial.Played.Has(TrialRules.SurrenderJudged)))
        {
            row.AddChild(Consequence(cost));
        }

        Button pull = new()
        {
            Text = HudText.PullThemOut.ToString(),
            CustomMinimumSize = new Vector2(184, OrderKey.Y),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        pull.Pressed += () =>
        {
            CloseConfirm();
            _pace.Ordered();
            onRetreat();
        };
        row.AddChild(UiKit.Cut(pull));

        // The way back lies where the order's own key lay a moment ago, and the hand starts on it: a
        // double click and a doubled Enter both put the order down again instead of giving it.
        Button stand = new()
        {
            Text = HudText.LetItStand.ToString(),
            CustomMinimumSize = new Vector2(OrderKey.X + 4, OrderKey.Y),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        stand.Pressed += CloseConfirm;
        row.AddChild(UiKit.WayOut(stand));

        SheetHold.On(sheet, cancel: CloseConfirm, first: () => stand);
        stand.GrabFocus();
    }

    /// <summary>One of the three things the order decides.</summary>
    private static Control Consequence(PullCost cost)
    {
        // Each card is as wide as what it has to say, so the longest clause does not make the band deeper.
        PanelContainer card = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = cost.Clause.Length + 24,
        };
        card.AddThemeStyleboxOverride("panel", UiKit.NightSlip(solid: 1));

        VBoxContainer column = UiKit.Padded(card, 10, 6);
        column.AddThemeConstantOverride("separation", 2);
        column.AddChild(UiKit.Body(string.Join(" ", cost.Label.ToCharArray()), UiKit.NightMuted, UiKit.NoteSize, wrap: false));
        column.AddChild(UiKit.OnNight(cost.What, UiKit.PaperInk, UiKit.HeadSize - 2, display: true));
        column.AddChild(UiKit.Body(cost.Clause, UiKit.NightMuted, UiKit.NoteSize));
        return card;
    }

    private void CloseConfirm()
    {
        if (_confirm is not null)
        {
            _foot.RemoveChild(_confirm);
            _confirm.QueueFree();
            _confirm = null;
            _watch.Visible = true;
            _pace.LetItStand();
        }
    }

    /// <summary>Called every frame.</summary>
    public void Refresh(ILiveFight battle)
    {
        ArgumentNullException.ThrowIfNull(battle);

        IReadOnlyList<CombatantSnapshot> snapshots = battle.Snapshots();

        foreach (CombatantSnapshot snapshot in snapshots)
        {
            if (_panels.TryGetValue(snapshot.Id, out WarriorPanel? panel))
            {
                panel.Refresh(snapshot, battle.IsFinished);
            }
        }

        RetreatPrompt prompt = HudModel.DescribeRetreat(snapshots, battle.ContactMade);
        _retreat.Text = prompt.Text;
        _oursHeading.Text = HudModel.DescribeSide(snapshots, ours: true);
        _theirsHeading.Text = HudModel.DescribeSide(snapshots, ours: false);

        if (_confirm is not null)
        {
            // Nobody left to pull: a question about men who are dead is taken off the screen.
            if (!prompt.Enabled || battle.IsFinished)
            {
                CloseConfirm();
            }
            else
            {
                _live.Text = HudModel.DescribePull(snapshots);
            }
        }

        TellPace();

        if (_first is GuideDay first)
        {
            _rule.Text = GameSettings.Line(GuideMoment.Fight, first);
        }

        _retreat.Disabled = !prompt.Enabled;
        _shut = prompt.Shut;

        ShowRefusalIfAny(battle);
        _order.Text = prompt.Locked
            ? _midStrike
            : prompt.Shut
                ? _refusal ?? _notMet
                : string.Empty;
        TellWhatHappened(battle);

        TellPlace(HudModel.StatusParts(_seed, battle.ElapsedSeconds, battle.Result, _field));
        _crowd?.Refresh(battle.Events, over: battle.Result is not null, stalled: battle.Result?.Outcome == BattleOutcome.Stalled);

        if (battle.Result is not null)
        {
            // There is no order left to give; the way out takes its place, and the last lines stay read.
            _orderPanel.Modulate = Colors.Transparent;
            _retreat.Visible = false;
            _notice.Text = _fieldClear;
            _notice.AddThemeColorOverride("font_color", UiKit.NightMuted);
        }
    }

    /// <summary>
    /// The status line, with the seed set apart in the small letters: it is there to reopen the fight by, and
    /// not to be read during it.
    /// </summary>
    private void TellPlace(IReadOnlyList<StatusPart> status)
    {
        _place.Text = string.Join("  ·  ", status.Where(part => part.Kind != StatusPartKind.Seed).Select(part => part.Text));
        _seedLabel.Text = status.FirstOrDefault(part => part.Kind == StatusPartKind.Seed).Text ?? string.Empty;
    }

    /// <summary>Prints whatever the fight has said since the last frame (see <see cref="FightTelling"/>).</summary>
    private void TellWhatHappened(ILiveFight battle)
    {
        IReadOnlyList<BattleEvent> events = battle.Events;
        bool yielded = battle.Result?.PlayerYielded == true;
        int told = _eventsTold;

        for (; _eventsTold < events.Count; _eventsTold++)
        {
            if (events[_eventsTold] is ArmorDestroyed { Slot: HitLocation.Head } broken
                && _panels.TryGetValue(broken.Warrior, out WarriorPanel? hit))
            {
                hit.LoseHelmet();
            }

            if (FightLog.Tell(events[_eventsTold], _names, _ours, yielded) is FightLine line)
            {
                _telling.Tell(line);
            }
        }

        if (told == _eventsTold)
        {
            return;
        }

        foreach (Node line in _stream.GetChildren())
        {
            _stream.RemoveChild(line);
            line.QueueFree();
        }

        foreach (FightLine line in _telling.Lines)
        {
            // The red of the page is for what the dojo has lost. In every line it would stand out from nothing.
            Color colour = line.Voice switch
            {
                _ when line.Lost => UiKit.BrickLit,
                FightVoice.Quiet => UiKit.NightMuted,
                _ => UiKit.PaperInk,
            };

            _stream.AddChild(UiKit.Body(line.Text, colour, UiKit.BodySize + 1, wrap: false));
        }
    }

    /// <summary>
    /// Answers a key pressed before the fight starts.
    /// </summary>
    /// <remarks>
    /// The core does not produce the text: it gives the number of refused presses, and what is written
    /// is decided by <see cref="HudModel.DescribeRefusal"/>.
    /// </remarks>
    private void ShowRefusalIfAny(ILiveFight battle)
    {
        if (battle.RefusedRetreatPresses <= _refusalsSeen)
        {
            return;
        }

        _refusalsSeen = battle.RefusedRetreatPresses;

        RetreatRefusalNotice notice = HudModel.DescribeRefusal(_refusalsSeen, _teachingShown);
        _refusal = notice.Text;

        if (notice.Kind == RetreatNoticeKind.Teaching)
        {
            _teachingShown++;
        }
    }

    /// <summary>
    /// The crowd on the strip. The chat's is bushi against ronin and what that comes to; until somebody types,
    /// it is the onlookers' mood in one word.
    /// </summary>
    /// <remarks>
    /// The figures are the size of the biggest letters on the field, because they are read off a stream. The
    /// onlookers get no figures and no bar of their own: those are votes, and nobody has voted
    /// (docs/GDD.md §9).
    /// </remarks>
    private sealed class CrowdStrip
    {
        private static readonly Color _forUs = new(0.62f, 0.74f, 0.96f);

        private readonly FightCrowd _of;
        private readonly Label _mark;
        private readonly Label _bushi;
        private readonly Label _ronin;
        private readonly Label _effect;
        private readonly ColorRect _for;
        private readonly ColorRect _against;
        private readonly HBoxContainer _bar;

        public CrowdStrip(FightCrowd of)
        {
            _of = of;

            HBoxContainer row = new();
            row.AddThemeConstantOverride("separation", 16);
            Root = row;

            _mark = UiKit.OnNight(string.Empty, UiKit.NightMuted, UiKit.NoteSize + 2);
            row.AddChild(_mark);

            _bushi = UiKit.OnNight(string.Empty, _forUs, UiKit.TitleSize, display: true);
            row.AddChild(_bushi);

            _bar = new HBoxContainer
            {
                CustomMinimumSize = new Vector2(150, 14),
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            };
            _bar.AddThemeConstantOverride("separation", 2);
            row.AddChild(_bar);
            _for = new ColorRect { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _against = new ColorRect { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            _bar.AddChild(_for);
            _bar.AddChild(_against);

            _ronin = UiKit.OnNight(string.Empty, UiKit.OchreLit, UiKit.TitleSize, display: true);
            row.AddChild(_ronin);

            _effect = UiKit.OnNight(string.Empty, UiKit.PaperInk, UiKit.BodySize + 1);
            row.AddChild(_effect);
        }

        public Control Root { get; }

        public void Refresh(IReadOnlyList<BattleEvent> events, bool over, bool stalled)
        {
            ChatMark? mark = _of.Mark();
            _mark.Text = mark?.Text ?? string.Empty;
            _mark.Visible = mark is not null;
            _mark.AddThemeColorOverride("font_color", UiKit.ChatColour(mark?.Mood));

            CrowdSaid said = _of.Said(events);
            _bar.Visible = said.Voices is not null;
            _ronin.Visible = said.Voices is not null;

            if (said.Voices is not LiveHonorResult heard)
            {
                AudienceLine line = CrowdModel.Live(
                    said.Audience ?? default, _of.MovesFee, canSpeak: _of.CanSpeak && mark is not null && !over, stalled);
                _bushi.Text = CrowdText.TheOnlookers.With(("mood", line.Mood));
                _bushi.AddThemeColorOverride("font_color", line.Leaning switch
                {
                    > 0 => _forUs,
                    < 0 => UiKit.OchreLit,
                    _ => UiKit.PaperInk,
                });
                _effect.Text = line.Effect;
                return;
            }

            _bushi.AddThemeColorOverride("font_color", _forUs);
            CrowdReading told = CrowdModel.Live(heard, _of.MovesFee);
            told = stalled ? CrowdModel.Dropped(told) : told;

            _bushi.Text = told.Bushi;
            _ronin.Text = told.Ronin;
            _effect.Text = told.Effect;
            _for.Color = told.Spoken ? new Color(0.42f, 0.55f, 0.80f) : UiKit.NightEdge;
            _against.Color = told.Spoken ? UiKit.Heading : UiKit.NightEdge;
            _for.Visible = told.Share > 0;
            _against.Visible = told.Share < 1;
            _for.SizeFlagsStretchRatio = Math.Max(0.02f, (float)told.Share);
            _against.SizeFlagsStretchRatio = Math.Max(0.02f, 1f - (float)told.Share);
        }
    }

    /// <summary>
    /// A single man on the field: his name, what is left of him, and what he is doing about it.
    /// </summary>
    /// <remarks>
    /// Indigo is yours and ochre is theirs, and the figure is printed beside the pips so a losing fight
    /// can be read without counting anything. The figure turns brick when a quarter of him is left —
    /// that is the interface's red, and the blood on the ground is the other one.
    /// </remarks>
    private sealed class WarriorPanel
    {
        private const float Head = FightArt.CardHead;

        private readonly Label _name;
        private readonly Label _figure;
        private readonly Label _state;
        private readonly PaperPips _pips;
        private readonly Color _colour;
        private readonly string _warriorName;
        private readonly string _standing = HudText.StillStanding.ToString();
        private readonly bool _ours;
        private float _room = -1;
        private readonly Control _root;
        private readonly Action<PlateWeight?> _drawFace;

        public WarriorPanel(string name, bool ours, string? number, Warrior man, string drawnFrom)
        {
            _warriorName = name;
            _ours = ours;
            _colour = ours ? new Color(0.42f, 0.55f, 0.80f) : UiKit.Heading;

            PanelContainer panel = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            panel.AddThemeStyleboxOverride("panel", UiKit.NightSlip(solid: 0.94f, strip: _colour));

            HBoxContainer row = new();
            row.AddThemeConstantOverride("separation", 12);
            UiKit.Padded(panel, 14, 8).AddChild(row);

            // His head is shorter than the three lines beside it, so the card is as tall as it was without it.
            WarriorPortrait face = new(PortraitCrop.Head, new Vector2(Head, Head), framed: false, enemy: !ours)
            {
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            };
            WarriorId id = man.Id;
            BodyPartSet lost = man.HasDisability(BodyPart.Eye) ? BodyPartSet.Eye : default;
            WarriorKit kit = WarriorKit.Of(man);
            _drawFace = head => face.Print(id, drawnFrom, lost, kit: head is PlateWeight worn ? kit with { Head = worn } : kit);
            _drawFace(null);
            Control bust = new() { CustomMinimumSize = new Vector2(Head, Head), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            bust.AddChild(face);
            row.AddChild(bust);

            // Four men of one school carry one name. The number is the same number the mark over his
            // head carries, and it is the only thing that ties the card to the man. It is pinned over the
            // corner of his picture, where it takes nothing from the line his name is on.
            if (number is not null)
            {
                Label mark = UiKit.OnNight(number, UiKit.Night, UiKit.HeadSize, display: true);
                mark.HorizontalAlignment = HorizontalAlignment.Center;
                mark.CustomMinimumSize = new Vector2(24, 0);
                PanelContainer square = new() { Position = new Vector2(-5, -5) };
                square.AddThemeStyleboxOverride("panel", new PaperBox { Paper = UiKit.OchreLit, Torn = 1.5f, Fibre = 0.15f });
                square.AddChild(mark);
                bust.AddChild(square);
            }

            VBoxContainer column = new()
            {
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            };
            column.AddThemeConstantOverride("separation", 5);
            row.AddChild(column);

            HBoxContainer heading = new();
            heading.AddThemeConstantOverride("separation", 8);
            column.AddChild(heading);

            // The core's name is kept for NameThatFits, which finds the epithet in it.
            _name = UiKit.OnNight(ours ? name : Names.Enemy(name), UiKit.PaperInk, UiKit.HeadSize, display: true);
            _name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _name.ClipText = true;
            _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            heading.AddChild(_name);

            _figure = UiKit.OnNight(string.Empty, UiKit.PaperInk, UiKit.HeadSize + 2, display: true);
            _figure.HorizontalAlignment = HorizontalAlignment.Right;
            heading.AddChild(_figure);

            _pips = new PaperPips(Pips, 13);
            column.AddChild(_pips);

            _state = UiKit.Body(string.Empty, UiKit.NightMuted, UiKit.BodySize, wrap: false);
            _root = panel;
            column.AddChild(_state);
        }

        public Control Root => _root;

        /// <summary>The helmet broke: his card shows his own hair, as the figure on the field does.</summary>
        public void LoseHelmet() => _drawFace(PlateWeight.Bare);

        public void Refresh(in CombatantSnapshot snapshot, bool over)
        {
            // Rounded up, so a man on his last sliver reads 1 and not 0: a living warrior printed as
            // dead is the one lie the interface must never tell.
            double health = Math.Max(snapshot.Health, 0);
            _figure.Text = $"{Math.Ceiling(health):0} / {Math.Ceiling(snapshot.MaxHealth):0}";

            bool spent = snapshot.HealthFraction <= 0.25;
            _figure.AddThemeColorOverride("font_color", spent ? UiKit.BrickLit : UiKit.PaperInk);

            int lit = (int)Math.Ceiling(Math.Clamp(snapshot.HealthFraction, 0, 1) * Pips);

            _pips.Left(lit, spent ? UiKit.Brick.Lightened(0.12f) : _colour);

            // Ours are called by the first word, over their heads too, so a long name may lose its end. Theirs
            // are told apart by the last.
            if (!_ours && !Mathf.IsEqualApprox(_room, _name.Size.X))
            {
                _room = _name.Size.X;
                Font face = _name.GetThemeFont("font");
                _name.Text = HudModel.NameThatFits(
                    _warriorName, text => face.GetStringSize(text, fontSize: UiKit.HeadSize).X <= _room);
            }

            _root.Modulate = snapshot.IsActive ? Colors.White : new Color(1, 1, 1, 0.55f);
            _state.Text = over && snapshot.IsActive ? _standing : HudModel.DescribeState(snapshot);
            _state.AddThemeColorOverride("font_color", spent ? UiKit.BrickLit : UiKit.NightMuted);
        }
    }
}
