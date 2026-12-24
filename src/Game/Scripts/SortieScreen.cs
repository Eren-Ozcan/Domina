using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The terms of going out, and the picking of the men who will walk them.
/// </summary>
/// <remarks>
/// <para>
/// The sheet is the whole moment of sending: what it pays and what it costs above, the men and the
/// road standing facing each other in the middle, and the roster to pick from underneath. The party
/// used to be ticked on the day's board and the terms read afterwards, which asked the player to
/// choose his men before anything had told him what the road was worth.
/// </para>
/// <para>
/// The reference game puts the same things on one page — the terms above, the two sides below, the
/// two answers at the foot (docs/REFERENCE-DOMINA-UI.md). What is taken from it is that <b>layout</b>
/// and not its widgets.
/// </para>
/// <para>
/// It <b>decides nothing</b>. Whether a party may go is
/// <see cref="OfferModel.Judge(DojoState, EncounterOffer, IReadOnlyList{WarriorId})"/>'s to say and the sheet only
/// prints that verdict; refusing leaves the day exactly as it was, and the ticked men are handed back
/// so the board remembers them.
/// </para>
/// <para>
/// The men are drawn, not listed. Each figure is the arena's own rig at his own build
/// (<see cref="WarriorLook"/>), so the party weighed here is the party watched fighting, and the
/// road's men are drawn the same way when the hut has read them.
/// </para>
/// </remarks>
public sealed partial class SortieScreen : CanvasLayer
{
    private static readonly Color PaidColor = UiKit.Good;
    private static readonly Color CostColor = UiKit.Brick;

    /// <summary>The least a man stands on this sheet. Whatever the paper has over goes to the figures.</summary>
    private const int CardWidth = 104;
    private const int CardHeight = 138;

    private readonly HashSet<WarriorId> _party = [];

    private VBoxContainer _bargain = null!;
    private HBoxContainer _figures = null!;
    private HBoxContainer _heading = null!;
    private VBoxContainer _list = null!;
    private Label _verdict = null!;
    private Button _send = null!;
    private Label _chalk = null!;
    private Seats _seats;

    /// <summary>The dojo the men are being taken out of.</summary>
    public required DojoState Dojo { get; init; }

    /// <summary>The job on the board these are the terms of; <c>null</c> when it is a contract.</summary>
    /// <remarks>Required, because several stand at once and only the board knows which one was chosen.</remarks>
    public required EncounterOffer? Posting { get; init; }

    /// <summary>The promise being kept; <c>null</c> when it is a job off the board.</summary>
    public BountyContract? Contract { get; init; }

    /// <summary>The men already ticked when the sheet opened.</summary>
    public IReadOnlyList<WarriorId> Chosen { get; init; } = [];

    /// <summary>They go. The ticked men are handed over.</summary>
    public Action<IReadOnlyList<WarriorId>>? Accepted { get; set; }

    /// <summary>Not today. The selection is handed back so the board keeps it.</summary>
    public Action<IReadOnlyList<WarriorId>>? Refused { get; set; }

    public override void _Ready()
    {
        _seats = OfferModel.SeatsFor(Contract?.AsOffer(Dojo.Day) ?? Job);
        _party.UnionWith(OfferModel.Seated(Dojo, Chosen, _seats));

        SortieSheet sheet = Read();

        Control page = new() { AnchorRight = 1, AnchorBottom = 1, Theme = UiKit.Theme };
        AddChild(page);
        page.AddChild(UiKit.Dim(0.76f));
        SheetHold.On(page, cancel: Refuse);

        Button away = new() { Text = "back to the board ×" };
        away.Pressed += Refuse;

        VBoxContainer paper = UiKit.Sheet(page, sheet.Heading, away, sheet.Line);

        // Six men are read here without a scroll in the smallest window, so the sheet stands a little closer.
        paper.AddThemeConstantOverride("separation", 11);

        // The one question this sheet asks is who goes, so the men stand first, at the full height of the
        // paper, and everything the answer is weighed against stands beside them rather than above them.
        HBoxContainer halves = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        halves.AddThemeConstantOverride("separation", 22);
        paper.AddChild(halves);

        Picking(halves);

        VBoxContainer read = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsStretchRatio = 1.5f,
        };
        read.AddThemeConstantOverride("separation", 16);
        halves.AddChild(read);

        Facing(read, sheet);

        _bargain = new VBoxContainer();
        read.AddChild(_bargain);

        HBoxContainer foot = new();
        foot.AddThemeConstantOverride("separation", 12);
        paper.AddChild(foot);

        // What refuses the act is printed beside the act, not on another line above it.
        _verdict = UiKit.Body(string.Empty, UiKit.Muted, UiKit.BodySize);
        _verdict.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _verdict.VerticalAlignment = VerticalAlignment.Center;
        _verdict.HorizontalAlignment = HorizontalAlignment.Right;
        foot.AddChild(_verdict);

