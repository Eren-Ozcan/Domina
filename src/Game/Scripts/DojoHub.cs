using Domina.Chat;
using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Dojo.Save;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Game.Combat;
using Domina.Presentation;
using Domina.Presentation.Text;
using Godot;

namespace Domina.Game;

/// <summary>The screens the hub can open.</summary>
public enum DojoTab
{
    /// <summary>The day's offer, the contract and the party.</summary>
    Day,

    /// <summary>The roster.</summary>
    Roster,

    /// <summary>The slave market.</summary>
    Market,

    /// <summary>The school tree.</summary>
    School,

    /// <summary>The quartermaster's counter — armour, repairs, the forge and the throwing slot.</summary>
    Armoury,

    /// <summary>The province board — a picture of the season, with nothing to press.</summary>
    Province,

    /// <summary>The hut: the infirmary, and the tribunal on the night a man is called.</summary>
    Hut,
}

/// <summary>
/// The root that navigates the dojo's four screens over a single <see cref="DojoState"/>.
/// </summary>
/// <remarks>
/// <para>
/// The dojo is built <b>once</b> and all four screens see the same object: a warrior bought at the
/// market must appear on the roster screen, and a facility bought at the school in the day's books,
/// immediately. If every screen carried its own copy, the day loop would drift apart in four places.
/// </para>
/// <para>
/// When the screen changes the new one is built from scratch and the old one deleted: because every
/// screen reads on opening (a screen hidden and shown again would print the old day), this is the
/// cheapest correct behaviour.
/// </para>
/// <para>
/// When an expedition goes out, <see cref="BattleArena"/> takes the screens' place: the fight is
/// watched, when it ends the expedition layer closes the books and the day screen comes back with the
/// report. The arena knows nothing of the dojo — it takes a prepared fight and gives a raw result.
/// veriyor.
/// </para>
/// <para>
/// The dojo comes from <see cref="TitleScreen"/>: it is either loaded from <see cref="SaveSlot"/> or
/// <see cref="NewGame.Create"/> builds a new expedition. None of the screens knows which; they all
/// take a ready dojo.
/// </para>
/// <para>
/// <b>Only the hub writes the save</b>: the screens say they changed the dojo with
/// <see cref="DojoScreen.Changed"/>, and the only place that knows the file is here. Writing happens
/// on every change — a 60-day expedition is not played in one session and the game can be closed in
/// the middle of a day.
/// </para>
/// </remarks>
public sealed partial class DojoHub : Node
{
    /// <summary>The clock's hold while a fight is being watched.</summary>
    private const string ArenaHold = "arena";

    /// <summary>The clock's hold while the window is not the one being looked at.</summary>
    private const string FocusHold = "focus";

    /// <summary>The clock's hold while the yard is introducing itself on the first day of a term.</summary>
    private const string IntroductionHold = "introduction";

    /// <summary>The clock's hold while somebody stands in the gateway and his sheet is open.</summary>
    private const string GateHold = "gate";

    /// <summary>The clock's hold while the chat votes on the man before the tribunal.</summary>
    private const string VoteHold = "vote";

    /// <summary>The speed control, in the order it is printed.</summary>
    private static readonly (string Text, ClockSpeed Speed)[] Speeds =
    [
        ("||", ClockSpeed.Paused),
        ("1x", ClockSpeed.Normal),
        ("2x", ClockSpeed.Fast),
        ("4x", ClockSpeed.Fastest),
    ];

    private DojoState? _dojo;
    private TitleScreen? _title;
    private DojoScreen? _screen;
    private ItemArtWarm? _warm;
    private NewTermScreen? _opening;
    private SavesScreen? _saves;
    private GateScreen? _gate;

    /// <summary>
    /// The viewers asking to be let into the yard.
    /// </summary>
    /// <remarks>
    /// It lives for the term: one man per viewer per term is the rule, and a gate rebuilt on a screen
    /// change, or on leaving for the title and coming back, would hand the same viewer a second man
    /// (design canvas → 9b).
    /// </remarks>
    private ViewerGate _viewers = new();

    /// <summary>The term <see cref="_viewers"/> and <see cref="_calls"/> belong to.</summary>
    private (int Slot, ulong Seed)? _viewersOf;

    /// <summary>When the next viewer may come to the gate.</summary>
    private readonly GateCalendar _calls = new();

    /// <summary>The day the player left the man at the gate standing; he is not asked about him again on it.</summary>
    private int? _leftWaitingOn;

    /// <summary>The man the open gate sheet is about.</summary>
    private GateArrival? _atTheGate;

    /// <summary>
    /// Makes the source of a channel's chat; <c>null</c> is Twitch. A bench sets it before the hub enters the
    /// tree, and nothing else does.
    /// </summary>
    public Func<string, IChatSource>? ChatSource { get; init; }

    /// <summary>
    /// The chat, for as long as the game is open: a viewer's <c>!no</c> has to outlive the term.
    /// </summary>
    private ChatSession _chat = null!;

    /// <summary>What the chat was last connected with, so that turning the letters up does not reconnect it.</summary>
    private ChatSettings _chatSet = ChatSettings.Off;

    /// <summary>The blocked names the chat last took, so that no other setting makes it look the men over again.</summary>
    private IReadOnlyList<string> _blocked = [];

    /// <summary>The least time between two saves made only because voices or Bits came in, in seconds.</summary>
    private const double ChatSavedEvery = 5;

    private double _chatSavedAt = double.NegativeInfinity;
    private bool _chatUnsaved;

    private readonly ChatStanding _standing = new();
    private readonly ChatTidings _tidings = new();
    private double _slipUntil;
    private Label? _chatLabel;

    /// <summary>What the crowd put into the books of the fight just over; <c>null</c> if it put nothing.</summary>
    private CrowdSaid? _crowd;
    private PauseScreen? _stopped;
    private AftermathScreen? _aftermath;
    private SettingsScreen? _settings;

    /// <summary>The language what is on screen is written in, so that no other setting writes it over again.</summary>
    private Language _writtenIn;

    private YardScreen? _yard;
    private CanvasLayer? _strip;
    private Node2D? _arena;
    private CanvasLayer? _arenaChrome;
    private DojoTab _tab = DojoTab.Day;
    private string? _report;

    /// <summary>What the fight that has just ended came to, until the sheet it is printed on opens.</summary>
    private Homecoming? _home;

    /// <summary>Is the fight on the field, or the one just over, a bout of the last night?</summary>
    private bool _boutOfTheNight;

    /// <summary>
    /// The men the last fight went out with; the sheet they walk back into prints them.
    /// </summary>
    /// <remarks>
    /// It is kept beside the report and cleared with it: both belong to one expedition, and a party
    /// left over from yesterday's fight would be printed under today's report as though those were the
    /// men who had just come home.
    /// </remarks>
    private IReadOnlyList<WarriorId> _party = [];

    /// <summary>
    /// The season's clock. It belongs to the hub because the hub is the only node that outlives a
    /// screen change: a clock owned by a screen would restart every time the player looked at the
    /// market (build step 8).
    /// </summary>
    private readonly DayClock _clock = new();

    /// <summary>
    /// The session-length measurement: real seconds per dojo day, written to
    /// <c>user://playtime{slot}.csv</c> (docs/ROADMAP.md → "The session length, measured now").
    /// </summary>
    private readonly PlayTimeLedger _playTime = new();

    /// <summary>Feeds the ledger one frame and writes the day it closes, if any.</summary>
    private void BookPlayTime(DojoState dojo, double delta)
    {
        PlayBucket bucket = PlayTimeLedger.Classify(
            _clock,
            inArena: _arena is not null,
            seasonRunning: dojo.Season.Phase == SeasonPhase.Running);

        WritePlayDay(_playTime.Record(dojo.Day, delta, bucket));
    }

