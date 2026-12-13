using Domina.Core.Honor;

namespace Domina.Chat;

/// <summary>How the voices of a live fight are counted.</summary>
public enum LiveVoicePolicy
{
    /// <summary>A viewer's first voice in a fight counts, the rest do not — the seppuku vote's rule.</summary>
    OnePerUser,

    /// <summary>Every command counts, however often the same viewer types it.</summary>
    EveryCommand,
}

/// <summary>The chat commands' tunable numbers and the readings the GDD leaves open.</summary>
public sealed record ChatTuning
{
    /// <summary>How long a viewer stays in the pool after his last line (GDD §1: one hour).</summary>
    public TimeSpan PoolFreshness { get; init; } = TimeSpan.FromHours(1);

    /// <summary>How long <c>!join</c> moves a viewer up (docs/COMPARISON-DOMINA.md §8: one hour).</summary>
    public TimeSpan JoinPriority { get; init; } = TimeSpan.FromHours(1);

    /// <summary>Does <c>!join</c> take back the same viewer's <c>!no</c>? The GDD does not say.</summary>
    public bool JoinLiftsOptOut { get; init; } = true;

    /// <summary>
    /// How a live fight counts its voices. The GDD gives one voice per user only to the seppuku vote.
    /// </summary>
    public LiveVoicePolicy LiveVoices { get; init; } = LiveVoicePolicy.OnePerUser;

    /// <summary>
    /// The least time between two targeted commands of the same viewer, whoever they name (GDD §6: one a
    /// minute). One that comes sooner does nothing and nobody is told. Zero means no limit.
    /// </summary>
    public TimeSpan TargetedCooldown { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>The honour numbers the commands run on.</summary>
    /// <remarks>The artificial crowd runs on the same ones.</remarks>
    public HonorTuning Honor { get; init; } = HonorTuning.Default;

    /// <summary>The GDD's reading of everything it states.</summary>
    public static ChatTuning Default { get; } = new();
}
