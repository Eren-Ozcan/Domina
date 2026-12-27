using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation;
using Domina.Presentation.Text;
using Godot;

namespace Domina.Game;

/// <summary>
/// The roster screen: warriors, stats, wounds, honour, name editing (GDD §6, §8).
/// </summary>
/// <remarks>
/// <para>
/// What it says and the order the rows come in are decided by <see cref="RosterModel"/> (engine-free,
/// tested); the job here is building the nodes and printing the text. The screen does not write to
/// <see cref="Roster"/> directly — the drill, the path and a name change go through
/// <see cref="DojoState"/>, and the rules live there.
/// </para>
/// <para>
/// The rename button is disabled through <see cref="RosterModel.JudgeRename"/>: on a clashing name
/// <see cref="Roster.Rename"/> throws, and the player should learn that from a dimmed button rather
/// than from an exception.
/// </para>
/// </remarks>
public sealed partial class RosterScreen : DojoScreen
{
    /// <inheritdoc/>
    protected override string SheetTitle => RosterText.Title.ToString();

    /// <inheritdoc/>
    /// <remarks>On the first man, and not on the arrows, which stand before the list.</remarks>
    protected override Control? StartsOn => _list.GetChildOrNull<Control>(0);

    /// <inheritdoc/>
    protected override string SheetLine => RosterText.Purpose.ToString();

    private static readonly Color ReadyColor = InkColor;
    private static readonly Color TrainingColor = PendingColor;
    private static readonly Color RecoveringColor = WarningColor;
    private static readonly Color FallenColor = MutedColor;

    /// <summary>Strikes a viewer's name off a man and gives back the one he goes by now.</summary>
    public Func<WarriorId, string?>? Struck { get; set; }

    private DojoState _dojo = null!;
    private VBoxContainer _list = null!;
    private Label _summary = null!;
    private Label _name = null!;
    private Label _status = null!;
    private Label _record = null!;
    private VBoxContainer _condition = null!;
    private LineEdit _nameEdit = null!;
    private Button _renameButton = null!;
    private Button _strikeButton = null!;
    private Button _releaseButton = null!;
    private Label _releaseNotice = null!;
    private Label _renameNotice = null!;
    private OptionButton _drillPicker = null!;
    private HBoxContainer _pathRow = null!;
    private Button _retireButton = null!;
    private Label _retireNotice = null!;
    private HFlowContainer _postRow = null!;
    private Button _previousButton = null!;
    private Button _nextButton = null!;
    private Label _placeLabel = null!;
    private Button _feastButton = null!;
    private Label _feastNotice = null!;
    private VBoxContainer _statTerms = null!;
    private VBoxContainer _gearTerms = null!;
    private Label _rackLabel = null!;
    private VBoxContainer _rackRows = null!;
    private Label _charmLabel = null!;
    private VBoxContainer _charmRows = null!;
    private VBoxContainer _charmColumn = null!;
    private Control _charmDrop = null!;
    private WarriorPortrait _portrait = null!;
    private Label _portraitCaption = null!;
    private WarriorId? _selected;