    /// <summary>Appends a closed day to the slot's ledger file. A failed write never stops the game.</summary>
    private static void WritePlayDay(PlayDay? day)
    {
        if (day is null)
        {
            return;
        }

        try
        {
            string path = ProjectSettings.GlobalizePath($"user://playtime{SaveSlot.Current}.csv");
            bool fresh = !System.IO.File.Exists(path);
            string line = PlayTimeLedger.CsvLine(day, DateTime.UtcNow, SaveSlot.Current);
            System.IO.File.AppendAllText(
                path,
                (fresh ? PlayTimeLedger.CsvHeader + "\n" : string.Empty) + line + "\n");
        }
        catch (System.IO.IOException failed)
        {
            GD.PushWarning($"The play-time ledger could not be written: {failed.Message}");
        }
        catch (UnauthorizedAccessException failed)
        {
            GD.PushWarning($"The play-time ledger could not be written: {failed.Message}");
        }
    }

    /// <summary>
    /// The paper the world is printed on: grain, inked edges and the hour's wash.
    /// </summary>
    /// <remarks>
    /// It belongs to the hub for the same reason the clock does — it outlives every screen change, and
    /// one rebuilt per screen would regenerate its noise field each time the player opened the market.
    /// </remarks>
    private PaperOverlay? _paper;

    /// <summary>What the strip keeps clear on either side.</summary>
    private const int StripMargin = 96;
    private const int StripGap = 26;

    private Control? _stripPage;
    private HBoxContainer? _stripRow;
    private Control? _hourRun;

    /// <summary>The underline of each speed on the strip.</summary>
    private readonly List<(ColorRect Mark, ClockSpeed Speed)> _speedMarks = [];
    private Label? _hourLabel;

    public override void _Ready()
    {
        GameSettings.Load();
        _writtenIn = GameSettings.Language;
        GameSettings.Apply(GetTree().Root);
        _chat = new ChatSession(ChatSource, printable: ChatLetters.Print);
        ApplyChat();
        ApplyPaper();
        ShowTitle(null);
    }

    /// <summary>The game is closing; the connection closes behind it.</summary>
    public override void _ExitTree() => _chat.Dispose();

    /// <summary>
    /// Writes what is on screen over again when the settings speak another language than it is written in.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The settings open from the title and from the acts beside the stopped yard and from nowhere else, so no sheet
    /// of the dojo and no fight is ever under them. Each screen keeps its page and writes on it again: nothing is
    /// closed, so the clock, its holds, the vote and the pile of sheets never hear of it.
    /// </para>
    /// <para>
    /// The report of a fight can lie under the stopped yard's acts. It stays as it was written, as a slip does: its
    /// sentences were made when the books were closed.
    /// </para>
    /// </remarks>
    private void ApplyLanguage()
    {
        if (_writtenIn == GameSettings.Language)
        {
            return;
        }

        _writtenIn = GameSettings.Language;
        RefreshStrip();

        if (_yard is YardScreen yard && IsInstanceValid(yard))
        {
            yard.Rewrite();
        }

        _title?.Rewrite();
        _stopped?.Rewrite();
        _settings?.Rewrite();
    }

    /// <summary>Connects the chat, or lets it go, when the settings say something else than they did.</summary>
    private void ApplyChat()
    {
        if (_chatSet != GameSettings.Chat)
        {
            _chatSet = GameSettings.Chat;
            _chat.Connect(_chatSet);
        }

        _chat.Commands = GameSettings.Commands;

        if (!_blocked.SequenceEqual(GameSettings.BlockedNames))
        {
            _blocked = GameSettings.BlockedNames;
            int renamed = _chat.Block(_blocked);

            if (renamed > 0)
            {
                NamesTaken(HubText.BlockedNameWasOn.With(("n", renamed)));
            }
        }
    }

    /// <summary>
    /// A viewer's name was taken off a man. Whatever the yard still has lying about with the name on it goes too.
    /// </summary>
    private void NamesTaken(string line)
    {
        CloseGate();
        _tidings.Forget();
        _report = null;
        Save();
        RefreshYardMen();

        if (_yard is YardScreen yard && IsInstanceValid(yard))
        {
            yard.PostChat(null);
            yard.ClearNotices();
            yard.Post(HubText.NameTakenOff.ToString(), line, HubText.Now.ToString());
        }

        _screen?.Refresh();
    }

    /// <summary>Strikes the viewer's name a man goes by.</summary>
    private string? StrikeName(WarriorId man)
    {
        string? now = _chat.StrikeName(man);

        if (now is not null)
        {
            NamesTaken(HubText.ManGoesBy.With(("name", now)));
        }

        return now;
    }

    /// <summary>The player ends the chat's vote: from the yard, from the board or from the hut.</summary>
    private void EndTheVote()
    {
        if (_chat.EndVote())
        {
            KeepVoices(now: true);
        }
    }

    /// <summary>
    /// Writes what the chat has put into the term since it was last written, a few seconds apart at most.
    /// </summary>
    /// <remarks>
    /// Nothing else writes the file while a vote is open: the day stands, and the player only listens. Without this
    /// the voices of a whole vote would be lost with a power cut. The strip is not printed again for it, which
    /// would take the hand off its buttons.
    /// </remarks>
    private void KeepVoices(bool now = false)
    {
        double time = Time.GetTicksMsec() / 1000.0;

        if (_dojo is DojoState dojo && _arena is null && _aftermath is null
            && (now || (_chatUnsaved && time - _chatSavedAt >= ChatSavedEvery)))
        {
            _chatUnsaved = false;
            _chatSavedAt = time;
            WriteTerm(dojo);
        }
    }

    /// <summary>
    /// Carries what the chat said into the dojo and onto the screen. Every frame, whatever is open and whether
    /// or not the clock runs.
    /// </summary>
    private void HearChat()
    {
        IReadOnlyList<ChatOutcome> said = _chat.Process(DateTimeOffset.UtcNow);
        double now = Time.GetTicksMsec() / 1000.0;

        if (said.Count > 0 && _dojo is DojoState dojo)
        {
            _tidings.Hear(said, id => dojo.Roster.Find(id)?.Name, now);

            _chatUnsaved |= said.Any(outcome => outcome is SeppukuVoteCounted or GoalRaised);
        }

        AskTheChat();
        KeepVoices();

        if (_chatLabel is Label label && IsInstanceValid(label))
        {
            ChatMark? mark = MarkChat();

            // In the yard the vote has a slip of its own under the strip, with the same count on it.
            label.Text = _chat.Vote is ChatVote vote
                ? InTheYard ? string.Empty : VoteThatFits(label, vote)
                : mark?.Text ?? string.Empty;
            label.AddThemeColorOverride(
                "font_color", _chat.Vote is not null ? UiKit.PaperInk : UiKit.ChatColour(mark?.Mood));
        }

        if (_yard is YardScreen yard && IsInstanceValid(yard))
        {
            yard.ShowVote(_chat.Vote, lost: _chat.State != ChatConnectionState.Connected);
            yard.ShowGoal(_dojo is DojoState home
                ? GoalModel.Describe(_chat.Goal, home.Day, home.HasRoomForAnother)
                : null);

            if (_tidings.Next(now, seen: InTheYard && !_introducing) is ChatSlip slip)
            {
                yard.PostChat(slip);
                _slipUntil = now + ChatTidings.Stands;
            }
            else if (_slipUntil > 0 && now >= _slipUntil)
            {
                yard.PostChat(null);
                _slipUntil = 0;
            }
        }

        // He said !no while his man stood in the gateway. The goal's man stays, and the sheet opens on him again.
        if (_gate is not null && _viewers.Next() != _atTheGate)
        {
            bool stays = _atTheGate is { OfTheGoal: true };
            CloseGate();

            if (!stays)
            {
                _yard?.Post(
                    HubText.GatewayEmpty.ToString(), HubText.TookHisNameBack.ToString(), HubText.Now.ToString());
            }
        }

        ShowGateIfAnyoneIsAsking();
    }

    /// <summary>The vote for the strip, whole or as its two figures: never the first half of a sentence.</summary>
    private static string VoteThatFits(Label label, ChatVote vote)
    {
        string whole = TribunalModel.Strip(vote);
        Vector2 room = label.GetThemeFont("font").GetStringSize(whole, fontSize: label.GetThemeFontSize("font_size"));
        return room.X <= label.Size.X ? whole : TribunalModel.StripShort(vote);
    }

