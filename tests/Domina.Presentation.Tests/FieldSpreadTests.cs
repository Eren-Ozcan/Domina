using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>
/// The spread is drawing only, so what is protected is what the drawing may still claim: who is left of
/// whom, who is nearer, that nobody is painted far from his own ground, and that nothing shakes.
/// </summary>
public class FieldSpreadTests
{
    private const double Frame = 1 / 60.0;

    private static readonly ArenaLayout Layout = new();

    private static ArenaChoreography Choreography() => new(Layout);

    private static IReadOnlyDictionary<WarriorId, FieldSpot> Settle(
        FieldSpread spread,
        IReadOnlyList<CombatantSnapshot> men,
        int frames = 240)
    {
        ArenaChoreography choreography = Choreography();
        IReadOnlyDictionary<WarriorId, FieldSpot> spots = spread.Place(men, choreography, Frame);

        for (int i = 1; i < frames; i++)
        {
            spots = spread.Place(men, choreography, Frame);
        }

        return spots;
    }

    private static List<CombatantSnapshot> Heap(int count, double x = 500, double y = 200) =>
        [.. Enumerable.Range(1, count).Select(id => TestSnapshots.Of(
            id,
            id % 2 == 0 ? Battle.EnemyTeam : Battle.PlayerTeam,
            position: new ArenaPoint(x, y)))];

    private static float Away(FieldSpot spot) => MathF.Sqrt(
        MathF.Pow(spot.Drawn.X - spot.True.X, 2) + MathF.Pow(spot.Drawn.Y - spot.True.Y, 2));

    [Fact]
    public void ManStandingAloneIsDrawnWhereHeStands()
    {
        FieldSpot spot = Settle(new FieldSpread(Layout), Heap(1))[new WarriorId(1)];

        Assert.Equal(0, Away(spot), 0.5);
    }

    [Fact]
    public void SevenMenOnOneSpotAreAllOpenedUp()
    {
        FieldSpread spread = new(Layout);
        List<FieldSpot> spots = [.. Settle(spread, Heap(7)).Values];

        for (int a = 0; a < spots.Count; a++)
        {
            for (int b = a + 1; b < spots.Count; b++)
            {
                float x = (spots[a].Drawn.X - spots[b].Drawn.X) / spread.ReachX;
                float y = (spots[a].Drawn.Y - spots[b].Drawn.Y) / spread.ReachY;
                Assert.True((x * x) + (y * y) > 0.2f, $"{a} and {b} are still one figure");
            }
        }
    }

    [Theory]
    [InlineData(500, 200)]
    [InlineData(0, 0)]
    [InlineData(1000, 400)]
    public void NobodyIsPaintedPastTheLimit(double x, double y)
    {
        FieldSpread spread = new(Layout);

        Assert.All(Settle(spread, Heap(8, x, y)).Values, spot =>
        {
            Assert.InRange(MathF.Abs(spot.Drawn.X - spot.True.X), 0, spread.LimitX + 0.5f);
            Assert.InRange(MathF.Abs(spot.Drawn.Y - spot.True.Y), 0, spread.LimitY + 0.5f);
            Assert.True(Away(spot) <= spread.Limit + 0.5f);
        });
    }

    [Fact]
    public void TheOrderAcrossAndIntoTheFieldIsKept()
    {
        List<CombatantSnapshot> men =
        [
            .. Enumerable.Range(0, 7).Select(i => TestSnapshots.Of(
                i + 1,
                i % 2 == 0 ? Battle.PlayerTeam : Battle.EnemyTeam,
                position: new ArenaPoint(480 + (i * 9), 180 + (i * 37 % 60)))),
        ];

        List<FieldSpot> spots = [.. Settle(new FieldSpread(Layout), men).Values];

        List<FieldSpot> across = [.. spots.OrderBy(spot => spot.True.X)];
        List<FieldSpot> back = [.. spots.OrderBy(spot => spot.True.Y)];

        for (int i = 1; i < spots.Count; i++)
        {
            Assert.True(across[i].Drawn.X >= across[i - 1].Drawn.X - 0.5f);
            Assert.True(back[i].Drawn.Y >= back[i - 1].Drawn.Y - 0.5f);
        }
    }

    /// <summary>The line a side forms up in: one straight behind another, which hides every head but one.</summary>
    [Fact]
    public void MenStraightBehindOneAnotherAreEachClearOfTheNext()
    {
        List<CombatantSnapshot> file =
        [
            TestSnapshots.Of(1, position: new ArenaPoint(200, 120)),
            TestSnapshots.Of(2, position: new ArenaPoint(200, 200)),
            TestSnapshots.Of(3, position: new ArenaPoint(200, 280)),
        ];

        FieldSpread spread = new(Layout);
        List<ScenePoint> at = [.. Settle(spread, file).Values.OrderBy(spot => spot.True.Y).Select(spot => spot.Drawn)];

        for (int i = 1; i < at.Count; i++)
        {
            float x = (at[i].X - at[i - 1].X) / spread.ReachX;
            float y = (at[i].Y - at[i - 1].Y) / spread.ReachY;
            Assert.True((x * x) + (y * y) > 0.8f, $"{i - 1} stands in front of {i}: {string.Join(", ", at)}");
        }
    }

