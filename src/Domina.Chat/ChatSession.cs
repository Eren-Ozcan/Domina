using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Chat;

/// <summary>What is wrong with the chat connection. The words for it are the screen's.</summary>
public enum ChatTrouble
{
    /// <summary>What was written is not a channel's name.</summary>
    BadChannelName,

    /// <summary>The source would not start.</summary>
    NotStarted,

    /// <summary>The connection was lost and is being tried again.</summary>
    ConnectionLost,

    /// <summary>The channel did not answer, and is being tried again.</summary>
    JoinTimedOut,

    /// <summary>Twitch refused the connection for good.</summary>
    LoginRefused,

    /// <summary>The channel is suspended or closed.</summary>
    ChannelUnavailable,

    /// <summary>Connected, but what carries the Bits was refused.</summary>
    TagsRefused,

    /// <summary>Something that has no name here.</summary>
    Unknown,
}

/// <summary>
/// Chat as the game sees it: one object that holds the connection, reads the lines and carries what they do
/// into the dojo.
/// </summary>
/// <remarks>
/// <para>
/// Make one when the game opens and keep it until it closes, because a viewer's <c>!no</c> lasts that long
/// (<see cref="NamePool"/>). A term is handed to it with <see cref="BeginTerm"/>, and again whenever another
/// dojo is loaded.
/// </para>
/// <para>
/// <b>Threads.</b> Everything here is called from the game's own thread; the source's threads end at the inbox.
/// Nothing here waits for the network, and a failing network never throws out of it: it shows in
/// <see cref="State"/> and <see cref="Problem"/>.
/// </para>
/// <para>
/// <b>Everything that touches the term goes through a door of the dojo that writes the journal</b>, because what
/// a crowd did is not a function of the seed. A session that is off, or a chat that says nothing, opens none of
/// them, and leaves the dojo and its journal as they would have been.
/// </para>
/// </remarks>
public sealed class ChatSession : IDisposable, IAsyncDisposable
{
    /// <summary>Longer than any platform's name or line; what is past it is not worth holding in memory.</summary>
    private const int LongestUser = 64;

    private const int LongestLine = 500;

    /// <summary>
    /// How often the targeted voices are written into the dojo. A raid shouting one name would otherwise write
    /// a journal line for every shout.
    /// </summary>
    private static readonly TimeSpan NamedEvery = TimeSpan.FromSeconds(1);

    private readonly FrameClock _clock;
    private readonly IRandomSource _random;
    private readonly Func<string, IChatSource> _open;
    private readonly Func<string, bool> _printable;
    private readonly ChatInbox _inbox = new();
    private readonly ChatEngine _engine;
    private readonly HonorEngine _honor;

    private readonly Dictionary<WarriorId, (double Honor, int Voices)> _named = [];
    private readonly Queue<HeroRequest> _heroes = new();
    private readonly bool _goal;

    /// <summary>Who has given towards the goal since its last man came, in the order they first gave.</summary>
    private readonly List<string> _givers = [];
    private readonly Roster _nobody = new();
    private List<ChatOutcome> _outcomes = [];
    private DateTimeOffset _namedAt = DateTimeOffset.MinValue;
    private DateTimeOffset? _voteSeen;

    private DojoState? _dojo;
    private ViewerGate _gate = new();

    private IChatSource? _source;
    private Task _starting = Task.CompletedTask;
    private Task _stopping = Task.CompletedTask;
    private ChatTrouble? _refused;
    private bool _disposed;

