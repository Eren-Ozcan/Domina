namespace Domina.Game.Combat;

/// <summary>
/// The rules the engine's fight keeps and the reference resolver (<c>Battle</c>) breaks: the five bugs held
/// back until Phase C's parity was read (docs/PLAN-ENGINE-RESOLUTION.md, section 4).
/// </summary>
/// <remarks>
/// <para>
/// A measuring switch, the way <c>CombatTuning.Ground</c> is: a fight runs with <see cref="All"/>, and only
/// the bed ever asks for less (<c>--fixes</c>). With <see cref="None"/> the engine's fight is the reference
/// resolver line for line, which is how the bed goes on proving that nothing but these rules parted the two;
/// with one of them on, that rule is measured alone. The readings are in
/// docs/engine-bed/2026-12-resolver-fixes/.
/// </para>
/// <para>
/// It lives here and not on <c>CombatTuning</c> because the resolver would ignore it there, silently. It goes
/// when <c>Battle</c> goes.
/// </para>
/// </remarks>
[Flags]
internal enum ResolverFixes
{
    /// <summary>The reference resolver's behaviour, bugs included.</summary>
    None = 0,

    /// <summary>A man whose strike is caught stays bound; attack recovery does not overwrite it (docs/GDD.md §7).</summary>
    Bind = 1,

    /// <summary>A stunned, bound or fleeing man takes no free hit at a man who flees or charges past (§5, §7).</summary>
    FreeHits = 2,

    /// <summary>The crowd on an enemy is the teammates still on the field (§4).</summary>
    Crowd = 4,

    /// <summary>A side whose men yielded was not wiped out: the match is filed as a withdrawal (§5).</summary>
    Yield = 8,

    /// <summary>The charge's count of free hits leaves out the ones a retreat draws.</summary>
    ChargeCount = 16,

    /// <summary>The engine's fight as it is fought.</summary>
    All = Bind | FreeHits | Crowd | Yield | ChargeCount,
}
