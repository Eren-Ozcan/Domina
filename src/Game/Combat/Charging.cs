using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// A man's charge in the engine's fight: whether he sees an opening and takes it, the target he commits to,
/// the run and its clock, the free hits he owes on the way, the momentum the arrival blow carries, and the
/// counts.
/// </summary>
/// <remarks>
/// <para>
/// Phase C, slice 8 (docs/engine-bed/2026-12-phase-c-8-charging/): the charge of <see cref="Battle"/>, which
/// lived on the engine-free <see cref="Combatant"/> (<c>SawChargeOpening</c>, <c>ChargeTarget</c>,
/// <c>ChargeSeconds</c>, <c>ChargeOpportunists</c>, <c>ChargeMomentumBroken</c>, <c>ChargeBonusPending</c>,
/// <c>ChargeImpactSpeed</c> and the six counts) and in the resolver's loop, moved onto the man who runs it.
/// What stays the fight's: whether there is room to gather (the distance to every enemy against his reach and
/// speed — the read the slice order names, beside slice 4's threat range), whether the target or a man run
/// past is in reach, the move itself on the slide, the states of the fighter's one machine
/// (<see cref="CombatState.ChargeWindup"/>, <see cref="CombatState.Charging"/>), the events and the order the
/// dice are rolled in.
/// </para>
/// <para>
/// The rule is <see cref="Battle"/>'s (docs/GDD.md §4 and §5), but for the count of free hits (<see cref="ResolverFixes"/>): the die is rolled once per opening,
/// not per decision step, on a chance drawn from Aggression between
/// <see cref="CombatTuning.ChargeChanceAtZeroAggression"/> and <see cref="CombatTuning.ChargeChanceAtMaxAggression"/>,
/// times the class's appetite and the side's; never under a flee order and never at a man pulling out. The
/// charge commits to its target; every enemy whose reach he runs into gets one free hit a charge, the target
/// only on <see cref="CombatTuning.ChargeTargetCounterChance"/>, and the target's counter-hit kills the
/// momentum. A run that lasts <see cref="CombatTuning.ChargeMaxSeconds"/> without arriving is wasted. On
/// arrival the momentum is caught at the run's speed, and the first strike spends it, landed or not.
/// </para>
/// </remarks>
internal sealed class Charging
{
    private readonly CombatTuning _tuning;

    /// <summary>The class's word on the chance: only the poison class has one.</summary>
    private readonly double _classAppetite;

    /// <summary>His side's word on the chance.</summary>
    private readonly double _sideAppetite;

    /// <summary>The field's word on the chance: mud keeps men from running.</summary>
    private readonly double _fieldAppetite;

    /// <summary>Which enemies used their free hit during this charge — once each a charge.</summary>
    private readonly HashSet<WarriorId> _opportunists = [];

    /// <summary>Was there room to gather at his last decision step? The die is rolled when it appears.</summary>
    private bool _sawOpening;

    /// <summary>The first strike after arrival has not resolved yet: the momentum is spent on it.</summary>
    private bool _bonusPending;

    /// <summary>The run's speed at the moment it reached the target — the arrival blow's force.</summary>
    private double _impactSpeed;

    /// <summary>The target's counter-hit held: the run arrives without its momentum.</summary>
    private bool _momentumBroken;

    /// <summary>The time the current run has lasted.</summary>
    private double _seconds;

    /// <param name="warrior">The man; his class has a word on the chance.</param>
    /// <param name="player">Is he on the player's side? Each side has its own appetite.</param>
    /// <param name="tuning">The fight's numbers.</param>
    /// <param name="field">What the ground does to them.</param>
    public Charging(Warrior warrior, bool player, CombatTuning tuning, FieldRules field)
    {
        _fieldAppetite = field.Charge;
        _tuning = tuning;
        _classAppetite = ClassAptitude.ChargeAppetite(warrior.Class, tuning.PoisonChargeAppetite);
        _sideAppetite = player ? tuning.PlayerChargeAppetite : tuning.EnemyChargeAppetite;
    }

    /// <summary>The target the charge committed to; <c>null</c> when he is not charging.</summary>
    public WarriorId? Target { get; private set; }

    /// <summary>How many times he launched a charge.</summary>
    public int Started { get; private set; }

    /// <summary>How many of his charges reached the target.</summary>
    public int Connected { get; private set; }

    /// <summary>
    /// The free hits his runs cost him — the charge's price. The ones a retreat draws are not in it, except
    /// when the bed asks for the reference resolver's count (<see cref="ResolverFixes.ChargeCount"/>).
    /// </summary>
    public int OpportunitiesTaken { get; private set; }

    /// <summary>How many of his charges a blow scattered in the windup.</summary>
    public int Broken { get; private set; }

    /// <summary>The sum of the moments his charges started at.</summary>
    public double StartSecondsSum { get; private set; }

    /// <summary>The moment his latest charge started.</summary>
    public double LastStartSeconds { get; private set; }

    /// <summary>How long he gathers before the run; zero starts the run at once.</summary>
    public double WindupSeconds => _tuning.ChargeWindupSeconds;

    /// <summary>His speed on the run, as a multiple of his walk.</summary>
    public double SpeedMultiplier => _tuning.ChargeSpeedMultiplier;

