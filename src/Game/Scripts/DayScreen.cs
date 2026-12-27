using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Game.Combat;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The day's screen: the offer, the contract, party selection and the buttons that close the day (GDD §10).
/// </summary>
/// <remarks>
/// <para>
/// What is shown, and whether the expedition is refused, is decided by <see cref="OfferModel"/>
/// (engine-free, tested). The side that sets up the fight and closes the day is
/// <see cref="Expedition"/> — this screen does not open a second door.
/// </para>
/// <para>
/// The enemy roster is <b>not</b> on screen: before going in, only the threat band and a rough
/// description are readable. The model never carries the roster, so it cannot be printed here by accident.
/// </para>
/// <para>
/// The fight is <b>watched in the arena</b>: the screen sets the fight up with <c>Expedition.Prepare</c>
/// and hands it to <see cref="Watcher"/>; the arena steps it in real time, and the raw result of the
/// finished fight is written to the roster with <c>Expedition.Settle</c>. The accounting lives in one
/// place — a watched fight leaves the same books as one resolved in batch simulation.
/// </para>
/// <para>
/// If no <see cref="Watcher"/> is given (the screen was opened on its own) the fight is resolved in the
/// background. The same two calls, only with no arena in between.
/// </para>
/// </remarks>
public sealed partial class DayScreen : DojoScreen
{
    /// <inheritdoc/>
    protected override string SheetTitle => "the board";

    /// <inheritdoc/>
    protected override string SheetLine =>
        "Work is posted here each morning. Take what the board offers, choose who walks it, and nothing else in this yard earns you anything.";

    /// <summary>What the board says when nothing stands on it.</summary>
    private const string NoWork = "No work is posted today.";

    /// <summary>The clock's hold while a party is being picked.</summary>
    private const string PartyHold = "party";

    private readonly HashSet<WarriorId> _party = [];
    private readonly Expedition _expedition = new();
    private readonly BoardChoice _choice = new();

    private DojoState _dojo = null!;
    private HFlowContainer _season = null!;
    private VBoxContainer _postings = null!;
    private Label _offerLabel = null!;
    private VBoxContainer _offerTerms = null!;
    private VBoxContainer _bountyTerms = null!;
    private Control _hunted = null!;
    private Label _readingLabel = null!;
    private VBoxContainer _patronRows = null!;
    private Label _bountyLabel = null!;
    private Label _standingLabel = null!;
    private Label _verdictLabel = null!;
    private Button _endVoteButton = null!;
    private Button _sendButton = null!;
    private SortieScreen? _terms;

    /// <summary>Has the hut read more of the men on the road than the board has room for?</summary>
    private bool _numbersWait;
    private Button _bountyButton = null!;
    private Button _acceptButton = null!;
    private Button _restButton = null!;
    private Label _log = null!;

    /// <summary>Why the day cannot be closed yet; <c>null</c> when it can.</summary>
    public Func<string?>? Waits { get; set; }

    /// <summary>Ends the chat's vote, which is what the day waits for.</summary>
    public Action? EndsVote { get; set; }

    /// <summary>Is the terms sheet open: is the player choosing who walks?</summary>
    public bool Deciding => _terms is not null;

    /// <summary>
    /// The side that will let the prepared fight be watched; <c>null</c> means the fight is resolved in the background.
    /// </summary>
    /// <remarks>
    /// This screen does not play the fight: the arena is a separate scene and the day screen closes and
    /// gives way to it. The side taking over returns <c>true</c>; if it does not, the screen resolves the
    /// fight itself, so the screen also works on its own.
    /// </remarks>
    public Func<RoadFight, bool>? Watcher { get; set; }

    /// <summary>The report to print when coming back from the arena; written once when the screen is built.</summary>
    public string? Report { get; set; }

