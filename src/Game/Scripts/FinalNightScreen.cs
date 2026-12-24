using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Game.Combat;
using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>
/// The last night: one bout at a time, the party chosen again for each (docs/GDD.md §10).
/// </summary>
/// <remarks>
/// <para>
/// It is deliberately <b>not</b> the day screen with a different label. There is no offer to decline,
/// no contract, no market and no day to close — the only decision the night has is <b>who goes out
/// next</b>, and the screen is that decision and its price: every man is listed with what is left of
/// him, because nothing heals between the bouts.
/// </para>
/// <para>
/// Like the day screen it hands the fight to <see cref="Watcher"/> and lets <see cref="FinalNight"/>
/// close the books. The accounting is not repeated here.
/// </para>
/// </remarks>
public sealed partial class FinalNightScreen : DojoScreen
{
    /// <inheritdoc/>
    /// <remarks>The last night is the ground itself; there is nowhere to go back to until it is decided.</remarks>
    protected override bool TakesTheStage => true;

    private readonly HashSet<WarriorId> _party = [];
    private readonly FinalNight _night = new(fighter: EngineFightRunner.Instance);

    private DojoState _dojo = null!;
    private Label _boutLabel = null!;
    private GridContainer _partyList = null!;
    private Label _verdictLabel = null!;
    private Button _sendButton = null!;
    private Label _log = null!;
    private Label _headline = null!;
    private Label _stake = null!;
    private PaperPicture _lanterns = null!;
    private int _bout = 1;
    private int _bouts = 5;

    /// <summary>The side that lets the bout be watched; <c>null</c> resolves it in the background.</summary>
    public Func<PendingBattle, bool>? Watcher { get; set; }

    /// <summary>The report to print when coming back from the arena.</summary>
    public string? Report { get; set; }

    /// <summary>Called when the night ends, whichever way it ends.</summary>
    public Action? Ended { get; set; }

    public override void Build(DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        _dojo = dojo;

        VBoxContainer page = BuildPage(
            "the last night",
            "Bouts one after another, and the only decision left is who goes out for each. "
            + "Nothing heals in between and there is no way back to the dojo.");

        // The large letters: all six men have to be in sight at once, so everything round them gives a little.
        bool tight = GameSettings.LargeText;
        if (tight)
        {
            page.AddThemeConstantOverride("separation", 8);
        }

        // The night is framed as the last thing the term does, so it is announced rather than listed:
        // an eyebrow, one line the size of a headline, and then the business (design canvas → 6g).
        HBoxContainer called = new();
        called.AddThemeConstantOverride("separation", 30);
        page.AddChild(called);

        VBoxContainer said = new()
        {
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        said.AddThemeConstantOverride("separation", tight ? 0 : 8);
        called.AddChild(said);
        said.AddChild(UiKit.SectionLabel("The final night · the last seat", onNight: true));

        _headline = UiKit.OnNight(string.Empty, UiKit.PaperInk, UiKit.DisplaySize, display: true);
        _headline.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        said.AddChild(_headline);

        _stake = UiKit.Body(string.Empty, UiKit.NightMuted, UiKit.NoteSize + 1);
        said.AddChild(_stake);

        // The bell, and a lantern to every bout: how far the night has gone, before a word of it is read.
        _lanterns = new PaperPicture(new Vector2(560, tight ? 104 : 142), (pen, room) =>
            PaperPictures.BellAndLanterns(pen, room, _bout, _bouts));
        called.AddChild(_lanterns);

        VBoxContainer bout = UiKit.Section(page, "The bout in front of you");
        _boutLabel = UiKit.Body();
        bout.AddChild(_boutLabel);

        VBoxContainer bell = UiKit.Section(page, "Who answers the bell", fill: true);

        ScrollContainer scroll = new()
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            CustomMinimumSize = new Vector2(0, 150),
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
        };
        bell.AddChild(scroll);

        MarginContainer room = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        room.AddThemeConstantOverride("margin_right", 10);
        scroll.AddChild(room);
        PaperFold.On(scroll, UiKit.Surface);

        _partyList = new GridContainer { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _partyList.AddThemeConstantOverride("h_separation", 16);
        _partyList.AddThemeConstantOverride("v_separation", tight ? 4 : 8);
        room.AddChild(_partyList);

        VBoxContainer orders = UiKit.Section(page, tight ? null : "Orders", UiKit.Leaf(strip: UiKit.Indigo));

        _verdictLabel = UiKit.Body();
        _verdictLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _verdictLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;

        _sendButton = UiKit.Act(new Button
        {
            Text = "Let them walk out",
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin,
        });
        _sendButton.Pressed += Guarded(_dojo, Send);
        HBoxContainer order = new();
        order.AddThemeConstantOverride("separation", 22);
        orders.AddChild(order);
        order.AddChild(_sendButton);
        order.AddChild(_verdictLabel);

        _log = UiKit.Note(Report ?? string.Empty);

        // An empty line under the order is a man fewer in sight above it.
        _log.Visible = _log.Text.Length > 0;
        orders.AddChild(_log);

        Refresh();
    }

    /// <summary>Reprints the bout, the men and the button.</summary>
    public override void Refresh()
    {
        if (SeasonModel.DescribeNight(_dojo) is not FinalNightCard card)
        {
            Ended?.Invoke();
            return;
        }

        (_bout, _bouts) = (card.Round, card.Rounds);
        _lanterns.QueueRedraw();

        _boutLabel.Text = string.Join(
            '\n',
            $"Bout {card.Round} of {card.Rounds}  ·  {card.Sighting}",
            card.Last
                ? "The man himself. Nothing is healed, nothing is held back."
                : "Nothing heals between the bouts. A party of at most "
                  + $"{card.MaxPartySize}; withdrawing loses the night.");
        _boutLabel.AddThemeColorOverride("font_color", card.Last ? WarningColor : InkColor);

        _headline.Text = card.Last
            ? $"{_dojo.Name} against the man himself"
            : $"{_dojo.Name} against {card.Sighting}";

        _stake.Text = "The winner's school keeps the province's first seat for the next term."
            + (card.Last ? " Nothing comes after this fight." : string.Empty);

        BuildPartyList();
        UpdateButton();
    }

    private void BuildPartyList()
    {
        Clear(_partyList);
        IReadOnlyList<NightCandidate> candidates = SeasonModel.Candidates(_dojo);
        int seats = SeasonModel.DescribeNight(_dojo)?.MaxPartySize ?? 0;

        // A man who can no longer stand must not stay selected: the button would be dimmed and the
        // screen would not say why.
        _party.IntersectWith(candidates.Where(c => c.CanStand).Select(c => c.Id));

        if (candidates.Count == 0)
        {
            _partyList.AddChild(UiKit.Body("There is nobody left to send.", UiKit.Warning));
            return;
        }

        foreach (NightCandidate candidate in candidates)
        {
            // The card the terms sheet prints a man on, and the same rule about it: ticked, he is raised
            // and inked; with the seats full, the rest are shut and say so.
            bool ticked = _party.Contains(candidate.Id);
            bool full = !ticked && _party.Count >= seats;
            Button box = UiKit.UnitButton(
                candidate.Name,
                candidate.CanStand ? $"power {candidate.Score:0}" : string.Empty,
                candidate.CanStand ? candidate.HealthShare : 0,
                !candidate.CanStand
                    ? "cannot be carried to the field"
                    : (ticked ? "going" : full ? "the seats are full" : "can stand")
                      + (candidate.WoundDays > 0 ? $"  ·  hurt, {candidate.HealthShare * 100:0}% of him left" : "  ·  whole"),
                bar: candidate.WoundDays > 0 ? UiKit.Warning : UiKit.Good,
                ours: ticked,
                selected: ticked,
                nameColor: candidate.CanStand && !full ? null : UiKit.Muted,
                alive: candidate.CanStand,
                face: candidate.Face);
            box.Disabled = !candidate.CanStand || full;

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

                BuildPartyList();
                UpdateButton();
            };

            _partyList.AddChild(box);
        }
    }

