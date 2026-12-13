using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Core.Tests;

/// <summary>
/// A ground that stands every man where the test puts him, and lets nobody but a man leaving the field walk.
/// </summary>
/// <remarks>
/// Most of the rules of docs/GDD.md §4, §5 and §7 depend on who stands where: in front, behind, in reach,
/// a step out of it. Walking a fight into that shape takes seeds and luck; here the shape is written down.
/// </remarks>
/// <param name="places">Where each man stands, the player's side first.</param>
internal sealed class PlacedGround(params ArenaPoint[] places) : IArenaSpace
{
    /// <summary>The men walk where they mean to; bodies still do not stop each other.</summary>
    public bool Walks { get; init; }

    /// <summary>Stands a man somewhere else, from the next tick on.</summary>
    public void Place(int body, ArenaPoint at) => places[body] = at;

    public void Begin(int bodies) => Assert.Equal(places.Length, bodies);

    /// <summary>The bridge's strip: the men already stand where the test wrote them down.</summary>
    public void Narrow(double near, double far)
    {
    }

    public ArenaPoint Enter(int body, ArenaPoint at) => places[body];

    public ArenaPoint Settle(int body, ArenaPoint intended, bool passing)
    {
        if (Walks || passing)
        {
            places[body] = intended;
        }

        return places[body];
    }

    public void Leave(int body)
    {
    }
}

/// <summary>What the tests that hold one rule at a time share.</summary>
internal static class RuleFixtures
{
    /// <summary>
    /// Every die and every drain that is not the rule under test is off: a test turns its own back on.
    /// </summary>
    public static CombatTuning OneRule { get; } = CombatTuning.Default with
    {
        BasePanicChance = 0,
        BaseDismembermentChance = 0,
        BaseStunChance = 0,
        BaseDisarmChance = 0,
        StunDisarmChance = 0,
        CatchDisarmChance = 0,
        ChargeChanceAtZeroAggression = 0,
        ChargeChanceAtMaxAggression = 0,
        EscapeMishapChance = 0,
        StaminaRegenPerSecond = 0,
        LowStaminaThreshold = 0,
        StallGuardSeconds = 20,
    };

    /// <summary>A one-handed blade; it reaches 100.</summary>
    public static Weapon Blade(double attackSeconds = 1.0, double damage = 20) =>
        new("Test blade", WeaponClass.Cutting, damage, TwoHanded: false, attackSeconds);

    /// <summary>
    /// A blade that goes back and never comes down: its man stands committed to one enemy, faces him and
    /// harms nobody.
    /// </summary>
    public static Weapon Raised { get; } = Blade(attackSeconds: 100_000) with { Name = "Raised blade" };

    /// <summary>Steps until something has happened; fails if the fight ends or a minute passes without it.</summary>
    public static void StepUntil(Battle battle, Func<Battle, bool> happened)
    {
        for (int i = 0; i < 1200 && !happened(battle); i++)
        {
            if (!battle.Step())
            {
                break;
            }
        }

        Assert.True(happened(battle), "It never happened.");
    }

    /// <summary>Steps until the fight's clock has reached a moment.</summary>
    public static void StepTo(Battle battle, double seconds)
    {
        while (battle.ElapsedSeconds < seconds - 1e-6 && battle.Step())
        {
            // Step() checks the end condition itself.
        }
    }
}
