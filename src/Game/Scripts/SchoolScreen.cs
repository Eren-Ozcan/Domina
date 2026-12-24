using Domina.Core.Dojo;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The school screen: three branches, nine facilities, paid up front (GDD §10).
/// </summary>
/// <remarks>
/// <para>
/// Which node is closed and why is decided by <see cref="SchoolModel"/> (engine-free,
/// tested); a purchase goes through <see cref="DojoState.BuySchoolNode"/> — that is the side that deducts
/// the price and applies the bonus to the settings.
/// </para>
/// <para>
/// A locked node is <b>not hidden</b>: the school is a long-term investment, and the player cannot
/// save toward something without seeing what he is saving for.
/// </para>
/// </remarks>
public sealed partial class SchoolScreen : DojoScreen
{
    /// <inheritdoc/>
    protected override string SheetTitle => "the post";

    /// <inheritdoc/>
    protected override string SheetLine =>
        "A day given to the post is a day not earning. It is also how a man stops dying — and what the dojo builds for him to train against.";

    private DojoState _dojo = null!;
    private GridContainer _columns = null!;
    private HFlowContainer _summary = null!;
    private Label _named = null!;
    private Label _branch = null!;
    private Label _detail = null!;
    private Label _stands = null!;
    private PaperPicture _drawn = null!;
    private SchoolBranch _shown;
    private Button _buyButton = null!;
    private Label _notice = null!;
    private VBoxContainer _posts = null!;
    private SchoolNodeId? _selected;