    /// <summary>Builds the screen and prints the day.</summary>
    public override void Build(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        _dojo = dojo;

        VBoxContainer page = BuildPage();

        // The large letters leave the sheet a tenth less room, and the acts at its foot have to stay on it.
        bool tight = GameSettings.LargeText;
        Vector2 act = new(0, tight ? 48 : 60);
        if (tight)
        {
            page.AddThemeConstantOverride("separation", 7);
        }

        // The season's line stands above everything: the countdown, the rival's next move, this week's
        // compulsory fight and the head gate are the four things every other decision on this screen is
        // made against (docs/GDD.md §10).
        _season = new HFlowContainer();
        _season.AddThemeConstantOverride("h_separation", 10);
        _season.AddThemeConstantOverride("v_separation", 6);
        page.AddChild(_season);

        // The board is read the way the reference game's contract sheet is read: the terms of the work
        // stand in one column and our own side stands in the other, so what a job pays and who would
        // walk it are compared without scrolling between them (docs/REFERENCE-DOMINA-UI.md §7).
        PanelContainer board = new() { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        board.AddThemeStyleboxOverride("panel", new PaperPlanks { ContentMarginBottom = tight ? 16 : 26 });
        page.AddChild(board);

        HBoxContainer columns = new();
        columns.AddThemeConstantOverride("separation", 20);
        board.AddChild(columns);

        // Three things are on the board and each has its own act at its own foot: the day's work, the
        // contract, and the houses. What a button does is said by the column it stands in. The work's column is
        // the widest because it has the most to say: narrower, the line about the ground and the hut's reading
        // ran to a second row each and the sheet grew past the page at 1600x900.
        VBoxContainer work = UiKit.Section(columns, "the work on the board", Posted(-3), fill: true, ratio: 1.5f);
        if (tight)
        {
            work.AddThemeConstantOverride("separation", 4);
        }

        // Every job still standing, the newest first; it is empty while there is only one.
        _postings = new VBoxContainer();
        _postings.AddThemeConstantOverride("separation", 8);
        work.AddChild(_postings);

        _offerLabel = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.TitleSize, display: true);
        _offerLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        work.AddChild(_offerLabel);

        _offerTerms = new VBoxContainer();
        work.AddChild(_offerTerms);

        // The diviner's reading sits directly under the offer it reads, and hides itself when the dojo
        // has no hut: an empty panel would advertise the information it is withholding.
        _readingLabel = UiKit.Body();
        _readingLabel.Visible = false;
        work.AddChild(_readingLabel);
        work.AddChild(Picture(PaperPictures.Road));

        // The guide's word lies where a drawing would. With two jobs up the work's column is full, and the slip
        // would push the sheet into a scroll, so it lies in the contract's: what it says of the threat holds there.
        bool full = _dojo.Board.Count > 1;
        Control? guide = GuideSlip(headed: !full);
        if (guide is not null && !full)
        {
            work.AddChild(guide);
        }

        _verdictLabel = UiKit.Note();
        work.AddChild(_verdictLabel);

        HBoxContainer acts = new();
        acts.AddThemeConstantOverride("separation", 12);
        MarginContainer clear = new();
        clear.AddThemeConstantOverride("margin_top", 6);
        clear.AddChild(acts);
        work.AddChild(clear);

        // Only while the chat is voting. It stands beside the act it holds up, so that the way on is where the
        // player was going.
        _endVoteButton = new Button
        {
            Text = TribunalModel.EndVote,
            CustomMinimumSize = act,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            Visible = false,
        };
        _endVoteButton.Pressed += () => EndsVote?.Invoke();
        acts.AddChild(UiKit.Act(_endVoteButton));
        UiKit.Explains(_endVoteButton, Chalk, "What the chat has said stands. With no voice, the yard decides when the day closes.");

        _sendButton = new Button
        {
            Text = "Choose who walks it",
            CustomMinimumSize = act,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        _sendButton.Pressed += Guarded(_dojo, SendToOffer);
        acts.AddChild(UiKit.Act(_sendButton));

        VBoxContainer contract = UiKit.Section(columns, "the contract", Posted(3.5f), fill: true, ratio: 1.15f);

        _bountyLabel = UiKit.OnPaper(string.Empty, UiKit.Ink, UiKit.TitleSize, display: true);
        _bountyLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        contract.AddChild(_bountyLabel);

        _bountyTerms = new VBoxContainer();
        contract.AddChild(_bountyTerms);
        contract.AddChild(_hunted = Picture(PaperPictures.HatAndSword));
        if (guide is not null && full)
        {
            // It takes the drawing's place, and holds the two acts down at the foot as the drawing does.
            _hunted.Visible = false;
            guide.SizeFlagsVertical = Control.SizeFlags.Expand;
            contract.AddChild(guide);
        }

        _acceptButton = new Button { Text = "Give the promise, go later" };
        _acceptButton.Pressed += Guarded(_dojo, AcceptBounty);
        contract.AddChild(UiKit.WayOut(_acceptButton));

        _bountyButton = new Button { Text = "Choose who goes for the head", CustomMinimumSize = act };
        _bountyButton.Pressed += Guarded(_dojo, SendToBounty);
        contract.AddChild(UiKit.WayOut(_bountyButton));

        VBoxContainer houses = UiKit.Section(columns, "the parties", Posted(-2.5f), fill: true);

        _patronRows = new VBoxContainer();
        _patronRows.AddThemeConstantOverride("separation", tight ? 7 : 12);
        houses.AddChild(_patronRows);
        houses.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });

