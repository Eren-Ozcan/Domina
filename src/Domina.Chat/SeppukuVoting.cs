using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Chat;

/// <summary>Who decided a seppuku vote.</summary>
public enum VoteDecider
{
    /// <summary>Real viewers voted, even if only one.</summary>
    Chat,

    /// <summary>
    /// <b>Nobody voted.</b> The outcome came from the artificial crowd
    /// (<see cref="ISeppukuFallback"/>, docs/GDD.md §9).
    /// </summary>
    ArtificialCrowd,
}

/// <summary>How a seppuku vote ended.</summary>
/// <param name="Warrior">Whose it was.</param>
/// <param name="Name">His name when the vote opened.</param>
/// <param name="Outcome">Pardoned, or the sword.</param>
/// <param name="Verdict">The votes; silent if none came in.</param>
/// <param name="DecidedBy">Chat, or the artificial crowd because there were no votes.</param>
/// <param name="HonorAfter">What a pardon sets his honour to; <c>null</c> if he was not pardoned.</param>
public sealed record SeppukuVoteResult(
    WarriorId Warrior,
    string Name,
    SeppukuOutcome Outcome,
    CrowdVerdict Verdict,
    VoteDecider DecidedBy,
    double? HonorAfter);

/// <summary>
/// The live seppuku vote on the session's clock (docs/GDD.md §6, "Queue mechanics").
/// </summary>
/// <remarks>
/// <para>
/// The vote itself — the window, one vote per user, the majority, the pardon — is the core's
/// <see cref="SeppukuArbiter"/>, unchanged. This class adds the clock and <b>holds the queue itself</b>,
/// handing the arbiter one man at a time: a warrior who falls below the threshold in a fight may die in
/// that same fight, and the arbiter, which copies him when he is queued, would open a vote on a corpse.
/// Handed over at his turn, he is judged as he then stands.
/// </para>
/// <para>
/// The window runs on whatever clock is given, so the game decides whether a pause stops it.
/// </para>
/// </remarks>
public sealed class SeppukuVoting
{
    private readonly SeppukuArbiter _arbiter;
    private readonly TimeProvider _clock;
    private readonly HonorTuning _tuning;
    private readonly List<Warrior> _waiting = [];
    private readonly Dictionary<WarriorId, DateTimeOffset> _immuneUntil = [];

    /// <summary>Creates the vote.</summary>
    /// <param name="random">The seeded stream the artificial crowd decides with.</param>
    /// <param name="clock">The clock the window runs on.</param>
    /// <param name="tuning">The honour numbers.</param>
    /// <param name="fallback">Who decides when nobody votes; the core's weighted die by default.</param>
    public SeppukuVoting(
        IRandomSource random,
        TimeProvider clock,
        HonorTuning? tuning = null,
        ISeppukuFallback? fallback = null)
    {
        ArgumentNullException.ThrowIfNull(clock);

        _tuning = tuning ?? HonorTuning.Default;
        _arbiter = new SeppukuArbiter(random, _tuning, fallback);
        _clock = clock;
    }

    /// <summary>While a fight runs no vote opens; one already open runs to its end.</summary>
    public bool FightInProgress
    {
        get => _arbiter.BattleInProgress;
        set => _arbiter.BattleInProgress = value;
    }

    /// <summary>The open vote, if there is one. There are never two.</summary>
    public SeppukuVote? Open => _arbiter.ActiveVote;

    /// <summary>How many are waiting their turn, the one being voted on not included.</summary>
    public int Waiting => _waiting.Count;

    /// <summary>Is this warrior under a pardon's protection?</summary>
    public bool IsImmune(WarriorId warrior) =>
        _immuneUntil.TryGetValue(warrior, out DateTimeOffset until) && _clock.GetUtcNow() < until;

    /// <summary>Queues a warrior whose honour has fallen below the threshold.</summary>
    /// <returns><c>true</c> if he was queued by this call.</returns>
    public bool Consider(Warrior warrior)
    {
        ArgumentNullException.ThrowIfNull(warrior);

        if (!warrior.IsAlive
            || warrior.Honor >= _tuning.SeppukuThreshold
            || IsImmune(warrior.Id)
            || Open?.WarriorId == warrior.Id
            || _waiting.Exists(w => w.Id == warrior.Id))
        {
            return false;
        }

        _waiting.Add(warrior);
        return true;
    }

    /// <summary>Casts a vote for or against the man the vote is open on.</summary>
    /// <param name="user">Who votes. One vote each; a second one does not replace the first.</param>
    /// <param name="bushi">For a pardon (<c>true</c>) or for the sword.</param>
    /// <returns><c>false</c> if no vote is open or this user has voted.</returns>
    public bool Cast(string user, bool bushi)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(user);
        return _arbiter.CastVote(user.Trim(), bushi);
    }

    /// <summary>
    /// Moves the vote on: closes a window that has run out, or opens the next one. Called every frame.
    /// </summary>
    /// <returns>The result if a vote closed in this call.</returns>
    public SeppukuVoteResult? Advance()
    {
        DateTimeOffset now = _clock.GetUtcNow();

        while (Open is null && _arbiter.PendingCount == 0 && !FightInProgress && _waiting.Count > 0)
        {
            Warrior next = _waiting[0];
            _waiting.RemoveAt(0);

            // Refused if he died, or his honour recovered, while he waited: then the next man is called.
            _arbiter.Consider(next, now);
        }

        if (_arbiter.Tick(now) is not SeppukuResolution closed)
        {
            return null;
        }

        bool pardoned = closed.Outcome == SeppukuOutcome.Pardoned;
        if (pardoned)
        {
            _immuneUntil[closed.WarriorId] = now + _tuning.PardonImmunity;
        }

        return new SeppukuVoteResult(
            closed.WarriorId,
            closed.WarriorName,
            closed.Outcome,
            closed.Verdict,
            closed.DecidedByAudience ? VoteDecider.ArtificialCrowd : VoteDecider.Chat,
            pardoned ? _tuning.PardonedHonor : null);
    }

    /// <summary>Takes a man out of the vote — he died, or he walked out free.</summary>
    /// <remarks>If the open vote was his, it closes with no result.</remarks>
    public void Forget(WarriorId warrior)
    {
        _waiting.RemoveAll(w => w.Id == warrior);

        if (Open?.WarriorId == warrior)
        {
            _arbiter.ForceResolve(_clock.GetUtcNow());
        }
    }
}
