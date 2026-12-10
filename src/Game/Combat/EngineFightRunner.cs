using Domina.Core.Combat;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// The fight the game fights: <see cref="EngineFight"/>, every fix on, over the C# ground its tuning names.
/// </summary>
/// <remarks>
/// <para>
/// Every fight a player meets starts here. The arena <see cref="Open"/>s one and steps it live; the screens
/// that resolve a fight unwatched, the books' re-runs and the journal's replay ask for it whole
/// (<see cref="Fight"/>). Both are the same call underneath, which is why watching a fight cannot change it.
/// </para>
/// <para>
/// It touches no engine object, so it needs neither Godot's physics server nor the bed (an export leaves
/// Bed/ out), and holds no state, so one instance serves every caller. <see cref="GodotFightRunner"/> is the
/// bed's: that one can put the same fight on the server, and measures it.
/// </para>
/// </remarks>
internal sealed class EngineFightRunner : IFightRunner
{
    public static EngineFightRunner Instance { get; } = new();

    private EngineFightRunner()
    {
    }

    /// <summary>Sets a fight up to be watched: nothing has moved until it is stepped.</summary>
    public static ILiveFight Open(BattleSetup setup, IRandomSource random) => New(setup, random);

    public BattleResult Fight(BattleSetup setup, IRandomSource random) => New(setup, random).Run();

    /// <summary>The C# ground a fight's tuning names, as <see cref="Battle"/> reads it.</summary>
    internal static IArenaSpace GroundFor(CombatTuning tuning) => tuning.Ground == ArenaGround.Kinematic
        ? new KinematicArenaSpace(tuning)
        : new SlideArenaSpace(tuning);

    // A ground of its own for every fight: a watched one is open for minutes, and a space carries one at a time.
    private static EngineFight New(BattleSetup setup, IRandomSource random)
    {
        ArgumentNullException.ThrowIfNull(setup);
        return new EngineFight(setup, random, GroundFor(setup.Tuning));
    }
}