    /// <summary>
    /// Asks the chat about a man who is called, once the player and his stream can see that he is.
    /// </summary>
    /// <remarks>
    /// The vote has no time limit: the day stands and cannot be closed by hand until the player ends it. The yard,
    /// the board and the hut each say so and each have the act, so that a day which does not turn is never a riddle.
    /// </remarks>
    private void AskTheChat()
    {
        bool seen = _yard is not null && _arena is null && _aftermath is null && _gate is null
            && _settings is null && _stopped is null && !_introducing && _screen is not DayScreen { Deciding: true };

        if (seen && _chat.OpenVote())
        {
            KeepVoices(now: true);
        }

        bool open = _chat.Vote is not null;

        if (open == _clock.IsHeldBy(VoteHold))
        {
            if (open)
            {
                (_screen as HutScreen)?.Recount();
            }

            return;
        }

        if (open)
        {
            _clock.Hold(VoteHold);
        }
        else
        {
            _clock.Release(VoteHold);
            KeepVoices(now: true);

            if (_chat.VoteStage == ChatVoteStage.Over && _dojo is DojoState dojo)
            {
                _yard?.Post(
                    HubText.VoteOver.ToString(),
                    TribunalModel.Describe(dojo, ChatVoteStage.Over).Tally,
                    HubText.Now.ToString());
            }
        }

        if (_screen is HutScreen or DayScreen)
        {
            _screen.Refresh();
        }
    }

    private ChatMark? MarkChat() => _standing.Read(_chatSet, _chat.State, ChatStanding.Say(_chat.Problem));

    /// <summary>Is the yard what the player is looking at, with no sheet over it?</summary>
    private bool InTheYard => _dojo is not null && _yard is not null && _screen is null && _arena is null
        && _aftermath is null && _gate is null && _settings is null;

    /// <summary>Is the yard still introducing itself?</summary>
    private bool _introducing;

    /// <summary>What the guide's slip in the yard is about; it is printed again when the hand changes over.</summary>
    private GuideMoment? _guideSays;

    /// <summary>Tells the guide how the term stands, before it is asked for anything.</summary>
    private static void LookAt(DojoState? dojo) =>
        GameSettings.Guide.Today = dojo is null ? null : GuideDay.Of(dojo);

    /// <summary>The key a slip of the guide names is the one under the hand: a key's, or a pad's.</summary>
    public override void _Input(InputEvent @event)
    {
        if (GameSettings.Notice(@event))
        {
            RewordGuide();
        }
    }

    /// <summary>
    /// Opens a term: on its first morning, while the guide is on, the yard speaks before the hour may run.
    /// </summary>
    /// <remarks>
    /// A term loaded in the middle of itself says nothing — the player has been standing in this yard for weeks
    /// (design canvas → 8b).
    /// </remarks>
    private void OpenTheGuide(DojoState dojo)
    {
        LookAt(dojo);
        IReadOnlyList<GuideMoment> opening = GameSettings.Guide.Opening;

        if (opening.Count == 0 || GameSettings.Guide.Today is not GuideDay today || _yard is not YardScreen yard)
        {
            return;
        }

        _clock.Hold(IntroductionHold);
        _introducing = true;
        yard.Introduce(
            opening,
            moment => GameSettings.Line(moment, today),
            GameSettings.Told,
            () =>
            {
                _introducing = false;
                _clock.Release(IntroductionHold);
                TellTheYard();
            });
    }

    /// <summary>Lays down what the guide has to say in the yard today, if it has anything.</summary>
    private void TellTheYard()
    {
        if (_dojo is not DojoState dojo || dojo.Season.Phase != SeasonPhase.Running
            || _yard is not YardScreen yard || !IsInstanceValid(yard))
        {
            return;
        }

        LookAt(dojo);

        if (GameSettings.Guide.Due is GuideMoment moment && GameSettings.Guide.Today is GuideDay today
            && GameSettings.Tells(moment))
        {
            _guideSays = moment;
            yard.PostGuide(GuideWords.Title(moment), GameSettings.Line(moment, today));
        }
    }

    private void RewordGuide()
    {
        if (_guideSays is GuideMoment moment && GameSettings.Guide.Today is GuideDay today
            && _yard is YardScreen yard && IsInstanceValid(yard))
        {
            yard.RewordGuide(GuideWords.Title(moment), GameSettings.Line(moment, today));
        }
    }

    /// <summary>
    /// Turns real time into the dojo's days.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The whole of build step 8 lands here: the frame's delta goes into <see cref="DayClock"/>, and
    /// every day it hands back is closed by the core's own <see cref="DojoState.Decline"/>. Nothing
    /// about a day changes — what changes is that the player no longer presses a button for it.
    /// </para>
    /// <para>
    /// The flow stops for what the player has to answer (<see cref="DayInterrupt"/>) and the rest of
    /// the rollovers in that frame are dropped: a happening must not be run past by the two days that
    /// were queued behind it. The save is written on every day that turns, because a season is now
    /// spent by sitting still and the game can be closed at any second of it.
    /// </para>
    /// </remarks>
    public override void _Process(double delta)
    {
        HearChat();
        UpdateHour();

        if (_paper is PaperOverlay paper && IsInstanceValid(paper))
        {
            // The wash is the world's way of saying the clock is running, so it reads the same
            // progress the strip's hour does rather than a second clock of its own.
            paper.Hour = _clock.Progress;
        }

        if (_dojo is DojoState playing)
        {
            BookPlayTime(playing, delta);
        }

        // Neither the last night nor the closing screen has a day to spend: the season's clock stops
        // being a clock the moment the run leaves its running phase.
        if (_dojo is not DojoState dojo || _arena is not null || dojo.Season.Phase != SeasonPhase.Running)
        {
            return;
        }

        int rollovers = _clock.Advance(delta);
        if (rollovers == 0)
        {
            return;
        }

        List<string> log = [];
        bool phaseChanged = false;

        for (int i = 0; i < rollovers; i++)
        {
            DayReport report;
            try
            {
                report = dojo.Decline();
            }
            catch (Exception broken)
            {
                // A day that throws would otherwise throw again on the next frame, for ever. The clock
                // stops, the fault is written into the journal beside the moves that led to it, and the
                // file is flushed at once — the next thing to happen may be the process dying.
                dojo.RecordFault("day", broken);
                Save();
                _clock.Pause();
                log.Add(HubText.DayBroken.ToString());
                break;
            }

            log.Add(DayLog.Line(report));

            if (report.Phase != SeasonPhase.Running)
            {
                phaseChanged = true;
            }

            if (DayInterrupt.Demands(report))
            {
                // Said out loud: the player has to know the flow stopped on purpose rather than
                // wonder whether he paused it himself somewhere.
                _clock.Pause();
                log.Add(HubText.ClockStopped.ToString());
                break;
            }
        }

        Save();

        if (phaseChanged)
        {
            // The last night and the closing screen take the hub over; the days that turned into them
            // are printed on the screen that opens.
            _report = string.Join(System.Environment.NewLine, log);
            ShowYard();
            return;
        }

        _screen?.Refresh();
        RefreshStrip();
        RefreshYardMen();
        (_screen as DayScreen)?.Note(string.Join(System.Environment.NewLine, log));

        // The same lines are set down at the edge of the yard, because the player is usually standing
        // in it rather than on the board's sheet when a day turns (design canvas → 7b).
        if (_yard is YardScreen yard && IsInstanceValid(yard))
        {
            string hour = HubText.OnDay.With(("day", dojo.Day));

            foreach (string told in log)
            {
                yard.Post(HubText.DayClosed.ToString(), told, hour);
            }
        }

        // After the day's own news, or that would take it up again at once.
        TellTheYard();
    }

