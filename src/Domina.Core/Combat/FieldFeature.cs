namespace Domina.Core.Combat;

/// <summary>Who stands first on the narrow bridge, as the bed measures it (<see cref="CombatTuning.BridgeOrder"/>).</summary>
/// <remarks>Men who tie keep the roster's order between them.</remarks>
public enum BridgeOrder
{
    /// <summary>The order the party was handed over in, or what the fight's rules say (No. 19).</summary>
    Roster,

    /// <summary>The highest sum of stats first, the sum a recruit is priced by.</summary>
    Strongest,

    /// <summary>The lowest sum first.</summary>
    Weakest,

    /// <summary>The most health left first: the user's choice (<see cref="Model.TrialRules.BridgeHealthFirst"/>).</summary>
    Healthiest,

    /// <summary>The heaviest armour first.</summary>
    Armoured,

    /// <summary>The shortest weapon first, and men with something to throw behind the rest.</summary>
    ShortestReach,
}

/// <summary>What the ground a fight takes place on does to it (docs/GDD.md §4, "Field features").</summary>
/// <remarks>
/// <para>
/// The feature travels in <see cref="BattleSetup.Field"/> as a name and nothing more; what it is worth is in
/// <see cref="CombatTuning"/>, under "Field features". The rules themselves are the engine's fight's: the
/// frozen resolver (<see cref="Battle"/>) has none of them and refuses any field but <see cref="Open"/>.
/// </para>
/// <para>
/// A fight has one field. The GDD speaks of "which field it takes place on", so features are not combined.
/// </para>
/// </remarks>
public enum FieldFeature
{
    /// <summary>The empty plane: no rule of a fight is changed.</summary>
    Open,

    /// <summary>Men see less far: a wound in the distance goes unnoticed and a throw carries less far.</summary>
    Fog,

    /// <summary>Everyone walks slower and charges less; heavy kit pays twice.</summary>
    Mud,

    /// <summary>A strip too narrow for two men side by side: nobody can be surrounded.</summary>
    Bridge,

    /// <summary>Everyone aims worse, and the blow a man has not seen coming is heavier.</summary>
    Night,

    /// <summary>A wooden shield planted in the middle of the field: the man behind it is safe from throws.</summary>
    Tate,
}
