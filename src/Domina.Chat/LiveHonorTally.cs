using Domina.Core.Honor;
using Domina.Core.Model;

namespace Domina.Chat;

/// <summary>What chat's reaction to a fight comes to.</summary>
/// <param name="Verdict">
/// The voices. <see cref="CrowdVerdict.BushiRatio"/> is also the ratio GDD §6 applies to the chance of
/// surviving a surrender.
/// </param>
/// <param name="HonorDelta">What each warrior who fought gains or loses in honour; 0 in silence.</param>
/// <param name="RewardMultiplier">What the fight's reward is multiplied by; 1 in silence.</param>
public sealed record LiveHonorResult(CrowdVerdict Verdict, double HonorDelta, double RewardMultiplier);

/// <summary>
/// Counts <c>!bushi</c> and <c>!ronin</c> over one live fight (docs/GDD.md §6).
/// </summary>
/// <remarks>
/// It is the <b>ratio</b> that acts, never the count, so a chat of five and a chat of five thousand
/// weigh the same, and both the honour swing and the reward are bounded however loud the chat is. The
/// arithmetic is the core's (<see cref="HonorEngine"/>, <see cref="CrowdVerdict"/>).
/// </remarks>
public sealed class LiveHonorTally
{
    private readonly HashSet<string> _spoken = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<WarriorId> _fighters;
    private readonly HonorEngine _honor;
    private readonly LiveVoicePolicy _policy;

    /// <summary>Opens the count for a fight.</summary>
    /// <param name="fighters">The dojo's men on the field — the ones the voices are about.</param>
    /// <param name="startedAt">Lines typed before this belong to no fight.</param>
    /// <param name="tuning">The numbers.</param>
    public LiveHonorTally(
        IEnumerable<WarriorId> fighters, DateTimeOffset startedAt, ChatTuning? tuning = null)
    {
        ArgumentNullException.ThrowIfNull(fighters);

        ChatTuning numbers = tuning ?? ChatTuning.Default;
        _fighters = [.. fighters];
        _honor = new HonorEngine(numbers.Honor);
        _policy = numbers.LiveVoices;
        StartedAt = startedAt;
    }

    /// <summary>When the fight began.</summary>
    public DateTimeOffset StartedAt { get; }

    /// <summary>The voices so far.</summary>
    public CrowdVerdict Verdict { get; private set; } = CrowdVerdict.Silent;

    /// <summary>The result if the fight ended now — also what a live indicator shows.</summary>
    public LiveHonorResult Result =>
        new(Verdict, _honor.LiveVoteDelta(Verdict), Verdict.RewardMultiplier(_honor.Tuning));

    /// <summary>Is this warrior in the fight?</summary>
    public bool Includes(WarriorId warrior) => _fighters.Contains(warrior);

    /// <summary>A viewer speaks for or against the men fighting.</summary>
    /// <returns><c>false</c> if his voice in this fight was already counted.</returns>
    public bool Speak(string user, bool bushi)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(user);

        if (_policy == LiveVoicePolicy.OnePerUser && !_spoken.Add(user.Trim()))
        {
            return false;
        }

        Verdict = bushi ? Verdict.WithBushi() : Verdict.WithRonin();
        return true;
    }
}
