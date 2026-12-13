namespace Domina.Core.Model;

/// <summary>
/// The balance trial: rules tried behind a switch, one flag each
/// (docs/engine-bed/2026-12-balance-trial/, docs/engine-bed/2026-12-decisions/).
/// </summary>
/// <remarks>
/// <para>
/// A switch and not a decision. Everything defaults to <see cref="None"/>, which is the game as it was measured
/// before the trial; the game itself asks for its set in one place (<c>Domina.Game.BalanceTrial</c>), and the
/// sim and the bed ask with <c>--trial</c>. A flag that is off leaves the old rule exactly as it was, so any one
/// of them can be taken back alone.
/// </para>
/// <para>
/// <b>A run says which rules it was played under.</b> The journal's opening line, each fight's line and the save
/// carry the set, and one that says nothing means <see cref="None"/>: a run from before the trial goes on
/// replaying under the rules it was played on.
/// </para>
/// <para>
/// The fight's own (<see cref="TrialRulesText.InTheFight"/>) are the engine's fight's and travel to it on
/// <see cref="Combat.BattleSetup.Trial"/>; the frozen resolver has none of them. The rest are the dojo's. The
/// numbers are the user's report's.
/// </para>
/// </remarks>
[Flags]
public enum TrialRules
{
    /// <summary>No trial: every rule as it was.</summary>
    None = 0,

    /// <summary>No. 2: the shoulder plates carry their share of a block (docs/GDD.md §5, the block row).</summary>
    ShoulderBlock = 1,

    /// <summary>No. 3: a lost eye costs a quarter of the hit rate itself (docs/GDD.md §7, the table).</summary>
    EyeHitRate = 2,

    /// <summary>No. 4: a limb lost in mid-fight is missed from that moment on.</summary>
    LimbAtOnce = 4,

    /// <summary>No. 17: a third of the board's ordinary jobs are fought off the open field (§4).</summary>
    BoardFields = 8,

    /// <summary>No. 27: a dojo that can neither eat nor send anybody out closes.</summary>
    StrandedCloses = 16,

    /// <summary>No. 28: only the unpaid leave, and medicine is not drawn for a man who goes hungry.</summary>
    UnpaidLeave = 32,

    /// <summary>No. 1: a man whose weapon was caught serves his attack's recovery when the bind lets go (§7).</summary>
    BindThenRecovery = 64,

    /// <summary>No. 12, first half: a man winding up a charge cannot evade (§4, the wind-up row).</summary>
    NoWindupDodge = 128,

    /// <summary>No. 12, second half: a dropped weapon lands as far off as §7 says.</summary>
    DropDistance = 256,

    /// <summary>No. 18: on the narrow bridge a man counts only the enemies who can reach him before he panics.</summary>
    BridgePanic = 512,

    /// <summary>No. 24: whether a man who fled the field lives is tied to the crowd's ratio (§6).</summary>
    SurrenderJudged = 1024,

    /// <summary>No. 19: on the narrow bridge our man with the most health left stands first (§4).</summary>
    BridgeHealthFirst = 2048,

    /// <summary>No. 5: a disarmed man with a weapon to fetch does not stand still on a charge (§7).</summary>
    UnarmedNoCharge = 4096,

    /// <summary>No. 29: the temple's Quiet mind gives 9 will and not 6 (§10).</summary>
    QuietMindNine = 8192,

    /// <summary>Every rule there is.</summary>
    All = ShoulderBlock | EyeHitRate | LimbAtOnce | BoardFields | StrandedCloses | UnpaidLeave
        | BindThenRecovery | NoWindupDodge | DropDistance | BridgePanic | SurrenderJudged
        | BridgeHealthFirst | UnarmedNoCharge | QuietMindNine,
}

/// <summary>How a trial set is asked for and written down: <c>all</c>, <c>none</c>, or the report's numbers.</summary>
public static class TrialRulesText
{
    /// <summary>The rules that are the fight's, and the only ones a fight is told of.</summary>
    public const TrialRules InTheFight = TrialRules.ShoulderBlock | TrialRules.EyeHitRate | TrialRules.LimbAtOnce
        | TrialRules.BindThenRecovery | TrialRules.NoWindupDodge | TrialRules.DropDistance | TrialRules.BridgePanic
        | TrialRules.BridgeHealthFirst | TrialRules.UnarmedNoCharge;

    private static readonly (string Number, TrialRules Rule)[] Numbers =
    [
        ("1", TrialRules.BindThenRecovery),
        ("2", TrialRules.ShoulderBlock),
        ("3", TrialRules.EyeHitRate),
        ("4", TrialRules.LimbAtOnce),
        ("5", TrialRules.UnarmedNoCharge),
        ("12a", TrialRules.NoWindupDodge),
        ("12b", TrialRules.DropDistance),
        ("17", TrialRules.BoardFields),
        ("18", TrialRules.BridgePanic),
        ("19", TrialRules.BridgeHealthFirst),
        ("24", TrialRules.SurrenderJudged),
        ("27", TrialRules.StrandedCloses),
        ("28", TrialRules.UnpaidLeave),
        ("29", TrialRules.QuietMindNine),
    ];

    /// <summary>Every number there is, for a message that has to name them.</summary>
    public static string Known { get; } = string.Join(',', Numbers.Select(n => n.Number));

    /// <summary>Is this rule on?</summary>
    public static bool Has(this TrialRules set, TrialRules rule) => (set & rule) != 0;

    /// <summary>The set as the journal and the reports write it: <c>none</c>, or <c>2,3,27</c>.</summary>
    public static string Format(TrialRules set) => set == TrialRules.None
        ? "none"
        : string.Join(',', Numbers.Where(n => set.Has(n.Rule)).Select(n => n.Number));

    /// <summary>Reads a set back; an unknown number is refused, never dropped in silence.</summary>
    public static bool TryParse(string? text, out TrialRules set)
    {
        set = TrialRules.None;
        string asked = text?.Trim() ?? string.Empty;

        if (asked.Equals("none", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (asked.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            set = TrialRules.All;
            return true;
        }

        TrialRules read = TrialRules.None;
        foreach (string part in asked.Split(','))
        {
            TrialRules rule = Numbers.FirstOrDefault(n => n.Number == part.Trim()).Rule;
            if (rule == TrialRules.None)
            {
                return false;
            }

            read |= rule;
        }

        set = read;
        return true;
    }
}
