namespace Domina.Game.Combat;

/// <summary>
/// Every call the engine fight makes into Godot, counted by kind.
/// </summary>
/// <remarks>
/// <para>
/// Phase C's speed gate (docs/PLAN-ENGINE-RESOLUTION.md, section 4): every slice that moves a decision
/// into the engine counts its engine calls per fight on the bed and writes the count into its record.
/// Phase A measured that the time goes to the crossings into the engine, not to the C# around them, so a
/// slice that adds queries shows here before it shows on the wall clock.
/// </para>
/// <para>
/// A call is one crossing from C# into the engine: a server method, a property set or read on an engine
/// object (a motion test's parameters and result are engine objects, so setting its start and reading
/// its travel are calls of their own). Managed work that never leaves C# is not counted.
/// </para>
/// </remarks>
internal sealed class EngineCalls
{
    /// <summary>Building and tearing down a fight's ground: the space, the bodies joining and leaving it.</summary>
    public long Setup;

    /// <summary>Motion tests: the test itself, its parameters set and its result read.</summary>
    public long Motion;

    /// <summary>Places handed to the server before a motion test reads them.</summary>
    public long Handover;

    /// <summary>Decisions asking the engine (Phase C): reach, threat, the ground, by collision or query.</summary>
    public long Query;

    /// <summary>Motion tests asked of the server — the server calls alone, without their parameters and results.</summary>
    public long MotionTests;

    public long Total => Setup + Motion + Handover + Query;

    /// <summary>The count per fight, kind by kind.</summary>
    public string Describe(long fights)
    {
        double per = Math.Max(1, fights);
        return $"engine calls {Total / per:F1} a fight (set-up {Setup / per:F1}, motion {Motion / per:F1}, "
            + $"hand-over {Handover / per:F1}, query {Query / per:F1}); motion tests {MotionTests / per:F1} a fight";
    }

    public void Add(EngineCalls other)
    {
        ArgumentNullException.ThrowIfNull(other);
        Setup += other.Setup;
        Motion += other.Motion;
        Handover += other.Handover;
        Query += other.Query;
        MotionTests += other.MotionTests;
    }
}