    private void UpdateButton()
    {
        NightVerdict verdict = SeasonModel.Judge(_dojo, [.. _party]);

        _sendButton.Disabled = !verdict.CanSend;
        _verdictLabel.Text = verdict.Refusal is FinalRefusal refusal
            ? RefusalText(refusal)
            : $"{verdict.Size} take the field.";
        _verdictLabel.AddThemeColorOverride(
            "font_color",
            verdict.CanSend ? GoodColor : WarningColor);
    }

    private void Send()
    {
        List<WarriorId> chosen = [.. _party];
        if (!SeasonModel.Judge(_dojo, chosen).CanSend)
        {
            return;
        }

        DojoState dojo = _dojo;
        List<RosterEntry> party = [.. SeasonModel.Party(dojo, chosen)];
        int round = dojo.Season.FinalRound;
        BattleSetup setup = FinalNight.Prepare(dojo, party, collectEvents: true);

        ulong seed = BoutSeed(round);

        Fight(new PendingBattle(
            setup,
            seed,
            battle => Describe(_night.Settle(dojo, setup, battle, seed), dojo),
            [.. party.Select(entry => entry.Id)]));
    }

    private void Fight(PendingBattle bout)
    {
        if (Watcher?.Invoke(bout) == true)
        {
            return;
        }

        _log.Text = bout.Settle(EngineFightRunner.Instance.Fight(bout.Setup, new SeededRandom(bout.Seed))).Text;
        _party.Clear();
        Persist();
        Refresh();
    }

    /// <summary>The bout that has been fought. No day closes on it, so what a man is hurt he stays hurt.</summary>
    private static Homecoming Describe(FinalRoundResult result, DojoState dojo)
    {
        IReadOnlyList<HomecomingMan> men = Homecoming.MenOf(dojo, result.Aftermath, ofTheNight: true);

        List<string> told = [];

        if (result.Phase == SeasonPhase.Triumph)
        {
            told.Add("Five bouts, one night. The licensing of the province is yours.");
        }
        else if (result.Phase == SeasonPhase.FinalNight && men.Any(man => man.DaysLeft > 0))
        {
            told.Add("Nothing heals before the next bout. Whoever is hurt goes into it hurt.");
        }

        return new Homecoming(
            result.Won
                ? $"Bout {result.Round} is won"
                : result.Battle.PlayerYielded
                    ? $"Bout {result.Round} is yielded, and the night is over"
                    : $"Bout {result.Round} is lost, and the night is over",
            men,
            told);
    }

    /// <summary>
    /// The bout's stream — the seed, the day and the bout number.
    /// </summary>
    /// <remarks>
    /// The bout number goes in because the night burns no day: without it the five bouts would all be
    /// the same fight, and reloading between them would reroll nothing.
    /// </remarks>
    private ulong BoutSeed(int round) =>
        _dojo.Seed ^ ((ulong)(_dojo.Day + round) * 0x9E3779B97F4A7C15);

    private static string RefusalText(FinalRefusal refusal) => refusal switch
    {
        FinalRefusal.EmptyParty => "Nobody selected.",
        FinalRefusal.WrongPartySize => "Too many for one bout.",
        FinalRefusal.Unfit => "One of those selected cannot answer the bell.",
        FinalRefusal.NightNotOpen => "The night is not open.",
        _ => "One of those selected is not on the roster.",
    };
}
