using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

public class FightCuesTests
{
    private static readonly WarriorId Striker = new(1);
    private static readonly WarriorId Struck = new(2);

    private static FightCue[] Read(ItemArtKind held, bool plated, params BattleEvent[] events) =>
        [.. new FightCueReader(_ => held, _ => plated).Drain(events)];

    [Theory]
    [InlineData(ItemArtKind.Katana, false, SoundCue.Cut, HitMark.Blood)]
    [InlineData(ItemArtKind.Tetsubo, false, SoundCue.Blunt, HitMark.Dust)]
    [InlineData(ItemArtKind.Katana, true, SoundCue.Plate, HitMark.Sparks)]
    public void ABlowIsHeardByWhatStruckAndWhatItStruck(ItemArtKind held, bool plated, SoundCue sound, HitMark mark)
    {
        FightCue cue = Assert.Single(Read(held, plated, new AttackLanded(1, Striker, Struck, 4, 96)));

        Assert.Equal(sound, cue.Sound);
        Assert.Equal(mark, cue.Mark);
        Assert.Equal(Struck, cue.At);
        Assert.Equal(Striker, cue.From);
    }

    [Fact]
    public void AHeavierBlowIsMoreOfItAndTheManIsHeard()
    {
        FightCue light = Read(ItemArtKind.Katana, false, new AttackLanded(1, Striker, Struck, 1, 99))[0];
        FightCue[] heavy = Read(ItemArtKind.Katana, false, new AttackLanded(1, Striker, Struck, 40, 60));

        Assert.InRange(light.Strength, 0.01, heavy[0].Strength - 0.01);
        Assert.Contains(heavy, cue => cue.Sound == SoundCue.Grunt);
    }

    [Fact]
    public void AMissIsAirAndABlockIsSteel()
    {
        Assert.Equal(SoundCue.Swing, Assert.Single(Read(ItemArtKind.Katana, true, new AttackMissed(1, Striker, Struck))).Sound);
        Assert.Equal(SoundCue.HeavySwing, Assert.Single(Read(ItemArtKind.Nodachi, true, new AttackDodged(1, Striker, Struck))).Sound);

        FightCue block = Assert.Single(Read(ItemArtKind.Katana, false, new AttackBlocked(1, Striker, Struck, 2)));
        Assert.Equal((SoundCue.Clash, HitMark.Sparks), (block.Sound, block.Mark));
    }

    [Fact]
    public void ADeadManReachesTheGroundAfterHeDies() =>
        Assert.True(Assert.Single(Read(ItemArtKind.Katana, false, new WarriorDied(1, Struck, default))).Delay > 0);

    [Fact]
    public void AnEventIsReadOnce()
    {
        List<BattleEvent> events = [new BattleStarted(0)];
        FightCueReader reader = new(_ => ItemArtKind.Katana, _ => false);

        Assert.Single(reader.Drain(events));
        Assert.Empty(reader.Drain(events));
        events.Add(new AttackMissed(1, Striker, Struck));
        Assert.Single(reader.Drain(events));
    }
}
