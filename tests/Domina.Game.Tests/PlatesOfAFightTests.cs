using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Game.Combat;
using Domina.Presentation;

namespace Domina.Game.Tests;

/// <summary>The name plates over whole fights of the kind the arena shows, frame by frame and not only at rest.</summary>
/// <remarks>
/// The men are where the engine's fight puts them and are painted where the arena paints them. What needs the figure
/// itself, a head bent into a blow and the reach of an arm, is not in it.
/// </remarks>
public class PlatesOfAFightTests
{
    private const double Frame = 1 / 60.0;
    private const float Tall = 240f;
    private const float UnderTheCards = 335f;

    /// <summary>How far from its own place over his head a man's plate may be: the farthest place looked at, a corner up.</summary>
    private const float Farthest = 205f;

    /// <summary>Three against three on the arena's own demo roster.</summary>
    [Theory]
    [InlineData(1373)]
    [InlineData(11)]
    [InlineData(12)]
    [InlineData(13)]
    [InlineData(52)]
    public void NoTwoPlatesAreDrawnOverEachOtherInAnyFrame(int seed) => Watch(DemoRoster.Setup(), (ulong)seed);

    /// <summary>Four against four, where the knots are thicker.</summary>
    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(7)]
    [InlineData(21)]
    public void NorInAFightOfEight(int seed)
    {
        BattleSetup three = DemoRoster.Setup();
        Watch(
            three with
            {
                PlayerSide = [.. three.PlayerSide, new Warrior(new WarriorId(4), "Kenshin", WarriorStats.Recruit(), Weapon.Katana(), Armor.Medium())],
                EnemySide = [.. three.EnemySide, new Warrior(new WarriorId(104), "Ronin", WarriorStats.Recruit(), Weapon.Yari(), Armor.Light())],
            },
            (ulong)seed);
    }

    private static void Watch(BattleSetup setup, ulong seed)
    {
        ArenaLayout layout = new();
        ArenaChoreography choreography = new(layout);
        FieldSpread field = new(layout);
        PlateSpread plates = new();
        ILiveFight fight = EngineFightRunner.Open(setup, new SeededRandom(seed));
        Dictionary<WarriorId, float> wide = [];
        foreach (Warrior man in setup.PlayerSide)
        {
            wide[man.Id] = 20 + (man.Name.Length * 11);
        }

        double seconds = 0;
        int frames = 0;
        bool running = true;
        while (running)
        {
            seconds += Frame;
            while (running && fight.ElapsedSeconds < seconds)
            {
                running = fight.Step();
            }

            IReadOnlyList<CombatantSnapshot> men = fight.Snapshots();
            IReadOnlyDictionary<WarriorId, FieldSpot> spots = field.Place(men, choreography, Frame);
            PlateAsk[] asks =
            [
                .. men.Where(man => man.IsActive).Select(man => new PlateAsk(
                    man.Id,
                    spots[man.Id].Drawn,
                    Tall * field.ScaleAt(spots[man.Id].Drawn),
                    wide.GetValueOrDefault(man.Id, 58))),
            ];
            IReadOnlyDictionary<WarriorId, ScenePoint> places = plates.Place(asks, UnderTheCards, Frame);
            frames++;

            for (int a = 0; a < asks.Length; a++)
            {
                ScenePoint home = PlateSpread.OverHead(asks[a].Feet, asks[a].Head);
                ScenePoint his = places[asks[a].Id];
                float away = MathF.Sqrt(((his.X - home.X) * (his.X - home.X)) + ((his.Y - home.Y) * (his.Y - home.Y)));
                Assert.True(away <= Farthest, $"seed {seed}, {seconds:0.00} s: the plate of {asks[a].Id} is {away:0} away from him");

                for (int b = a + 1; b < asks.Length; b++)
                {
                    ScenePoint one = places[asks[a].Id];
                    ScenePoint other = places[asks[b].Id];
                    Assert.False(
                        MathF.Abs(one.X - other.X) < ((asks[a].Wide + asks[b].Wide) / 2) - 0.01f
                            && MathF.Abs(one.Y - other.Y) < PlateSpread.High - 0.01f,
                        $"seed {seed}, {seconds:0.00} s: the plates of {asks[a].Id} and {asks[b].Id}");
                }
            }
        }

        Assert.True(frames > 300, $"seed {seed} was over after {frames} frames");
    }
}
