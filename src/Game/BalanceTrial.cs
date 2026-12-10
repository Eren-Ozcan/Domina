using Domina.Core.Model;

namespace Domina.Game;

/// <summary>Which of the balance trial's rules the game is played under (docs/engine-bed/2026-12-balance-trial/).</summary>
/// <remarks>
/// <para>
/// This is the game's one switch. The lost eye is on because docs/GDD.md §7 gives its number; No. 27 and 28 are on
/// by the user's word (2026-12-23, §10 and §11). The others wait for it, built and tested. To turn one on, add its name:
/// </para>
/// <code>
/// No. 2   TrialRules.ShoulderBlock
/// No. 4   TrialRules.LimbAtOnce
/// No. 17  TrialRules.BoardFields
/// </code>
/// <para>
/// as in <c>... | TrialRules.BoardFields</c>. A term already saved goes over to this set when it
/// is next opened, and its journal says so. The sim and the bed do not read it; they default to none and ask with
/// <c>--trial</c>.
/// </para>
/// </remarks>
internal static class BalanceTrial
{
    public const TrialRules Played =
        TrialRules.EyeHitRate | TrialRules.StrandedCloses | TrialRules.UnpaidLeave;
}
