using Domina.Core.Dojo;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Chat;

/// <summary>
/// The chat command engine (docs/ROADMAP.md 5.2): takes what the sources delivered and says what it
/// means for the game.
/// </summary>
/// <remarks>
/// <para>
/// One engine is one <b>session</b>. It is made when the game opens and never saved, which is what gives
/// <c>!no</c> its lifetime (<see cref="NamePool"/>).
/// </para>
/// <para>
/// It runs on the game loop's thread: call <see cref="Process"/> once a frame. The threads end at the
/// <see cref="ChatInbox"/>.
/// </para>
/// <para>
/// A viewer is his name, without regard to case, on every platform — the same identity the arbiter, the
/// tribunal and the <see cref="ViewerGate"/> use.
/// </para>
/// </remarks>
public sealed class ChatEngine
{
    private readonly ChatTuning _tuning;
    private readonly TimeProvider _clock;
    private readonly HonorEngine _honor;
    private readonly IReadOnlyDictionary<ChatPlatform, HeroScale> _heroes;
    private readonly Dictionary<string, DateTimeOffset> _lastTargeted = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Opens a session.</summary>
    /// <param name="random">The seeded stream the artificial crowd decides a silent vote with.</param>
    /// <param name="clock">The clock the sources stamp their events with.</param>
    /// <param name="tuning">The numbers and the open readings.</param>
    /// <param name="filter">The username filter.</param>
    /// <param name="heroes">What a donation buys, per platform; without a scale it summons nobody.</param>
    /// <param name="fallback">Who decides a vote nobody cast.</param>
    public ChatEngine(
        IRandomSource random,
        TimeProvider clock,
        ChatTuning? tuning = null,
        UsernameFilter? filter = null,
        IReadOnlyDictionary<ChatPlatform, HeroScale>? heroes = null,
        ISeppukuFallback? fallback = null)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(clock);

