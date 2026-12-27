using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation;
using Domina.Presentation.Text;
using Godot;

namespace Domina.Game;

/// <summary>
/// The quartermaster's counter: armour, repairs, the forge and the throwing slot, one warrior at a time.
/// </summary>
/// <remarks>
/// <para>
/// The core has been able to do all four since the economy landed, and until now nothing on screen
/// called any of it — the only side shopping for steel was the measuring policy. What the counter will
/// sell, and why it refuses, is decided by <see cref="QuartermasterModel"/> (engine-free, tested); the
/// purchase itself goes through <see cref="Quartermaster"/>, so a row that offers to sell and a
/// purchase that is turned away can never disagree.
/// </para>
/// <para>
/// It is its own screen rather than another panel on the roster: a kit is six regions, three or four
/// pieces each, a repair line and a stall, and hung under the roster's detail column it would push
/// everything the roster exists for off the bottom of the window.
/// </para>
/// <para>
/// A piece that needs the smith is <b>listed and refused</b>, never hidden: the plate works is a
/// long-term investment and the player cannot save toward something he cannot see.
/// </para>
/// </remarks>
public sealed partial class ArmouryScreen : DojoScreen
{
    private DojoState _dojo = null!;
    private HFlowContainer _summaryRow = null!;
    private VBoxContainer _list = null!;
    private VBoxContainer _counter = null!;
    private Label _notice = null!;
    private WarriorId? _selected;

    /// <summary>Builds the screen and prints the counter.</summary>
    public override void Build(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        _dojo = dojo;

        VBoxContainer page = BuildPage(
            ArmouryText.Title.ToString(),
            ArmouryText.Purpose.ToString());

        // One line and no panel: a purse and a headcount are read once, and the height is the kit's.
        _summaryRow = UiKit.ChipRow();
        _summaryRow.AddThemeConstantOverride("h_separation", 26);
        _summaryRow.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        // What a purchase came to is said beside the purse it came out of. Under the sheets it kept a line of the
        // kit's height empty for as long as nothing had been bought.
        _notice = UiKit.Note();
        _notice.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _notice.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _notice.HorizontalAlignment = HorizontalAlignment.Right;
        HBoxContainer head = new();
        head.AddThemeConstantOverride("separation", 26);
        head.AddChild(_summaryRow);
        head.AddChild(_notice);
        page.AddChild(head);

        HBoxContainer split = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        split.AddThemeConstantOverride("separation", 12);
        page.AddChild(split);

        VBoxContainer men = UiKit.Section(split, ArmouryText.TheMen.ToString(), fill: true);

        ScrollContainer names = new()
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(340, 0),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        men.AddChild(names);

        _list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 4);
        names.AddChild(_list);
        PaperFold.On(names, UiKit.Surface);

        VBoxContainer kit = UiKit.Section(split, ArmouryText.HisKit.ToString(), fill: true, ratio: 2.4f);

        ScrollContainer counter = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        kit.AddChild(counter);

