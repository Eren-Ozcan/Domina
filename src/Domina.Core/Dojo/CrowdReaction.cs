namespace Domina.Core.Dojo;

/// <summary>What a watched fight's crowd does to that fight's books (docs/GDD.md §6).</summary>
/// <param name="HonorDelta">What each man who comes back gains or loses.</param>
/// <param name="RewardMultiplier">What the fight's fee is multiplied by.</param>
/// <param name="Mercy">
/// The chance of living it leaves a man of ours who fled; <c>null</c> when it was not asked
/// (<see cref="Model.TrialRules.SurrenderJudged"/>).
/// </param>
internal readonly record struct CrowdReaction(double HonorDelta, double RewardMultiplier, double? Mercy = null)
{
    /// <summary>Nobody watched, or nobody had an opinion: the books are what they would have been.</summary>
    public static CrowdReaction None { get; } = new(0, 1);
}
