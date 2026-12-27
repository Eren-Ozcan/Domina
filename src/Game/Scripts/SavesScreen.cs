using System.Globalization;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;
using Domina.Presentation;
using Domina.Presentation.Text;
using Godot;

namespace Domina.Game;

/// <summary>
/// The terms kept: three slots, what each of them is holding, and an overwrite shaped unlike a load.
/// </summary>
/// <remarks>
/// <para>
/// A term writes itself into its slot at every dawn, so there is no save button here and nothing to
/// confirm about keeping one. What the sheet is for is the two things that need a choice: which kept
/// term to go back into, and — when all three slots are full — which one a new term is written over
/// (design canvas → 6c).
/// </para>
/// <para>
/// Loading is paper and writing over is cut, because one of them can be undone by loading the other
/// and the other cannot be undone at all.
/// </para>
/// </remarks>
public sealed partial class SavesScreen : CanvasLayer
{
    /// <summary>Why the sheet was opened: to go back into a term, or to make room for a new one.</summary>
    public required bool ChoosingRoom { get; init; }

    /// <summary>A kept term was chosen to be played.</summary>
    public Action<int>? Loaded { get; set; }

    /// <summary>A slot was freed for a new term.</summary>
    public Action<int>? Freed { get; set; }

    /// <summary>Back to the title.</summary>
    public Action? Closed { get; set; }

    private VBoxContainer _rows = null!;
    private Control _page = null!;

    public override void _Ready()
    {
        _page = new Control { AnchorRight = 1, AnchorBottom = 1, Theme = UiKit.Theme };
        AddChild(_page);
        YardScreen.Set(NightStage.On(_page));
        _page.AddChild(UiKit.Dim(0.8f));
        SheetHold.On(_page, cancel: Closed);

        Button back = new();

        if (Closed is Action closed)
        {
            back.Pressed += closed;
        }

        back.Text = TitleText.BackCorner.ToString();

        VBoxContainer sheet = UiKit.Sheet(
            _page,
            SavesText.Title.ToString(),
            back,
            (ChoosingRoom ? SavesText.PurposeOfRoom : SavesText.Purpose).ToString());

        _rows = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _rows.AddThemeConstantOverride("separation", 12);
        sheet.AddChild(_rows);

        Build();
    }

    /// <summary>Prints the three slots as they stand.</summary>
    private void Build()
    {
        foreach (Node child in _rows.GetChildren())
        {
            _rows.RemoveChild(child);
            child.QueueFree();
        }

        for (int slot = 1; slot <= SaveSlot.Slots; slot++)
        {
            _rows.AddChild(SaveSlot.Exists(slot) ? Kept(slot) : Empty(slot));
        }
    }

    /// <summary>A slot with a term in it.</summary>
    private Control Kept(int slot)
    {
        LoadResult read = SaveSlot.Peek(slot);

        PanelContainer card = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", UiKit.Leaf(shadow: 7));

        HBoxContainer row = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 26);
        UiKit.Padded(card, 22, 14).AddChild(row);
        row.AddChild(Book(slot, written: true));

        VBoxContainer said = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        said.AddThemeConstantOverride("separation", 5);
        row.AddChild(said);

        if (read.State is not DojoState kept)
        {
            said.AddChild(UiKit.OnPaper(SavesText.Slot.With(("slot", slot)), UiKit.Ink, UiKit.HeadSize + 4, display: true));
            said.AddChild(UiKit.Body(
                SavesText.Unreadable.ToString(),
                UiKit.Brick,
                UiKit.NoteSize));
            row.AddChild(Over(slot, SavesText.UnreadableCost.ToString()));
            return card;
        }

        said.AddChild(UiKit.OnPaper(kept.Name, UiKit.Ink, UiKit.TitleSize + 2, display: true));

        // Two terms of the same school are told apart by the man keeping it, so the card names him
        // under the school (design canvas → 6b).
        said.AddChild(UiKit.Body(SavesText.KeptBy.With(("instructor", kept.Instructor)), UiKit.Muted, UiKit.NoteSize, wrap: false));

        HBoxContainer figures = new();
        figures.AddThemeConstantOverride("separation", 26);
        said.AddChild(figures);