        // The cards are held off the scrollbar by a margin of their own: stretched to the scroll's
        // full width they run under it, and the right edge of every card in the kit is clipped.
        _counter = UiKit.Padded(counter, 0, 0);
        PaperFold.On(counter, UiKit.Surface);
        MarginContainer counterMargin = _counter.GetParent<MarginContainer>();
        counterMargin.AddThemeConstantOverride("margin_right", 12);
        counterMargin.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _counter.AddThemeConstantOverride("separation", 8);
        _counter.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        Refresh();
    }

    /// <summary>Reprints the men and the selected man's counter.</summary>
    public override void Refresh()
    {
        Clear(_list);
        Clear(_counter);

        IReadOnlyList<RosterRow> rows = [.. RosterModel.Describe(_dojo).Where(r => r.IsAlive)];

        Clear(_summaryRow);
        _summaryRow.AddChild(Counted(ItemArtIcon.Of(ItemArtKind.Gold, ItemArtIcon.PurseSize, plate: false), $"{_dojo.Resources.Gold}", StripText.Gold.ToString(), _dojo.Resources.Gold > 0));
        _summaryRow.AddChild(Counted(UiKit.Emblem(Mark.Person, UiKit.Muted, 24), $"{rows.Count}", ArmouryText.MenToEquip.ToString(), true));

        if (rows.Count == 0)
        {
            _counter.AddChild(UiKit.Body(ArmouryText.NobodyLeft.ToString(), UiKit.Warning));
            return;
        }

        if (_selected is not WarriorId chosen || rows.All(r => r.Id != chosen))
        {
            _selected = rows[0].Id;
        }

        foreach (RosterRow row in rows)
        {
            // The same card the roster prints. Its bar is how much of him is covered.
            int covered = Covered(row.Id);
            Button button = UiKit.UnitButton(
                row.Name,
                Names.Armour(row.ArmorName),
                covered / 6.0,
                ThrownName(row.Id),
                bar: covered >= 5 ? UiKit.Good : covered >= 2 ? PendingColor : WarningColor,
                ours: true,
                selected: row.Id == _selected,
                lost: row.Lost,
                kit: row.Kit,
                face: row.Face);

            WarriorId id = row.Id;
            button.Pressed += Guarded(_dojo, () =>
            {
                _selected = id;
                _notice.Text = string.Empty;
                Refresh();
            });

            _list.AddChild(button);
        }

        if (QuartermasterModel.Describe(_dojo, _selected!.Value) is CounterCard card)
        {
            BuildCounter(card, rows.First(r => r.Id == _selected));
        }
    }

    private void BuildCounter(CounterCard card, RosterRow man)
    {
        // The counter served six slots and a forge with no one standing at it, so the player fitted
        // armour to a name. The man himself is at the head of it now — his own figure, with what he has
        // already lost missing from it, which is the same thing the slot map says in words.
        HBoxContainer standing = new();
        standing.AddThemeConstantOverride("separation", 18);
        _counter.AddChild(standing);

        WarriorPortrait fitted = new(PortraitCrop.Full, new Vector2(138, 196));
        fitted.Print(man);
        standing.AddChild(fitted);

        VBoxContainer beside = new()
        {
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        beside.AddThemeConstantOverride("separation", 6);
        standing.AddChild(beside);
        Label named = UiKit.OnPaper(man.Name, UiKit.Ink, UiKit.TitleSize, display: true);
        named.ClipText = true;
        named.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        beside.AddChild(named);
        beside.AddChild(UiKit.Note(Names.Armour(man.ArmorName), wrap: false));
        beside.AddChild(ItemArtIcon.Of(ItemArtKinds.OfWeapon(man.WeaponName), ItemArtIcon.HeldPlate));
        beside.AddChild(UiKit.Note(Names.Weapon(man.WeaponName), wrap: false));

        // The rows below say what is on each part; the figure says where he is bare, which is the question
        // that is actually asked before a man is sent out, so it stands beside the man it is about.
        VBoxContainer covered = new() { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        covered.AddThemeConstantOverride("separation", 6);
        covered.AddChild(UiKit.SectionLabel(ArmouryText.WhereCovered.ToString()));
        covered.AddChild(new SlotMap { Slots = card.Slots });
        standing.AddChild(covered);

        _counter.AddChild(UiKit.Rule());
        _counter.AddChild(UiKit.SectionLabel(ArmouryText.Armour.ToString()));

        // Two to a line, so an arm stands beside an arm and a leg beside a leg.
        GridContainer parts = new() { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        parts.AddThemeConstantOverride("h_separation", 14);
        parts.AddThemeConstantOverride("v_separation", 12);
        _counter.AddChild(parts);
        foreach (ArmorSlotRow slot in card.Slots)
        {
            parts.AddChild(SlotRow(slot));
        }

        _counter.AddChild(UiKit.Rule());
        _counter.AddChild(UiKit.SectionLabel(ArmouryText.TheBlade.ToString()));
        _counter.AddChild(ForgeRow(card));

        _counter.AddChild(UiKit.Rule());
        _counter.AddChild(UiKit.SectionLabel(ArmouryText.ThrowingSlot.ToString()));

        _counter.AddChild(UiKit.Body(
            ArmouryLines.Carrying(card.Carrying),
            card.Carrying is null ? MutedColor : InkColor));

        foreach (ThrownOffer offer in card.Thrown)
        {
            _counter.AddChild(ThrownRow(card, offer));
        }
    }

    /// <summary>A figure and what it counts, on the page's own paper.</summary>
    private static Control Counted(Control emblem, string figure, string name, bool well)
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(emblem);
        row.AddChild(UiKit.OnPaper(figure, well ? UiKit.Ink : UiKit.Warning, UiKit.FigureSize, display: true));
        row.AddChild(UiKit.Note(name, wrap: false));
        return row;
    }

    /// <summary>How many of his six parts have something on them.</summary>
    private int Covered(WarriorId id)
    {
        if (_dojo.Roster.Find(id)?.Warrior.Armor is not Armor worn)
        {
            return 0;
        }

        return Enum.GetValues<HitLocation>().Count(part => worn.At(part).IsWorn);
    }

    private Control SlotRow(ArmorSlotRow slot)
    {
        // Each part gets a card of its own: worn on the top line, everything the counter will sell for
        // it on the bottom. Six parts printed as loose labels ran together into one grey block, and
        // the player could not see where one part's buttons ended and the next part's began.
        PanelContainer panel = new();
        panel.AddThemeStyleboxOverride("panel", UiKit.Leaf(UiKit.Fresh, line: new Color(UiKit.Ink, 0.28f), shadow: 3, width: 1.2f));
        panel.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
        panel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        VBoxContainer box = UiKit.Padded(panel, 12, 10);
        box.AddThemeConstantOverride("separation", 8);

        HBoxContainer worn = new();
        worn.AddThemeConstantOverride("separation", 12);
        box.AddChild(worn);
        worn.AddChild(ItemArtIcon.Of(slot.Worn.IsWorn ? ItemArtKinds.OfArmour(slot.Worn.Name) : ItemArtKind.None, ItemArtIcon.WornPlate));

        VBoxContainer said = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        said.AddThemeConstantOverride("separation", 2);
        worn.AddChild(said);
        said.AddChild(UiKit.Note(ArmouryLines.Part(slot.Slot), wrap: false));
        Label piece = UiKit.OnPaper(ArmouryLines.Worn(slot.Worn), slot.Worn.IsWorn ? InkColor : MutedColor, UiKit.BodySize + 1, display: true);
        said.AddChild(piece);
        if (slot.Worn.IsWorn)
        {
            Color state = slot.WornShare >= 0.75 ? WarningColor : MutedColor;
            said.AddChild(UiKit.Note(ArmouryText.Worn.With(("wear", slot.Wear), ("durability", slot.Worn.Durability)), state, wrap: false));
            said.AddChild(ItemArtGauge.Of(1 - slot.WornShare, slot.WornShare >= 0.75 ? WarningColor : UiKit.Good, built: 1));
        }

        HFlowContainer buttons = new();
        buttons.AddThemeConstantOverride("h_separation", 12);
        buttons.AddThemeConstantOverride("v_separation", 8);
        box.AddChild(buttons);

        Button repair = new()
        {
            Text = ArmouryLines.Mend(slot.RepairPrice),
        };
        Shut(repair, ArmouryLines.MendRefusal(slot));
        HitLocation region = slot.Slot;
        repair.Pressed += Guarded(_dojo, () => Repair(region));
        buttons.AddChild(repair);

        foreach (ArmorOffer offer in slot.Offers)
        {
            Button buy = new()
            {
                Text = ArmouryText.PieceFor.With(("piece", Names.Piece(offer.Piece.Name)), ("price", offer.Price)),
            };
            Shut(buy, offer.CanBuy ? null : ArmouryLines.Refusal(offer.Refusal));

            ArmorOffer chosen = offer;
            buy.Pressed += Guarded(_dojo, () => Fit(chosen));

            HBoxContainer sold = new();
            sold.AddThemeConstantOverride("separation", 4);
            sold.AddChild(ItemArtIcon.Of(ItemArtKinds.OfArmour(offer.Piece.Name), ItemArtIcon.OfferSize, plate: false, grey: !offer.CanBuy));
            sold.AddChild(buy);
            buttons.AddChild(sold);
        }

        return panel;
    }

    private Control ForgeRow(CounterCard card)
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 14);
        row.AddChild(ItemArtIcon.Of(ItemArtKinds.OfWeapon(card.WeaponName), ItemArtIcon.HeldPlate));

        Label label = UiKit.Body(ArmouryText.KitMending.With(
            ("weapon", Names.Weapon(card.WeaponName)), ("price", card.FullRepairPrice)));
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(label);

        Button forge = new()
        {
            Text = ArmouryText.Reforge.With(("price", card.ForgePrice)),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        Shut(forge, card.CanForge ? null : ArmouryLines.Refusal(card.ForgeRefusal));
        forge.Pressed += Guarded(_dojo, AskForge);
        row.AddChild(forge);

        return row;
    }

    private Control ThrownRow(CounterCard card, ThrownOffer offer)
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 14);

        ThrownWeapon thrown = offer.Thrown;
        row.AddChild(ItemArtIcon.Of(ItemArtKinds.Of(thrown), ItemArtIcon.ThrownPlate, grey: !offer.CanBuy && offer.Refusal != CounterRefusal.AlreadyCarried));
        Label label = UiKit.Body(
            ArmouryLines.ThrownTerms(offer),
            offer.ClassGated ? PendingColor : InkColor);
        label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        label.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(label);

        Button buy = new()
        {
            Text = RosterText.Buy.With(("price", offer.Price)),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        Shut(buy, offer.CanBuy ? null : ArmouryLines.Refusal(offer.Refusal));

        buy.Pressed += Guarded(_dojo, () => Carry(card.Id, thrown));
        row.AddChild(buy);

        return row;
    }

    private void Fit(ArmorOffer offer)
    {
        if (Warrior() is not Warrior warrior)
        {
            return;
        }

        Say(
            _dojo.Quartermaster.Equip(_dojo, warrior, offer.Slot, offer.Piece),
            ArmouryText.Fitted.With(("piece", Names.Piece(offer.Piece.Name)), ("price", offer.Price)),
            ArmouryText.NotSold.ToString());

        After();
    }

    /// <summary>Mends the worn piece in one slot.</summary>
    private void Repair(HitLocation slot)
    {
        if (Warrior() is not Warrior warrior)
        {
            return;
        }

        int price = _dojo.Quartermaster.RepairPrice(warrior, slot);
        bool mended = _dojo.Quartermaster.Repair(_dojo, warrior, slot);

        Say(
            mended,
            ArmouryText.Mended.With(("part", ArmouryLines.Part(slot)), ("price", price)),
            ArmouryText.NotMended.ToString());

        if (!mended)
        {
            Undone(
                ArmouryText.MendOrdered.With(
                    ("name", warrior.Name), ("part", ArmouryLines.Part(slot)), ("price", price)),
                ArmouryText.MendRefused.ToString(),
                ArmouryLines.AsItIs(slot));
        }

        After();
    }

    /// <summary>
    /// Asks before the blade goes into the fire: it is the one act on this counter that takes something from the
    /// man himself, and it cannot be taken back.
    /// </summary>
    private void AskForge()
    {
        if (Warrior() is not Warrior warrior)
        {
            return;
        }

        CutConfirm.Ask(
            Page,
            ArmouryText.Reforging.With(("weapon", Names.Weapon(warrior.Weapon.Name)), ("name", warrior.Name)),
            QuartermasterModel.ForgeCosts(warrior, _dojo.Quartermaster.ForgePrice(warrior)),
            ArmouryText.ReforgeIt.ToString(),
            ArmouryText.LeaveIt.ToString(),
            Guarded(_dojo, Forge));
    }

    private void Forge()
    {
        if (Warrior() is not Warrior warrior)
        {
            return;
        }

        int price = _dojo.Quartermaster.ForgePrice(warrior);

        // The mastery he built on the old blade does not come with the new one, and the screen says so
        // rather than letting a veteran lose it quietly (docs/GDD.md §10).
        bool forged = _dojo.Quartermaster.Forge(_dojo, warrior);

        Say(
            forged,
            ArmouryText.Reforged.With(("price", price)),
            ArmouryText.NotReforged.ToString());

        if (!forged)
        {
            Undone(
                ArmouryText.ForgeOrdered.With(("name", warrior.Name), ("price", price)),
                ArmouryText.ForgeRefused.ToString(),
                ArmouryText.ForgeCost.ToString());
        }

        After();
    }

    private void Carry(WarriorId id, ThrownWeapon thrown)
    {
        if (_dojo.Roster.Find(id)?.Warrior is not Warrior warrior)
        {
            return;
        }

        int price = _dojo.Quartermaster.ThrownPrice(thrown);
        string? had = warrior.Thrown?.Name;

        Say(
            _dojo.Quartermaster.EquipThrown(_dojo, warrior, thrown),
            ArmouryLines.ThrownBought(thrown.Name, price, had),
            ArmouryText.ThrownNotSold.ToString());

        After();
    }

    private Warrior? Warrior() =>
        _selected is WarriorId id ? _dojo.Roster.Find(id)?.Warrior : null;

    private void After()
    {
        Persist();
        Refresh();
    }

    /// <summary>Writes the counter's answer, in green when it sold and in red when it refused.</summary>
    private void Say(bool sold, string done, string refused)
    {
        _notice.Text = sold ? done : refused;
        _notice.AddThemeColorOverride("font_color", sold ? UiKit.Good : UiKit.Warning);
    }

    /// <summary>
    /// An order the counter took and then would not fill.
    /// </summary>
    /// <remarks>
    /// A line of red text under the counter is what this used to be, and it is the one thing a player
    /// does not read while he is looking at the rack. An order that came back undone is reported as
    /// what it is (design canvas -> 10a): the order quoted, what struck it, and what is still in the
    /// chest because of it.
    /// </remarks>
    private void Undone(string ordered, string struckBy, string cost) =>
        Returned(
            ordered,
            struckBy,
            cost,
            ArmouryText.NotCost.ToString());

    private string ThrownName(WarriorId id) =>
        ArmouryLines.Throws(_dojo.Roster.Find(id)?.Warrior.Thrown?.Name);
}
