using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>Where the living go when the fight is over: off the dead, on the field, and not onto each other.</summary>
public class StandAsideTests
{
    private static readonly ArenaLayout Layout = new();

    private static readonly FallenGround One = new(860, 690, 1100, 750);

    private static ScenePoint Place(ScenePoint feet, IReadOnlyList<FallenGround> dead, params ScenePoint[] loose) =>
        new StandAside(Layout).Places([(new WarriorId(1), feet)], dead, loose)[new WarriorId(1)];

    private static void IsClear(ScenePoint at, IReadOnlyList<FallenGround> dead)
    {
        Assert.All(dead, one => Assert.True(StandAside.Between(at, one) >= StandAside.Room));
        Assert.InRange(at.X, 70, Layout.Width - 70);
        Assert.InRange(at.Y, Layout.BackGroundY, Layout.FrontGroundY);
    }

    [Fact]
    public void ManOnADeadOneStepsOffHim()
    {
        ScenePoint at = Place(new ScenePoint(1000, 730), [One]);

        IsClear(at, [One]);
        Assert.True(StandAside.Paces(new ScenePoint(1000, 730), at) < 400, "that is more than a step aside");
    }

    [Fact]
    public void HeGetsClearOfAPileOfThem()
    {
        FallenGround[] pile = [One, new(700, 640, 930, 700), new(1000, 760, 1260, 830), new(1040, 610, 1290, 670), new(640, 770, 900, 840)];

        IsClear(Place(new ScenePoint(960, 720), pile), pile);
    }

    [Fact]
    public void ManWhoIsClearAlreadyDoesNotMove()
    {
        ScenePoint feet = new(1400, 700);

        Assert.Equal(feet, Place(feet, [One]));
        Assert.Equal(feet, Place(feet, []));
    }

    /// <summary>The nearest free ground is off the field there, and he does not take it.</summary>
    [Theory]
    [InlineData(80, 850)]
    [InlineData(1840, 850)]
    [InlineData(80, 625)]
    [InlineData(1840, 625)]
    public void InACornerHeStaysOnTheField(float x, float y)
    {
        FallenGround[] dead = [new(x - 150, y - 50, x + 150, y + 10)];

        IsClear(Place(new ScenePoint(x, y), dead), dead);
    }

    [Fact]
    public void TwoMenDoNotPickTheSameSpot()
    {
        IReadOnlyDictionary<WarriorId, ScenePoint> places = new StandAside(Layout).Places(
            [(new WarriorId(1), new ScenePoint(1000, 730)), (new WarriorId(2), new ScenePoint(1002, 730))], [One], []);

        ScenePoint one = places[new WarriorId(1)];
        ScenePoint other = places[new WarriorId(2)];
        IsClear(one, [One]);
        IsClear(other, [One]);
        Assert.True(MathF.Abs(one.X - other.X) >= StandAside.ManWide || MathF.Abs(one.Y - other.Y) >= 80);
    }

    /// <summary>Nor does he take the spot of one who had no need to move.</summary>
    [Fact]
    public void HeKeepsOffAManWhoStayed()
    {
        ScenePoint free = Place(new ScenePoint(1080, 730), [One]);
        IReadOnlyDictionary<WarriorId, ScenePoint> places = new StandAside(Layout).Places(
            [(new WarriorId(1), new ScenePoint(1080, 730)), (new WarriorId(2), free)], [One], []);

        Assert.Equal(free, places[new WarriorId(2)]);
        Assert.True(MathF.Abs(places[new WarriorId(1)].X - free.X) >= StandAside.ManWide || MathF.Abs(places[new WarriorId(1)].Y - free.Y) >= 80);
    }

    [Fact]
    public void HeDoesNotStandInFrontOfALooseWeapon()
    {
        ScenePoint feet = new(1080, 730);
        ScenePoint free = Place(feet, [One]);
        ScenePoint weapon = new(free.X, free.Y - 20);

        ScenePoint at = Place(feet, [One], weapon);

        IsClear(at, [One]);
        Assert.False(MathF.Abs(at.X - weapon.X) < StandAside.ManWide && weapon.Y < at.Y && weapon.Y > at.Y - 200);
    }

    [Fact]
    public void OnTheBridgeHeOnlyGoesAlongIt()
    {
        ScenePoint at = new StandAside(Layout) { IntoTheField = false }
            .Places([(new WarriorId(1), new ScenePoint(1000, 733))], [One], [])[new WarriorId(1)];

        Assert.Equal(733, at.Y);
        Assert.True(StandAside.Between(at, One) >= StandAside.Room);
    }

    [Fact]
    public void TheGroundUnderAManTakesInTheThicknessOfHisLimbs()
    {
        FallenGround ground = FallenGround.Under(
            [new BodyPiece(new ScenePoint(100, 50), new ScenePoint(200, 50), 20), new BodyPiece(new ScenePoint(150, 40), new ScenePoint(150, 90), 10)]);

        Assert.Equal(new FallenGround(100, 40, 200, 90), ground);
    }

    [Theory]
    [InlineData(20)]
    [InlineData(300)]
    public void TheWalkStartsAndEndsAtAStandAndNeverJumps(float far)
    {
        AsideWalk walk = new(new ScenePoint(500, 700), new ScenePoint(500 - far, 700));
        Assert.Equal((walk.From, 0f, 0f), walk.After(0));
        Assert.Equal((walk.To, far, 0f), walk.After(walk.Seconds + 1));
        Assert.Equal(-1, walk.Facing);

        float last = 0;
        for (double at = 0; at < walk.Seconds + 0.1; at += 1 / 60.0)
        {
            (ScenePoint spot, float gone, _) = walk.After(at);
            Assert.InRange(gone - last, -0.01f, (AsideWalk.Speed / 60) + 0.05f);
            Assert.Equal(500 - gone, spot.X, 1f);
            last = gone;
        }

        Assert.Equal(far, last, 0.5f);
    }

    /// <summary>It is a walk and not a slide: the legs change over, and by the ground covered and not the clock.</summary>
    [Fact]
    public void TheLegsGoByTheGroundHeCovers()
    {
        RigPose At(float gone, float pace) => new RigAnimator { Walk = (gone, pace) }.Advance(CombatState.Idle, 0, 0);

        RigPose stands = new RigAnimator().Advance(CombatState.Idle, 0, 0);
        Assert.Equal(stands, At(50, 0));

        // A negative hip is the thigh swung forward: half a turn on, the other leg is the one ahead.
        Assert.True(At(0, 1).NearHip < At(0, 1).FarHip);
        Assert.True(At(88, 1).FarHip < At(88, 1).NearHip);
        Assert.Equal(At(0, 1).NearHip, At(176, 1).NearHip, 0.001f);
    }
}