    /// <summary>Makes a session with chat off.</summary>
    /// <param name="open">Makes the source for a channel; Twitch by default.</param>
    /// <param name="random">
    /// What the names are drawn with. Its own stream and never the dojo's: the name drawn is in the journal, so
    /// a replay does not need the draw.
    /// </param>
    /// <param name="time">The clock the sources stamp their events with.</param>
    /// <param name="tuning">The numbers and the open readings.</param>
    /// <param name="filter">The username filter.</param>
    /// <param name="heroes">
    /// What a donation buys. No scale is decided yet (docs/ROADMAP.md 5.4), so without one it buys nothing.
    /// </param>
    /// <param name="printable">
    /// Can the game's letters print this name? A name they cannot is never put on a man; all pass if left out.
    /// </param>
    /// <param name="goal">
    /// Is the chat's shared goal played? <see cref="BitsGoal.IsOn"/> decides it for the game; a test says it here.
    /// </param>
    public ChatSession(
        Func<string, IChatSource>? open = null,
        IRandomSource? random = null,
        TimeProvider? time = null,
        ChatTuning? tuning = null,
        UsernameFilter? filter = null,
        IReadOnlyDictionary<ChatPlatform, HeroScale>? heroes = null,
        Func<string, bool>? printable = null,
        bool goal = BitsGoal.IsOn)
    {
        _goal = goal;
        TimeProvider clock = time ?? TimeProvider.System;
        _clock = new FrameClock(clock.GetUtcNow());
        _random = random ?? new SeededRandom(unchecked((ulong)clock.GetUtcNow().Ticks));
        _open = open ?? (channel => new TwitchChatSource(channel, time: clock));
        _printable = printable ?? (static _ => true);
        _engine = new ChatEngine(_random, _clock, tuning, filter, heroes);
        _honor = new HonorEngine((tuning ?? ChatTuning.Default).Honor);
    }

    /// <summary>Is chat turned on? It stays on through a network failure.</summary>
    public bool IsOn => _source is not null;

    /// <summary>The connection as it stands.</summary>
    public ChatConnectionState State => _source?.State ?? ChatConnectionState.Stopped;

    /// <summary>What is wrong now, in words for the streamer; <c>null</c> if nothing is.</summary>
    public ChatTrouble? Problem => _refused ?? (_source is null ? null : Describe(_source));

    /// <summary>
    /// The last thing that was wrong since chat was turned on, even if it has passed. Read by
    /// <see cref="Process"/>.
    /// </summary>
    public ChatTrouble? LastProblem { get; private set; }

    /// <summary>How many lines were lost because the game did not read them in time.</summary>
    public long Dropped => _inbox.Dropped;

    /// <summary>The voices of the fight being watched, for a live indicator; <c>null</c> between fights.</summary>
    public LiveHonorResult? Crowd => _engine.Fight?.Result;

    /// <summary>
    /// The commands that are answered; <c>!no</c> always is. What was said before one was switched off still counts.
    /// </summary>
    /// <remarks>
    /// Nothing of it goes into the journal, and nothing has to: the journal holds what the chat did to the dojo and
    /// not what was typed, so a term walked again comes to the same end whatever is on now.
    /// </remarks>
    public ChatCommands Commands
    {
        get => _engine.Commands;
        set => _engine.Commands = value;
    }

    /// <summary>Can a viewer speak on a fight or on a man who is called? Not while those two words are off.</summary>
    public bool TakesVoices => IsOn && Commands.HasFlag(ChatCommands.Voices);

    /// <summary>The men donations have paid for who are not in the dojo yet, oldest first.</summary>
    /// <remarks>They are kept over a change of term, and lost when the game closes.</remarks>
    public IReadOnlyCollection<HeroRequest> Heroes => _heroes;

    // ------------------------------------------------------------ connection

    /// <summary>
    /// Turns chat on or off as the settings say. Returns at once; <see cref="State"/> tells how it went.
    /// </summary>
    public void Connect(ChatSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        ObjectDisposedException.ThrowIf(_disposed, this);

        Disconnect();
        if (!settings.Enabled)
        {
            return;
        }

        if (!TwitchChatSource.TryReadChannel(settings.Channel, out string? channel))
        {
            Refuse(ChatTrouble.BadChannelName);
            return;
        }

        try
        {
            IChatSource source = _open(channel);
            source.Received += Accept;
            _source = source;
            _starting = source.StartAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // Whatever a source throws on its way up, the game goes on without chat and says so.
            Disconnect();
            Refuse(ChatTrouble.NotStarted);
        }
    }

    /// <summary>
    /// Turns chat off. Returns at once; the connection closes behind it.
    /// </summary>
    /// <remarks>What was said before this still counts: a fight being watched keeps its voices.</remarks>
    public void Disconnect()
    {
        _refused = null;
        LastProblem = null;

        if (_source is not IChatSource source)
        {
            return;
        }

        source.Received -= Accept;
        _source = null;
        _stopping = Task.WhenAll(_stopping, CloseAsync(source, _starting));
        _starting = Task.CompletedTask;
    }

    // ------------------------------------------------------------------ term

