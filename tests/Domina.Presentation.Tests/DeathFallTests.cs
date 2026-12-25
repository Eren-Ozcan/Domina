using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Presentation.Tests;

/// <summary>
/// How a man was killed is read off the events and shown in the way he falls. The angles are the drawing's own;
/// what is tested is which fall it is, when he is down, and that the same fight always falls alike.
/// </summary>
public class DeathFallTests
{
    private const double _frame = 1.0 / 60;

    private static readonly WarriorId _man = new(1);
    private static readonly WarriorId _foe = new(2);

    private static WarriorFall Killed(ItemArtKind weapon, params BattleEvent[] events) =>
        Assert.Single(new DeathReader(id => id == _foe ? weapon : ItemArtKind.Katana).Drain(events));

    private static AttackLanded Hit(double at = 1) => new(at, _foe, _man, 40, 0);

    private static WarriorDied Death(DeathCause cause = DeathCause.Wounds, double at = 1) => new(at, _man, cause);

    [Theory]
    [InlineData(ItemArtKind.Katana, DeathKind.Cut)]
    [InlineData(ItemArtKind.Yari, DeathKind.Cut)]
    [InlineData(ItemArtKind.Jitte, DeathKind.Cut)]
    [InlineData(ItemArtKind.Tetsubo, DeathKind.Blow)]
    public void TheWeaponSaysHowHeFalls(ItemArtKind weapon, DeathKind kind) =>
        Assert.Equal(new WarriorFall(_man, kind, _foe, null), Killed(weapon, Hit(), Death()));

    [Fact]
    public void TheLastBlowIsTheOneThatCounts()
    {
        var shot = new ProjectileHit(2, _foe, _man, 20, 0);

        Assert.Equal(DeathKind.Missile, Killed(ItemArtKind.Tetsubo, Hit(), shot, Death(at: 2)).Kind);
        Assert.Equal(DeathKind.Blow, Killed(ItemArtKind.Tetsubo, shot, Hit(3), Death(at: 3)).Kind);
    }

    [Fact]
    public void PoisonIsNobodysBlow() =>
        Assert.Equal(
            new WarriorFall(_man, DeathKind.Poison, null, null),
            Killed(ItemArtKind.Tetsubo, Hit(), new PoisonTicked(4, _man, 3, 0), Death(DeathCause.Poison, at: 4)));

    [Theory]
    [InlineData(BodyPart.SwordArm, DeathKind.ArmLost)]
    [InlineData(BodyPart.LeftLeg, DeathKind.LegLost)]
    public void ALimbTakenByTheKillingBlowShowsInTheFall(BodyPart part, DeathKind kind) =>
        Assert.Equal(
            new WarriorFall(_man, kind, _foe, part),
            Killed(ItemArtKind.Nodachi, Hit(), new WarriorDismembered(1, _man, part), Death(DeathCause.GrievousBlow)));

    [Fact]
    public void ALimbLostLongAgoAndAnEyeDoNot()
    {
        Assert.Equal(DeathKind.Cut, Killed(
            ItemArtKind.Katana, Hit(), new WarriorDismembered(1, _man, BodyPart.OffArm), Hit(9), Death(at: 9)).Kind);
        Assert.Equal(DeathKind.Cut, Killed(
            ItemArtKind.Katana, Hit(), new WarriorDismembered(1, _man, BodyPart.Eye), Death(DeathCause.GrievousBlow)).Kind);
    }

    [Fact]
    public void WhatHeLostOrTookUpIsWhatHeStrikesWith()
    {
        var dropped = new WeaponDropped(0.5, _foe, "Tetsubo", null);
        var found = new WeaponPickedUp(0.8, _foe, "Tetsubo");

        Assert.Equal(DeathKind.Cut, Killed(ItemArtKind.Tetsubo, dropped, Hit(), Death()).Kind);
        Assert.Equal(DeathKind.Blow, Killed(ItemArtKind.Katana, dropped, found, Hit(), Death()).Kind);
    }

    [Theory]
    [InlineData(1, 100, 180, false)]
    [InlineData(1, 100, 20, true)]
    [InlineData(-1, 100, 180, true)]
    [InlineData(-1, 100, 20, false)]
    [InlineData(1, 100, 100, false)]
    public void ABlowFromBehindIsToldByTheWayHeFaces(int facing, double man, double striker, bool behind) =>
        Assert.Equal(behind, DeathFall.Behind(facing, man, striker));

