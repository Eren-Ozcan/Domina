using Domina.Core.Combat;

namespace Domina.Game.Combat;

/// <summary>
/// The poison in a man's blood in the engine's fight: the dose, its two clocks, who gave it, and what it cost.
/// </summary>
/// <remarks>
/// <para>
/// Phase C, slice 3 (docs/engine-bed/2026-12-phase-c-3-poison/): the poison of <see cref="Battle"/>, which
/// lived on the engine-free <see cref="Combatant"/>, moved onto the man who carries it. Like the armour it is
/// pure rule with no geometry, so it carries no engine call, and its state is read by others — the speed, the
/// attack cycle, Accuracy and Evasion through <see cref="Grip"/>, the poisoner's step back, the HUD and the
/// summary — all of them here now.
/// </para>
/// <para>
/// The rule is <see cref="Battle"/>'s, unchanged (docs/GDD.md §4): the dose accumulates up to
/// <see cref="CombatTuning.PoisonMaxDose"/> while the timer restarts on every strike; the tick clock starts
/// only when the first dose enters clean blood; each tick costs <see cref="CombatTuning.PoisonDamagePerTick"/>
/// times the dose, through neither armour nor Defence. What the tick does to his health, and his death by it,
/// stay the fight's to carry out: his health is not a slice of its own yet.
/// </para>
/// </remarks>
internal sealed class Poison(CombatTuning tuning)
{
    /// <summary>The time left until the next tick; poison runs on its own clock, not on the fight's step.</summary>
    private double _tickTimer;

    /// <summary>The strength of the poison in his blood. 0 = clean.</summary>
    public double Dose { get; private set; }

    /// <summary>The time left until the poison runs out.</summary>
    public double SecondsLeft { get; private set; }

    /// <summary>Who gave the last dose — the man the damage is credited to.</summary>
    public Fighter? Source { get; private set; }

    /// <summary>Is he poisoned?</summary>
    public bool IsPoisoned => Dose > 0 && SecondsLeft > 0;

    /// <summary>How far the dose has gone, as a share of the cap (0-1): the one reading the afflictions take.</summary>
    /// <remarks>
    /// A share of <see cref="CombatTuning.PoisonMaxDose"/> and not of the dose itself, so the sickness stops
    /// growing where the dose does and a poisoner cannot stack a man into a statue.
    /// </remarks>
    public double Grip => !IsPoisoned || tuning.PoisonMaxDose <= 0
        ? 0
        : Math.Clamp(Dose / tuning.PoisonMaxDose, 0, 1);

    /// <summary>How many poisoned strikes he took.</summary>
    public int TimesPoisoned { get; private set; }

    /// <summary>How many poisoned strikes he landed.</summary>
    public int Inflicted { get; private set; }

    /// <summary>The poison damage he took.</summary>
    public double DamageTaken { get; private set; }

    /// <summary>The poison damage credited to him as the source.</summary>
    public double DamageDealt { get; private set; }

    /// <summary>
    /// Takes the dose of a poisoned strike: it adds to what is in his blood up to the cap, the timer restarts,
    /// and the giver becomes the source. No die is rolled.
    /// </summary>
    /// <param name="dose">The dose, the blade's potency already scaled by the giver's class.</param>
    /// <param name="source">The man who struck.</param>
    public void Take(double dose, Fighter source)
    {
        bool wasClean = !IsPoisoned;

        Dose = Math.Min(Dose + dose, tuning.PoisonMaxDose);
        SecondsLeft = tuning.PoisonSeconds;
        Source = source;

        // The clock is only started when the first dose enters clean blood: reset on every strike, a
        // fast poisoned weapon would cancel its own poison by endlessly postponing the damage.
        if (wasClean)
        {
            _tickTimer = tuning.PoisonTickSeconds;
        }

        TimesPoisoned++;
        source.Poison.Inflicted++;
    }

    /// <summary>
    /// Advances the poison's clocks by one step of the fight; when the tick clock comes round, prices the tick
    /// and credits it to the source.
    /// </summary>
    /// <param name="damage">The tick's damage, when there is one.</param>
    /// <param name="source">The man the tick is credited to, read before the poison can run out.</param>
    /// <returns>True if a tick fell on this step.</returns>
    public bool Advance(out double damage, out Fighter? source)
    {
        damage = 0;
        source = null;

        if (!IsPoisoned)
        {
            return false;
        }

        SecondsLeft -= tuning.TickSeconds;
        _tickTimer -= tuning.TickSeconds;

        if (_tickTimer > 0)
        {
            if (SecondsLeft <= 0)
            {
                Clear();
            }

            return false;
        }

        damage = tuning.PoisonDamagePerTick * Dose;
        DamageTaken += damage;

        source = Source;
        if (source is not null)
        {
            source.Poison.DamageDealt += damage;
        }

        _tickTimer += tuning.PoisonTickSeconds;

        if (SecondsLeft <= 0)
        {
            Clear();
        }

        return true;
    }

    /// <summary>Clears the poison — dose, clocks and source together.</summary>
    private void Clear()
    {
        Dose = 0;
        SecondsLeft = 0;
        _tickTimer = 0;
        Source = null;
    }
}
