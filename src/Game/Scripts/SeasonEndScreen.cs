using Domina.Core.Campaign;
using Domina.Core.Dojo;
using Domina.Presentation;
using Domina.Presentation.Text;
using Godot;

namespace Domina.Game;

/// <summary>
/// The closing screen: how the run ended and what it cost (docs/GDD.md §10).
/// </summary>
/// <remarks>
/// <para>
/// The two columns are the point of it. The dead are the price; <b>the men who walked out free</b> —
/// those released while the season ran and everyone still standing when it ended — are the score that
/// is not gold. The dojo is a sentence being served, so the ending is counted in people rather than in
/// the treasury.
/// </para>
/// <para>
/// There is one button and it goes back to the title: the run is over and nothing on this screen can
/// be acted on. A run that ended is not reopened — permadeath ends the season too.
/// </para>
/// </remarks>
public sealed partial class SeasonEndScreen : DojoScreen
{
    /// <inheritdoc/>
    /// <remarks>The book is closed; the yard it was kept in is not there to come back to.</remarks>
    protected override bool TakesTheStage => true;

    /// <summary>The way back — the title screen.</summary>
    public Action? Closed { get; set; }

    public override void Build(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        SeasonEndCard card = SeasonModel.Close(dojo);
        VBoxContainer page = BuildPage(
            SeasonText.EndTitle.ToString(),
            SeasonText.EndPurpose.ToString());

        Judgement(page, card, dojo);
        Letter(page, dojo);

        HBoxContainer columns = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        columns.AddThemeConstantOverride("separation", 14);
        page.AddChild(columns);

        Turned(columns, dojo);
        Counted(columns, card, dojo);
        Gone(columns, card);
        Carried(columns, card, dojo);

        HBoxContainer foot = new() { Alignment = BoxContainer.AlignmentMode.End };
        foot.AddThemeConstantOverride("separation", 10);
        page.AddChild(foot);

        Button back = new() { Text = SeasonText.CloseTheBook.ToString() };
        back.Pressed += () => Closed?.Invoke();
        foot.AddChild(UiKit.Act(back));
    }

    /// <summary>
    /// The one line the term is judged by, and what the province calls the dojo after it.
    /// </summary>
    /// <remarks>
    /// A term that ended badly is not printed on paper at all: it is cut out of the night with a brick
    /// edge, the same shape every act that cannot be taken back wears (design canvas -> 7c, 9a).
    /// </remarks>
    private static void Judgement(Control page, SeasonEndCard card, DojoState dojo)
    {
        bool won = card.Phase == SeasonPhase.Triumph;

        PanelContainer told = new();
        told.AddThemeStyleboxOverride(
            "panel",
            won
                ? UiKit.Leaf(UiKit.Fresh, line: UiKit.Ink, shadow: 9, width: 2.4f)
                : new PaperBox { Paper = UiKit.Night, Line = UiKit.Brick, Width = 3, Inner = new Color(UiKit.Brick, 0.6f), Cut = 22, Fibre = 0.08f });
        page.AddChild(told);

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 20);
        UiKit.Padded(told, 28, 14).AddChild(row);

        // The term is sealed when it was won; when it was not, the lantern over the gate is out.
        row.AddChild(won
            ? new PaperSeal(92)
            : new PaperPicture(new Vector2(74, 92), (pen, room) =>
                PaperPictures.Lantern(pen, new Vector2(room.X / 2, 0), room.Y, lit: false)));

        VBoxContainer said = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        said.AddThemeConstantOverride("separation", 0);
        said.AddChild(UiKit.Body(
            SeasonEndLines.Ended(RanOut(dojo)),
            won ? UiKit.Muted : UiKit.NightMuted,
            UiKit.NoteSize));
        said.AddChild(won
            ? Headline(UiKit.OnPaper(card.Headline, UiKit.Ink, UiKit.SheetTitleSize + 2, display: true))
            : Headline(UiKit.OnNight(card.Headline, UiKit.BrickLit, UiKit.SheetTitleSize + 2, display: true)));
        row.AddChild(said);

        VBoxContainer calls = new() { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        calls.AddThemeConstantOverride("separation", 2);
        calls.AddChild(UiKit.Body(
            SeasonText.ProvinceCallsYou.ToString(),
            won ? UiKit.Muted : UiKit.NightMuted,
            UiKit.NoteSize,
            wrap: false));
        string called = SeasonEndLines.Called(dojo.Standing.TierOf(Patron.Clerk));
        calls.AddChild(won
            ? UiKit.OnPaper(called, UiKit.Ink, UiKit.HeadSize + 6, display: true)
            : UiKit.OnNight(called, UiKit.PaperInk, UiKit.HeadSize + 6, display: true));
        row.AddChild(calls);
    }

    /// <summary>Did the last day of the term close? The counter has moved past it by then.</summary>
    private static bool RanOut(DojoState dojo) => dojo.Day > dojo.Season.Tuning.Days;

    private static Label Headline(Label line)
    {
        line.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return line;
    }