        Button refuse = new() { Text = "Not today" };
        refuse.Pressed += Refuse;
        foot.AddChild(UiKit.WayOut(refuse));

        _send = new Button { Text = "Open the gate" };
        _send.Pressed += () => Accepted?.Invoke([.. _party]);
        foot.AddChild(UiKit.Act(_send));
        _chalk = UiKit.ChalkLine(paper);

        Reprint();
    }

    /// <summary>The terms as they stand with the men currently ticked.</summary>
    private SortieSheet Read() =>
        Contract is not null && OfferModel.DescribeBounty(Dojo) is BountyCard bounty
            ? SortieModel.Describe(Dojo, bounty, [.. _party])
            : SortieModel.Describe(Dojo, Job, [.. _party]);

    private EncounterOffer Job =>
        Posting ?? throw new InvalidOperationException("The terms were opened with neither a job nor a contract.");

    private void Refuse() => Refused?.Invoke([.. _party]);

    /// <summary>
    /// Reprints everything a tick changes: the terms, the figures, the count and the verdict.
    /// </summary>
    /// <remarks>
    /// The roster list is printed again too, because a tick changes every card in it once the seats are
    /// full. The scroll keeps its place, and the sheet's hold gives the hand back to the man it was on.
    /// </remarks>
    private void Reprint()
    {
        SortieSheet sheet = Read();

        Clear(_bargain);
        Bargain(_bargain, sheet);

        Clear(_figures);

        if (sheet.Party.Count == 0)
        {
            // The gate and the road beyond it, until there is somebody to go through it.
            VBoxContainer empty = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            empty.AddThemeConstantOverride("separation", 12);
            empty.AddChild(UiKit.Body("Nobody is ticked yet.", UiKit.Muted, wrap: false));
            empty.AddChild(YardScreen.Mounted(
                new Rect2(1566, 440, 300, 262),
                (SceneryBlock.Once("Gate", YardArt.Gate), new Vector2(1612, 432))));
            _figures.AddChild(empty);
        }

        foreach (RosterRow man in sheet.Party)
        {
            _figures.AddChild(Ours(man));
        }

        Clear(_heading);
        _heading.AddChild(new Label
        {
            Text = "Who walks out",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        });
        _heading.AddChild(UiKit.Counter("chosen", _party.Count, _seats.Most));

        FillList();
        Judge();
    }

    /// <summary>Prints the verdict and dresses the one act beside it.</summary>
    /// <remarks>
    /// A blocked act is never hidden and never brick: it stays where the act will be, pressed into the
    /// paper, with the line beside it saying what refuses it (design canvas → 7a).
    /// </remarks>
    private void Judge()
    {
        List<WarriorId> party = [.. _party];
        PartyVerdict verdict = Contract is BountyContract contract
            ? OfferModel.JudgeBounty(Dojo, contract, party)
            : OfferModel.Judge(Dojo, Job, party);

        if (verdict.Refusal is ExpeditionRefusal refusal)
        {
            _verdict.Text = RefusalText(refusal);
            _verdict.AddThemeColorOverride("font_color", UiKit.Warning);
            UiKit.Refused(_send, _chalk, RefusalText(refusal));
            return;
        }

        _verdict.Text = _seats.Taken(party.Count);
        _verdict.AddThemeColorOverride("font_color", UiKit.Muted);
        UiKit.Explains(UiKit.Act(_send), _chalk, string.Empty);
        _send.Disabled = false;
    }

    /// <summary>The bargain: what winning is worth on the left, what it costs on the right.</summary>
    private static void Bargain(Control parent, SortieSheet sheet)
    {
        HBoxContainer columns = new();
        columns.AddThemeConstantOverride("separation", 34);
        parent.AddChild(columns);

        VBoxContainer paid = UiKit.Section(columns, "What it pays", fill: true);
        GridContainer pays = UiKit.Terms(paid);

        foreach (SortieTerm term in sheet.Pays)
        {
            UiKit.Term(pays, term.Label, term.Value, Mark.Coin, term.Grave ? CostColor : PaidColor);
        }

        VBoxContainer owed = UiKit.Section(columns, "What it costs", fill: true);
        GridContainer costs = UiKit.Terms(owed);

        foreach (SortieTerm term in sheet.Costs)
        {
            UiKit.Term(costs, term.Label, term.Value, Mark.None, term.Grave ? CostColor : null);
        }
    }

    /// <summary>The two sides, standing on the two edges of the sheet with the road between them.</summary>
    private void Facing(Control parent, SortieSheet sheet)
    {
        // The bargain under them takes the height it needs and the men take the rest, so a small window
        // shortens the figures instead of pushing the terms off the paper.
        HBoxContainer sides = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        sides.AddThemeConstantOverride("separation", 20);
        parent.AddChild(sides);

        VBoxContainer ours = UiKit.Section(sides, "The men going", fill: true, ratio: 1.7f);
        _figures = new HBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _figures.AddThemeConstantOverride("separation", 12);
        ours.AddChild(_figures);

        VBoxContainer between = new() { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        sides.AddChild(between);
        between.AddChild(UiKit.OnPaper("against", UiKit.Muted, UiKit.NoteSize, display: true));

        VBoxContainer theirs = UiKit.Section(sides, "What is on the road", fill: true);

        HBoxContainer road = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        road.AddThemeConstantOverride("separation", 12);
        theirs.AddChild(road);

        if (!sheet.Read)
        {
            // An unread road is not an empty one. A blank column would say the road is clear; the card
            // marked unread says the dojo never paid to have it read (GDD §10 — only the band is free).
            road.AddChild(Unread());
            theirs.AddChild(UiKit.Body(
                "The hut has not read this road. The band above is all that can be known before the "
                + "gate opens.",
                UiKit.Muted));
            return;
        }

        IReadOnlyList<string> faces = WarriorLook.Apart([.. sheet.Enemies.Select(line => line.Name)]);
        foreach ((EnemyLine line, string face) in sheet.Enemies.Zip(faces))
        {
            road.AddChild(Theirs(line, face));
        }
    }

    /// <summary>The roster, ticked a man at a time. Built once; the ticking only changes the cards.</summary>
    private void Picking(Control parent)
    {
        VBoxContainer picked = UiKit.Section(parent, null, fill: true);

        // A man's name is what he is picked by, so the terms beside the list never squeeze it.
        picked.CustomMinimumSize = new Vector2(420, 0);

        _heading = new HBoxContainer();
        _heading.AddThemeConstantOverride("separation", 14);
        picked.AddChild(_heading);

        ScrollContainer scroll = new()
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        picked.AddChild(scroll);

        MarginContainer room = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        room.AddThemeConstantOverride("margin_right", 10);
        scroll.AddChild(room);
        PaperFold.On(scroll, UiKit.Surface);

        _list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 6);
        room.AddChild(_list);
    }

    /// <summary>Prints the men again: a ticked card is a different card, not the same one with a tick lost.</summary>
    private void FillList()
    {
        Clear(_list);

        IReadOnlyList<PartyCandidate> candidates = OfferModel.Candidates(Dojo);

        // A man who dropped off the roster must not stay ticked: the verdict would then refuse the
        // party over a man the player can no longer see.
        _party.IntersectWith(candidates.Where(candidate => candidate.Fit).Select(candidate => candidate.Id));

        if (candidates.Count == 0)
        {
            _list.AddChild(UiKit.Body("Nobody left on the roster.", UiKit.Warning));
            return;
        }

        foreach (PartyCandidate candidate in candidates)
        {
            // The bar is the one gate this sheet cares about: a man is fit for the road or he is in the
            // infirmary. A fraction of his power would invite a comparison the resolver does not make.
            bool ticked = _party.Contains(candidate.Id);
            bool full = !ticked && _seats.Full(_party.Count);
            Button box = UiKit.UnitButton(
                candidate.Name,
                candidate.Fit ? $"power {candidate.Score:0}" : string.Empty,
                candidate.Fit ? 1 : 0,
                !candidate.Fit
                    ? $"infirmary, {Words.Days(candidate.RecoveryDaysRemaining)}"
                    : ticked ? "going" : full ? "the seats are full" : "fit for the road",
                bar: candidate.Fit ? UiKit.Good : UiKit.Warning,
                ours: ticked,
                selected: ticked,
                nameColor: candidate.Fit && !full ? null : UiKit.Muted,
                face: candidate.Face);
            box.Disabled = !candidate.Fit || full;
            UiKit.Explains(box, _chalk, !candidate.Fit
                ? "A man in the infirmary is not sent out."
                : full ? $"{_seats.Rule} Untick a man to make room for him." : string.Empty);

            WarriorId id = candidate.Id;
            box.Toggled += pressed =>
            {
                if (pressed)
                {
                    _party.Add(id);
                }
                else
                {
                    _party.Remove(id);
                }

                Reprint();
            };

            _list.AddChild(box);
        }
    }

    /// <summary>One of ours: his whole figure, his name, the spirits he walks out with, his blade.</summary>
    private static Control Ours(RosterRow man)
    {
        PanelContainer card = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", UiKit.Leaf(UiKit.Fresh, line: UiKit.Indigo, shadow: 4));

        VBoxContainer column = UiKit.Padded(card, 10, 10);
        column.AddThemeConstantOverride("separation", 5);

        // The whole man, not a bust: what is being weighed is whether to put a body on a road, and a
        // man missing a leg has to be visible as one.
        WarriorPortrait figure = new(PortraitCrop.Full, new Vector2(CardWidth, CardHeight));
        figure.Print(man);
        figure.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        figure.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        column.AddChild(figure);

        column.AddChild(Named(man.Name));
        column.AddChild(UiKit.Bar(MoraleScale.Clamp(man.Morale) / MoraleScale.Max, UiKit.Indigo, height: 5));

        column.AddChild(Drawn(ItemArtKinds.OfWeapon(man.WeaponName)));
        Label note = UiKit.Note(man.WeaponName, wrap: false);
        note.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(note);

        return card;
    }

    /// <summary>One of theirs, as the hut read him.</summary>
    private static Control Theirs(EnemyLine line, string face)
    {
        PanelContainer card = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", UiKit.Leaf(UiKit.Fresh, line: UiKit.Brick, shadow: 4));

        VBoxContainer column = UiKit.Padded(card, 10, 10);
        column.AddThemeConstantOverride("separation", 5);

        WarriorPortrait figure = new(
            PortraitCrop.Full,
            new Vector2(CardWidth, CardHeight),
            ink: new Color(0.46f, 0.24f, 0.20f),
            enemy: true);
        ItemArtKind weapon = ItemArtKinds.OfWeapon(line.Weapon);
        figure.Print(default, face, kit: Holding(weapon), weapon: line.Weapon);
        figure.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        figure.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        column.AddChild(figure);

        column.AddChild(Named(line.Name));

        column.AddChild(Drawn(weapon));
        Label carried = UiKit.Note(line.Weapon, wrap: false);
        carried.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(carried);

        if (line.Stats is string stats)
        {
            Label numbers = UiKit.Note(stats);
            numbers.CustomMinimumSize = new Vector2(CardWidth, 0);
            column.AddChild(numbers);
        }

        return card;
    }

    /// <summary>His weapon on a strip as wide as his card.</summary>
    private static Control Drawn(ItemArtKind weapon)
    {
        ItemArtIcon art = ItemArtIcon.Of(weapon, CardWidth, 32);
        art.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return art;
    }

    /// <summary>What the hut read in his hand, as the figure needs it.</summary>
    private static WarriorKit Holding(ItemArtKind weapon) => WarriorKit.Default with
    {
        Weapon = weapon switch
        {
            ItemArtKind.Nodachi => WeaponShape.LongBlade,
            ItemArtKind.Yari => WeaponShape.Spear,
            ItemArtKind.Tetsubo => WeaponShape.Club,
            ItemArtKind.Jitte or ItemArtKind.Sai => WeaponShape.Hook,
            ItemArtKind.Tanto or ItemArtKind.PoisonedTanto => WeaponShape.ShortBlade,
            ItemArtKind.Fists => WeaponShape.Unarmed,
            _ => WeaponShape.Blade,
        },
    };

    /// <summary>The road nobody read: a card with a man-shaped hole where the figure would be.</summary>
    private static Control Unread()
    {
        PanelContainer card = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", UiKit.PaperStyle(UiKit.Pressed, shadow: 0, border: UiKit.Edge));

        VBoxContainer column = UiKit.Padded(card, 10, 10);
        column.AddThemeConstantOverride("separation", 5);

        Label mark = UiKit.OnPaper("?", UiKit.Muted, UiKit.DisplaySize, display: true);
        mark.HorizontalAlignment = HorizontalAlignment.Center;
        mark.VerticalAlignment = VerticalAlignment.Center;
        mark.CustomMinimumSize = new Vector2(CardWidth, CardHeight);
        mark.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        column.AddChild(mark);

        Label named = UiKit.Note("unread", wrap: false);
        named.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(named);

        return card;
    }

    private static Label Named(string name)
    {
        Label named = UiKit.OnPaper(name, UiKit.Ink, UiKit.BodySize, display: true);
        named.HorizontalAlignment = HorizontalAlignment.Center;
        named.ClipText = true;
        named.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        named.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        named.CustomMinimumSize = new Vector2(CardWidth, 0);
        return named;
    }

    private static void Clear(Node node)
    {
        foreach (Node child in node.GetChildren())
        {
            node.RemoveChild(child);
            child.QueueFree();
        }
    }

    private string RefusalText(ExpeditionRefusal refusal) => refusal switch
    {
        ExpeditionRefusal.EmptyParty => "Nobody is ticked.",
        ExpeditionRefusal.StaleOffer => "This job is no longer on the board.",
        ExpeditionRefusal.WrongPartySize => _seats.Rule,
        ExpeditionRefusal.Unfit => "One of those ticked is not fit for an expedition.",
        _ => "One of those ticked is not on the roster.",
    };
}
