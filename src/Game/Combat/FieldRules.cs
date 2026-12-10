using Domina.Core.Combat;

namespace Domina.Game.Combat;

/// <summary>
/// What the field a fight takes place on does to the fight's own rules: the multipliers of docs/GDD.md §4,
/// "Field features".
/// </summary>
/// <remarks>
/// <para>
/// A field opens no rule set of its own. Each property here is a factor in a rule the fight already has, and on
/// the open field every one of them is the number that changes nothing — which is why the open field is the
/// fight it was, blow for blow. The men read theirs (<see cref="Throwing"/>, <see cref="Targeting"/>,
/// <see cref="Charging"/>, <see cref="Striking"/>); the fight reads the rest.
/// </para>
/// <para>
/// The two fields that are a place rather than a factor are the bridge, whose edges the ground enforces
/// (<see cref="IArenaSpace.Narrow"/>), and the tate, which stands somewhere (<see cref="Covers"/>).
/// </para>
/// </remarks>
internal sealed class FieldRules
{
    private static readonly FieldRules _open = new(CombatTuning.Default);

    private readonly CombatTuning _tuning;

    private FieldRules(CombatTuning tuning) => _tuning = tuning;

    /// <summary>The factor on every distance a man has to see over (fog).</summary>
    public double Sight { get; private init; } = 1;

    /// <summary>The factor on every man's walk, whatever he wears (mud).</summary>
    public double Speed { get; private init; } = 1;

    /// <summary>What a full weight of armour costs here on top: the kit's second punishment (mud).</summary>
    public double ArmorPenalty { get; private init; }

    /// <summary>The factor on the chance of taking an opening to charge (mud).</summary>
    public double Charge { get; private init; } = 1;

    /// <summary>The factor on every man's Accuracy (night).</summary>
    public double Accuracy { get; private init; } = 1;

    /// <summary>The factor on the first melee blow to land on a man (night).</summary>
    public double FirstBlow { get; private init; } = 1;

    /// <summary>Is the fight on a bridge: a strip the men stand on in file?</summary>
    public bool Bridge { get; private init; }

    /// <summary>Is a shield planted in the middle of the field?</summary>
    public bool Tate { get; private init; }

    /// <summary>The rules of the field a fight was set up on.</summary>
    public static FieldRules Of(BattleSetup setup)
    {
        CombatTuning t = setup.Tuning;
        return setup.Field switch
        {
            FieldFeature.Open => _open,
            FieldFeature.Fog => new(t) { Sight = t.FogSight },
            FieldFeature.Mud => new(t)
            {
                Speed = t.MudSpeed,
                ArmorPenalty = t.MudArmorPenaltyAtFullWeight,
                Charge = t.MudCharge,
            },
            FieldFeature.Bridge => new(t) { Bridge = true },
            FieldFeature.Night => new(t) { Accuracy = t.NightAccuracy, FirstBlow = t.NightFirstBlow },
            FieldFeature.Tate => new(t) { Tate = true },
            _ => throw new ArgumentException($"The engine's fight has no field '{setup.Field}'.", nameof(setup)),
        };
    }

    /// <summary>
    /// Does a planted shield stand between a throw and the man it arrives at, with the man close behind it?
    /// </summary>
    /// <remarks>
    /// The shield covers whoever is behind it, from either side: it belongs to the ground, not to a team. It has
    /// to be close to the man struck and not to the thrower, so nobody's own shield stops his own throw.
    /// </remarks>
    /// <param name="from">Where the throw was let go.</param>
    /// <param name="target">Where the man struck stands.</param>
    public bool Covers(ArenaPoint from, ArenaPoint target)
    {
        if (!Tate)
        {
            return false;
        }

        double shieldX = _tuning.ArenaWidth / 2;
        double behind = target.X - shieldX;
        double before = shieldX - from.X;

        // Opposite signs, or a man standing on the line itself: the wood is not between the two.
        if (behind * before <= 0 || Math.Abs(behind) > _tuning.TateCover)
        {
            return false;
        }

        double crossesAt = from.Y + ((target.Y - from.Y) * before / (target.X - from.X));
        return Math.Abs(crossesAt - (_tuning.ArenaDepth / 2)) <= _tuning.TateWidth / 2;
    }
}