    /// <summary>What the clerk's office thinks of the term, said as the letter that closes it.</summary>
    private static void Letter(Control page, DojoState dojo)
    {
        StandingTier tier = dojo.Standing.TierOf(Patron.Clerk);

        PanelContainer panel = new();
        panel.AddThemeStyleboxOverride("panel", new PaperLetter());
        page.AddChild(panel);

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 22);
        UiKit.Padded(panel, 28, 12).AddChild(row);

        PanelContainer seal = new() { CustomMinimumSize = new Vector2(64, 64) };
        seal.AddThemeStyleboxOverride("panel", new PaperBox { Paper = UiKit.Indigo, Torn = 2, Inner = UiKit.IndigoInk, Inset = 5, Fibre = 0.1f });
        seal.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        CenterContainer middle = new();
        seal.AddChild(middle);
        middle.AddChild(UiKit.OnNight("侍", UiKit.PaperInk, 30, display: true));
        row.AddChild(seal);

        VBoxContainer said = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        said.AddThemeConstantOverride("separation", 4);
        said.AddChild(UiKit.Body(
            SeasonEndLines.From(RanOut(dojo)),
            UiKit.Muted,
            UiKit.NoteSize));

        // The letter is addressed, because this is the one place in the term the province speaks to
        // the player rather than about the school (design canvas → 6b).
        said.AddChild(UiKit.Body(
            SeasonText.LetterTo.With(("instructor", dojo.Instructor), ("school", dojo.Name)),
            UiKit.Muted,
            UiKit.BodySize));
        Label verdict = UiKit.OnPaper(SeasonEndLines.Letter(tier), UiKit.Ink, UiKit.HeadSize, display: true);
        verdict.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        said.AddChild(verdict);
        row.AddChild(said);
    }

    /// <summary>
    /// Where it turned: the days the term was decided on, printed before the figures.
    /// </summary>
    /// <remarks>
    /// The figures say what the term came to; these say where it went, which is the only part of a
    /// closing screen a player can do anything with next time (design canvas → 9a).
    /// </remarks>
    private static void Turned(Control parent, DojoState dojo)
    {
        VBoxContainer panel = UiKit.Section(parent, SeasonText.WhereItTurned.ToString(), fill: true, ratio: 1.35f);

        IReadOnlyList<TurningPoint> points = TurningPoints.Describe(dojo);

        if (points.Count == 0)
        {
            panel.AddChild(UiKit.Body(SeasonText.NothingTurned.ToString()));
            return;
        }

        // The days are as many as they are; the sheet is one window deep and the list turns inside it.
        ScrollContainer scroll = new()
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        panel.AddChild(scroll);
        VBoxContainer days = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        days.AddThemeConstantOverride("separation", 8);
        scroll.AddChild(days);

        // The same thing said of several days is said once, with the days beside it.
        foreach (IGrouping<(string Line, bool Grave), TurningPoint> same in points.GroupBy(point => (point.Line, point.Grave)))
        {
            TurningPoint point = same.First();

            HBoxContainer row = new();
            row.AddThemeConstantOverride("separation", 12);

            Label when = UiKit.OnPaper(
                SeasonEndLines.When([.. same.Select(one => one.Number)]),
                point.Grave ? UiKit.Brick : UiKit.Ink,
                UiKit.BodySize + 1,
                display: true);
            when.CustomMinimumSize = new Vector2(76, 0);
            when.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            when.SizeFlagsVertical = Control.SizeFlags.ShrinkBegin;
            row.AddChild(when);

            Label what = UiKit.Body(point.Line, point.Grave ? UiKit.Brick : UiKit.Ink, UiKit.NoteSize);
            what.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            row.AddChild(what);

            days.AddChild(row);
        }

        if (!GameSettings.LargeText)
        {
            Control board = YardScreen.Mounted(
                new Rect2(604, 612, 420, 150),
                (SceneryBlock.Once("Board", YardArt.Board), new Vector2(706, 596)));
            board.SizeFlagsStretchRatio = 1.5f;
            panel.AddChild(board);
        }

        panel.AddChild(UiKit.Note(SeasonText.DaysCompounded.ToString()));
    }

    /// <summary>The term, counted: the figures the ledger would show.</summary>
    private static void Counted(Control parent, SeasonEndCard card, DojoState dojo)
    {
        VBoxContainer panel = UiKit.Section(parent, SeasonText.Counted.ToString(), fill: true);

        panel.AddChild(Spread(SeasonText.DaysPlayed.ToString(), Figure(card.Days)));
        panel.AddChild(Spread(
            SeasonText.Fights.ToString(), SeasonText.FightsWon.With(("won", card.Victories), ("fought", card.Battles))));
        panel.AddChild(Spread(
            SeasonText.HeadsTaken.ToString(),
            SeasonText.HeadsToTheGate.With(("heads", card.Heads), ("gate", dojo.Season.Tuning.BountyGate))));
        panel.AddChild(Spread(SeasonText.WeeksUnfiled.ToString(), Figure(card.MissedWeeks)));
        panel.AddChild(Spread(
            SeasonText.Villages.ToString(),
            SeasonText.VillagesHeld.With(("yours", card.SettlementsHeld), ("his", card.SettlementsHis))));
        panel.AddChild(Spread(SeasonText.TimesUnanswered.ToString(), Figure(card.Sacks)));
    }

    /// <summary>The stone at the shrine, wet and dark.</summary>
    private static readonly Color Stone = new(0.145f, 0.137f, 0.129f);

    /// <summary>Who is not here for the next one, on ink because it is not a figure.</summary>
    private static void Gone(Control parent, SeasonEndCard card)
    {
        PanelContainer panel = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        panel.AddThemeStyleboxOverride("panel", new PaperBox
        {
            Paper = Stone, Line = UiKit.Ink, Width = 2.4f, Inner = new Color(UiKit.NightMuted, 0.5f), Inset = 7, Cut = 9, Fibre = 0.2f, Shadow = 6,
        });
        parent.AddChild(panel);

        VBoxContainer said = UiKit.Padded(panel, 24, 20);
        said.AddThemeConstantOverride("separation", 10);
        said.AddChild(UiKit.Headed(SeasonText.WhoIsNotHere.ToString(), onNight: true));

        ScrollContainer scroll = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        said.AddChild(scroll);

        VBoxContainer names = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        names.AddThemeConstantOverride("separation", GameSettings.LargeText ? 2 : 8);
        scroll.AddChild(names);

        if (card.Dead.Count == 0)
        {
            names.AddChild(UiKit.Body(SeasonText.NobodyDied.ToString(), UiKit.PaperInk));
        }

        for (int i = 0; i < card.Dead.Count; i++)
        {
            string name = card.Dead[i];
            HBoxContainer row = new();
            row.AddThemeConstantOverride("separation", 12);

            // The face over the name on the stone. A dead man is printed in ash, the same grey the
            // roster greys him with, so the list reads as men who were here and not as a column of text.
            float face = GameSettings.LargeText ? 46 : 68;
            WarriorPortrait head = new(PortraitCrop.Head, new Vector2(face, face));
            head.Print(default, card.DeadFaces?.ElementAtOrDefault(i) ?? name, alive: false);
            head.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            row.AddChild(head);

            // Under his name and not across from it: the stone is narrow, and the bar of a long list took the end off it.
            VBoxContainer cut = new() { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            cut.AddThemeConstantOverride("separation", -4);
            cut.AddChild(UiKit.OnNight(name, UiKit.PaperInk, UiKit.BodySize + 1, display: true));
            cut.AddChild(UiKit.Body(SeasonText.InTheGround.ToString(), UiKit.NightMuted, UiKit.NoteSize, wrap: false));
            row.AddChild(cut);
            names.AddChild(row);
        }

        said.AddChild(UiKit.Body(
            SeasonText.CutIntoTheStone.ToString(),
            UiKit.NightMuted,
            UiKit.NoteSize));
    }

    /// <summary>
    /// What the term ends holding - which is where it stops, because there is no term after it.
    /// </summary>
    /// <remarks>
    /// The design's closing sheet offers a next term the men, the chest and the buildings (design
    /// canvas -> 6h). <b>The game is one term.</b> The campaign ends at the final tournament and
    /// nothing is played past it (docs/GDD.md §10, closed decision 2b), so the panel counts what the
    /// school ended with and says the book closes there. It is not a carry-over the build owes and
    /// has not paid: a second term is not a thing this game has.
    /// </remarks>
    private static void Carried(Control parent, SeasonEndCard card, DojoState dojo)
    {
        VBoxContainer panel = UiKit.Section(parent, SeasonText.EndsHolding.ToString(), fill: true);

        panel.AddChild(Reading(SeasonText.MenStanding.ToString(), Figure(card.Freed.Count)));
        panel.AddChild(Reading(SeasonText.TheChest.ToString(), OfferText.Gold.With(("n", dojo.Resources.Gold))));
        panel.AddChild(UiKit.Body(SeasonText.RackAndBuildings.ToString(), UiKit.Muted, UiKit.BodySize));
        panel.AddChild(UiKit.OnPaper(SeasonText.KeptUntilClosed.ToString(), UiKit.Ink, UiKit.BodySize + 1, display: true));

        // The large letters leave no room for it.
        if (!GameSettings.LargeText)
        {
            Control hall = YardScreen.Mounted(new Rect2(790, 288, 440, 270));
            panel.AddChild(hall);
        }

        panel.AddChild(UiKit.Rule());

        Label last = UiKit.Body(
            SeasonText.NoTermAfter.ToString(),
            UiKit.Muted,
            UiKit.NoteSize);
        last.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        panel.AddChild(last);
    }

    /// <summary>A line with its figure set against the right edge.</summary>
    private static Control Reading(string what, string figure) => UiKit.Reading(what, figure);

    /// <summary>One figure of a column that is as deep as the ones beside it: they stand evenly down it.</summary>
    private static Control Spread(string what, string figure)
    {
        Control row = Reading(what, figure);
        row.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        return row;
    }

    private static string Figure(int value) =>
        value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
