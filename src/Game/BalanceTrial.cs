using Domina.Core.Model;

namespace Domina.Game;

/// <summary>Which of the balance trial's rules the game is played under (docs/engine-bed/2026-12-balance-trial/,
/// docs/engine-bed/2026-12-decisions/).</summary>
/// <remarks>
/// <para>
/// This is the game's one switch. The lost eye is on because docs/GDD.md §7 gives its number; the others are on by
/// the user's word (2026-12-23). One waits for it, built and tested: No. 17, <see cref="TrialRules.BoardFields"/>.
/// To turn it on, add its name. The bridge's panic (No. 18) and its order (No. 19) are on and have nothing to do
/// until that one is, since no job of the board is fought on a bridge before it.
/// </para>
/// <para>
/// A term already saved goes over to this set when it is next opened, and its journal says so. The sim and the bed
/// do not read it; they default to none and ask with <c>--trial</c>.
/// </para>
/// </remarks>
internal static class BalanceTrial
{
    public const TrialRules Played =
        TrialRules.EyeHitRate | TrialRules.StrandedCloses | TrialRules.UnpaidLeave
        | TrialRules.ShoulderBlock | TrialRules.LimbAtOnce
        | TrialRules.BindThenRecovery | TrialRules.NoWindupDodge | TrialRules.DropDistance
        | TrialRules.BridgePanic | TrialRules.SurrenderJudged
        | TrialRules.BridgeHealthFirst | TrialRules.UnarmedNoCharge | TrialRules.QuietMindNine;
}