    /// <summary>Builds the screen and prints the tree.</summary>
    public override void Build(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        _dojo = dojo;

        VBoxContainer page = BuildPage();

        _summary = new HFlowContainer();
        _summary.AddThemeConstantOverride("h_separation", 26);
        page.AddChild(_summary);

        // The tree and the payroll stand side by side: a building is bought once and a person is paid
        // every day, and the decision the screen exists for is which of the two the purse can carry
        // (docs/GDD.md §10). Reading them on separate screens would hide the trade.
        HBoxContainer body = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        bool tight = GameSettings.LargeText;
        body.AddThemeConstantOverride("separation", tight ? 12 : 18);
        if (tight)
        {
            page.AddThemeConstantOverride("separation", 7);
        }
        page.AddChild(body);

        // Seven branches in one row are 2100 wide on a sheet of 1744, and the sheet itself was pushed off
        // the screen with its way out on it. Four and three fit, and a branch keeps its own column.
        _columns = new GridContainer
        {
            Columns = 4,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        _columns.AddThemeConstantOverride("h_separation", tight ? 9 : 14);
        _columns.AddThemeConstantOverride("v_separation", tight ? 8 : 14);
        body.AddChild(_columns);

        body.AddChild(BuildStaffColumn());

        page.AddChild(BuildDetailPanel());

        Refresh();
    }

    private Control BuildStaffColumn()
    {
        HBoxContainer room = new() { CustomMinimumSize = new Vector2(GameSettings.LargeText ? 420 : 430, 0) };
        VBoxContainer column = UiKit.Section(room, "the payroll", fill: true);

        ScrollContainer scroll = new()
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        column.AddChild(scroll);

        _posts = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _posts.AddThemeConstantOverride("separation", 7);
        scroll.AddChild(_posts);
        PaperFold.On(scroll, UiKit.Surface);

        return room;
    }

    /// <summary>Prints the eleven posts and the one button each of them has.</summary>
    /// <remarks>
    /// A post whose building is not up is shown rather than hidden, and says which building it waits
    /// for: the payroll is something the player plans toward, and a row that disappeared would take
    /// the plan with it.
    /// </remarks>
    private void BuildPosts()
    {
        Clear(_posts);

        foreach (PostRow post in SchoolModel.Posts(_dojo))
        {
            HBoxContainer row = new();
            row.AddThemeConstantOverride("separation", 10);
            _posts.AddChild(row);

            VBoxContainer told = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            told.AddThemeConstantOverride("separation", -1);
            row.AddChild(told);
            told.AddChild(UiKit.OnPaper(post.Name, post.Standing ? InkColor : MutedColor, UiKit.BodySize + 1, display: true));
            told.AddChild(UiKit.Note(
                post.Standing
                    ? post.Filled
                        ? post.HeldByMaster
                            ? "a master of the house, no wage"
                            : $"{post.Wage} gold/day  ·  in post"
                        : $"{post.Wage} gold/day  ·  empty"
                    : $"waits for the {post.Building.ToLowerInvariant()}",
                post.Filled ? GoodColor : MutedColor));

            if (!post.Standing)
            {
                continue;
            }

            StaffRole role = post.Role;
            bool filled = post.Filled;
            Button button = new()
            {
                Text = filled ? "Let him go" : $"Hire ({post.Wage} a day)",
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            };
            button.Pressed += Guarded(_dojo, () =>
            {
                if (filled)
                {
                    _dojo.Dismiss(role);
                }
                else
                {
                    _dojo.Hire(role);
                }

                Persist();
                Refresh();
            });

            row.AddChild(button);
        }
    }

    private Control BuildDetailPanel()
    {
        PanelContainer panel = new();
        panel.AddThemeStyleboxOverride("panel", UiKit.Leaf(line: UiKit.Ink, strip: UiKit.Brick, shadow: 7));

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 24);
        UiKit.Padded(panel, 22, 12).AddChild(row);

        _drawn = new PaperPicture(new Vector2(78, 78), (pen, room) => PaperPictures.BranchMark(pen, room, _shown))
        {
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        row.AddChild(_drawn);

        VBoxContainer said = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        said.AddThemeConstantOverride("separation", 1);
        row.AddChild(said);

        HBoxContainer head = new();
        head.AddThemeConstantOverride("separation", 14);
        said.AddChild(head);
        _named = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.TitleSize, display: true);
        head.AddChild(_named);
        _branch = UiKit.Note(wrap: false);
        _branch.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        head.AddChild(_branch);

        _detail = UiKit.Body(size: UiKit.BodySize + 1);
        said.AddChild(_detail);
        _stands = UiKit.Note();
        said.AddChild(_stands);

        _notice = UiKit.Body(color: WarningColor);
        said.AddChild(_notice);

        _buyButton = new Button
        {
            Text = "Buy",
            CustomMinimumSize = new Vector2(300, 64),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        _buyButton.Pressed += Guarded(_dojo, Buy);
        row.AddChild(UiKit.Act(_buyButton));

        return panel;
    }

    /// <summary>Reprints the tree and the selected node's detail.</summary>
    public override void Refresh()
    {
        Clear(_columns);

        IReadOnlyList<SchoolBranchColumn> columns = SchoolModel.Describe(_dojo);
        _selected ??= columns[0].Nodes[0].Id;

        foreach (SchoolBranchColumn column in columns)
        {
            VBoxContainer box = UiKit.Section(_columns, null);
            box.AddThemeConstantOverride("separation", 0);

            HBoxContainer head = new();
            head.AddThemeConstantOverride("separation", 10);
            box.AddChild(head);
            SchoolBranch branch = column.Branch;
            head.AddChild(new PaperPicture(new Vector2(42, 42), (pen, room) => PaperPictures.BranchMark(pen, room, branch)));

            VBoxContainer named = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            named.AddThemeConstantOverride("separation", -2);
            head.AddChild(named);
            Label title = UiKit.OnPaper(BranchName(branch), InkColor, UiKit.HeadSize - 1, display: true);
            title.ClipText = true;
            title.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            named.AddChild(title);
            named.AddChild(UiKit.Note($"{column.Owned} of {column.Nodes.Count}", wrap: false));

            foreach (SchoolNodeRow node in column.Nodes)
            {
                // What has to stand first is above, and the post between the two carries it.
                bool reached = node.State is not SchoolNodeState.Locked;
                box.AddChild(new PaperPicture(new Vector2(0, 6), (pen, room) =>
                    pen.Line(reached ? UiKit.Ink : UiKit.Edge, reached ? 4 : 2.5f, 20, 0, 20, room.Y, 0.2f)));

                Button button = new()
                {
                    Text = node.Name,
                    Alignment = HorizontalAlignment.Left,
                    ToggleMode = true,
                    ButtonPressed = node.Id == _selected,
                    ClipText = true,
                    TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                };
                button.AddThemeFontSizeOverride("font_size", UiKit.NoteSize);

                // The name gives way to the figure when the row is too short for both.
                Label price = UiKit.Body(NodeText(node), StateColor(node.State), UiKit.NoteSize, wrap: false);
                float figure = price.GetCombinedMinimumSize().X + 12;
                button.AddThemeStyleboxOverride("normal", Tile(node.State, node.Id == _selected, over: false, figure));
                button.AddThemeStyleboxOverride("hover", Tile(node.State, node.Id == _selected, over: true, figure));
                button.AddThemeStyleboxOverride("pressed", Tile(node.State, node.Id == _selected, over: false, figure));

                foreach (string state in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" })
                {
                    button.AddThemeColorOverride(state, StateColor(node.State));
                }

                price.SetAnchorsPreset(Control.LayoutPreset.FullRect);
                price.OffsetRight = -9;
                price.HorizontalAlignment = HorizontalAlignment.Right;
                price.VerticalAlignment = VerticalAlignment.Center;
                button.AddChild(price);

                SchoolNodeId id = node.Id;
                button.Pressed += Guarded(_dojo, () =>
                {
                    _selected = id;
                    Refresh();
                });

                box.AddChild(button);
            }
        }

        // Seven branches in rows of four leave one place, and the post itself is printed in it as it stands in the yard.
        _columns.AddChild(YardScreen.Mounted(
            new Rect2(330, 478, 290, 300),
            (SceneryBlock.Once("Post", YardArt.Post), new Vector2(378, 470))));

        BuildPosts();

        SchoolSummary summary = SchoolModel.Summarize(_dojo);
        Clear(_summary);
        Tell("purse", $"{summary.Gold} gold");
        Tell("facilities", $"{summary.Owned} of {summary.Total}");

        if (summary.Building > 0)
        {
            Tell("going up", $"{summary.Building}");
        }

        Tell("posts", $"{summary.Staffed} at {summary.DailyWage} gold/day");
        Tell("affordable today", $"{summary.Affordable}");
        Tell("next cost", summary.NextCost is int next ? $"{next} gold" : "the tree is complete");

        ShowDetail(columns.SelectMany(c => c.Nodes).Single(n => n.Id == _selected));
    }

    private void ShowDetail(SchoolNodeRow node)
    {
        _shown = node.Branch;
        _drawn.QueueRedraw();
        _named.Text = node.Name;
        _branch.Text = $"{node.Cost} gold  ·  {BranchName(node.Branch)} branch, tier {node.Tier}";
        _detail.Text = Effect(node.Id);
        _stands.Text = StateText(node);

        Shut(_buyButton, node.State switch
        {
            SchoolNodeState.Affordable => null,
            SchoolNodeState.Owned => "It is already bought.",
            SchoolNodeState.Building => $"It is going up: {Words.Count(node.DaysLeft, "more day")}.",
            SchoolNodeState.Locked => $"{Required(node)} must be bought first.",
            _ => $"The purse is short: {node.GoldShort} gold missing.",
        });
        _buyButton.Text = node.State == SchoolNodeState.Owned
            ? "Bought"
            : $"Buy ({node.Cost} gold)";
        _notice.Text = node.State == SchoolNodeState.TooExpensive
            ? $"The purse is short: {node.GoldShort} gold missing."
            : string.Empty;
        _notice.Visible = _notice.Text.Length > 0;
    }

    private void Buy()
    {
        if (_selected is SchoolNodeId id && !_dojo.BuySchoolNode(id))
        {
            _notice.Text = "This facility cannot be bought now.";
            _notice.Visible = true;
            return;
        }

        Persist();
        Refresh();
    }

    /// <summary>
    /// A building's tile. What is standing is filled, what can be bought lies raised on the paper with an
    /// edge, and what is locked is flat: the three are told apart without reading the word after the dash.
    /// </summary>
    private static PaperBox Tile(SchoolNodeState state, bool selected, bool over, float figure)
    {
        (Color paper, float shadow, Color line) = state switch
        {
            SchoolNodeState.Owned => (Stands, 0f, UiKit.Good),
            SchoolNodeState.Building => (Stands.Lerp(UiKit.Fresh, 0.5f), 0f, UiKit.Good),
            SchoolNodeState.Affordable => (UiKit.Fresh, 4f, UiKit.Ink),
            SchoolNodeState.TooExpensive => (UiKit.Raised, 0f, UiKit.Pending),
            _ => (UiKit.Pressed, 0f, UiKit.Edge),
        };

        PaperBox tile = new PaperBox
        {
            Paper = over ? paper.Lerp(Colors.White, 0.4f) : paper,
            Line = selected || over ? UiKit.Ink : line,
            Width = selected ? 3 : over ? 2.4f : 1.3f,
            Strip = selected ? UiKit.Brick : state == SchoolNodeState.Owned ? UiKit.Good : null,
            Carved = state == SchoolNodeState.Locked ? new Color(UiKit.Edge, 0.6f) : null,
            Fibre = 0.14f,
            Shadow = shadow,
        }.Room(11, 3);
        tile.ContentMarginRight = figure;
        return tile;
    }

    /// <summary>The paper of a thing that stands: the moss of <see cref="UiKit.Good"/>, washed out.</summary>
    private static readonly Color Stands = new(0.784f, 0.788f, 0.651f);

    /// <summary>One figure of the line over the tree, its name before it.</summary>
    private void Tell(string what, string figure)
    {
        HBoxContainer pair = new();
        pair.AddThemeConstantOverride("separation", 8);
        pair.AddChild(UiKit.Note(what, wrap: false));
        pair.AddChild(UiKit.OnPaper(figure, UiKit.Ink, UiKit.BodySize + 1, display: true));
        _summary.AddChild(pair);
    }

    private static string NodeText(SchoolNodeRow node) => node.State switch
    {
        SchoolNodeState.Owned => "bought",
        SchoolNodeState.Building => $"up in {Words.Days(node.DaysLeft)}",
        SchoolNodeState.Locked => "locked",
        _ => $"{node.Cost} gold",
    };

    private static string StateText(SchoolNodeRow node) => node.State switch
    {
        SchoolNodeState.Owned => "This facility is bought; its bonus works every day.",
        SchoolNodeState.Locked => $"{Required(node)} must be bought first.",
        SchoolNodeState.TooExpensive => "Its turn has come; the purse is short.",
        _ => "Affordable today. A facility is paid up front and cannot be sold back.",
    };

    private static string Required(SchoolNodeRow node) =>
        node.Requires is SchoolNodeId id ? SchoolTree.Find(id).Name : "the previous tier";

    /// <summary>What the node sells — in one sentence.</summary>
    /// <remarks>
    /// The text stands on screen and the number lives in <see cref="SchoolTuning"/>: the size of the bonuses
    /// is a balance number and changes with measurement; the sentence does not.
    /// </remarks>
    private static string Effect(SchoolNodeId id) => id switch
    {
        SchoolNodeId.TrainingGround => "A training day gains more.",
        SchoolNodeId.FormsMaster => "The stat ceiling a warrior can approach rises.",
        SchoolNodeId.InnerDojo => "Training speeds up again, and the weapon master teaches mastery.",
        SchoolNodeId.Infirmary => "Natural healing takes off one more day.",
        SchoolNodeId.Herbalist => "Medicine takes off one more day.",
        SchoolNodeId.BoneSetter => "More damage counts as a scratch — fewer infirmary days.",
        SchoolNodeId.Steward => "Daily food, water and medicine get cheaper.",
        SchoolNodeId.Patron => "Victory pays more.",
        SchoolNodeId.Broker => "Hiring warriors and repairing armour get cheaper.",
        SchoolNodeId.Forge => "Repairs cost less, and the smith's post opens.",
        SchoolNodeId.PlateWorks => "Full ō-yoroi can be fitted — the smith has to be in post.",
        SchoolNodeId.SwordForge => "A weapon can be reforged into a better one of its own kind.",
        SchoolNodeId.Kitchen => "The day's food need falls.",
        SchoolNodeId.Shrine => "Temple charms can be bought and worn.",
        SchoolNodeId.BardHall => "The roster's spirits rise every day.",
        SchoolNodeId.DivinerHut => "The day's offer can be read before going in.",
        SchoolNodeId.ToriteHall => "The catching class can be trained.",
        SchoolNodeId.PoisonGarden => "The poison class can be trained.",
        SchoolNodeId.ArcheryRange => "The range class can be trained.",
        _ => "The dojo can house more men.",
    };

    private static string BranchName(SchoolBranch branch) => branch switch
    {
        SchoolBranch.Training => "Training ground",
        SchoolBranch.Infirmary => "Infirmary",
        SchoolBranch.Steward => "Steward",
        SchoolBranch.Equipment => "Forge",
        SchoolBranch.Support => "Support",
        SchoolBranch.Class => "Class halls",
        _ => "Quarters",
    };

    private static Color StateColor(SchoolNodeState state) => state switch
    {
        SchoolNodeState.Owned => UiKit.Ink,
        SchoolNodeState.Affordable => InkColor,
        SchoolNodeState.TooExpensive => PendingColor,
        _ => MutedColor,
    };
}