        _tuning = tuning ?? ChatTuning.Default;
        _clock = clock;
        _honor = new HonorEngine(_tuning.Honor);
        _heroes = heroes ?? new Dictionary<ChatPlatform, HeroScale>();
        Pool = new NamePool(_tuning, filter);
        Voting = new SeppukuVoting(random, clock, _tuning.Honor, fallback);
    }

    /// <summary>The viewers a recruit can be named after.</summary>
    public NamePool Pool { get; }

    /// <summary>The seppuku vote and its queue.</summary>
    public SeppukuVoting Voting { get; }

    /// <summary>The commands that are answered. One that is off is read as any other line of chat.</summary>
    public ChatCommands Commands { get; set; } = ChatCommands.All;

    /// <summary>The count of the fight being fought; <c>null</c> between fights.</summary>
    public LiveHonorTally? Fight { get; private set; }

    /// <summary>A fight began: bare commands count towards it, and no vote opens until it ends.</summary>
    /// <exception cref="InvalidOperationException">A fight is already being counted.</exception>
    public void BeginFight(IEnumerable<WarriorId> fighters)
    {
        if (Fight is not null)
        {
            throw new InvalidOperationException("A fight is already being counted.");
        }

        Fight = new LiveHonorTally(fighters, _clock.GetUtcNow(), _tuning);
        Voting.FightInProgress = true;
    }

    /// <summary>
    /// The fight ended. Call <see cref="Process"/> first, or the last lines typed in it are lost.
    /// </summary>
    /// <remarks>
    /// The caller applies the result. A stalled fight is the exception: its honour stays as it was, in
    /// either direction (GDD §7), so the delta is dropped.
    /// </remarks>
    /// <exception cref="InvalidOperationException">No fight is being counted.</exception>
    public LiveHonorResult EndFight()
    {
        LiveHonorTally fight = Fight ?? throw new InvalidOperationException("No fight is being counted.");
        Fight = null;
        Voting.FightInProgress = false;
        return fight.Result;
    }

    /// <summary>Takes what is waiting in the inbox, then moves the seppuku vote on.</summary>
    /// <remarks>
    /// In that order: a vote typed in the window's last second counts even if the frame that reads it
    /// comes after the window ended.
    /// </remarks>
    public IReadOnlyList<ChatOutcome> Process(ChatInbox inbox, Roster roster)
    {
        ArgumentNullException.ThrowIfNull(inbox);
        ArgumentNullException.ThrowIfNull(roster);

        List<ChatOutcome> outcomes = [];
        foreach (ChatEvent chatEvent in inbox.Drain())
        {
            Handle(chatEvent, roster, outcomes);
        }

        if (Voting.Advance() is SeppukuVoteResult result)
        {
            outcomes.Add(new SeppukuDecided(result));
        }

        return outcomes;
    }

    private void Handle(ChatEvent chatEvent, Roster roster, List<ChatOutcome> outcomes)
    {
        string user = chatEvent.User.Trim();

        switch (chatEvent)
        {
            case ChatMessage message:
                Line(user, message.Text, message.At, roster, outcomes);
                break;

            case ChatDonation donation:
                // The words sent with a donation are a line like any other, and are read first: a "!no"
                // in them has to hold for the donation it came with.
                if (!string.IsNullOrWhiteSpace(donation.Text))
                {
                    Line(user, donation.Text, donation.At, roster, outcomes);
                }

                outcomes.Add(Summon(user, donation, roster));
                break;
        }
    }

    private void Line(
        string user, string text, DateTimeOffset at, Roster roster, List<ChatOutcome> outcomes)
    {
        bool isCommand = ChatCommand.TryParse(text, out ChatCommand command);

        if (isCommand && command.Verb == ChatVerb.No)
        {
            Pool.Leave(user);
            outcomes.Add(new PoolLeft(user));
            return;
        }

        Pool.Hear(user, at);

        // Nothing is reported of one that is off, and nothing would answer it: to the viewer the word does not exist.
        if (isCommand && Commands.Answers(command))
        {
            outcomes.Add(Obey(user, command, at, roster));
        }
    }

    private ChatOutcome Obey(string user, ChatCommand command, DateTimeOffset at, Roster roster)
    {
        if (command.Verb == ChatVerb.Join)
        {
            return Pool.Join(user, at)
                ? new PoolJoined(user)
                : new CommandIgnored(user, command, IgnoredReason.OptedOut);
        }

        return command.Target is null ? Speak(user, command, at) : Target(user, command, at, roster);
    }

    /// <summary>
    /// A bare <c>!bushi</c> / <c>!ronin</c>. While a vote is open it counts towards the vote only
    /// (GDD §6, rule 5), otherwise towards the fight.
    /// </summary>
    private ChatOutcome Speak(string user, ChatCommand command, DateTimeOffset at)
    {
        bool bushi = command.Verb == ChatVerb.Bushi;

        if (Voting.Open is SeppukuVote vote)
        {
            if (at < vote.OpenedAt || at >= vote.ClosesAt)
            {
                return new CommandIgnored(user, command, IgnoredReason.OutsideWindow);
            }

            return Voting.Cast(user, bushi)
                ? new SeppukuVoteCounted(user, vote.WarriorId, bushi)
                : new CommandIgnored(user, command, IgnoredReason.AlreadySpoken);
        }

        if (Fight is not LiveHonorTally fight)
        {
            return new CommandIgnored(user, command, IgnoredReason.NothingToJudge);
        }

        if (at < fight.StartedAt)
        {
            return new CommandIgnored(user, command, IgnoredReason.OutsideWindow);
        }

        return fight.Speak(user, bushi)
            ? new LiveVoiceCounted(user, bushi)
            : new CommandIgnored(user, command, IgnoredReason.AlreadySpoken);
    }

    private ChatOutcome Target(string user, ChatCommand command, DateTimeOffset at, Roster roster)
    {
        if (Find(roster, command.Target!) is not RosterEntry named)
        {
            return new CommandIgnored(user, command, IgnoredReason.TargetNotFound);
        }

        if (Fight?.Includes(named.Warrior.Id) == true)
        {
            return new CommandIgnored(user, command, IgnoredReason.TargetInFight);
        }

        if (_tuning.TargetedCooldown > TimeSpan.Zero)
        {
            if (_lastTargeted.TryGetValue(user, out DateTimeOffset last)
                && at - last < _tuning.TargetedCooldown)
            {
                return new CommandIgnored(user, command, IgnoredReason.TooSoon);
            }

            _lastTargeted[user] = at;
        }

        return new TargetedHonor(
            user, named.Warrior.Id, _honor.TargetedVoteDelta(command.Verb == ChatVerb.Bushi));
    }

    /// <summary>
    /// The whole of what was typed is tried first, since the player can give a warrior a name with a
    /// space in it; then its first word, for <c>!bushi-Kenji well fought</c>.
    /// </summary>
    private static RosterEntry? Find(Roster roster, string typed) =>
        roster.FindLiving(typed)
        ?? roster.FindLiving(typed.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries)[0]);

    private ChatOutcome Summon(string user, ChatDonation donation, Roster roster)
    {
        if (!_heroes.TryGetValue(donation.Platform, out HeroScale? scale))
        {
            return new HeroRefused(donation, HeroRefusal.NoScale);
        }

        if (donation.Amount < scale.Minimum)
        {
            return new HeroRefused(donation, HeroRefusal.BelowMinimum);
        }

        if (Pool.IsOptedOut(user))
        {
            return new HeroRefused(donation, HeroRefusal.OptedOut);
        }

        HeroNameState state = !Pool.Filter.Allows(user) ? HeroNameState.Filtered
            : roster.IsNameTaken(user) ? HeroNameState.Taken
            : HeroNameState.Free;

        return new HeroSummoned(new HeroRequest(
            donation, state == HeroNameState.Free ? user : null, state, scale.LevelFor(donation.Amount)));
    }
}