    [Fact]
    public void MenDoNotShakeWhileNobodyMoves()
    {
        FieldSpread spread = new(Layout);
        ArenaChoreography choreography = Choreography();
        List<CombatantSnapshot> men = Heap(7);
        IReadOnlyDictionary<WarriorId, FieldSpot> last = Settle(spread, men);

        for (int i = 0; i < 120; i++)
        {
            IReadOnlyDictionary<WarriorId, FieldSpot> now = spread.Place(men, choreography, Frame);
            Assert.All(now, one => Assert.InRange(
                MathF.Abs(one.Value.Drawn.X - last[one.Key].Drawn.X) + MathF.Abs(one.Value.Drawn.Y - last[one.Key].Drawn.Y),
                0,
                1f));
            last = now;
        }
    }

    /// <summary>Two men trading a step of ground must not throw the whole picture across the field.</summary>
    [Fact]
    public void NoFigureJumpsBetweenTwoFrames()
    {
        FieldSpread spread = new(Layout);
        ArenaChoreography choreography = Choreography();
        IReadOnlyDictionary<WarriorId, FieldSpot>? last = null;

        for (int i = 0; i < 600; i++)
        {
            double sway = Math.Sin(i * 0.15) * 6;
            List<CombatantSnapshot> men =
            [
                .. Enumerable.Range(1, 7).Select(id => TestSnapshots.Of(
                    id,
                    id % 2 == 0 ? Battle.EnemyTeam : Battle.PlayerTeam,
                    position: new ArenaPoint(500 + (id % 2 == 0 ? sway : -sway), 200 + (id * 2)))),
            ];

            IReadOnlyDictionary<WarriorId, FieldSpot> now = spread.Place(men, choreography, Frame);

            if (last is not null)
            {
                foreach ((WarriorId id, FieldSpot spot) in now)
                {
                    float moved = MathF.Abs(spot.Drawn.X - last[id].Drawn.X) + MathF.Abs(spot.Drawn.Y - last[id].Drawn.Y);
                    Assert.True(moved < 30, $"{id} jumped {moved} at frame {i}");
                }
            }

            last = now;
        }
    }

    [Fact]
    public void LeavingManIsNotHeldAtTheEdge()
    {
        List<CombatantSnapshot> men =
        [
            .. Heap(4, x: 20),
            TestSnapshots.Of(9, state: CombatState.Retreating, position: new ArenaPoint(-60, 200)),
        ];

        FieldSpot spot = Settle(new FieldSpread(Layout), men)[new WarriorId(9)];

        Assert.Equal(spot.True.X, spot.Drawn.X, 0.5);
        Assert.True(spot.Drawn.X < Layout.Project(new ArenaPoint(0, 200)).X);
    }

    [Fact]
    public void DeadManLiesWhereHeFellAndPushesNobody()
    {
        FieldSpread spread = new(Layout);
        FieldSpot fell = Settle(spread, Heap(5))[new WarriorId(1)];

        List<CombatantSnapshot> after = Heap(5);
        after[0] = TestSnapshots.Of(1, state: CombatState.Dead, health: 0, position: new ArenaPoint(500, 200));
        FieldSpot lies = Settle(spread, after)[new WarriorId(1)];

        Assert.Equal(fell.Drawn.X, lies.Drawn.X, 0.5);
        Assert.Equal(fell.Drawn.Y, lies.Drawn.Y, 0.5);

        FieldSpot alone = Settle(new FieldSpread(Layout), [after[0], after[1]])[new WarriorId(2)];
        Assert.Equal(0, Away(alone), 0.5);
    }

    /// <summary>Four men killed on one spot are four men on the ground, not one heap.</summary>
    [Fact]
    public void TheFallenLieClearOfOneAnotherAndThenStay()
    {
        FieldSpread spread = new(Layout);
        List<CombatantSnapshot> men = Heap(8);

        for (int dead = 0; dead < 4; dead++)
        {
            men[dead] = TestSnapshots.Of(dead + 1, state: CombatState.Dead, health: 0, position: new ArenaPoint(500, 200));
            Settle(spread, men, 90);
        }

        IReadOnlyDictionary<WarriorId, FieldSpot> lie = Settle(spread, men, 60);
        ScenePoint[] at = [.. Enumerable.Range(1, 4).Select(id => lie[new WarriorId(id)].Drawn)];

        for (int a = 0; a < at.Length; a++)
        {
            for (int b = a + 1; b < at.Length; b++)
            {
                Assert.True(MathF.Abs(at[a].X - at[b].X) > 120 || MathF.Abs(at[a].Y - at[b].Y) > 45, string.Join(", ", at));
            }
        }

        IReadOnlyDictionary<WarriorId, FieldSpot> later = Settle(spread, men);
        Assert.All(Enumerable.Range(1, 4), id => Assert.Equal(lie[new WarriorId(id)].Drawn.X, later[new WarriorId(id)].Drawn.X, 0.5));
    }

    [Fact]
    public void NobodyOnTheFieldIsNotAnError() =>
        Assert.Empty(new FieldSpread(Layout).Place([], Choreography(), Frame));
}