    /// <summary>
    /// The decision step reads the room to gather again; the answer is whether the opening has just appeared.
    /// </summary>
    /// <param name="roomToGather">The fight's read: no enemy on foot can reach him inside the windup.</param>
    public bool SeeOpening(bool roomToGather)
    {
        bool isNew = roomToGather && !_sawOpening;
        _sawOpening = roomToGather;
        return isNew;
    }

    /// <summary>
    /// Does he launch a charge? Only at an opening that has just appeared, never under a flee order nor at a
    /// man pulling out; then the die. The die is rolled only when the rest holds, as the core rolls it.
    /// </summary>
    /// <param name="stats">His effective stats; Aggression is read off them.</param>
    /// <param name="retreatRequested">The flee key was pressed for him.</param>
    /// <param name="targetRetreating">The target is pulling out.</param>
    /// <param name="openingIsNew">The answer of <see cref="SeeOpening"/>.</param>
    /// <param name="random">The fight's one seeded source.</param>
    public bool Launches(
        WarriorStats stats, bool retreatRequested, bool targetRetreating, bool openingIsNew, IRandomSource random) =>
        !retreatRequested
        && !targetRetreating
        && openingIsNew
        && random.Chance(Chance(stats));

    /// <summary>His chance of launching a charge at an opening — it comes out of his identity.</summary>
    public double Chance(WarriorStats stats) => Math.Clamp(
        Lerp(
            _tuning.ChargeChanceAtZeroAggression,
            _tuning.ChargeChanceAtMaxAggression,
            Math.Clamp(stats.Aggression / 100.0, 0, 1))
        * _classAppetite
        * _sideAppetite
        * _fieldAppetite,
        0,
        1);

    /// <summary>
    /// The charge starts: what was left of the last one is cleared, the opening is spent, the target is
    /// committed to, and the start is counted.
    /// </summary>
    /// <param name="target">The man he runs at.</param>
    /// <param name="elapsedSeconds">The fight's clock.</param>
    public void Begin(WarriorId target, double elapsedSeconds)
    {
        Clear();

        // The opening is spent. If there is still a gap when the charge ends, that is a new opening and he
        // decides again — a man who cuts down his target and finds a gap in front of him launching at the
        // next one depends on this.
        _sawOpening = false;

        Target = target;
        Started++;
        StartSecondsSum += elapsedSeconds;
        LastStartSeconds = elapsedSeconds;
    }

    /// <summary>A blow scattered the windup: the charge is gone, and counted as broken.</summary>
    public void Break()
    {
        Clear();
        Broken++;
    }

    /// <summary>Is this man the one the charge is committed to?</summary>
    public bool IsTarget(WarriorId id) => Target == id;

    /// <summary>
    /// He runs into an enemy's reach: is this enemy's free hit still owed on this charge? Marks it used.
    /// </summary>
    public bool PassesBy(WarriorId hunter) => _opportunists.Add(hunter);

    /// <summary>The target meets the run head-on — a die, rolled once a charge.</summary>
    /// <param name="random">The fight's one seeded source.</param>
    public bool Countered(IRandomSource random) => random.Chance(_tuning.ChargeTargetCounterChance);

    /// <summary>He paid a free hit on the run.</summary>
    public void OweHit() => OpportunitiesTaken++;

    /// <summary>The target's counter-hit landed: the run arrives without its momentum.</summary>
    public void LoseMomentum() => _momentumBroken = true;

    /// <summary>
    /// He reached the target: the run's clock and the free hits are reset, the momentum is caught at the run's
    /// speed unless it was broken on the way, and the arrival is counted.
    /// </summary>
    /// <param name="baseMoveSpeed">His walk, as the fight reads it.</param>
    public void Arrive(double baseMoveSpeed)
    {
        _seconds = 0;
        _opportunists.Clear();
        _bonusPending = !_momentumBroken;

        // The strike resolves on later ticks, by which time he is no longer running: the momentum is caught
        // at the moment of impact.
        _impactSpeed = baseMoveSpeed * _tuning.ChargeSpeedMultiplier;
        Connected++;
    }

    /// <summary>One more tick on the run; the answer is whether the run has gone on too long.</summary>
    public bool RunsOut()
    {
        _seconds += _tuning.TickSeconds;
        return _seconds >= _tuning.ChargeMaxSeconds;
    }

    /// <summary>
    /// His strike comes down: the momentum it carries, spent even on a miss. Never against a man pulling out —
    /// the momentum comes from crashing into an enemy who stands his ground.
    /// </summary>
    /// <param name="defenderRetreating">The man struck is pulling out.</param>
    /// <returns>The damage multiplier; 1 when there is no momentum to spend.</returns>
    public double SpendMomentum(bool defenderRetreating)
    {
        double impactSpeed = _impactSpeed;
        bool pending = _bonusPending;
        _bonusPending = false;

        return pending && !defenderRetreating
            ? 1 + (impactSpeed / _tuning.MoveSpeedAtMaxSpeed * _tuning.ChargeDamageAtFullSpeed)
            : 1.0;
    }

    /// <summary>The charge is gone — missed, cut short, bound or frozen; its counts stay.</summary>
    public void Clear()
    {
        _bonusPending = false;
        _impactSpeed = 0;
        _momentumBroken = false;
        _seconds = 0;
        Target = null;
        _opportunists.Clear();
    }

    private static double Lerp(double from, double to, double t) => from + ((to - from) * t);
}