    /// <summary>Builds the screen and prints the roster.</summary>
    /// <param name="dojo">The dojo to show — the screen reads it and gives its commands to it.</param>
    public override void Build(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        _dojo = dojo;

        VBoxContainer page = BuildPage();
        if (GameSettings.LargeText)
        {
            page.AddThemeConstantOverride("separation", 7);
        }

        // The arrows and the striking of a name stand on the summary's line and not on the man's page, so no
        // scrolling takes them away.
        HBoxContainer top = new();
        top.AddThemeConstantOverride("separation", 10);
        page.AddChild(top);
        _summary = new Label { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        top.AddChild(_summary);
        BuildBrowse(top);

        HSplitContainer split = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        page.AddChild(split);

        // Neither column scrolls sideways: the list is as wide as its cards, and what is long in the detail
        // wraps. A page that has to be pushed left and right hides the button at the end of every row.
        ScrollContainer scroll = new()
        {
            CustomMinimumSize = new Vector2(344, 0),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        split.AddChild(scroll);

        _list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(_list);
        PaperFold.On(scroll, UiKit.Mount);

        // The detail column scrolls on its own. What can be done with the man is over the fold; only the two
        // counters, the rack and the charms, go under it.
        ScrollContainer detail = new()
        {
            CustomMinimumSize = new Vector2(580, 0),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        detail.AddChild(BuildDetailPanel());
        PaperFold.On(detail, UiKit.Mount);
        split.AddChild(detail);
        detail.GetVScrollBar().ValueChanged += _ => KeepCharmsInSight(detail);
        _charmColumn.GetParent<Control>().ItemRectChanged += () => KeepCharmsInSight(detail);

        // The next man's rack can be shorter, and the charms standing low would hold the page at the old length.
        RackPaper.MinimumSizeChanged += () => KeepCharmsInSight(detail);

        Refresh();
    }

    /// <summary>Which man of how many is on the page, the way to the next one, and the striking of a viewer's name.</summary>
    /// <remarks>
    /// The list is on the left and the detail on the right, and comparing two men meant going back to the list for
    /// each of them. The arrows walk the roster in place, in the order the list is in.
    /// </remarks>
    private void BuildBrowse(Control row)
    {
        _previousButton = new Button();
        _previousButton.Pressed += Guarded(_dojo, () => Step(-1));
        _nextButton = new Button();
        _nextButton.Pressed += Guarded(_dojo, () => Step(1));

        _placeLabel = new Label();
        row.AddChild(_placeLabel);

        // At the head of the page, where no size of letters pushes it out of sight, and only for a man who goes by
        // a viewer's name: one press, for a name that must be off the stream now.
        _strikeButton = UiKit.Strike(StrikeName);
        row.AddChild(UiKit.Explains(_strikeButton, Chalk, UiKit.StrikeClause));
        row.AddChild(UiKit.Browse(_previousButton, _nextButton, string.Empty));
    }

    /// <summary>The man's page: himself and what is ordered of him, and under that the two counters.</summary>
    /// <remarks>
    /// It ran as two columns with the acts at the foot of the longer one, under every weapon and charm for sale, and
    /// with the large letters that was three screens down. The man, what he has on him and every order now stand on
    /// the first screen, and the rack and the charms lie side by side below.
    /// </remarks>
    private Control BuildDetailPanel()
    {
        // The detail column must not stretch forever on a wide screen: the rows should stay narrow
        // enough to read, and the space in between should go to the margin rather than to the list.
        VBoxContainer panel = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(560, 0),
        };
        panel.AddThemeConstantOverride("separation", 12);

        // The reference game's gladiator panel is the densest screen it has, and it earns the density by
        // putting the man on the left and what he carries on the right rather than running one column
        // down the middle (docs/REFERENCE-DOMINA-UI.md §3).
        HBoxContainer body = Pair(panel);
        BuildMan(UiKit.Section(body, RosterText.TheMan.ToString(), fill: true));
        VBoxContainer kit = UiKit.Section(body, RosterText.Carries.ToString(), fill: true);
        _gearTerms = new VBoxContainer();
        kit.AddChild(_gearTerms);
        if (GameSettings.LargeText)
        {
            kit.AddThemeConstantOverride("separation", 6);
        }

        kit.AddChild(UiKit.Headed(RosterText.Asked.ToString()));
        BuildOrders(kit);

        HBoxContainer counters = Pair(panel);

        // The rack hangs on the man's own page rather than at the armoury counter because arming him is
        // a decision about the man, not about his kit: the weapon he carries and the mastery he built on
        // it are already printed above, and this is where a player asks "should he be holding
        // that" (docs/GDD.md §10, Open Decision #21).
        VBoxContainer rack = UiKit.Section(counters, RosterText.Rack.ToString(), fill: true);
        _rackLabel = UiKit.Body();
        rack.AddChild(_rackLabel);
        _rackRows = new VBoxContainer();
        _rackRows.AddThemeConstantOverride("separation", 4);
        rack.AddChild(_rackRows);

        // The charms sit beside the rack because they are the other thing carried onto the field, and
        // unlike the path they can be moved from one man to another on any day (docs/GDD.md §10).
        // The rack is several screens long and they are a few lines, so they come down along it (KeepCharmsInSight).
        _charmColumn = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _charmColumn.AddThemeConstantOverride("separation", 0);
        counters.AddChild(_charmColumn);
        _charmDrop = new Control();
        _charmColumn.AddChild(_charmDrop);
        VBoxContainer charms = UiKit.Section(_charmColumn, RosterText.Charms.ToString(), fill: true);
        _charmLabel = UiKit.Body();
        charms.AddChild(_charmLabel);
        _charmRows = new VBoxContainer();
        _charmRows.AddThemeConstantOverride("separation", 4);
        charms.AddChild(_charmRows);

        return panel;
    }

    /// <summary>The rack's paper, beside the charms in their row.</summary>
    private Control RackPaper => _charmColumn.GetParent().GetChild<Control>(0);

    /// <summary>Brings the charms down with the page while the rack beside them goes on.</summary>
    /// <remarks>
    /// The rack makes the row as high as it is. The charms' paper starts lower in it by as much as has gone out of
    /// sight, and never so low that its last line would not fit: neither the page nor the rack changes its length.
    /// </remarks>
    private void KeepCharmsInSight(ScrollContainer page)
    {
        Control paper = _charmColumn.GetChild<Control>(1);
        // The bar's own figure: the page itself has not moved yet when the bar says it has.
        float starts = _charmColumn.GlobalPosition.Y - page.GetChild<Control>(0).GlobalPosition.Y;
        float gone = page.ScrollVertical - starts;
        float room = RackPaper.GetCombinedMinimumSize().Y - paper.GetCombinedMinimumSize().Y;
        float drop = Mathf.Round(Mathf.Clamp(gone, 0, Mathf.Max(0, room)));
        if (!Mathf.IsEqualApprox(drop, _charmDrop.CustomMinimumSize.Y))
        {
            _charmDrop.CustomMinimumSize = new Vector2(0, drop);
        }
    }

    private static HBoxContainer Pair(Control parent)
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 14);
        parent.AddChild(row);
        return row;
    }