    /// <summary>Gives the session the dojo being played. Call it for a new term and for a loaded one.</summary>
    /// <param name="dojo">The dojo.</param>
    /// <param name="gate">The queue the gateway screen reads; its own if left out (<see cref="Gate"/>).</param>
    public void BeginTerm(DojoState dojo, ViewerGate? gate = null)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        EndTerm();
        _dojo = dojo;
        _gate = gate ?? new ViewerGate();

        // A word added since this term was last open.
        Unname();
    }

    /// <summary>
    /// The term is over or was left. Chat stays connected and the pool goes on filling; nothing reaches a dojo.
    /// </summary>
    public void EndTerm()
    {
        AbandonFight();
        _named.Clear();
        _givers.Clear();
        _voteSeen = null;
        _dojo = null;
    }

    /// <summary>The gateway of this term.</summary>
    public ViewerGate Gate => _gate;

    /// <summary>
    /// Reads what chat said since the last call and carries it into the dojo. Called once a frame, a paused
    /// game included.
    /// </summary>
    /// <param name="now">The time, on the same clock the sources stamp with (UTC).</param>
    /// <returns>What happened, for the screens and later for the bot.</returns>
    public IReadOnlyList<ChatOutcome> Process(DateTimeOffset now)
    {
        if (_disposed)
        {
            return [];
        }

        _clock.Now = now;
        LastProblem = Problem ?? LastProblem;

        Read();
        MindVote();

        // The first voice is felt at once and the ones after it once a second.
        if (now - _namedAt >= NamedEvery || now < _namedAt)
        {
            ApplyNamed();
        }

        if (_outcomes.Count == 0)
        {
            return [];
        }

        List<ChatOutcome> told = _outcomes;
        _outcomes = [];
        return told;
    }

    // ----------------------------------------------------------------- fight

    /// <summary>
    /// A fight the player watches has begun. A fight resolved without the arena never comes here, and so has no
    /// crowd.
    /// </summary>
    /// <param name="fighters">The dojo's men on the field.</param>
    public void BeginFight(IEnumerable<WarriorId> fighters)
    {
        ArgumentNullException.ThrowIfNull(fighters);
        if (_disposed)
        {
            return;
        }

        // What is waiting was typed before the fight, and belongs to what was open then.
        AbandonFight();
        Read();
        ApplyNamed();
        _engine.BeginFight(fighters);
    }

    /// <summary>
    /// The watched fight has ended. Call it <b>before</b> the fight is settled: the settling pays the reward and
    /// closes the day.
    /// </summary>
    /// <returns>
    /// What the crowd put into the books; <c>null</c> if it put nothing there — nobody spoke, or the fight hit
    /// the stall guard, which has no honour to give (docs/GDD.md §7).
    /// </returns>
    public LiveHonorResult? EndFight(BattleResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (_disposed || _engine.Fight is null)
        {
            return null;
        }

        Read();
        LiveHonorResult told = _engine.EndFight();

        return result.Outcome != BattleOutcome.Stalled
            && told.Verdict.HasVotes
            && _dojo?.HearCrowd(told.Verdict, told.HonorDelta, told.RewardMultiplier) == true
                ? told
                : null;
    }

    /// <summary>The watched fight was left without an end; its voices are dropped.</summary>
    public void AbandonFight()
    {
        if (_engine.Fight is not null)
        {
            _engine.EndFight();
        }
    }

    // ------------------------------------------------------------------ vote

    /// <summary>The vote that is open on the man before the tribunal; <c>null</c> when none is.</summary>
    /// <remarks>
    /// It only gathers voices. The verdict is the tribunal's, once, when the day closes: by the voices if there
    /// is one, and by its own draw if there is none (docs/GDD.md §6). So a man is never judged twice.
    /// </remarks>
    public ChatVote? Vote => _dojo?.Tribunal.Standing is { Vote: SummonsVote.Open } called
        ? new ChatVote(
            called.Warrior,
            called.Name,
            called.Tally,
            _voteSeen is DateTimeOffset since && _clock.Now > since ? _clock.Now - since : TimeSpan.Zero)
        : null;

    /// <summary>How far the chat has got with the man who stands before the tribunal now.</summary>
    public ChatVoteStage VoteStage => _dojo?.Tribunal.Standing?.Vote switch
    {
        SummonsVote.Open => ChatVoteStage.Open,
        SummonsVote.Over => ChatVoteStage.Over,
        _ => ChatVoteStage.NotAsked,
    };

    /// <summary>
    /// Asks the chat about the man standing before the tribunal. The game calls it when the player, and so the
    /// stream, can see that he has been called.
    /// </summary>
    /// <remarks>
    /// A chat that is not connected, or whose word is switched off, is not asked, and the tribunal answers for the yard. The vote has no clock: it
    /// stays open until <see cref="EndVote"/>, through a lost connection as well, and a chat that comes back can
    /// go on speaking.
    /// </remarks>
    /// <returns><c>true</c> if a vote opened with this call.</returns>
    public bool OpenVote()
    {
        if (_disposed
            || State != ChatConnectionState.Connected
            || !TakesVoices
            || _engine.Fight is not null
            || _dojo is not
            {
                Season.Phase: SeasonPhase.Running,
                Tribunal.Standing.Vote: SummonsVote.NotAsked,
            } dojo)
        {
            return false;
        }

        // Typed before he was asked about, though no frame has read it yet: it is not a voice on him.
        Read();
        if (!dojo.OpenVote())
        {
            return false;
        }

        _voteSeen = _clock.Now;
        return true;
    }

    /// <summary>
    /// The player ends the vote. What was said up to now stands, and with nobody's voice the tribunal draws as it
    /// does for a silent yard.
    /// </summary>
    /// <returns><c>false</c> if no vote was open.</returns>
    public bool EndVote()
    {
        if (_disposed || Vote is null)
        {
            return false;
        }

        // Typed before the button was pressed: it counts, though no frame has read it yet.
        Read();
        _voteSeen = null;
        return _dojo?.EndVote() == true;
    }

    /// <summary>
    /// Counts how long the vote has been open, and ends it if chat or its word was turned off: nobody could speak any more.
    /// </summary>
    private void MindVote()
    {
        if (Vote is null)
        {
            _voteSeen = null;
        }
        else if (!TakesVoices)
        {
            _voteSeen = null;
            _dojo?.EndVote();
        }
        else
        {
            _voteSeen ??= _clock.Now;
        }
    }

    // ----------------------------------------------------------------- names

    /// <summary>
    /// Names a man who has just joined after a viewer. Call it after the hiring; the player can still rename him.
    /// </summary>
    /// <returns>The name, or <c>null</c> if chat has nobody to give: he keeps the one he came with.</returns>
    public string? NameRecruit(WarriorId recruit)
    {
        if (_dojo is not DojoState dojo || dojo.Roster.Find(recruit) is null)
        {
            return null;
        }

        return Draw(dojo, static _ => false) is string name && dojo.RenameWarrior(recruit, name, viewers: true)
            ? name
            : null;
    }

    /// <summary>
    /// Draws a viewer and stands his man in the gateway. How often that happens is the game's to decide.
    /// </summary>
    /// <returns>The viewer, or <c>null</c> if there is nobody who has not had his one man this term.</returns>
    public string? CallToGate()
    {
        if (_dojo is not DojoState dojo)
        {
            return null;
        }

        return Draw(dojo, _gate.HasAsked) is string name && _gate.Ask(name, dojo) ? name : null;
    }

    /// <summary>Lets the man standing in the gateway in.</summary>
    /// <returns>The man, or <c>null</c> if nobody stands there or there is no bed; he then goes on standing.</returns>
    public RosterEntry? LetIn()
    {
        if (_dojo is not DojoState dojo || _gate.Next() is not GateArrival arrival)
        {
            return null;
        }

        RosterEntry? entry = arrival.OfTheGoal
            ? dojo.LetGoalRecruitIn(arrival.Man.Name, arrival.Viewer is not null)
            : dojo.TakeIn(arrival.Man, arrival.Viewer is not null);

        if (entry is not null)
        {
            _gate.Take();
        }

        return entry;
    }

    /// <summary>Sends the man standing in the gateway away.</summary>
    /// <returns>Who it was; <c>null</c> if nobody stood there.</returns>
    public GateArrival? SendAway()
    {
        if (_gate.Take() is not GateArrival arrival)
        {
            return null;
        }

        if (arrival.OfTheGoal)
        {
            _dojo?.SendGoalRecruitAway();
        }

        return arrival;
    }

    // ------------------------------------------------------------- the filter

    /// <summary>
    /// Takes the streamer's own blocked words, beside the ones the game came with. They hold for every name drawn
    /// from now on, and a man who already goes by a viewer's name that one of them blocks is given another.
    /// </summary>
    /// <remarks>A name the player wrote himself is his own business and is left alone.</remarks>
    /// <returns>How many men, in the dojo and at the gate, got another name.</returns>
    public int Block(IEnumerable<string> words)
    {
        _engine.Pool.Filter = UsernameFilter.With(words);
        return Unname();
    }

    /// <summary>
    /// Takes a viewer's name off the man at the gate, and off anybody else who has it. The viewer is not drawn
    /// again until the game closes.
    /// </summary>
    /// <returns>The name the man goes by now; <c>null</c> if no viewer's name stood there.</returns>
    public string? StrikeAtGate()
    {
        if (_gate.Next() is not { Viewer: string viewer })
        {
            return null;
        }

        Strike(viewer);
        return _gate.Next()?.Man.Name;
    }

    /// <summary>
    /// Takes a viewer's name off a man of the dojo; the viewer is not drawn again until the game closes.
    /// </summary>
    /// <returns>The name he goes by now; <c>null</c> if he does not carry a viewer's name.</returns>
    public string? StrikeName(WarriorId warrior)
    {
        if (_dojo?.Roster.Find(warrior) is not { ViewerNamed: true } man)
        {
            return null;
        }

        Strike(man.Name);
        return man.Name;
    }

    private void Strike(string name)
    {
        _engine.Pool.Strike(name);

        // A second man of one name is called "name 2", and it is still the viewer's name.
        int space = name.LastIndexOf(' ');
        if (space > 0 && name[(space + 1)..].All(char.IsAsciiDigit))
        {
            _engine.Pool.Strike(name[..space]);
        }

        Unname();
    }

    /// <summary>Gives a new name to every man who goes by a viewer's name that may not be used.</summary>
    private int Unname()
    {
        if (_dojo is not DojoState dojo)
        {
            return 0;
        }

        bool Barred(string name) => _engine.Pool.IsStruck(name) || !_engine.Pool.Filter.Allows(name);

        int unnamed = _gate.Unname(Barred, () => NewName(dojo));

        // The dead and the released as well: their names are still on the screens.
        foreach (RosterEntry man in dojo.Roster.Entries.Where(e => e.ViewerNamed && Barred(e.Name)).ToList())
        {
            if (dojo.RenameWarrior(man.Id, NewName(dojo)))
            {
                unnamed++;
            }
        }

        return unnamed;
    }

    /// <summary>A name off the recruit's stall that no man has; a figure after it when the stall has run out.</summary>
    private string NewName(DojoState dojo)
    {
        bool Free(string name) =>
            !dojo.Roster.Entries.Any(e => string.Equals(e.Name, name, StringComparison.OrdinalIgnoreCase))
            && !_gate.Any(name);

        IReadOnlyList<string> names = dojo.Market.Tuning.Names.Count > 0 ? dojo.Market.Tuning.Names : ["Nanashi"];
        List<string> clean = [.. names.Where(_engine.Pool.Filter.Allows)];
        List<string> from = clean.Count > 0 ? clean : [.. names];
        List<string> free = [.. from.Where(Free)];

        if (free.Count > 0)
        {
            return free[_random.NextInt(free.Count)];
        }

        string name = from[_random.NextInt(from.Count)];
        int figure = 2;
        while (!Free($"{name} {figure}"))
        {
            figure++;
        }

        return $"{name} {figure}";
    }

    // --------------------------------------------------------------- the goal

    /// <summary>The chat's shared goal in this term; <c>null</c> while it is not played.</summary>
    public CommunityGoal? Goal => _goal ? _dojo?.Goal : null;

    /// <summary>
    /// Stands the goal's man in the gateway, if the bar is full and one may come today. Call it when the player
    /// can see the gate.
    /// </summary>
    /// <remarks>
    /// He goes by the name of somebody who gave towards him: one of them at random, under the same rules as any
    /// name out of the pool. Who gave is kept in memory and nowhere else, so a man whose givers were heard before
    /// the game was last closed keeps his own name.
    /// </remarks>
    /// <returns><c>true</c> if somebody came with this call.</returns>
    public bool CallGoalToGate()
    {
        if (Goal is not CommunityGoal goal || _dojo is not DojoState dojo || _gate.HoldsTheGoals)
        {
            return false;
        }

        // He was standing there when the term was last closed; or he comes now.
        bool stood = goal.Man is not null;
        if (goal.Man is null && (!goal.IsDue(dojo.Day) || !dojo.HasRoomForAnother || dojo.CallGoalRecruit() is null))
        {
            return false;
        }

        List<string> able =
        [
            .. _givers.Where(name => !_engine.Pool.IsOptedOut(name)
                && _engine.Pool.Filter.Allows(name)
                && CanBeWorn(name)
                && !dojo.Roster.IsNameTaken(name)
                && !_gate.Any(name)),
        ];
        string? named = stood || able.Count == 0 ? null : able[_random.NextInt(able.Count)];

        _gate.Stand(goal.Man!, named);
        _givers.Clear();
        return true;
    }

    /// <summary>Takes in the oldest man a donation paid for.</summary>
    /// <param name="man">
    /// The man at the level paid for. What a level is worth is not decided, so the game makes him; the donor's
    /// name goes on him if it can, and he keeps his own if it cannot.
    /// </param>
    /// <returns>The man, or <c>null</c> if nobody is waiting or there is no bed; he then goes on waiting.</returns>
    public RosterEntry? TakeInHero(RecruitOffer man)
    {
        ArgumentNullException.ThrowIfNull(man);

        if (_dojo is not DojoState dojo || !_heroes.TryPeek(out HeroRequest? next) || !dojo.HasRoomForAnother)
        {
            return null;
        }

        // Asked again: he may have said !no, or somebody may have taken the name, while he waited.
        bool named = next.Name is string donor
            && !_engine.Pool.IsOptedOut(donor)
            && !dojo.Roster.IsNameTaken(donor);

        _heroes.Dequeue();
        return dojo.TakeIn(named ? man with { Name = next.Name! } : man, viewers: named);
    }

    // --------------------------------------------------------------- the end

    /// <summary>Turns chat off for good, without waiting for the connection to close.</summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            Disconnect();
            EndTerm();
            _disposed = true;
        }
    }

    /// <summary>Turns chat off for good and waits until the connection has closed.</summary>
    public async ValueTask DisposeAsync()
    {
        Dispose();
        await _stopping.ConfigureAwait(false);
    }

    // ----------------------------------------------------------------- inside

    /// <summary>On the source's thread: nothing is touched here but the inbox.</summary>
    private void Accept(ChatEvent said)
    {
        switch (said)
        {
            // Dropped, unless it was paid for: his name will not be used, but his donation is reported.
            case ChatMessage when said.User.Length > LongestUser:
                return;

            case ChatMessage message when message.Text.Length > LongestLine:
                _inbox.Post(message with { Text = message.Text[..LongestLine] });
                return;

            case ChatDonation donation when donation.Text.Length > LongestLine:
                _inbox.Post(donation with { Text = donation.Text[..LongestLine] });
                return;

            default:
                _inbox.Post(said);
                return;
        }
    }

    private void Read()
    {
        foreach (ChatOutcome outcome in _engine.Process(_inbox, _dojo?.Roster ?? _nobody))
        {
            _outcomes.Add(Carry(outcome));
        }
    }

    private ChatOutcome Carry(ChatOutcome outcome)
    {
        switch (outcome)
        {
            case TargetedHonor said:
                (double honor, int voices) = _named.GetValueOrDefault(said.Warrior);
                _named[said.Warrior] = (honor + said.HonorDelta, voices + 1);
                return outcome;

            case CommandIgnored { Reason: IgnoredReason.NothingToJudge } said
                when _dojo is DojoState dojo && dojo.Tribunal.Standing is Summons standing:
                return Vote is null
                    ? said with { Reason = IgnoredReason.OutsideWindow }
                    : Cast(said.User, said.Command.Verb == ChatVerb.Bushi, dojo)
                        ? new SeppukuVoteCounted(said.User, standing.Warrior, said.Command.Verb == ChatVerb.Bushi)
                        : said with { Reason = IgnoredReason.AlreadySpoken };

            case PoolLeft left:
                _gate.Withdraw(left.User);
                _givers.RemoveAll(name => string.Equals(name, left.User, StringComparison.OrdinalIgnoreCase));

                // What is left of him there is on the goal's man, who goes back to a name of his own.
                if (_dojo is DojoState yard)
                {
                    _gate.Unname(
                        name => string.Equals(name, left.User, StringComparison.OrdinalIgnoreCase), () => NewName(yard));
                }

                return outcome;

            case HeroRefused { Reason: HeroRefusal.NoScale, Donation: ChatDonation given }
                when given.Platform != ChatPlatform.Kick
                && given.Amount > 0
                && Goal is { IsOver: false }
                && _dojo?.RaiseGoal(given.Amount) == true:
                if (!_givers.Contains(given.User.Trim(), StringComparer.OrdinalIgnoreCase))
                {
                    _givers.Add(given.User.Trim());
                }

                return new GoalRaised(given.Amount, _dojo!.Goal.Bits);

            case HeroSummoned hero:
                HeroRequest request = hero.Request.Name is string name && !CanBeWorn(name)
                    ? hero.Request with { Name = null, NameState = HeroNameState.Filtered }
                    : hero.Request;
                _heroes.Enqueue(request);
                return new HeroSummoned(request);

            default:
                return outcome;
        }
    }

    /// <summary>
    /// A bare command while the vote is open is a voice on the man before the tribunal (docs/GDD.md §6).
    /// During a fight the same words are about the fight.
    /// </summary>
    /// <returns><c>false</c> if this viewer has voted on this man.</returns>
    private static bool Cast(string user, bool bushi, DojoState dojo) =>
        // Asked here first, because the dojo writes a refused vote into the journal too.
        ViewerName.Alias(user) is string alias && !dojo.Tribunal.HasVoted(alias) && dojo.CastVote(alias, bushi);

    private void ApplyNamed()
    {
        if (_named.Count == 0)
        {
            return;
        }

        foreach ((WarriorId warrior, (double honor, int voices)) in _named.OrderBy(n => n.Key.Value))
        {
            // He may have died or walked out since he was named.
            if (_dojo?.Roster.Find(warrior) is { Released: false, Warrior.IsAlive: true } man)
            {
                double before = man.Warrior.Honor;

                // A crowd at the day's ceiling is still told of, and writes nothing.
                double counts = Math.Round(_honor.NamedWithinTheDay(man.NamedToday, honor), 3);
                if (counts != 0)
                {
                    _dojo.HearNamed(warrior, counts, voices);
                }

                _outcomes.Add(new NamedHonorSettled(warrior, man.Warrior.Honor - before, voices));
            }
        }

        _named.Clear();
        _namedAt = _clock.Now;
    }

    private string? Draw(DojoState dojo, Func<string, bool> isSpent) =>
        IsOn
            ? _engine.Pool.Draw(
                _random,
                _clock.Now,
                name => dojo.Roster.IsNameTaken(name) || _gate.Any(name) || isSpent(name) || !CanBeWorn(name))
            : null;

    private bool CanBeWorn(string name) => ViewerName.Fits(name) && _printable(name);

    private void Refuse(ChatTrouble why)
    {
        _refused = why;
        LastProblem = why;
    }

    private ChatTrouble? Describe(IChatSource source)
    {
        if (_starting.IsFaulted)
        {
            return ChatTrouble.NotStarted;
        }

        return source is not TwitchChatSource twitch
            ? null
            : twitch.Problem switch
            {
                TwitchChatProblem.None => null,
                TwitchChatProblem.ConnectionLost => ChatTrouble.ConnectionLost,
                TwitchChatProblem.JoinTimedOut => ChatTrouble.JoinTimedOut,
                TwitchChatProblem.LoginRefused => ChatTrouble.LoginRefused,
                TwitchChatProblem.ChannelUnavailable => ChatTrouble.ChannelUnavailable,
                TwitchChatProblem.TagsRefused => ChatTrouble.TagsRefused,
                _ => ChatTrouble.Unknown,
            };
    }

    private static async Task CloseAsync(IChatSource source, Task starting)
    {
        try
        {
            await starting.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            await source.StopAsync().ConfigureAwait(false);
            if (source is IAsyncDisposable disposable)
            {
                await disposable.DisposeAsync().ConfigureAwait(false);
            }
        }
        catch (Exception)
        {
            // It was being thrown away; there is nobody left to tell.
        }
    }

    /// <summary>The time of the frame being played, so that everything read in one frame shares it.</summary>
    private sealed class FrameClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
