using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>An authored stroke against the fight's clock: the blade is on the foe when the blow is resolved.</summary>
public class StrokeClipTests
{
    // The torso turns from 0 to 1 over the clip, so a pose says where in the clip it was taken.
    private static StrokeClip Ramp(double land) =>
        new([.. Enumerable.Range(0, 11).Select(i => new RigPose { Visible = true, Torso = i / 10f })], land);

    [Theory]
    [InlineData(0.3)]
    [InlineData(0.6)]
    public void TheWindupEndsAndTheRecoveryBeginsOnTheBlow(double land)
    {
        StrokeClip clip = Ramp(land);

        Assert.Equal(0, clip.Windup(0).Torso, 4);
        Assert.Equal(land, clip.Windup(1).Torso, 4);
        Assert.Equal(land, clip.Recovery(0).Torso, 4);
        Assert.Equal(1, clip.Recovery(1).Torso, 4);
    }

    [Fact]
    public void AClipWhoseBlowIsOutsideItIsRefused()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Ramp(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Ramp(1));
    }

    [Fact]
    public void TheAnimatorPlaysTheClipForABlowAndNotForAThrow()
    {
        var animator = new RigAnimator { Stroke = Ramp(0.6) };

        Assert.Equal(0.6, animator.Advance(CombatState.AttackWindup, 1, 0).Torso, 4);
        Assert.Equal(0.6, animator.Advance(CombatState.AttackRecovery, 0, 0).Torso, 4);
        Assert.NotEqual(0.6, animator.Advance(CombatState.ThrowWindup, 1, 0).Torso, 4);
    }

    [Fact]
    public void AThrowHasAClipOfItsOwn()
    {
        var animator = new RigAnimator { Stroke = Ramp(0.6), Throw = Ramp(0.4) };

        Assert.Equal(0.4, animator.Advance(CombatState.ThrowWindup, 1, 0).Torso, 4);

        // The step that lets it go adds no swing to it.
        animator.React(new RigReaction(new WarriorId(1), RigReactionKind.Throw));
        Assert.Equal(0.4, animator.Advance(CombatState.ThrowRecovery, 0, 0).Torso, 4);
        Assert.Equal(StrokeKind.Shoot, StrokeClip.ThrowOf(ItemArtKinds.Of(ThrownWeapon.Yumi())));
        Assert.Equal(StrokeKind.Throw, StrokeClip.ThrowOf(ItemArtKinds.Of(ThrownWeapon.Shuriken())));
    }

    /// <summary>A charge being gathered is answered by hitting him first; it must not read as a raised blade.</summary>
    [Fact]
    public void AChargeIsGatheredLowAndABlowHigh()
    {
        RigPose charge = new RigAnimator().Advance(CombatState.ChargeWindup, 0.6, 0);
        RigPose blow = new RigAnimator().Advance(CombatState.AttackWindup, 0.6, 0);

        Assert.True(charge.HipOffsetY > blow.HipOffsetY + 10);
        Assert.True(charge.NearShoulder > 0 && blow.NearShoulder < -1.5f);
    }

    /// <summary>The fight reports 20 times a second; the frames between two reports carry the stroke on.</summary>
    [Fact]
    public void TheStrokeMovesBetweenTwoStepsOfTheFightAndNeverPastTheNext()
    {
        var animator = new RigAnimator { Stroke = Ramp(0.5) };
        const double frame = 0.05 / 3;

        animator.Advance(CombatState.AttackWindup, 0, frame);
        animator.Advance(CombatState.AttackWindup, 0, frame);
        animator.Advance(CombatState.AttackWindup, 0, frame);
        float reported = animator.Advance(CombatState.AttackWindup, 0.3, frame).Torso;
        float between = animator.Advance(CombatState.AttackWindup, 0.3, frame).Torso;
        float held = animator.Advance(CombatState.AttackWindup, 0.3, 10).Torso;

        Assert.Equal(0.15, reported, 4);
        Assert.InRange(between, 0.16, 0.29);
        Assert.Equal(0.30, held, 4);
    }

    [Fact]
    public void EveryWeaponHasTheMotionItsShapeAsksFor()
    {
        Assert.Equal(StrokeKind.Cut, StrokeClip.KindOf(WarriorKit.ShapeOf(Weapon.Katana())));
        Assert.Equal(StrokeKind.Heavy, StrokeClip.KindOf(WarriorKit.ShapeOf(Weapon.Nodachi())));
        Assert.Equal(StrokeKind.Thrust, StrokeClip.KindOf(WarriorKit.ShapeOf(Weapon.Yari())));

        foreach (Weapon weapon in new[] { Weapon.Katana(), Weapon.Nodachi(), Weapon.Yari(), Weapon.Jitte(), Weapon.Sai(), Weapon.Tanto() })
        {
            Assert.Equal(StrokeClip.KindOf(WarriorKit.ShapeOf(weapon)), StrokeClip.KindOf(ItemArtKinds.Of(weapon)));
        }
    }
}