    /// <summary>
    /// Writes the final state as the game closes.
    /// </summary>
    /// <remarks>
    /// It is already written on every change; this is a last pass in case anything was left over.
    /// The close cannot be relied on (a crash, a power cut) — which is why it is not the only write point.
    /// </remarks>
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            Save();
            WritePlayDay(_playTime.Flush());
        }

        // A window the player has clicked away from does not spend his season. It is a hold rather
        // than a pause, so he comes back to the speed he left running (build step 8).
        if (what == NotificationApplicationFocusOut)
        {
            _clock.Hold(FocusHold);
        }

        if (what == NotificationApplicationFocusIn)
        {
            _clock.Release(FocusHold);
        }
    }

    /// <summary>Shows the title screen; an expedition starts or is loaded from here.</summary>
    private void ShowTitle(Func<string>? warning)
    {
        // Leaving a term (or switching slot) closes its open day in the ledger, so a day of another
        // slot is never booked onto it.
        WritePlayDay(_playTime.Flush());
        _chat.EndTerm();
        LookAt(null);
        _guideSays = null;
        CloseGate();
        CloseArena();
        CloseScreen();
        CloseStrip();
        CloseYard();
        CloseStopped();
        CloseSaves();

        if (_opening is not null)
        {
            RemoveChild(_opening);
            _opening.QueueFree();
            _opening = null;
        }

        TitleScreen title = new() { Warning = warning };
        title.Continued = Continue;
        title.Opening = ShowNewTerm;
        title.Settings = ShowSettings;
        title.Keeping = () => ShowSaves(choosingRoom: false);

        _title = title;
        AddChild(title);
    }

    /// <summary>
    /// The sheet of kept terms: which one to go back into, or which one to write a new term over.
    /// </summary>
    private void ShowSaves(bool choosingRoom)
    {
        CloseTitle();
        CloseSaves();

        SavesScreen saves = new() { ChoosingRoom = choosingRoom };

        saves.Closed = () =>
        {
            CloseSaves();
            ShowTitle(null);
        };

        saves.Loaded = slot =>
        {
            SaveSlot.Current = slot;
            CloseSaves();
            Continue();
        };

        saves.Freed = slot =>
        {
            SaveSlot.Current = slot;
            CloseSaves();
            ShowNewTerm();
        };

        _saves = saves;
        AddChild(saves);
    }

    private void CloseSaves()
    {
        if (_saves is not null)
        {
            RemoveChild(_saves);
            _saves.QueueFree();
            _saves = null;
        }
    }

    private void CloseTitle()
    {
        if (_title is not null)
        {
            RemoveChild(_title);
            _title.QueueFree();
            _title = null;
        }
    }

    /// <summary>
    /// The sheet a term is opened on: a name, an instructor, a province and a seed.
    /// </summary>
    /// <remarks>
    /// It takes the title's place rather than opening over it, because the title is not a place in the
    /// world and there is no ground behind it to come back to (design canvas → 6a, 6b).
    /// </remarks>
    private void ShowNewTerm()
    {
        CloseTitle();

        // A new term takes an empty slot without asking. When all of them are kept, the player is sent
        // to choose which one is written over, and that choice is a cut act (design canvas -> 6c).
        if (SaveSlot.FirstEmpty() is int free)
        {
            SaveSlot.Current = free;
        }
        else if (_saves is null)
        {
            ShowSaves(choosingRoom: true);
            return;
        }

        NewTermScreen opening = new()
        {
            Closed = () => ShowTitle(null),
        };

        opening.Opened = (name, instructor, tier, seed) =>
        {
            RemoveChild(opening);
            opening.QueueFree();
            Start(name, instructor, tier, seed);
        };

        _title = null;
        _opening = opening;
        AddChild(opening);
    }

    /// <summary>Loads the saved expedition; if it cannot be loaded the title screen stays and the reason is written.</summary>
    private void Continue()
    {
        LoadResult result = SaveSlot.Load();
        if (result.State is not DojoState dojo)
        {
            ShowTitle(() => LoadLines.Say(result.Warnings));
            return;
        }

        // Merge-on-load must not stay silent: a save that loaded incompletely says so in the day
        // screen's report, and the player sees what he lost (GDD §2).
        _report = result.Warnings.Count == 0 ? null : LoadLines.Say(result.Warnings);

        // And it goes into the journal as a fault: what a save could not carry is the kind of thing
        // that shows up as a strange run three days later, and by then nothing remembers why. The journal keeps
        // the core's English line, whatever the screen speaks.
        if (result.Warnings.Count > 0)
        {
            dojo.RecordFault("save", "the save loaded incompletely", result.Warnings.Select(lost => lost.ToString()));
        }

        // A term saved under another set of the trial's rules goes on under this build's, and its journal says from where.
        dojo.SetTrial(BalanceTrial.Played);

        Play(dojo);
    }

    /// <summary>Sets up a new expedition and writes the first day immediately.</summary>
    /// <remarks>
    /// The seed is random: the same seed gives the same offers, so every expedition takes its own seed.
    /// The seed itself goes into the save (GDD §2), so when the expedition is loaded again the same days
    /// come back.
    /// </remarks>
    private void Start(string name, string instructor, DifficultyTier tier, ulong seed)
    {
        SaveSlot.Delete();
        _report = null;
        Play(NewGame.Create(
            seed, tier: tier, dojoName: name, instructor: instructor, trial: BalanceTrial.Played));
        Save();
    }

    private void Play(DojoState dojo)
    {
        _dojo = dojo;

        // Where a fault may leave a file of its own. The core does not know Godot's user:// and must
        // not learn it, so the path is resolved here and handed in: a fight that hits the stall guard
        // writes its blow-by-blow stream next to the save and names the file on its fault line.
        dojo.DiagnosticsFolder = ProjectSettings.GlobalizePath("user://diagnostics");
        _tab = DojoTab.Day;

        if (_viewersOf != (SaveSlot.Current, dojo.Seed))
        {
            _viewersOf = (SaveSlot.Current, dojo.Seed);
            _viewers = new ViewerGate();
            _calls.Open(dojo.Day);
        }

        _leftWaitingOn = null;
        _crowd = null;
        _tidings.Forget();
        _chat.BeginTerm(dojo, _viewers);

        if (_title is not null)
        {
            RemoveChild(_title);
            _title.QueueFree();
            _title = null;
        }

        _opening = null;

        bool home = FinishTheRoad(dojo);

        // The strip first: the yard is walked together with it, and asks for it as it opens.
        BuildStrip();
        BuildYard();

        if (home)
        {
            ShowAftermath();
        }
        else
        {
            ShowYard();
        }

        if (!home)
        {
            OpenTheGuide(dojo);
        }
    }

    /// <summary>
    /// Stands the yard up. It is built once per term and outlives every sheet opened over it.
    /// </summary>
    /// <remarks>
    /// The yard is the hub and the hub is a place: rebuilding it when a sheet closes would throw away
    /// the one thing on screen the player is meant to be learning by looking at it (design canvas → 7c).
    /// </remarks>
    private void BuildYard()
    {
        CloseYard();

        // The yard is the ground and everything stands on it — including the hour's wash, which is
        // laid on layer 0 so the world takes the colour of the time of day and the sheets over it
        // never do (see PaperOverlay).
        YardScreen yard = new()
        {
            Layer = -1,
            Walked = Walk,
            Left = Stop,
            VoteEnded = EndTheVote,
            Beside = () => _stripPage,
            Skipped = SkipGuide,
        };
        _yard = yard;
        AddChild(yard);
        yard.Build();
        ApplyGuide();
        RefreshYardMen();
    }

    /// <summary>The player wants no guide: it goes now, and stays gone until he turns it on in the settings.</summary>
    private void SkipGuide()
    {
        GameSettings.Guide.Skip();
        GameSettings.Save();
        ApplyGuide();
    }

    private void ApplyGuide()
    {
        if (_yard is YardScreen yard && IsInstanceValid(yard))
        {
            yard.AlwaysNamed = GameSettings.Guide.On;
            yard.OffersToSkip = GameSettings.Guide.OffersToSkip;

            if (GameSettings.Guide.On)
            {
                RewordGuide();
            }
            else
            {
                yard.TakeUpGuide();
            }
        }
    }

    /// <summary>Walks to one of the things standing in the yard.</summary>
    private void Walk(YardPlace place) => Show(place switch
    {
        YardPlace.Rack => DojoTab.Armoury,
        YardPlace.Post => DojoTab.School,
        YardPlace.Cart => DojoTab.Market,
        YardPlace.Men => DojoTab.Roster,
        YardPlace.Gate => DojoTab.Province,
        YardPlace.Hut => DojoTab.Hut,
        _ => DojoTab.Day,
    });

    /// <summary>
    /// Closes whatever is open and leaves the player standing in the yard.
    /// </summary>
    /// <remarks>
    /// Every sheet ends here, and so does a fight: there is no screen in the game whose way out is
    /// another screen. The season is asked first, because a term that ended while a sheet was open has
    /// no yard left to come back to.
    /// </remarks>
    private void ShowYard()
    {
        CloseArena();
        CloseScreen();
        CloseStopped();
        CloseGate();

        if (_aftermath is not null)
        {
            RemoveChild(_aftermath);
            _aftermath.QueueFree();
            _aftermath = null;
        }

        if (_dojo is not DojoState dojo)
        {
            return;
        }

        if (dojo.Season.Phase == SeasonPhase.FinalNight)
        {
            ShowNight(dojo);
            return;
        }

        if (dojo.Season.IsOver)
        {
            ShowEnd(dojo);
            return;
        }

        if (_yard is null)
        {
            BuildYard();
        }

        RefreshStrip();
        RefreshYardMen();

        if (_warm is null)
        {
            _warm = new ItemArtWarm();
            AddChild(_warm);
        }

        _warm.Begin(dojo);
        TellTheYard();
    }

    /// <summary>The slip that says the term could not be written, while it lies in the yard.</summary>
    private Control? _unwritten;

    /// <summary>Writes the term, and keeps the yard's word on it true: a good write takes the slip up again.</summary>
    private bool WriteTerm(DojoState dojo)
    {
        bool written = SaveSlot.Write(dojo);

        if (_unwritten is Control said && IsInstanceValid(said) && !said.IsQueuedForDeletion())
        {
            said.GetParent()?.RemoveChild(said);
            said.QueueFree();
        }

        _unwritten = written || _yard is not YardScreen yard || !IsInstanceValid(yard)
            ? null
            : yard.Post(
                HubText.NotWritten.ToString(),
                HubText.SlotNotWritten.With(("slot", SaveSlot.Current)),
                HubText.Now.ToString());
        return written;
    }

    /// <summary>Writes the dojo as it now stands into the slot.</summary>
    /// <returns>False when the file could not be written; the yard has said so by then.</returns>
    private bool Save()
    {
        bool written = true;
        if (_dojo is DojoState dojo)
        {
            written = WriteTerm(dojo);

            // A sheet can turn the day and spend from the stores with the strip in sight above it.
            RefreshStrip();

            // A day spent from the day sheet can be the one that ends the season. The clock's rollover
            // is not what turned it, so the hub has to look: the last night and the closing screen take
            // over, rather than the sheet staying up and spending days the season no longer has. A fight's
            // own way back (the aftermath) already routes through the yard, so it is left alone.
            if (dojo.Season.Phase != SeasonPhase.Running
                && _screen is DayScreen
                && _arena is null
                && _aftermath is null)
            {
                Callable.From(ShowYard).CallDeferred();
            }
        }

        return written;
    }

    private void Show(DojoTab tab)
    {
        if (_dojo is not DojoState dojo)
        {
            return;
        }

        _tab = tab;
        CloseArena();
        CloseScreen();

        // The season decides which screen this is. Once the run is over the four tabs are meaningless —
        // there is no day to close, no market to buy from — so the hub stops offering them rather than
        // leaving the player to work out that the buttons do nothing.
        if (dojo.Season.Phase == SeasonPhase.FinalNight)
        {
            ShowNight(dojo);
            return;
        }

        if (dojo.Season.IsOver)
        {
            ShowEnd(dojo);
            return;
        }

        DojoScreen screen = tab switch
        {
            DojoTab.Roster => new RosterScreen(),
            DojoTab.Market => new MarketScreen(),
            DojoTab.School => new SchoolScreen(),
            DojoTab.Armoury => new ArmouryScreen(),
            DojoTab.Province => new ProvinceScreen(),
            DojoTab.Hut => new HutScreen
            {
                Vote = () => (_chat.VoteStage, _chat.Vote?.Ran ?? TimeSpan.Zero),
                EndsVote = EndTheVote,
            },
            _ => new DayScreen(),
        };

        screen.Clock = _clock;

        if (screen is DayScreen day)
        {
            day.Watcher = Fight;
            day.Waits = () => _chat.Vote is ChatVote vote ? TribunalModel.Waits(vote.Name) : null;
            day.EndsVote = EndTheVote;
            day.Report = _report;
            _report = null;
        }

        if (screen is MarketScreen market)
        {
            market.Named = _chat.NameRecruit;
            market.Struck = StrikeName;
        }

        if (screen is RosterScreen roster)
        {
            roster.Struck = StrikeName;
        }

        screen.Back = ShowYard;
        screen.Changed = () => Save();
        _screen = screen;
        AddChild(screen);
        LookAt(dojo);
        screen.Build(dojo);
    }

    /// <summary>The last night takes the hub over: one bout at a time until the run ends.</summary>
    private void ShowNight(DojoState dojo)
    {
        FinalNightScreen night = new()
        {
            Watcher = Fight,
            Report = _report,

            // The night has no navigation: there is nowhere else to go until it is decided.
            Changed = () => Save(),
            Ended = ShowYard,
        };

        _report = null;
        _screen = night;
        AddChild(night);
        night.Build(dojo);
    }

    /// <summary>The closing screen. The only way on from here is a new season.</summary>
    private void ShowEnd(DojoState dojo)
    {
        // The term is decided; nothing said from here on may change it.
        _chat.EndTerm();

        // The yard is learnt by now, so the guide goes with the first term that is played to its end.
        if (GameSettings.Guide.TermEnded())
        {
            GameSettings.Save();
            ApplyGuide();
        }

        SeasonEndScreen end = new()
        {
            Closed = () =>
            {
                // The finished run is not carried back into the title screen's "continue": the save is
                // cleared here, so the next start is a new season rather than a dead one reopened.
                SaveSlot.Delete();
                _dojo = null;
                ShowTitle(null);
            },
        };

        _screen = end;
        AddChild(end);
        end.Build(dojo);
    }

    /// <summary>
    /// Stops the clock and lets it run, from anywhere the clock is running at all.
    /// </summary>
    /// <remarks>
    /// The way out of a sheet is not answered here: every sheet holds the hand itself and closes itself
    /// (<see cref="SheetHold"/>), so Esc and the pad's back button never reach past the topmost one.
    /// </remarks>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (_dojo is null || _arena is not null || _settings is not null || _gate is not null
            || !@event.IsActionPressed(SheetHold.StopTheClock))
        {
            return;
        }

        _clock.Toggle();

        // Stopping the world puts the four acts in the corner of the yard; letting it run on takes
        // them away again. There is no third state and no word for either (design canvas → 6e).
        if (_clock.Speed == ClockSpeed.Paused && _screen is null)
        {
            ShowStopped();
        }
        else
        {
            CloseStopped();
        }

        GetViewport().SetInputAsHandled();
    }

    /// <summary>
    /// Esc in the yard with nothing over it stops the world: it is the key a player presses looking for
    /// the settings, and the four acts are where the settings are.
    /// </summary>
    private void Stop()
    {
        _clock.Set(ClockSpeed.Paused);
        ShowStopped();
    }

    /// <summary>
    /// The speed the strip was told to run at — and the world's four acts with it.
    /// </summary>
    /// <remarks>
    /// The bar's <c>||</c> and the space bar are the same act and must land in the same place: the
    /// button used to stop only the clock, so a player who never found the key could stop the world
    /// and still never see the four acts — which is the only way into the settings once a term is
    /// running (design canvas → 6e).
    /// </remarks>
    private void Choose(ClockSpeed speed)
    {
        _clock.Set(speed);

        if (speed == ClockSpeed.Paused && _screen is null && _gate is null)
        {
            ShowStopped();
        }
        else
        {
            CloseStopped();
        }
    }

    private void CloseScreen()
    {
        if (_screen is not null)
        {
            RemoveChild(_screen);
            _screen.QueueFree();
            _screen = null;
        }
    }

    /// <summary>
    /// Plays the prepared fight in the arena.
    /// </summary>
    /// <remarks>
    /// The screens close: the arena is a full-screen scene and the dojo interface must not sit on top of
    /// it. When the fight ends the books are closed by <see cref="RoadFight.Settle"/> (the expedition
    /// layer) and the arena only gives the raw result — the accounting is not split in two.
    /// </remarks>
    private bool Fight(RoadFight bout)
    {
        ArgumentNullException.ThrowIfNull(bout);

        CloseScreen();

        _party = bout.Party;
        _boutOfTheNight = bout.OfTheNight;

        // Written before the first blow: from here on, closing the game does not take the fight back
        // (docs/GDD.md §10, "The gate is a one-way door").
        _dojo?.Depart(bout.Departure);
        Save();

        // Every fight that is watched has a crowd: the chat's, or the game's own where nobody types.
        WatchedFight? watched = _dojo is DojoState home ? new WatchedFight(_chat, home, bout.Setup) : null;
        _crowd = null;

        BattleArena arena = new()
        {
            Bout = bout.Setup,
            Seed = unchecked((long)bout.Seed),
            LastNight = _boutOfTheNight,
            Crowd = watched is null ? null : new FightCrowd(watched.Now, MarkChat, bout.CrowdMovesFee) { CanSpeak = _chat.TakesVoices },
            Gore = GameSettings.Gore,
        };

        // When the result arrives the books close at once but the screen does not change: the player
        // must not be thrown back into the dojo before seeing the fight's last frame, he returns with his own key.
        arena.Finished += result =>
        {
            // Before the books: they are closed with what the crowd said, and the day closes with them.
            _crowd = watched?.End(result);
            _home = Settled(bout, result);
            Save();
            ShowReturnButton();
        };

        arena.Pulled += second =>
        {
            _dojo?.PressedAway(second);
            Save();
        };

        // The dojo's day does not run underneath a fight: the expedition already paid for it, and a
        // player watching the arena cannot answer anything the morning would bring (build step 8).
        _clock.Hold(ArenaHold);

        LookAt(_dojo);
        _arena = arena;
        AddChild(arena);
        if (_yard is not null)
        {
            _yard.Covered = true;
        }

        // The day's strip belongs to the yard. Over the field it covered the fight's own strip, and its
        // clock looked like four live buttons that did nothing.
        if (_strip is not null)
        {
            _strip.Visible = false;
        }

        return true;
    }

    /// <summary>Closes the books of a finished fight. Nobody is out after it, whether they closed or not.</summary>
    private Homecoming Settled(RoadFight bout, BattleResult result)
    {
        try
        {
            return bout.Settle(result, EngineFightRunner.Instance);
        }
        catch (Exception broken) when (_dojo is DojoState hurt)
        {
            // The fight is over and its result is in hand; what failed is the accounting. The run
            // is left standing and the failure is filed with the fight's own seed beside it.
            hurt.ComeHome();
            hurt.RecordFault("expedition", broken);
            return Homecoming.Only(HubText.BooksBroken.ToString());
        }
    }

    /// <summary>
    /// Fights to its end the fight the game was closed on, before the yard opens.
    /// </summary>
    /// <remarks>
    /// The chat that watched it is gone with the last run of the game, so the artificial crowd judges it.
    /// </remarks>
    /// <returns>Whether there is an aftermath to show.</returns>
    private bool FinishTheRoad(DojoState dojo)
    {
        if (dojo.Departed is not Departure left)
        {
            return false;
        }

        try
        {
            if (RoadFight.Of(dojo, left) is RoadFight bout)
            {
                WatchedFight watched = new(_chat, dojo, bout.Setup);
                BattleResult result = bout.Resolve(EngineFightRunner.Instance);

                _party = bout.Party;
                _boutOfTheNight = bout.OfTheNight;
                _crowd = watched.End(result);
                _home = Settled(bout, result).FinishedUnwatched();
                Save();
                return true;
            }

            dojo.RecordFault("save", "the fight the term was saved on could not be put together again");
        }
        catch (Exception broken)
        {
            _chat.AbandonFight();
            dojo.RecordFault("expedition", broken);
        }

        dojo.ComeHome();
        _report = string.Join('\n', new[] { _report, HubText.FightLost.ToString() }.OfType<string>());
        Save();
        return false;
    }

    /// <summary>
    /// The one act that appears when the fight ends: walk back through the gate.
    /// </summary>
    /// <remarks>
    /// The last frame of the fight is left standing behind it. A player whose man has just been killed
    /// is not thrown into the yard before he has seen it happen — he leaves the field himself.
    /// </remarks>
    private void ShowReturnButton()
    {
        CanvasLayer chrome = new() { Layer = 2 };

        // It stands where the order stood: the hand is already there, and the last lines of the fight stay
        // readable beside it.
        MarginContainer margin = new() { AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorBottom = 1, OffsetRight = 912 };
        margin.AddThemeConstantOverride("margin_bottom", 70);
        chrome.AddChild(margin);

        Button back = new()
        {
            Text = HubText.BackThroughTheGate.ToString(),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
            SizeFlagsVertical = Control.SizeFlags.ShrinkEnd,
            CustomMinimumSize = new Vector2(420, 76),
        };
        back.Pressed += ShowAftermath;
        margin.AddChild(UiKit.Act(back));
        SheetHold.On(margin);

        _arenaChrome = chrome;
        AddChild(chrome);
        back.GrabFocus();
    }

    /// <summary>
    /// The sheet the party walks back into the yard with: what the work paid and what it cost.
    /// </summary>
    /// <remarks>
    /// The report was a paragraph at the top of the day's screen, which a player reached by pressing
    /// something else first; it is the thing the fight was for, so it opens over the yard by itself
    /// (design canvas → 5d).
    /// </remarks>
    private void ShowAftermath()
    {
        CloseArena();
        CloseScreen();

        if (_home is not Homecoming told)
        {
            _party = [];
            ShowYard();
            return;
        }

        _home = null;
        IReadOnlyList<RosterRow> returned = Returned();
        _party = [];

        if (_yard is null)
        {
            BuildYard();
        }

        RefreshStrip();

        AftermathScreen aftermath = new()
        {
            Layer = 1,
            Told = told,
            Returned = returned,
            OfTheNight = _boutOfTheNight,
            Crowd = _crowd?.Audience is AudienceReading judged
                ? CrowdModel.Aftermath(judged, told, _chat.TakesVoices)
                : CrowdModel.Aftermath(_crowd?.Voices, told),
            CrowdHeading = CrowdModel.Heading(_crowd),
        };
        _crowd = null;

        aftermath.Closed = () =>
        {
            RemoveChild(aftermath);
            aftermath.QueueFree();
            _aftermath = null;
            ShowYard();
        };

        _aftermath = aftermath;
        LookAt(_dojo);
        AddChild(aftermath);
    }

    /// <summary>
    /// The party that went out, as the roster has them now the books are closed.
    /// </summary>
    /// <remarks>
    /// The rows are read <b>after</b> the accounting rather than kept from before it: what the sheet
    /// has to print is the wound, the days in the hut and the empty bed, and none of those exist until
    /// the expedition layer has written them. The order the men were ticked in is kept, so the sheet
    /// reads as the party the player put together.
    /// </remarks>
    private IReadOnlyList<RosterRow> Returned()
    {
        if (_dojo is not DojoState dojo || _party.Count == 0)
        {
            return [];
        }

        Dictionary<WarriorId, RosterRow> rows = [];

        foreach (RosterRow row in RosterModel.Describe(dojo))
        {
            rows[row.Id] = row;
        }

        List<RosterRow> party = [];

        foreach (WarriorId id in _party)
        {
            if (rows.TryGetValue(id, out RosterRow row))
            {
                party.Add(row);
            }
        }

        return party;
    }

    private void CloseArena()
    {
        _clock.Release(ArenaHold);
        if (_yard is not null)
        {
            _yard.Covered = false;
        }

        // Only a fight that was open moved the day; a sheet opened over the yard must not wind the
        // morning back, or a player who reads sheets often never sees a day turn.
        if (_arena is not null)
        {
            _clock.Restart();
        }

        if (_arenaChrome is not null)
        {
            RemoveChild(_arenaChrome);
            _arenaChrome.QueueFree();
            _arenaChrome = null;
        }

        if (_arena is not null)
        {
            // A fight that was settled has none left to abandon.
            _chat.AbandonFight();
            RemoveChild(_arena);
            _arena.QueueFree();
            _arena = null;

            if (_strip is not null)
            {
                _strip.Visible = true;
            }
        }
    }

    /// <summary>
    /// The four acts that appear when the world stops.
    /// </summary>
    /// <remarks>
    /// They are put up rather than opened: the yard is not covered and not dimmed to a sheet's weight,
    /// because the player is still standing in it and is about to carry on standing in it.
    /// </remarks>
    private void ShowStopped()
    {
        if (_stopped is not null || _dojo is not DojoState dojo)
        {
            return;
        }

        PauseScreen stopped = new()
        {
            Dojo = dojo,
            Layer = 1,
            Resumed = () =>
            {
                CloseStopped();
                _clock.Set(ClockSpeed.Normal);
            },
            Wrote = () =>
            {
                if (Save())
                {
                    _yard?.Post(
                        HubText.Written.ToString(), HubText.KeptInSlot.With(("slot", SaveSlot.Current)), HubText.Now.ToString());
                }

                CloseStopped();
                _clock.Set(ClockSpeed.Normal);
            },
            Settings = ShowSettings,
            Left = () =>
            {
                // An unwritten term is not dropped for the title: the yard stays, with the reason in it.
                bool written = Save();
                CloseStopped();
                if (written)
                {
                    _dojo = null;
                    ShowTitle(null);
                }
            },
            Abandoned = () =>
            {
                // The one act on the stack that cannot be taken back, and the only place the term is
                // thrown away on purpose: the slot is freed and the title takes the yard's place.
                SaveSlot.Delete();
                _dojo = null;
                CloseStopped();
                ShowTitle(null);
            },
        };

        _stopped = stopped;
        AddChild(stopped);
    }

    private void CloseStopped()
    {
        if (_stopped is not null)
        {
            RemoveChild(_stopped);
            _stopped.QueueFree();
            _stopped = null;
        }
    }

    /// <summary>
    /// Opens the gateway sheet if somebody is standing in it and nothing else is.
    /// </summary>
    /// <remarks>
    /// It waits for the yard: a man asking to be let in while the player is halfway through choosing a
    /// party would take the decision out from under him, and the gateway is patient. A man left standing is
    /// asked about again the next day.
    /// </remarks>
    private void ShowGateIfAnyoneIsAsking()
    {
        if (!InTheYard || _stopped is not null || _introducing
            || _dojo is not DojoState dojo
            || dojo.Season.Phase != SeasonPhase.Running
            || _leftWaitingOn == dojo.Day)
        {
            return;
        }

        if (_chat.IsOn
            && _calls.Asks(dojo.Day, dojo.HasRoomForAnother, standing: _viewers.Waiting > 0)
            && _chat.CallToGate() is not null)
        {
            _calls.Came(dojo.Day);
        }

        // The goal's own man, on the goal's own calendar. Nobody comes while it is not played.
        if (_chat.CallGoalToGate())
        {
            Save();
        }

        if (_viewers.Next() is not GateArrival arrival)
        {
            return;
        }

        _clock.Hold(GateHold);
        _atTheGate = arrival;
        GateScreen gate = new() { Arrival = arrival, Dojo = dojo, Layer = 1 };

        gate.LetIn = () =>
        {
            RosterEntry? man = _chat.LetIn();
            Save();
            CloseGate();

            if (man is null)
            {
                // The sheet refuses the act when there is no bed, so this is a bed lost while it was open.
                _leftWaitingOn = dojo.Day;
                _yard?.Post(HubText.NobodyLetIn.ToString(), HubText.NoMat.ToString(), HubText.Dusk.ToString());
                return;
            }

            RefreshStrip();
            RefreshYardMen();
            _yard?.Post(
                HubText.LetIn.ToString(), HubText.SleepsInTheHut.With(("name", man.Name)), HubText.Dusk.ToString());
        };

        gate.LeftWaiting = () =>
        {
            _leftWaitingOn = dojo.Day;
            CloseGate();
        };

        gate.SentAway = () =>
        {
            _chat.SendAway();
            Save();
            CloseGate();
            _yard?.Post(
                HubText.SentAway.ToString(), HubText.WalkedBack.With(("name", arrival.Man.Name)), HubText.Dusk.ToString());
        };

        gate.Struck = () =>
        {
            // The sheet opens again on the same man in the next frame, under the name he has now.
            if (_chat.StrikeAtGate() is string now)
            {
                NamesTaken(HubText.ManAtTheGateGoesBy.With(("name", now)));
            }
        };

        _gate = gate;
        AddChild(gate);
    }

    private void CloseGate()
    {
        _clock.Release(GateHold);
        _atTheGate = null;

        if (_gate is not null)
        {
            RemoveChild(_gate);
            _gate.QueueFree();
            _gate = null;
        }
    }

    /// <summary>The settings sheet, opened over whatever is on screen and closing back onto it.</summary>
    private void ShowSettings()
    {
        if (_settings is not null)
        {
            return;
        }

        SettingsScreen settings = new()
        {
            Layer = 3,
            ChatSaid = () => ChatStanding.Explain(GameSettings.Chat, _chat.State, ChatStanding.Say(_chat.Problem)),
            ChatTrouble = () => ChatStanding.Trouble(
                GameSettings.Chat, ChatStanding.Say(_chat.Problem), ChatStanding.Say(_chat.LastProblem), _chat.Dropped),
        };
        settings.Closed = () =>
        {
            RemoveChild(settings);
            settings.QueueFree();
            _settings = null;
        };

        settings.Changed = () =>
        {
            ApplyGuide();

            if (_stopped is PauseScreen stopped && IsInstanceValid(stopped))
            {
                stopped.Reword();
            }

            ApplyPaper();
            ApplyChat();
            ApplyLanguage();
        };

        _settings = settings;
        AddChild(settings);
    }

    /// <summary>
    /// The strip along the top of the world: the day, the stores, what is coming, and the hour.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It belongs to the hub because it is the one piece of interface that outlives every screen, and
    /// it sits on a layer above them because it is printed onto the night over the top of the yard
    /// rather than pushed into a screen's own first row (design canvas → 7a, 8a).
    /// </para>
    /// <para>
    /// The speed control lives here with the hour: a pausable-real-time game is played with one hand on
    /// the clock, and a clock the player has to walk to is a clock he will forget to stop.
    /// </para>
    /// </remarks>
    private void BuildStrip()
    {
        CloseStrip();

        CanvasLayer layer = new() { Layer = 2 };
        Control page = new() { AnchorRight = 1, Theme = UiKit.Theme };
        layer.AddChild(page);
        _stripPage = page;

        PanelContainer band = new() { AnchorRight = 1 };
        band.AddThemeStyleboxOverride("panel", new PaperEave());
        page.AddChild(band);

        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", StripGap);
        UiKit.Padded(band, StripMargin, 18).AddChild(row);

        _stripRow = row;
        _strip = layer;
        AddChild(layer);
        RefreshStrip();
    }

    /// <summary>
    /// Stands the roster on the ground of the yard again.
    /// </summary>
    /// <remarks>
    /// It is called wherever the strip is reprinted, and for the same reason: both say what the dojo
    /// is today, and a yard whose men were bought yesterday is as wrong as a strip whose day is.
    /// </remarks>
    private void RefreshYardMen()
    {
        if (_dojo is DojoState dojo && _yard is YardScreen yard && IsInstanceValid(yard))
        {
            yard.StandMen(RosterModel.Describe(dojo));
        }
    }

    /// <summary>Reprints the strip. The day, the stores and the hour are all read off the dojo.</summary>
    private void RefreshStrip()
    {
        if (_stripRow is not HBoxContainer row || !IsInstanceValid(row) || _dojo is not DojoState dojo)
        {
            return;
        }

        foreach (Node child in row.GetChildren())
        {
            row.RemoveChild(child);
            child.QueueFree();
        }

        StripLine line = StripModel.Describe(dojo);
        row.AddThemeConstantOverride("separation", StripGap);

        row.AddChild(UiKit.Figure(line.Day, line.Term, UiKit.TitleSize + 2));
        row.AddChild(Divider());

        HBoxContainer stores = new();

        // How the chat stands has to be said whole with the large letters too.
        stores.AddThemeConstantOverride("separation", GameSettings.LargeText ? 16 : 26);
        row.AddChild(stores);

        List<Control> marks = [];
        foreach (StripStore store in line.Stores)
        {
            HBoxContainer kept = new();
            kept.AddThemeConstantOverride("separation", 8);
            stores.AddChild(kept);

            // The mark is the first thing to go when the large letters need the room.
            if (GetViewport().GetVisibleRect().Size.X >= 1800)
            {
                StoreKind what = store.Kind;
                PaperPicture mark = new(new Vector2(30, 30), (pen, room) => PaperPictures.StoreMark(pen, room, what))
                {
                    SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                };
                kept.AddChild(mark);
                marks.Add(mark);
            }

            kept.AddChild(UiKit.Figure(
                store.Figure,
                store.Name,
                UiKit.TitleSize + 2,
                store.Pressing ? UiKit.BrickLit : null));
        }

        // How the chat stands is said in the room between the stores and the hour. With chat off it is empty.
        _chatLabel = UiKit.OnNight(string.Empty, UiKit.NightMuted, UiKit.NoteSize + 2);
        _chatLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _chatLabel.HorizontalAlignment = HorizontalAlignment.Right;
        _chatLabel.ClipText = true;
        _chatLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        row.AddChild(_chatLabel);
        row.AddChild(Divider());
        row.AddChild(BuildHour());

        // Full stores make long figures: the marks give way before the speeds are pushed to the edge of the screen.
        float room = GetViewport().GetVisibleRect().Size.X - (2 * StripMargin);
        if (row.GetCombinedMinimumSize().X > room)
        {
            foreach (Control mark in marks)
            {
                mark.Hide();
            }
        }

        // The large letters carry no marks to give up, so there the gaps close.
        row.AddThemeConstantOverride("separation", row.GetCombinedMinimumSize().X > room ? 12 : StripGap);
    }

    /// <summary>The hour of the day, as a run along a trough, with the speed control beside it.</summary>
    private Control BuildHour()
    {
        HBoxContainer row = new();
        row.AddThemeConstantOverride("separation", 10);

        _hourLabel = UiKit.OnNight(string.Empty, UiKit.NightUnit, UiKit.NoteSize + 2);
        row.AddChild(_hourLabel);

        PanelContainer trough = new()
        {
            CustomMinimumSize = new Vector2(GameSettings.LargeText ? 72 : 116, 14),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        trough.AddThemeStyleboxOverride("panel", new PaperBox { Paper = UiKit.Night, Line = new Color(UiKit.NightMuted, 0.6f), Width = 1.2f }.Room(3, 3));
        row.AddChild(trough);

        // The run is laid out by ratio inside the trough, so the hour keeps its place whatever the
        // window does to the strip's width.
        HBoxContainer split = new();
        trough.AddChild(split);

        ColorRect run = new() { Color = UiKit.Heading, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        Control rest = new() { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        split.AddChild(run);
        split.AddChild(rest);
        _hourRun = run;

        _speedMarks.Clear();
        foreach ((string text, ClockSpeed speed) in Speeds)
        {
            Button button = new() { Text = text };
            button.AddThemeFontSizeOverride("font_size", UiKit.NoteSize);
            ClockSpeed chosen = speed;
            button.Pressed += () => Choose(chosen);
            row.AddChild(UiKit.WayOut(button));

            // The speed the day runs at is underlined in brick, like the page a tab is open on.
            ColorRect mark = new()
            {
                Color = UiKit.Brick,
                AnchorTop = 1,
                AnchorRight = 1,
                AnchorBottom = 1,
                OffsetLeft = 6,
                OffsetRight = -6,
                OffsetTop = -9,
                OffsetBottom = -4,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            button.AddChild(mark);
            _speedMarks.Add((mark, speed));
        }

        UpdateHour();
        return row;
    }

    /// <summary>
    /// Hangs the paper over the world, or takes it away — whichever the settings ask for.
    /// </summary>
    /// <remarks>
    /// Called when the term opens and whenever the switch is moved, so the change lands on the screen
    /// the player is looking at rather than on the next one.
    /// </remarks>
    private void ApplyPaper()
    {
        if (GameSettings.PaperGrain)
        {
            if (_paper is null || !IsInstanceValid(_paper))
            {
                _paper = new PaperOverlay { Hour = _clock.Progress };
                AddChild(_paper);
            }

            return;
        }

        if (_paper is PaperOverlay paper && IsInstanceValid(paper))
        {
            RemoveChild(paper);
            paper.QueueFree();
        }

        _paper = null;
    }

    /// <summary>A hairline standing up between two runs of the strip.</summary>
    private static Control Divider() =>
        new ColorRect { Color = UiKit.NightEdge, CustomMinimumSize = new Vector2(1, 0) };

    /// <summary>Moves the hour along. Called every frame, so it touches nothing it need not.</summary>
    private void UpdateHour()
    {
        if (_hourLabel is null || !IsInstanceValid(_hourLabel))
        {
            return;
        }

        _hourLabel.Text = HubLines.Hour(_clock.IsHeldBy(VoteHold), _clock.IsHeld, _clock.Speed);

        foreach ((ColorRect mark, ClockSpeed speed) in _speedMarks)
        {
            if (IsInstanceValid(mark))
            {
                mark.Visible = speed == _clock.Speed;
            }
        }

        if (_hourRun is Control run && IsInstanceValid(run))
        {
            // The hour stands still under an open vote, and the count needs its room more in a small window.
            if (run.GetParent()?.GetParent() is Control trough)
            {
                trough.Visible = !_clock.IsHeldBy(VoteHold);
            }

            run.SizeFlagsStretchRatio = Math.Max(0.001f, (float)_clock.Progress);

            if (run.GetParent() is Control split && split.GetChildCount() > 1
                && split.GetChild(1) is Control left)
            {
                left.SizeFlagsStretchRatio = Math.Max(0.001f, 1f - (float)_clock.Progress);
            }
        }
    }

    /// <summary>Takes the strip down — the term is over, or the player is back at the title.</summary>
    private void CloseStrip()
    {
        _stripRow = null;
        _stripPage = null;
        _hourLabel = null;
        _hourRun = null;
        _chatLabel = null;

        if (_strip is not null)
        {
            RemoveChild(_strip);
            _strip.QueueFree();
            _strip = null;
        }
    }

    /// <summary>Takes the yard down. Only the title screen and a finished term do this.</summary>
    private void CloseYard()
    {
        // The introduction lets the clock go only when it finishes; a yard taken down before then
        // (the term left mid-introduction) must let it go itself, or the next term's clock never runs.
        _clock.Release(IntroductionHold);
        _clock.Release(VoteHold);
        _introducing = false;
        _slipUntil = 0;

        if (_yard is not null)
        {
            RemoveChild(_yard);
            _yard.QueueFree();
            _yard = null;
        }
    }
}
