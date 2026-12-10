using Domina.Core.Rng;

namespace Domina.Chat.Tests;

/// <summary>The opt-out name pool (GDD §8): who is in, for how long, and who is drawn first.</summary>
public class NamePoolTests
{
    private static readonly DateTimeOffset _t0 = new(2026, 12, 23, 20, 0, 0, TimeSpan.Zero);

    private static SeededRandom Random(ulong seed = 7) => new(seed);

    [Fact]
    public void EverybodyWhoSpokeIsInAndAnEmptyPoolDrawsNobody()
    {
        NamePool pool = new();
        Assert.Null(pool.Draw(Random(), _t0));

        pool.Hear("aoi", _t0);
        pool.Hear("ren", _t0);
        pool.Hear("AOI", _t0);

        Assert.Equal(2, pool.Candidates(_t0).Count);
    }

    [Fact]
    public void AViewerDropsOutAnHourAfterHisLastLine()
    {
        NamePool pool = new();
        pool.Hear("early", _t0);
        pool.Hear("aoi", _t0);
        pool.Hear("aoi", _t0.AddMinutes(30));

        Assert.Equal(2, pool.Candidates(_t0.AddHours(1)).Count);
        Assert.Equal(["aoi"], pool.Candidates(_t0.AddMinutes(61)));
        Assert.Empty(pool.Candidates(_t0.AddMinutes(91)));
    }

    /// <summary><c>!no</c> is not subject to the hour: talking on does not put him back.</summary>
    [Fact]
    public void NoHoldsForTheWholeSession()
    {
        NamePool pool = new();
        pool.Hear("aoi", _t0);
        pool.Leave("Aoi");
        pool.Hear("aoi", _t0.AddHours(5));

        Assert.True(pool.IsOptedOut("aoi"));
        Assert.Empty(pool.Candidates(_t0.AddHours(5)));
    }

    [Fact]
    public void JoinTakesBackANoOnlyWhereTheTuningSaysSo()
    {
        NamePool lenient = new();
        lenient.Leave("aoi");
        Assert.True(lenient.Join("aoi", _t0));
        Assert.Equal(["aoi"], lenient.Candidates(_t0));

        NamePool strict = new(new ChatTuning { JoinLiftsOptOut = false });
        strict.Leave("aoi");
        Assert.False(strict.Join("aoi", _t0));
        Assert.Empty(strict.Candidates(_t0));
    }

    [Fact]
    public void JoinIsDrawnFirstAndTheDrawSpendsIt()
    {
        for (ulong seed = 0; seed < 30; seed++)
        {
            NamePool pool = Crowd(20);
            pool.Join("asked", _t0);

            Assert.Equal("asked", pool.Draw(Random(seed), _t0));
        }

        NamePool once = Crowd(20);
        once.Join("asked", _t0);
        SeededRandom random = Random();
        Assert.Contains(Enumerable.Range(0, 5).Select(_ => once.Draw(random, _t0)), n => n != "asked");
    }

    [Fact]
    public void JoinPriorityFadesAfterAnHourEvenIfHeKeepsTalking()
    {
        DateTimeOffset later = _t0.AddMinutes(61);
        HashSet<string?> drawn = [];
        for (ulong seed = 0; seed < 30; seed++)
        {
            NamePool pool = new();
            pool.Join("asked", _t0);
            pool.Hear("asked", later);
            pool.Hear("aoi", later);
            drawn.Add(pool.Draw(Random(seed), later));
        }

        Assert.Equal(2, drawn.Count);
    }

    [Fact]
    public void ATakenOrFilteredNameIsNotDrawn()
    {
        NamePool pool = new(filter: new UsernameFilter(["rude"]));
        pool.Join("rude", _t0);
        pool.Join("kenji", _t0);
        pool.Hear("aoi", _t0);

        Assert.Equal("aoi", pool.Draw(Random(), _t0, name => name == "kenji"));
    }

    [Fact]
    public void TheSameSeedDrawsTheSameViewerWhateverOrderTheySpokeIn()
    {
        NamePool forwards = new();
        NamePool backwards = new();
        for (int i = 0; i < 20; i++)
        {
            forwards.Hear($"v{i}", _t0);
            backwards.Hear($"v{19 - i}", _t0);
        }

        Assert.Equal(forwards.Draw(Random(3), _t0), backwards.Draw(Random(3), _t0));
    }

    private static NamePool Crowd(int count)
    {
        NamePool pool = new();
        for (int i = 0; i < count; i++)
        {
            pool.Hear($"v{i}", _t0);
        }

        return pool;
    }
}