        _standingLabel = UiKit.Note();
        houses.AddChild(_standingLabel);

        _restButton = new Button { Text = "Send nobody, skip to tomorrow", CustomMinimumSize = act };
        _restButton.Pressed += Guarded(_dojo, Rest);
        houses.AddChild(UiKit.WayOut(_restButton));

        _log = UiKit.Body();
        Tell(Report ?? string.Empty);
        page.AddChild(_log);

        Refresh();
    }

    /// <summary>What the guide says before the first job, while it still has it to say.</summary>
    /// <remarks>
    /// Not the yard's slip: its hour stands beside the words and takes a line's width from them, and a column of
    /// the board is narrow. With two jobs up and the large letters there is no room for a heading either.
    /// </remarks>
    private static Control? GuideSlip(bool headed)
    {
        if (!GameSettings.Tells(GuideMoment.Job) || GameSettings.Guide.Today is not GuideDay today)
        {
            return null;
        }

        PanelContainer slip = new();
        slip.AddThemeStyleboxOverride("panel", UiKit.NightSlip(shadow: 6, strip: UiKit.NightMuted));
        VBoxContainer said = UiKit.Padded(slip, 16, 8);
        said.AddThemeConstantOverride("separation", 2);

        if (headed)
        {
            HBoxContainer head = new();
            Label title = UiKit.OnNight(GuideWords.Title(GuideMoment.Job), UiKit.PaperInk, UiKit.HeadSize - 3, display: true);
            title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            head.AddChild(title);
            head.AddChild(UiKit.Body(GuideWords.Mark, UiKit.NightMuted, UiKit.NoteSize, wrap: false));
            said.AddChild(head);
        }

        said.AddChild(UiKit.Body(GameSettings.Line(GuideMoment.Job, today), UiKit.NightMuted, UiKit.NoteSize));
        return slip;
    }

    /// <summary>A paper held to the board by one nail, a little out of true. The words on it are level.</summary>
    private static PaperBox Posted(float askew)
    {
        PaperBox paper = new()
        {
            Paper = UiKit.Surface,
            Torn = 2.5f,
            Fibre = 0.22f,
            Aged = 0.07f,
            Shadow = 8,
            Nailed = true,
            Askew = askew,
        };
        paper.ContentMarginTop = 12;
        return paper;
    }

    /// <summary>A drawing in whatever room the words leave: none on a full day, a whole road on a quiet one.</summary>
    private static PaperPicture Picture(Action<PaperPen, Vector2> drawn) =>
        new(Vector2.Zero, drawn) { SizeFlagsVertical = Control.SizeFlags.ExpandFill };

    /// <summary>
    /// The season's line, a slip to each thing it says; the one that presses is in the pending ink.
    /// </summary>
    private void ShowSeason()
    {
        Clear(_season);
        SeasonBanner banner = SeasonModel.Describe(_dojo);
        foreach (SeasonSlip said in SeasonModel.Slips(banner))
        {
            Color ink = said.Kind switch
            {
                SeasonSlipKind.Fight when banner.AtRisk => PendingColor,
                SeasonSlipKind.Fight when banner.FiledThisWeek => GoodColor,
                SeasonSlipKind.Gate when banner.GateOpen => GoodColor,
                SeasonSlipKind.Province when banner.UnderRaid => WarningColor,
                _ => InkColor,
            };
            PanelContainer slip = new();
            slip.AddThemeStyleboxOverride("panel", UiKit.Leaf(UiKit.Surface, strip: ink == InkColor ? UiKit.Muted : ink, shadow: 3));
            MarginContainer room = UiKit.Padded(slip, 13, 3).GetParent<MarginContainer>();
            room.AddThemeConstantOverride("margin_left", 17);
            room.GetChild(0).AddChild(UiKit.Body(said.Text, ink, UiKit.NoteSize, wrap: false));
            _season.AddChild(slip);
        }
    }

    /// <summary>Reprints the day, the party and the buttons.</summary>
    public override void Refresh()
    {
        ShowSeason();

        // The strip above the sheet already carries the purse and the three stores with their days; the
        // board prints only what the strip does not have.
        RosterSummary men = RosterModel.Summarize(_dojo);
        _standingLabel.Text =
            $"{men.Living} of {men.Beds} beds taken  ·  "
            + $"spirits {RosterModel.Band(men.Morale).ToString().ToLowerInvariant()}  ·  "
            + $"{_dojo.Resources.Sake} sake for a feast";

        ShowWork();
        BuildPatronRows();

        ShowBounty(OfferModel.DescribeBounty(_dojo));
        UpdateButtons();
    }

    /// <summary>Where the hand starts: on the act, with the postings to pick from just above it.</summary>
    protected override Control? StartsOn =>
        _endVoteButton.Visible ? _endVoteButton : _sendButton.Disabled ? null : _sendButton;

    /// <summary>Prints the postings and, under them, everything about the one that is chosen.</summary>
    private void ShowWork()
    {
        EncounterOffer? chosen = _choice.Of(_dojo);

        FillPostings(chosen);

        // An empty board is said, not drawn over: the job printed here is the job the act below sends men on.
        _offerLabel.AddThemeColorOverride("font_color", chosen is null ? MutedColor : InkColor);

        if (chosen is null)
        {
            _offerLabel.Text = NoWork;
            Clear(_offerTerms);
            ShowReading([]);
            return;
        }

        OfferCard offer = OfferModel.Describe(_dojo, chosen);
        _offerLabel.Text = offer.Sighting;
        ShowOfferTerms(offer);
        ShowReading(OfferModel.ReadOffer(_dojo, chosen));
    }

    /// <summary>The jobs to pick between: who is on the road, what it pays today, and how it stands.</summary>
    private void FillPostings(EncounterOffer? chosen)
    {
        Clear(_postings);

        IReadOnlyList<PostingRow> rows = OfferModel.Rows(_dojo, chosen);
        _postings.Visible = rows.Count > 0;

        foreach (PostingRow row in rows)
        {
            Button box = UiKit.ListRow($"{row.Card.Sighting}\n{row.Card.Row}", row.Chosen);
            UiKit.Explains(box, Chalk, row.Card.Clause);

            int posted = row.Card.Day;
            box.Pressed += Guarded(_dojo, () =>
            {
                _choice.Pick(_dojo, posted);
                ShowWork();
                UpdateButtons();
            });

            _postings.AddChild(box);
        }

        // Up and down stay in this column. Left to the engine, the hand went from the last job to the
        // contract beside it, and from the act to the contract again, never between the two.
        _sendButton.FocusNeighborTop = new NodePath();

        if (_postings.GetChildOrNull<Button>(-1) is Button last)
        {
            last.FocusNeighborBottom = last.GetPathTo(_sendButton);
            _sendButton.FocusNeighborTop = _sendButton.GetPathTo(last);
        }
    }

    /// <summary>The offer's terms: the threat, what it pays, what walking it costs, and how long it stands.</summary>
    /// <remarks>
    /// The cost is the day the expedition spends, priced in what that day draws off the store — the
    /// same arithmetic the morning charges (<see cref="DojoState.DailyDraw"/>), so the figure beside
    /// the reward cannot drift from what going out actually takes.
    /// </remarks>
    private void ShowOfferTerms(OfferCard offer)
    {
        Clear(_offerTerms);
        GridContainer grid = UiKit.Terms(_offerTerms);

        UiKit.Term(grid, "threat", ThreatName(offer.Threat), Mark.Blade, ThreatColor(offer.Threat));
        UiKit.Term(
            grid,
            "reward",
            offer.IsStanding
                ? $"{offer.PromisedReward} gold — {offer.FullReward} on the day it was posted"
                : $"{offer.PromisedReward} gold",
            Mark.Coin,
            offer.IsStanding ? PendingColor : GoodColor);

        if (Words.Ground(offer.Field) is string ground)
        {
            UiKit.Term(grid, "ground", $"{ground}: {Words.GroundClause(offer.Field)}", Mark.None, PendingColor, wrap: true);
        }

        Resources draw = _dojo.DailyDraw();
        UiKit.Term(grid, "setting out", $"one day · {DrawText(draw)}", Mark.Grain);

        UiKit.Term(
            grid,
            "party",
            offer.RequiredPartySize is int size ? $"exactly {size}" : $"at most {offer.MaxPartySize}",
            Mark.Person);

        UiKit.Term(
            grid,
            "stands",
            offer.Stands,
            Mark.None,
            offer.LastDay ? WarningColor : MutedColor);
    }

    /// <summary>What one day takes off the store, as a single line.</summary>
    private static string DrawText(Resources draw)
    {
        List<string> parts = [];
        if (draw.Gold > 0)
        {
            parts.Add($"{draw.Gold} gold");
        }

        if (draw.Food > 0)
        {
            parts.Add($"{draw.Food} food");
        }

        if (draw.Water > 0)
        {
            parts.Add($"{draw.Water} water");
        }

        return parts.Count == 0 ? "the store is not drawn" : string.Join(", ", parts);
    }

    private static Color ThreatColor(ThreatBand threat) => threat switch
    {
        ThreatBand.Faint => GoodColor,
        ThreatBand.Rising => InkColor,
        ThreatBand.Heavy => PendingColor,
        _ => WarningColor,
    };

    /// <summary>Prints what the diviner's hut could read off the chosen posting.</summary>
    /// <remarks>
    /// The label is emptied and hidden when there is no hut: a dojo that has not bought the reading
    /// must not see an empty panel where the numbers would be, or the screen would be advertising what
    /// it is withholding.
    /// </remarks>
    private void ShowReading(IReadOnlyList<EnemyLine> lines)
    {
        _readingLabel.Visible = lines.Count > 0;
        _readingLabel.Text = OfferModel.Road(lines);
        _numbersWait = lines.Any(line => line.Stats is not null);
    }

    /// <summary>The three parties, what they are worth today, and the gift button.</summary>
    /// <remarks>
    /// A gift is the only thing on this screen that buys a relationship with gold rather than with
    /// work, and each one is worth less than the last — so the button says the price and the panel
    /// says the tier, and the diminishing return is left for the player to notice.
    /// </remarks>
    private void BuildPatronRows()
    {
        Clear(_patronRows);

        foreach (PatronCard card in OfferModel.Patrons(_dojo))
        {
            VBoxContainer line = new();
            line.AddThemeConstantOverride("separation", 7);

            HBoxContainer head = new();
            head.AddThemeConstantOverride("separation", 12);
            line.AddChild(head);
            head.AddChild(new PaperPicture(new Vector2(48, 48), (pen, room) => PaperPictures.PatronMark(pen, room, card.Patron)));

            VBoxContainer told = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            told.AddThemeConstantOverride("separation", 0);
            head.AddChild(told);
            told.AddChild(UiKit.OnPaper(card.Name, UiKit.Ink, UiKit.HeadSize, display: true));
            Label name = UiKit.Body($"{OfferModel.TierName(card.Tier)} · {card.Effect}", size: UiKit.NoteSize);
            name.AddThemeColorOverride("font_color", card.Tier == StandingTier.Neutral ? MutedColor : TierColor(card.Tier));
            told.AddChild(name);

            Patron patron = card.Patron;
            Button gift = new() { Text = $"Send a gift ({card.GiftPrice})" };
            Shut(gift, card.CanGift ? null : "The purse will not cover it.");
            gift.Pressed += Guarded(_dojo, () =>
            {
                if (_dojo.SendGift(patron))
                {
                    Persist();
                }

                Refresh();
            });

            line.AddChild(gift);
            _patronRows.AddChild(line);
        }
    }

    private static Color TierColor(StandingTier tier) => tier switch
    {
        StandingTier.Hostile => WarningColor,
        StandingTier.Cold => PendingColor,
        StandingTier.Pleased or StandingTier.Loyal => GoodColor,
        _ => InkColor,
    };

    private void ShowBounty(BountyCard? card)
    {
        Clear(_bountyTerms);
        _hunted.Modulate = card is null ? Colors.Transparent : Colors.White;

        if (card is not BountyCard bounty)
        {
            _bountyLabel.Text = "No contract on the board today.";
            _bountyLabel.AddThemeColorOverride("font_color", MutedColor);
            return;
        }

        _bountyLabel.Text = bounty.Accepted
            ? $"The promise is given: {bounty.TargetName}."
            : $"{bounty.TargetName} — {bounty.Patron}";
        _bountyLabel.AddThemeColorOverride("font_color", bounty.Accepted ? PendingColor : InkColor);

        GridContainer grid = UiKit.Terms(_bountyTerms);
        UiKit.Term(grid, "issued by", bounty.Patron, Mark.None, MutedColor);
        UiKit.Term(grid, "threat", ThreatName(bounty.Threat), Mark.Blade, ThreatColor(bounty.Threat));
        UiKit.Term(grid, "reward", $"{bounty.Reward} gold", Mark.Coin, GoodColor);
        UiKit.Term(
            grid,
            "the head is worth",
            $"{bounty.HonorReward:0} honour to the party that brings it",
            Mark.Person,
            GoodColor);
        UiKit.Term(
            grid,
            "time",
            bounty.DaysLeft <= 1 ? "the last day" : Words.Days(bounty.DaysLeft),
            Mark.None,
            bounty.DaysLeft <= 1 ? WarningColor : MutedColor);
        UiKit.Term(
            grid,
            "if the promise breaks",
            bounty.Accepted
                ? $"the roster loses {bounty.BrokenHonorPenalty:0} honour"
                : $"once given, {bounty.BrokenHonorPenalty:0} honour off the roster",
            Mark.None,
            WarningColor);
    }

    /// <summary>
    /// Dresses the day's three acts.
    /// </summary>
    /// <remarks>
    /// The party's own verdict is not read here any more: the men are ticked on the terms sheet, which
    /// prints the refusal beside its own act. What this screen still has to say is whether there is
    /// anybody to send at all — an act opening a sheet with an empty roster behind it is a door onto
    /// nothing.
    /// </remarks>
    private void UpdateButtons()
    {
        int fit = OfferModel.Candidates(_dojo).Count(candidate => candidate.Fit);
        BountyContract? contract = _dojo.Bounty;

        _bountyButton.Visible = contract is not null;
        _acceptButton.Visible = contract is not null;
        Shut(_acceptButton, _dojo.AcceptedBountyDay is not null ? "The promise is already given." : null);

        // Everything here that spends the day waits while the chat is voting on a man.
        string? waits = Waits?.Invoke();
        _endVoteButton.Visible = waits is not null;
        Shut(_restButton, waits);

        if (waits is not null)
        {
            _verdictLabel.Text = waits;
            _verdictLabel.AddThemeColorOverride("font_color", WarningColor);
            UiKit.Refused(_sendButton, Chalk, waits);
            Shut(_bountyButton, waits);
            return;
        }

        // A blocked act is never hidden and never brick: it stays where the act will be, pressed into
        // the paper, with the line beside it saying what refuses it (design canvas → 7a).
        if (fit == 0)
        {
            _verdictLabel.Text = "Nobody in the yard can walk out today.";
            _verdictLabel.AddThemeColorOverride("font_color", WarningColor);
            UiKit.Refused(_sendButton, Chalk, "Nobody is fit for the road.");
            Shut(_bountyButton, "Nobody is fit for the road.");
            return;
        }

        Shut(_bountyButton, null);
        _verdictLabel.AddThemeColorOverride("font_color", MutedColor);

        if (_choice.Of(_dojo) is null)
        {
            _verdictLabel.Text = "The board is bare until the morning.";
            UiKit.Refused(_sendButton, Chalk, NoWork);
            return;
        }

        _verdictLabel.Text = _numbersWait
            ? "Nobody leaves yet: the terms sheet opens first, with the numbers."
            : "Nobody leaves yet: the terms sheet opens first.";
        Shut(UiKit.Act(_sendButton), null);
    }

    /// <summary>Opens the terms; the men are ticked there and the sending is what accepting does.</summary>
    private void SendToOffer()
    {
        // Taken once, here: the sheet's terms, the fight and its books are all this one posting's.
        if (_choice.Of(_dojo) is not EncounterOffer offer)
        {
            return;
        }

        ReadTerms(offer, null, chosen =>
        {
            if (!OfferModel.Judge(_dojo, offer, chosen).CanSend)
            {
                return;
            }

            Send(DepartureKind.Board, offer.Day, chosen);
        });
    }

    private void SendToBounty()
    {
        if (_dojo.Bounty is not BountyContract contract)
        {
            return;
        }

        ReadTerms(null, contract, chosen =>
        {
            if (!OfferModel.JudgeBounty(_dojo, contract, chosen).CanSend)
            {
                return;
            }

            Send(DepartureKind.Bounty, contract.PostedDay, chosen);
        });
    }

    /// <summary>The ticked men walk out of the gate.</summary>
    private void Send(DepartureKind kind, int posted, IReadOnlyList<WarriorId> chosen)
    {
        IReadOnlyList<WarriorId> party = [.. OfferModel.Party(_dojo, chosen).Select(entry => entry.Id)];
        if (RoadFight.Of(_dojo, new Departure(kind, posted, party, BattleSeed(), [])) is RoadFight bout)
        {
            Fight(bout);
        }
    }

    /// <summary>
    /// Opens the terms over the day: the men are ticked there, and sending is what accepting them does.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The sheet is opened over this screen rather than handed to the hub, because refusing must leave
    /// the day exactly as it was — the ticked men included, which a screen the hub closed and rebuilt
    /// would lose.
    /// </para>
    /// <para>
    /// The clock is held for as long as the sheet stands: a party half chosen is a decision half made,
    /// and the morning must not arrive on top of it (build step 8).
    /// </para>
    /// </remarks>
    /// <param name="posting">The job off the board, or <c>null</c> for a contract.</param>
    /// <param name="contract">The promise being kept, or <c>null</c> for a job off the board.</param>
    /// <param name="send">What accepting the terms does, with the men ticked on the sheet.</param>
    private void ReadTerms(
        EncounterOffer? posting,
        BountyContract? contract,
        Action<IReadOnlyList<WarriorId>> send)
    {
        if (_terms is not null)
        {
            return;
        }

        SortieScreen terms = new()
        {
            Dojo = _dojo,
            Posting = posting,
            Contract = contract,
            Chosen = [.. _party],
            Layer = 4,
        };

        terms.Refused = Remember;
        terms.Accepted = chosen =>
        {
            Remember(chosen);
            send(chosen);
        };

        _terms = terms;
        Clock?.Hold(PartyHold);
        AddChild(terms);
    }

    /// <summary>Closes the sheet and keeps the men it was left holding.</summary>
    private void Remember(IReadOnlyList<WarriorId> chosen)
    {
        _party.Clear();
        _party.UnionWith(chosen);
        Clock?.Release(PartyHold);

        if (_terms is not null)
        {
            RemoveChild(_terms);
            _terms.QueueFree();
            _terms = null;
        }

        UpdateButtons();
    }

    /// <summary>
    /// Lets the fight be watched; if there is nobody to watch it, resolves it here.
    /// </summary>
    /// <remarks>
    /// In a watched fight this screen closes and the report is printed on the screen returning from the
    /// arena; that is why the callback that closes the books <b>does not touch this node</b>, it only
    /// produces text.
    /// </remarks>
    private void Fight(RoadFight bout)
    {
        if (Watcher?.Invoke(bout) == true)
        {
            return;
        }

        Tell(bout.Settle(bout.Resolve(EngineFightRunner.Instance), EngineFightRunner.Instance).Text);
        AfterDay();
    }

    private void AcceptBounty()
    {
        if (_dojo.AcceptBounty() is BountyContract contract)
        {
            Tell($"The promise is given: {contract.Target.Name}, last day {contract.Deadline}.");
            Persist();
        }

        Refresh();
    }

    private void Rest()
    {
        DayReport report = _dojo.Decline();
        Tell($"The day passed in the dojo.\n{DayText(report)}");

        // The clock did not turn this day, the button did: the next morning starts at the morning
        // rather than at whatever fraction of the skipped day was left on it.
        Clock?.Restart();
        AfterDay();
    }

    /// <summary>
    /// Lets the clock go as the screen is taken down.
    /// </summary>
    /// <remarks>
    /// The party hold outlives this node otherwise: the screen is freed on a tab change and when the
    /// arena opens, and a hold nobody owns any more would stop the season for the rest of the run.
    /// </remarks>
    public override void _ExitTree() => Clock?.Release(PartyHold);

    /// <summary>Prints a day the clock closed while the player was standing on this screen.</summary>
    /// <remarks>
    /// The hub is the side that turns those days — this screen only shows what they said. An empty
    /// text is ignored so that a quiet frame does not wipe the report the player is reading.
    /// </remarks>
    public void Note(string text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            Tell(text);
        }
    }

    /// <summary>Writes the line under the board; with nothing to say it takes no room.</summary>
    private void Tell(string text)
    {
        _log.Text = text;
        _log.Visible = text.Length > 0;
    }

    private void AfterDay()
    {
        _party.Clear();
        Clock?.Release(PartyHold);
        Persist();
        Refresh();
    }

    /// <summary>
    /// The expedition's stream — derived from the day and the seed.
    /// </summary>
    /// <remarks>
    /// So that the same save gives the same fight on the same day, it is the <b>day</b> that is mixed in
    /// rather than the clock: a random seed would open the door to "load the save and reroll the
    /// fight".
    /// </remarks>
    private ulong BattleSeed() => _dojo.Seed ^ ((ulong)_dojo.Day * 0x9E3779B97F4A7C15);

    /// <summary>
    /// The day's own news.
    /// </summary>
    /// <remarks>
    /// The text itself lives in <see cref="DayLog"/>: with the clock running, days also turn while the
    /// player is standing on another screen, and the hub prints those. One formatter, so a day reads
    /// the same wherever it was spent.
    /// </remarks>
    private static string DayText(DayReport report) => DayLog.Line(report);

    private static string ThreatName(ThreatBand threat) => threat switch
    {
        ThreatBand.Faint => "patrol work",
        ThreatBand.Rising => "an ordinary day",
        ThreatBand.Heavy => "the roster should prepare",
        _ => "a high risk of death",
    };
}