    public static TheoryData<DeathKind, bool, bool> Falls => new()
    {
        // The kind, whether it came from behind, and whether he ends on his face.
        { DeathKind.Cut, false, true },
        { DeathKind.Cut, true, true },
        { DeathKind.Blow, false, false },
        { DeathKind.Blow, true, true },
        { DeathKind.Missile, false, false },
        { DeathKind.Missile, true, true },
        { DeathKind.Poison, false, true },
        { DeathKind.ArmLost, false, false },
        { DeathKind.ArmLost, true, true },
        { DeathKind.LegLost, false, false },
        { DeathKind.LegLost, true, true },
    };

    [Theory]
    [MemberData(nameof(Falls))]
    public void HeIsDownWhenTheFallIsHeardAndStaysDown(DeathKind kind, bool behind, bool onHisFace)
    {
        for (int lies = 0; lies < 3; lies++)
        {
            RigAnimator animator = Dying(new DeathFall(kind, behind), lies);
            RigPose halfway = Run(animator, DeathPoses.Down / 2);
            RigPose down = Run(animator, (DeathPoses.Down / 2) + _frame);

            Assert.True(MathF.Abs(halfway.RootRotation) < 1f);
            Assert.InRange(MathF.Abs(down.RootRotation), 1.25f, 1.55f);
            Assert.Equal(onHisFace, down.RootRotation > 0);
            Assert.Equal(0, down.RootOffsetX);
            Assert.Equal(down, Run(animator, 2));
        }
    }

    /// <summary>He goes down from the pose the blow found him in; nothing jumps on the frame he dies.</summary>
    [Theory]
    [MemberData(nameof(Falls))]
    public void TheFallStartsFromThePoseHeWasIn(DeathKind kind, bool behind, bool onHisFace)
    {
        _ = onHisFace;
        var animator = new RigAnimator { Fall = new DeathFall(kind, behind) };
        RigPose living = animator.Advance(CombatState.AttackWindup, 0.9, _frame);
        RigPose first = animator.Advance(CombatState.Dead, 0, 0.001);

        Assert.Equal(living.NearShoulder, first.NearShoulder, 1);
        Assert.Equal(living.Torso, first.Torso, 1);
        Assert.Equal(living.RootRotation, first.RootRotation, 1);
    }

    [Fact]
    public void EachKindIsItsOwnFall()
    {
        List<RigPose> lying = [];
        foreach (DeathKind kind in Enum.GetValues<DeathKind>())
        {
            lying.Add(Run(Dying(new DeathFall(kind), 0), 1));
        }

        Assert.Equal(lying.Count, lying.Distinct().Count());
    }

    [Fact]
    public void AFightWatchedTwiceHasTheSameDeaths()
    {
        List<WarriorFall> Watch(long seed)
        {
            BattleSetup setup = DemoRoster.Setup();
            var battle = new Battle(setup, new SeededRandom((ulong)seed));
            var reader = new DeathReader(id => ItemArtKinds.Of(
                setup.PlayerSide.Concat(setup.EnemySide).First(man => man.Id == id).Weapon));
            List<WarriorFall> falls = [];
            while (battle.Step())
            {
                falls.AddRange(reader.Drain(battle.Events));
            }

            falls.AddRange(reader.Drain(battle.Events));
            Assert.Equal(battle.Events.OfType<WarriorDied>().Select(d => d.Warrior), falls.Select(f => f.Warrior));
            return falls;
        }

        for (long seed = 1; seed <= 10; seed++)
        {
            Assert.Equal(Watch(seed), Watch(seed));
        }
    }

    private static RigAnimator Dying(DeathFall fall, int lies)
    {
        var animator = new RigAnimator { Fall = fall, Lies = lies };
        animator.Advance(CombatState.Idle, 0, _frame);
        return animator;
    }

    private static RigPose Run(RigAnimator animator, double seconds)
    {
        RigPose pose = default;
        for (double t = 0; t < seconds; t += _frame)
        {
            pose = animator.Advance(CombatState.Dead, 0, _frame);
        }

        return pose;
    }
}