    /// <summary>The man himself: his figure, his name, how he is, and his numbers.</summary>
    private void BuildMan(VBoxContainer man)
    {
        // The reference puts the man's own figure beside his numbers and names his class under it; a
        // page of nothing but figures gives the player no one to look at (docs/UI-PAPER-THEATRE.md).
        // The portrait is the arena's rig posed standing, so what a fight took off him is missing here
        // too, and the path is the line under it — it is what our men have in place of a class.
        bool tight = GameSettings.LargeText;
        HBoxContainer face = new();
        face.AddThemeConstantOverride("separation", tight ? 14 : 18);
        man.AddChild(face);

        VBoxContainer plate = new();
        plate.AddThemeConstantOverride("separation", 6);
        face.AddChild(plate);

        _portrait = new WarriorPortrait(PortraitCrop.Full, tight ? new Vector2(196, 326) : new Vector2(212, 352));
        plate.AddChild(_portrait);

        _portraitCaption = UiKit.Note(string.Empty, wrap: false);
        _portraitCaption.HorizontalAlignment = HorizontalAlignment.Center;
        plate.AddChild(_portraitCaption);

        VBoxContainer beside = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        beside.AddThemeConstantOverride("separation", tight ? 5 : 9);
        face.AddChild(beside);

        _name = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.TitleSize, display: true);
        _name.ClipText = true;
        _name.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        beside.AddChild(_name);
        _status = UiKit.Body();
        beside.AddChild(_status);

        // What he feels and what he is thought of move by the day; the numbers under them by the season.
        _condition = new VBoxContainer();
        beside.AddChild(_condition);
        _record = UiKit.Note();
        beside.AddChild(_record);
        beside.AddChild(UiKit.Rule());

        // A name, a run and a figure on its right edge: the run is compared and the figure is read.
        _statTerms = new VBoxContainer();
        beside.AddChild(_statTerms);

        HBoxContainer renameRow = new();
        man.AddChild(renameRow);

        _nameEdit = new LineEdit
        {
            PlaceholderText = RosterText.NewName.ToString(),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        _nameEdit.TextChanged += _ => UpdateRenameControls();
        renameRow.AddChild(_nameEdit);

        _renameButton = new Button { Text = RosterText.Rename.ToString() };
        _renameButton.Pressed += Guarded(_dojo, ApplyRename);
        renameRow.AddChild(_renameButton);

        _renameNotice = new Label();
        man.AddChild(_renameNotice);
    }

