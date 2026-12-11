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
    private Label _summary = null!;
    private Label _detail = null!;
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

        _summary = new Label();
        page.AddChild(_summary);

        // The tree and the payroll stand side by side: a building is bought once and a person is paid
        // every day, and the decision the screen exists for is which of the two the purse can carry
        // (docs/GDD.md §10). Reading them on separate screens would hide the trade.
        HBoxContainer body = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        body.AddThemeConstantOverride("separation", 24);
        page.AddChild(body);

        // Seven branches in one row are 2100 wide on a sheet of 1744, and the sheet itself was pushed off
        // the screen with its way out on it. Four and three fit, and a branch keeps its own column.
        _columns = new GridContainer
        {
            Columns = 4,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        _columns.AddThemeConstantOverride("h_separation", 18);
        _columns.AddThemeConstantOverride("v_separation", 14);
        body.AddChild(_columns);

        body.AddChild(BuildStaffColumn());

        page.AddChild(BuildDetailPanel());

        Refresh();
    }

    private Control BuildStaffColumn()
    {
        VBoxContainer column = new() { CustomMinimumSize = new Vector2(400, 0) };
        column.AddThemeConstantOverride("separation", 8);

        column.AddChild(UiKit.SectionLabel("the payroll"));

        ScrollContainer scroll = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        column.AddChild(scroll);

        _posts = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        scroll.AddChild(_posts);

        return column;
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
            Label line = new()
            {
                Text = post.Standing
                    ? post.Filled
                        ? post.HeldByMaster
                            ? $"{post.Name}  —  a master of the house, no wage"
                            : $"{post.Name}  —  {post.Wage} gold/day  ·  in post"
                        : $"{post.Name}  —  {post.Wage} gold/day  ·  empty"
                    : $"{post.Name}  —  waits for the {post.Building.ToLowerInvariant()}",
                AutowrapMode = TextServer.AutowrapMode.WordSmart,
            };
            line.AddThemeColorOverride(
                "font_color",
                !post.Standing ? MutedColor : post.Filled ? GoodColor : InkColor);
            _posts.AddChild(line);

            if (!post.Standing)
            {
                continue;
            }

            StaffRole role = post.Role;
            bool filled = post.Filled;
            Button button = new() { Text = filled ? "Let him go" : $"Hire ({post.Wage} a day)" };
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

            _posts.AddChild(button);
        }
    }

    private Control BuildDetailPanel()
    {
        PanelContainer panel = new();
        panel.AddThemeStyleboxOverride("panel", UiKit.PaperStyle(UiKit.Raised, shadow: 5));

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 24);
        UiKit.Padded(panel, 18, 12).AddChild(row);

        VBoxContainer said = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(said);

        _detail = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        said.AddChild(_detail);

        _notice = new Label();
        _notice.AddThemeColorOverride("font_color", WarningColor);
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
            VBoxContainer box = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            box.AddThemeConstantOverride("separation", 4);

            box.AddChild(new Label
            {
                Text = $"{BranchName(column.Branch)}  ({column.Owned}/{column.Nodes.Count})",
            });

            foreach (SchoolNodeRow node in column.Nodes)
            {
                Button button = new()
                {
                    Text = NodeText(node),
                    Alignment = HorizontalAlignment.Left,
                    ToggleMode = true,
                    ButtonPressed = node.Id == _selected,
                    ClipText = true,
                };
                button.AddThemeFontSizeOverride("font_size", UiKit.NoteSize);
                button.AddThemeStyleboxOverride("normal", Tile(node.State, node.Id == _selected));
                button.AddThemeStyleboxOverride("hover", Tile(node.State, node.Id == _selected));
                button.AddThemeStyleboxOverride("pressed", Tile(node.State, node.Id == _selected));
                button.AddThemeColorOverride("font_color", StateColor(node.State));

                SchoolNodeId id = node.Id;
                button.Pressed += Guarded(_dojo, () =>
                {
                    _selected = id;
                    Refresh();
                });

                box.AddChild(button);
            }

            _columns.AddChild(box);
        }

        BuildPosts();

        SchoolSummary summary = SchoolModel.Summarize(_dojo);
        _summary.Text =
            $"Day {_dojo.Day}  ·  Purse {summary.Gold} gold" +
            $"  ·  Facilities {summary.Owned}/{summary.Total}" +
            (summary.Building > 0 ? $"  ·  Going up {summary.Building}" : string.Empty) +
            $"  ·  Posts {summary.Staffed} at {summary.DailyWage} gold/day" +
            $"  ·  Affordable today {summary.Affordable}" +
            (summary.NextCost is int next ? $"  ·  Next cost {next} gold" : "  ·  The tree is complete");

        ShowDetail(columns.SelectMany(c => c.Nodes).Single(n => n.Id == _selected));
    }

    private void ShowDetail(SchoolNodeRow node)
    {
        _detail.Text = string.Join(
            '\n',
            $"{node.Name}  —  {node.Cost} gold  ·  {BranchName(node.Branch)} branch, tier {node.Tier}",
            Effect(node.Id),
            StateText(node));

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
    }

    private void Buy()
    {
        if (_selected is SchoolNodeId id && !_dojo.BuySchoolNode(id))
        {
            _notice.Text = "This facility cannot be bought now.";
            return;
        }

        Persist();
        Refresh();
    }

    /// <summary>
    /// A building's tile. What is standing is filled, what can be bought lies raised on the paper with an
    /// edge, and what is locked is flat: the three are told apart without reading the word after the dash.
    /// </summary>
    private static StyleBoxFlat Tile(SchoolNodeState state, bool selected)
    {
        StyleBoxFlat tile = state switch
        {
            SchoolNodeState.Owned => UiKit.FlatStyle(new Color(UiKit.Good, 0.22f)),
            SchoolNodeState.Affordable => UiKit.PaperStyle(UiKit.Raised, shadow: 4, border: UiKit.Muted),
            _ => UiKit.FlatStyle(UiKit.Pressed),
        };

        if (selected)
        {
            tile.BorderColor = UiKit.Ink;
            tile.SetBorderWidthAll(3);
        }

        tile.ContentMarginLeft = tile.ContentMarginRight = 12;
        tile.ContentMarginTop = tile.ContentMarginBottom = 7;
        return tile;
    }

    private static string NodeText(SchoolNodeRow node) => node.State switch
    {
        SchoolNodeState.Owned => $"{node.Name}  —  bought",
        SchoolNodeState.Locked => $"{node.Name}  —  locked",
        SchoolNodeState.TooExpensive => $"{node.Name}  —  {node.Cost} gold (not enough)",
        _ => $"{node.Name}  —  {node.Cost} gold",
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