        figures.AddChild(UiKit.OnPaper(
            SeasonText.Date.With(("day", kept.Day), ("days", kept.Season.Tuning.Days)),
            UiKit.Ink,
            UiKit.HeadSize,
            display: true));
        figures.AddChild(UiKit.Body(
            SavesText.OnTheRoster.With(("living", kept.Roster.Living.Count())),
            UiKit.Ink,
            UiKit.BodySize,
            wrap: false));
        figures.AddChild(UiKit.Body(OfferText.Gold.With(("n", kept.Resources.Gold)), UiKit.Ink, UiKit.BodySize, wrap: false));
        figures.AddChild(UiKit.Body(
            SavesText.Heads.With(("taken", kept.Season.HeadsTaken), ("gate", kept.Season.Tuning.BountyGate)),
            UiKit.Ink,
            UiKit.BodySize,
            wrap: false));

        // How much of the term is behind it, read before any of the figures is.
        Control gone = UiKit.Bar(kept.Day / (double)Math.Max(1, kept.Season.Tuning.Days), UiKit.Indigo, 8);
        said.AddChild(gone);
        said.AddChild(UiKit.Note(SavesText.WrittenAt.With(("day", kept.Day), ("slot", slot))));

        if (ChoosingRoom)
        {
            row.AddChild(Over(slot, TermLines.WrittenOver(kept)));
            return card;
        }

        Button load = new() { Text = SavesText.ContinueThis.ToString() };
        int chosen = slot;
        load.Pressed += () => Loaded?.Invoke(chosen);
        load.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        load.CustomMinimumSize = new Vector2(260, 64);
        row.AddChild(UiKit.Act(load));
        return card;
    }

    /// <summary>A slot with nothing in it.</summary>
    private Control Empty(int slot)
    {
        PanelContainer card = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel", UiKit.Well(UiKit.Pressed));

        HBoxContainer row = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("separation", 26);
        UiKit.Padded(card, 22, 14).AddChild(row);
        row.AddChild(Book(slot, written: false));

        Label named = UiKit.OnPaper(SavesText.SlotEmpty.With(("slot", slot)), UiKit.Muted, UiKit.HeadSize + 2, display: true);
        named.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        named.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(named);
        Label waits = UiKit.Note(SavesText.WritesItself.ToString(), wrap: false);
        waits.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(waits);

        if (ChoosingRoom)
        {
            Button take = new() { Text = SavesText.OpenHere.ToString() };
            int chosen = slot;
            take.Pressed += () => Freed?.Invoke(chosen);
            take.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            row.AddChild(UiKit.Act(take));
        }

        return card;
    }

    /// <summary>The slot as the ledger it is: bound in indigo once a term is written in it, blank until then.</summary>
    private static PaperPicture Book(int slot, bool written)
    {
        PaperPicture book = new(new Vector2(126, 158), (pen, room) => PaperPictures.Ledger(pen, room, written))
        {
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };

        Label number = UiKit.OnPaper(Figure(slot), written ? UiKit.Ink : UiKit.Muted, UiKit.TitleSize + 8, display: true);
        number.Position = new Vector2(43, 18);
        number.Size = new Vector2(49, 75);
        number.HorizontalAlignment = HorizontalAlignment.Center;
        number.VerticalAlignment = VerticalAlignment.Center;
        book.AddChild(number);
        return book;
    }

    /// <summary>The cut act: writing a new term over a kept one.</summary>
    private Control Over(int slot, string cost)
    {
        Button over = new() { Text = SavesText.WriteOver.ToString() };
        int chosen = slot;
        over.Pressed += () => CutConfirm.Ask(
            _page,
            SavesText.WritingOver.With(("slot", chosen)),
            cost,
            SavesText.WriteOver.ToString(),
            SavesText.KeepIt.ToString(),
            () =>
            {
                SaveSlot.Delete(chosen);
                Freed?.Invoke(chosen);
            });
        over.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        over.CustomMinimumSize = new Vector2(220, 64);
        return UiKit.Cut(over);
    }

    private static string Figure(int value) => value.ToString(CultureInfo.InvariantCulture);
}