    /// <summary>Everything the player can tell him to do, from his drill to the gate.</summary>
    private void BuildOrders(VBoxContainer orders)
    {
        _drillPicker = new OptionButton();
        foreach (Drill drill in Enum.GetValues<Drill>())
        {
            _drillPicker.AddItem(RosterLines.Drill(drill), (int)drill);
        }

        _drillPicker.ItemSelected += index => AssignDrill((Drill)_drillPicker.GetItemId((int)index));
        orders.AddChild(_drillPicker);

        _pathRow = new HBoxContainer();
        orders.AddChild(_pathRow);

        // The feast is the roster's lever, not one warrior's: one measure of sake per living head, and then a
        // week's wait. What it wants stands beside it.
        HBoxContainer feast = new();
        feast.AddThemeConstantOverride("separation", 12);
        orders.AddChild(feast);
        _feastButton = new Button { Text = RosterText.HoldAFeast.ToString() };
        _feastButton.Pressed += Guarded(_dojo, Feast);
        feast.AddChild(_feastButton);
        _feastNotice = UiKit.Body();
        _feastNotice.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _feastNotice.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        feast.AddChild(_feastNotice);

        orders.AddChild(UiKit.Rule());

        // The two look alike and mean opposite things — one man walks out, the other stays for good — so
        // they do not stand against each other.
        HBoxContainer cuts = new();
        cuts.AddThemeConstantOverride("separation", 32);
        orders.AddChild(cuts);

        // Releasing a man cannot be undone and costs nothing to press, so it is asked about on a sheet
        // that names him and what goes with him (see CutConfirm).
        _releaseButton = UiKit.Danger(new Button { Text = RosterText.EndHisTerm.ToString(), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        _releaseButton.Pressed += Guarded(_dojo, Release);
        cuts.AddChild(_releaseButton);

        // Retirement is the other irreversible move: what the dojo gets back is a man who eats nothing
        // and can hold a post, and what it loses is a sword it cannot have back.
        _retireButton = UiKit.Danger(new Button { Text = RosterText.RetireHim.ToString(), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        _retireButton.Pressed += Guarded(_dojo, Retire);
        cuts.AddChild(_retireButton);

        // Under both and as wide as both: in half the width each of them ran to a second and a third line.
        _releaseNotice = UiKit.Body();
        orders.AddChild(_releaseNotice);
        _retireNotice = UiKit.Body();
        orders.AddChild(_retireNotice);

        _postRow = new HFlowContainer();
        _postRow.AddThemeConstantOverride("h_separation", 6);
        _postRow.AddThemeConstantOverride("v_separation", 6);
        orders.AddChild(_postRow);
    }

    /// <summary>Prints a notice, and gives its line back to the page when it has nothing to say.</summary>
    private static void Say(Label notice, string what)
    {
        notice.Text = what;
        notice.Visible = what.Length > 0;
    }

    /// <summary>Reprints the roster and the selected warrior's detail.</summary>
    public override void Refresh()
    {
        Clear(_list);

        IReadOnlyList<RosterRow> rows = RosterModel.Describe(_dojo);
        _selected ??= rows.Count > 0 ? rows[0].Id : null;

        bool parted = false;

        foreach (RosterRow row in rows)
        {
            if (!row.IsAlive && !parted)
            {
                // The dead stand at the foot of the list already; the line is what says where the men end.
                parted = true;
                _list.AddChild(UiKit.Rule());
                // Clear of the first card, whose frame stands out over its edge when he is the one chosen.
                MarginContainer heading = new();
                heading.AddThemeConstantOverride("margin_bottom", 8);
                heading.AddChild(UiKit.SectionLabel(RosterText.TheDead.ToString()));
                _list.AddChild(heading);
            }

            // The same card the party list and the arena HUD print. Outside a fight there is no current
            // health to read — a man is either on the mat or in the infirmary — so the bar carries his
            // spirits, which is the number that decides how he fights today.
            Button button = UiKit.UnitButton(
                row.Name,
                RosterLines.Path(row.Path),
                MoraleScale.Clamp(row.Morale) / MoraleScale.Max,
                RosterLines.Card(row),
                bar: StatusColor(row.Status),
                ours: row.IsAlive && row.Status != RosterStatus.Freed,
                selected: row.Id == _selected,
                nameColor: row.IsAlive ? null : StatusColor(row.Status),
                lost: row.Lost,
                alive: row.IsAlive,
                kit: row.Kit,
                face: row.Face);

            WarriorId id = row.Id;
            button.Pressed += Guarded(_dojo, () =>
            {
                _selected = id;
                Refresh();
            });

            _list.AddChild(button);
        }

        RosterSummary summary = RosterModel.Summarize(_dojo);
        _summary.Text = RosterLines.Summary(_dojo.Day, summary);

        UpdateFeastControls(summary);

        int place = _selected is WarriorId shown ? IndexOf(rows, shown) : -1;
        Shut(_previousButton, place <= 0 ? RosterText.NobodyBefore.ToString() : null);
        Shut(_nextButton, place < 0 || place >= rows.Count - 1 ? RosterText.NobodyAfter.ToString() : null);
        _placeLabel.Text = place < 0
            ? string.Empty
            : RosterText.Place.With(("place", place + 1), ("count", rows.Count));

        ShowDetail(rows.FirstOrDefault(r => r.Id == _selected));
    }

    /// <summary>Moves the selection one place along the list the screen is showing.</summary>
    /// <remarks>
    /// It walks <see cref="RosterModel.Describe"/>'s order rather than the roster's own, so the arrows
    /// follow what the player can see: the dead sort to the bottom and the arrows reach them last.
    /// </remarks>
    private void Step(int by)
    {
        IReadOnlyList<RosterRow> rows = RosterModel.Describe(_dojo);
        if (rows.Count == 0 || _selected is not WarriorId id)
        {
            return;
        }

        int place = IndexOf(rows, id);
        if (place < 0)
        {
            return;
        }

        int moved = Math.Clamp(place + by, 0, rows.Count - 1);
        if (moved == place)
        {
            return;
        }

        _selected = rows[moved].Id;
        Refresh();
    }

    private static int IndexOf(IReadOnlyList<RosterRow> rows, WarriorId id)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private void ShowDetail(RosterRow row)
    {
        if (row.Name is null)
        {
            _name.Text = string.Empty;
            _status.Text = RosterText.EmptyRoster.ToString();
            _record.Text = string.Empty;
            Clear(_condition);
            Clear(_statTerms);
            Clear(_gearTerms);
            _nameEdit.Editable = false;
            Shut(_drillPicker, RosterText.NobodyToDrill.ToString());
            Shut(_renameButton, RosterText.NobodyToName.ToString());
            _strikeButton.Visible = false;
            _releaseButton.Visible = false;
            _retireButton.Visible = false;
            Say(_releaseNotice, string.Empty);
            _pathRow.Visible = false;
            _portrait.Clear();
            _portraitCaption.Text = string.Empty;
            return;
        }

        WarriorStats raw = row.BaseStats;
        WarriorStats live = row.EffectiveStats;

        _name.Text = row.Name;
        _status.Text = RosterLines.Status(row.Status, row.RecoveryDaysRemaining);
        _status.AddThemeColorOverride("font_color", StatusColor(row.Status));
        _record.Text = row.IsAlive
            ? RosterText.TrainingDays.With(("n", row.TrainingDays))
            : RosterText.DiedRecord.ToString();

        Clear(_condition);
        if (row.IsAlive)
        {
            GridContainer grid = Runs(_condition);
            Run(grid, RosterText.Honour.ToString(), $"{row.Honor:0}", row.Honor / 100, UiKit.Indigo);
            Run(
                grid,
                RosterText.Spirits.ToString(),
                RosterLines.Spirits(row.Morale),
                MoraleScale.Clamp(row.Morale) / MoraleScale.Max,
                UiKit.Good);
        }

        _portrait.Print(row);
        _portraitCaption.Text = row.IsAlive ? RosterLines.Path(row.Path) : RosterText.FallenCaption.ToString();

        ShowStats(raw, live);
        ShowGear(row);

        _strikeButton.Visible = row.ViewerNamed;
        _nameEdit.Editable = row.IsAlive && row.Status != RosterStatus.Freed;
        Shut(_drillPicker, row.IsFitForCampaign ? null : RosterText.CannotDrill.ToString());
        UpdateReleaseControls(row);
        UpdateRetirementControls(row);

        // A man back from the hut rests until he is told otherwise. Showing his old drill there would say he is at it,
        // and choosing the drill already shown does nothing, so he could not be sent back to it.
        if (row.Status == RosterStatus.Ready)
        {
            _drillPicker.Select(-1);
            _drillPicker.Text = RosterText.NoDrill.ToString();
        }
        else
        {
            _drillPicker.Select(_drillPicker.GetItemIndex((int)row.Drill));
        }

        BuildPathButtons(row);
        BuildRackRows(row);
        BuildCharmRows(row);
        UpdateRenameControls();
    }

    /// <summary>The man's numbers, as the reference prints them: a name, and the figure beside it.</summary>
    /// <remarks>
    /// Both figures stand on the same line when a wound has moved one: what he was built to, and what
    /// he would fight at today. The block was padded text before, which only lines up while the face
    /// is monospaced — ours is not.
    /// </remarks>
    private void ShowStats(WarriorStats raw, WarriorStats live)
    {
        Clear(_statTerms);
        GridContainer grid = Runs(_statTerms);

        // Health and wind run past a hundred and the rest do not, so those two are measured on a longer rule.
        Stat(grid, RosterText.Health.ToString(), raw.MaxHealth, live.MaxHealth, 180);
        Stat(grid, RosterText.Stamina.ToString(), raw.MaxStamina, live.MaxStamina, 180);
        Stat(grid, RosterText.Aggression.ToString(), raw.Aggression, live.Aggression);
        Stat(grid, RosterText.Strength.ToString(), raw.Strength, live.Strength);
        Stat(grid, RosterText.Accuracy.ToString(), raw.Accuracy, live.Accuracy);
        Stat(grid, RosterText.Speed.ToString(), raw.Speed, live.Speed);
        Stat(grid, RosterText.Defence.ToString(), raw.Defense, live.Defense);
        Stat(grid, RosterText.Evasion.ToString(), raw.Evasion, live.Evasion);
    }

    /// <summary>A block of measured lines: the name, the run, the figure.</summary>
    private static GridContainer Runs(Control parent)
    {
        GridContainer grid = new() { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 1);
        parent.AddChild(grid);
        return grid;
    }

    private static void Run(GridContainer grid, string name, string figure, double share, Color ink, double? built = null)
    {
        grid.AddChild(UiKit.Note(name, wrap: false));
        grid.AddChild(ItemArtGauge.Of(share, ink, built));
        Label read = UiKit.Body(figure, UiKit.Ink, UiKit.BodySize, wrap: false);
        read.HorizontalAlignment = HorizontalAlignment.Right;
        grid.AddChild(read);
    }

    private static void Stat(GridContainer grid, string name, double raw, double live, double most = 100) =>
        Run(grid, name, Pair(raw, live), live / most, UiKit.Muted, raw / most);

    /// <summary>What he is holding, printed above the rack he would change it at.</summary>
    private void ShowGear(RosterRow row)
    {
        Clear(_gearTerms);

        HBoxContainer carried = new();
        carried.AddThemeConstantOverride("separation", 14);
        _gearTerms.AddChild(carried);
        VBoxContainer hand = Carried(carried, ItemArtKinds.OfWeapon(row.WeaponName), GameSettings.LargeText ? new Vector2(98, 72) : ItemArtIcon.CarriedPlate, RosterText.Weapon.ToString(), Names.Weapon(row.WeaponName));
        string mastery = row.WeaponSkill > 0
            ? RosterText.Mastery.With(("share", row.WeaponSkill * 100))
            : RosterText.NoMastery.ToString();
        hand.AddChild(UiKit.Note(mastery, wrap: false));
        hand.AddChild(ItemArtGauge.Of(row.WeaponSkill, UiKit.Good));

        VBoxContainer worn = Carried(carried, ItemArtKinds.OfArmour(row.ArmorName), ItemArtIcon.CoatPlate, RosterText.Armour.ToString(), Names.Armour(row.ArmorName));
        worn.AddChild(UiKit.Note(RosterText.Wear.With(("wear", row.ArmorWear)), wrap: false));

        GridContainer grid = UiKit.Terms(_gearTerms);
        grid.Columns = 4;
        UiKit.Term(grid, RosterText.Limbs.ToString(), RosterLines.Lost(row.Lost), Mark.None, row.Lost == BodyPartSet.None ? MutedColor : WarningColor, wrap: true);
        UiKit.Term(grid, RosterText.Path.ToString(), RosterLines.Path(row.Path), Mark.None);
    }

    /// <summary>One thing he has on him, drawn, with its name beside it.</summary>
    private static VBoxContainer Carried(Control parent, ItemArtKind kind, Vector2 size, string what, string name)
    {
        parent.AddChild(ItemArtIcon.Of(kind, size));
        VBoxContainer said = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        said.AddThemeConstantOverride("separation", 1);
        parent.AddChild(said);
        said.AddChild(UiKit.Note(what, wrap: false));
        Label named = UiKit.OnPaper(name, UiKit.Ink, UiKit.BodySize + 1, display: true);
        named.ClipText = true;
        named.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        said.AddChild(named);
        return said;
    }

    /// <summary>
    /// The rack: every melee weapon the dojo can put in this man's hand, and what it costs him.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is for sale and why a row is refused is decided by <see cref="QuartermasterModel.Rack"/>
    /// (engine-free, tested); the purchase goes through <see cref="Quartermaster.EquipWeapon"/>, so an
    /// offered row and a refused purchase can never disagree.
    /// </para>
    /// <para>
    /// The mastery is on the heading and not in a tooltip, because it is the real price of changing
    /// weapon: the gold is printed on the button and the years are not (docs/GDD.md §10).
    /// </para>
    /// </remarks>
    private void BuildRackRows(RosterRow row)
    {
        Clear(_rackRows);

        if (QuartermasterModel.Rack(_dojo, row.Id) is not RackCard rack)
        {
            _rackLabel.Text = RosterText.DeadHand.ToString();
            _rackLabel.AddThemeColorOverride("font_color", MutedColor);
            return;
        }

        _rackLabel.Text = RosterLines.Carrying(rack.Carrying.Name, rack.Mastery);
        _rackLabel.AddThemeColorOverride("font_color", InkColor);

        bool armable = row.IsAlive && row.Status != RosterStatus.Freed;

        // The plate gives way to the letters: with the large ones what the weapon does ran to a second line.
        Vector2 plate = GameSettings.LargeText ? new Vector2(104, 42) : ItemArtIcon.RackPlate;

        List<Button[]> column = [];
        foreach (WeaponOffer offer in rack.Offers)
        {
            HBoxContainer line = new();
            line.AddThemeConstantOverride("separation", 10);

            Weapon weapon = offer.Weapon;
            line.AddChild(ItemArtIcon.Of(ItemArtKinds.Of(weapon), plate, grey: !offer.CanBuy && offer.Refusal != CounterRefusal.AlreadyCarried));
            line.AddChild(Told(
                Names.Weapon(weapon.Name),
                RosterLines.WeaponTerms(weapon.Damage, weapon.AttackSeconds, offer.Wasted),
                offer.Wasted ? PendingColor : InkColor,
                weapon.TwoHanded ? RosterText.TwoHanded.ToString() : string.Empty));

            Button buy = new()
            {
                Text = RosterText.ArmHim.With(("price", offer.Price)),
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                CustomMinimumSize = new Vector2(140, 0),
            };
            Shut(buy, !armable
                ? RosterText.GoneFromRoster.ToString()
                : offer.CanBuy ? null : RosterLines.RackRefusal(offer.Refusal));

            WeaponOffer chosen = offer;
            buy.Pressed += Guarded(_dojo, () => Arm(row.Id, chosen));
            line.AddChild(buy);

            _rackRows.AddChild(line);
            column.Add([buy]);
        }

        KeepToColumn(column);
    }

    /// <summary>Up and down stay in the counter they are in; left and right cross to the other one.</summary>
    /// <remarks>
    /// The rack and the charms lie side by side with rows of different heights, and the nearest button below was as
    /// often as not in the other counter: the hand went from a spear to a charm and back.
    /// </remarks>
    private static void KeepToColumn(List<Button[]> rows)
    {
        for (int i = 0; i < rows.Count; i++)
        {
            for (int j = 0; j < rows[i].Length; j++)
            {
                Button at = rows[i][j];
                if (i > 0)
                {
                    Button[] above = rows[i - 1];
                    at.FocusNeighborTop = at.GetPathTo(above[Math.Min(j, above.Length - 1)]);
                }

                Button[] below = rows[Math.Min(i + 1, rows.Count - 1)];
                at.FocusNeighborBottom = at.GetPathTo(below[Math.Min(j, below.Length - 1)]);
            }
        }
    }

    /// <summary>A thing for sale: its name, and under it what it does.</summary>
    /// <param name="kind">One word on it that stands beside the name, if it has one.</param>
    private static Control Told(string name, string what, Color colour, string kind = "")
    {
        VBoxContainer said = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        said.AddThemeConstantOverride("separation", 0);
        HBoxContainer head = new();
        head.AddThemeConstantOverride("separation", 10);
        said.AddChild(head);
        head.AddChild(UiKit.OnPaper(name, colour, UiKit.BodySize + 1, display: true));
        if (kind.Length > 0)
        {
            head.AddChild(UiKit.Note(kind, wrap: false));
        }

        said.AddChild(UiKit.Note(what, colour == InkColor ? MutedColor : colour));
        return said;
    }

    /// <summary>Buys one weapon off the rack for this man; what he carried is gone.</summary>
    private void Arm(WarriorId id, WeaponOffer offer)
    {
        if (_dojo.Roster.Find(id)?.Warrior is not Warrior warrior)
        {
            return;
        }

        string had = warrior.Weapon.Name;
        if (_dojo.Quartermaster.EquipWeapon(_dojo, warrior, offer.Weapon))
        {
            Persist();
        }
        else
        {
            Returned(
                RosterText.ArmOrdered.With(
                    ("name", warrior.Name), ("weapon", Names.Weapon(offer.Weapon.Name)), ("price", offer.Price)),
                RosterText.ArmRefused.With(("weapon", Names.Weapon(had))),
                RosterText.ArmCost.ToString(),
                RosterText.ArmNotCost.ToString());
        }

        Refresh();
    }

    /// <summary>
    /// The charms he wears, the slots he has left, and the temple's stall.
    /// </summary>
    /// <remarks>
    /// A dojo with no shrine sees one line saying so rather than an empty panel: the omamori is the
    /// temple's supply, and a screen that showed five buyable charms with nowhere to put them would be
    /// advertising a system the dojo has not bought.
    /// </remarks>
    private void BuildCharmRows(RosterRow row)
    {
        Clear(_charmRows);

        if (row.CharmSlots <= 0)
        {
            _charmLabel.Text = RosterLines.NoCharms(_dojo.School);
            return;
        }

        IReadOnlyList<OmamoriKind> worn = row.Charms ?? [];
        _charmLabel.Text = RosterText.HeWears.With(("worn", worn.Count), ("slots", row.CharmSlots));

        List<Button[]> column = [];
        foreach (OmamoriKind charm in worn)
        {
            OmamoriKind kind = charm;
            string taken = Names.Charm(Omamori.Find(kind).Name);
            Button off = new() { Text = RosterText.TakeOff.With(("charm", taken)) };
            off.Pressed += Guarded(_dojo, () =>
            {
                _dojo.UnfitCharm(row.Id, kind);
                Persist();
                Refresh();
            });

            _charmRows.AddChild(off);
            column.Add([off]);
        }

        bool his = row.IsAlive && row.Status != RosterStatus.Freed;
        bool room = worn.Count < row.CharmSlots;

        foreach (OmamoriCharm charm in Omamori.All)
        {
            int held = _dojo.CharmStore.GetValueOrDefault(charm.Kind);
            HBoxContainer line = new();
            line.AddThemeConstantOverride("separation", 8);
            line.AddChild(ItemArtIcon.Of(ItemArtKinds.Of(charm.Kind), ItemArtIcon.CharmPlate, grey: held == 0 && _dojo.Resources.Gold < charm.Price));

            // The blessing is on the row because the five are no longer the same size: the charms
            // cost the same and give 4 to 40 points, so a row without it would hide the whole
            // decision behind five identical price tags.
            line.AddChild(Told(
                Names.Charm(charm.Name),
                RosterLines.CharmTerms(charm.Kind, charm.Bonus, held),
                held > 0 ? InkColor : MutedColor));

            OmamoriKind kind = charm.Kind;

            Button buy = new()
            {
                Text = RosterText.Buy.With(("price", charm.Price)),
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            };
            Shut(buy, _dojo.Resources.Gold < charm.Price ? RosterText.PurseShort.ToString() : null);
            buy.Pressed += Guarded(_dojo, () =>
            {
                _dojo.BuyCharm(kind);
                Persist();
                Refresh();
            });
            line.AddChild(buy);

            Button fit = new() { Text = RosterText.Fit.ToString(), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            Shut(fit, !his
                ? RosterText.CharmNotForHim.ToString()
                : held == 0
                ? RosterText.NoneInStore.ToString()
                : room ? null : RosterText.NoRoomForCharm.ToString());
            fit.Pressed += Guarded(_dojo, () =>
            {
                _dojo.FitCharm(row.Id, kind);
                Persist();
                Refresh();
            });
            line.AddChild(fit);

            Button sell = new() { Text = RosterText.Sell.ToString(), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            Shut(sell, held == 0 ? RosterText.NoneInStore.ToString() : null);
            sell.Pressed += Guarded(_dojo, () =>
            {
                _dojo.SellCharm(kind);
                Persist();
                Refresh();
            });
            line.AddChild(sell);

            _charmRows.AddChild(line);
            column.Add([buy, fit, sell]);
        }

        KeepToColumn(column);
    }

    /// <summary>
    /// What the feast would cost today, and why it cannot be held if it cannot.
    /// </summary>
    /// <remarks>
    /// The two refusals are different and must read differently: no sake is something the player can
    /// go and buy, the cooldown is something only the calendar answers (docs/GDD.md §3).
    /// </remarks>
    private void UpdateFeastControls(RosterSummary summary)
    {
        _feastButton.Text = RosterText.HoldAFeastFor.With(("sake", summary.FeastSake));

        // What it wants is on the button; beside it stands what there is.
        _feastNotice.Text = RosterLines.FeastNotice(summary);

        Shut(_feastButton, RosterLines.FeastRefusal(summary));
        _feastNotice.AddThemeColorOverride("font_color", summary.CanFeast ? InkColor : MutedColor);
    }

    private void Feast()
    {
        if (_dojo.Feast())
        {
            Persist();
        }

        Refresh();
    }

    private void BuildPathButtons(RosterRow row)
    {
        Clear(_pathRow);

        _pathRow.Visible = row.IsAlive;
        if (!row.IsAlive)
        {
            return;
        }

        if (row.Path != WarriorPath.None)
        {
            _pathRow.AddChild(new Label
            {
                Text = RosterText.PathChosen.With(("path", RosterLines.Path(row.Path))),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            });
            return;
        }

        if (!row.PathUnlocked)
        {
            _pathRow.AddChild(new Label
            {
                Text = RosterText.PathAhead.With(
                    ("n", row.TrainingDays), ("of", row.TrainingDays + row.TrainingDaysToPath)),
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            });
            return;
        }

        foreach (WarriorPath path in new[] { WarriorPath.Blade, WarriorPath.Stone, WarriorPath.Shadow })
        {
            Button button = new() { Text = RosterLines.Path(path) };
            WarriorId id = row.Id;
            WarriorPath chosen = path;
            button.Pressed += () => CutConfirm.Ask(
                Page,
                RosterText.PathFor.With(("path", RosterLines.Path(chosen)), ("name", row.Name)),
                RosterText.OnePath.ToString(),
                RosterText.SetHimOnIt.ToString(),
                RosterText.LeaveItOpen.ToString(),
                Guarded(_dojo, () =>
                {
                    _dojo.ChoosePath(id, chosen);
                    Persist();
                    Refresh();
                }));
            _pathRow.AddChild(button);
        }
    }

    /// <summary>The release button and what it warns about.</summary>
    private void UpdateReleaseControls(RosterRow row)
    {
        _releaseButton.Visible = row.IsAlive && row.Status != RosterStatus.Freed;
        Shut(_releaseButton, row.CanBeReleased ? null : RosterText.HurtStaysIn.ToString());

        Say(_releaseNotice, row.Status switch
        {
            RosterStatus.Freed => RosterText.TermOver.ToString(),
            RosterStatus.Recovering => RosterText.HurtStaysIn.ToString(),
            _ => string.Empty,
        });
        _releaseNotice.AddThemeColorOverride(
            "font_color",
            row.Status == RosterStatus.Freed ? MutedColor : PendingColor);
    }

    /// <summary>
    /// The retirement button, and the posts a master of the house can be put into.
    /// </summary>
    /// <remarks>
    /// The posts are listed only for a man who has already retired: the three trades that need an
    /// outsider (a physician, a cook, a diviner) are left out of the list entirely rather than shown
    /// disabled, because they are not something he is bad at — they are not his to take.
    /// </remarks>
    private void UpdateRetirementControls(RosterRow row)
    {
        Clear(_postRow);

        bool master = row.Status == RosterStatus.Master;
        _retireButton.Visible = row.IsAlive && row.Status != RosterStatus.Freed && !master;

        _retireNotice.Text = RosterLines.Retirement(row);
        Shut(_retireButton, row.CanRetire ? null : _retireNotice.Text);

        _retireNotice.AddThemeColorOverride("font_color", master ? GoodColor : PendingColor);

        if (!master)
        {
            return;
        }

        foreach (PostRow open in SchoolModel.Posts(_dojo))
        {
            // One man, one post: while he holds one, the only thing to offer him is the way out of it.
            if (!open.Standing || !open.MastersMayHold
                || (row.Post is null ? open.Filled : open.Role != row.Post))
            {
                continue;
            }

            StaffRole role = open.Role;
            bool his = open.Role == row.Post;
            Button button = new() { Text = his ? RosterLines.LeavePost(role) : open.Name };
            button.Pressed += Guarded(_dojo, () =>
            {
                if (his)
                {
                    _dojo.Dismiss(role);
                }
                else
                {
                    _dojo.Appoint(row.Id, role);
                }

                Persist();
                Refresh();
            });

            _postRow.AddChild(button);
        }
    }

    /// <summary>Takes the selected warrior off the field — the second press is the one that does it.</summary>
    private void Retire()
    {
        if (_selected is not WarriorId id)
        {
            return;
        }

        CutConfirm.Ask(
            Page,
            RosterLines.Retiring(NameOf(id)),
            RosterText.RetiringCosts.ToString(),
            RosterText.TakeHimOff.ToString(),
            RosterText.KeepHisSword.ToString(),
            Guarded(_dojo, () =>
            {
                if (_dojo.Retire(id))
                {
                    Persist();
                }

                Refresh();
            }));
    }

    /// <summary>Ends the selected warrior's term — the second press is the one that does it.</summary>
    private void Release()
    {
        if (_selected is not WarriorId id)
        {
            return;
        }

        CutConfirm.Ask(
            Page,
            RosterLines.EndingTerm(NameOf(id)),
            RosterText.Leaving.ToString(),
            RosterText.LetHimGo.ToString(),
            RosterText.KeepHim.ToString(),
            Guarded(_dojo, () =>
            {
                if (_dojo.Release(id))
                {
                    Persist();
                }

                Refresh();
            }));
    }

    private string? NameOf(WarriorId id) => _dojo.Roster.Find(id)?.Name;

    private void UpdateRenameControls()
    {
        if (_selected is not WarriorId id)
        {
            return;
        }

        RenameVerdict verdict = RosterModel.JudgeRename(_dojo.Roster, id, _nameEdit.Text);
        bool alive = _dojo.Roster.Find(id)?.Warrior.IsAlive ?? false;

        Shut(_renameButton, !alive
            ? RosterText.DeadKeepNames.ToString()
            : verdict switch
            {
                RenameVerdict.Ok => null,
                RenameVerdict.Taken => RosterText.NameTaken.ToString(),
                RenameVerdict.Unchanged => RosterText.NameUnchanged.ToString(),
                _ => RosterText.NameFirst.ToString(),
            });
        Say(_renameNotice, verdict switch
        {
            RenameVerdict.Taken => RosterText.NameTaken.ToString(),
            RenameVerdict.Unchanged => RosterText.NameUnchanged.ToString(),
            _ => string.Empty,
        });
        _renameNotice.AddThemeColorOverride("font_color", WarningColor);
    }

    private void StrikeName()
    {
        if (_selected is WarriorId id)
        {
            Struck?.Invoke(id);
        }
    }

    private void ApplyRename()
    {
        if (_selected is not WarriorId id
            || RosterModel.JudgeRename(_dojo.Roster, id, _nameEdit.Text) != RenameVerdict.Ok)
        {
            return;
        }

        _dojo.RenameWarrior(id, _nameEdit.Text.Trim());
        _nameEdit.Text = string.Empty;
        Persist();
        Refresh();
    }

    private void AssignDrill(Drill drill)
    {
        if (_selected is WarriorId id)
        {
            _dojo.SetDrill(id, drill);
            Persist();
            Refresh();
        }
    }

    private static string Pair(double raw, double effective) =>
        Math.Abs(raw - effective) < 0.05
            ? $"{raw:0}"
            : $"{raw:0}  →  {effective:0}";

    private static Color StatusColor(RosterStatus status) => status switch
    {
        RosterStatus.Training => TrainingColor,
        RosterStatus.Recovering => RecoveringColor,
        RosterStatus.Fallen => FallenColor,
        RosterStatus.Freed => MutedColor,
        _ => ReadyColor,
    };
}
