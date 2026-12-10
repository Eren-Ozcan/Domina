using Domina.Core.Combat;
using Domina.Core.Rng;
using Domina.Sim;

namespace Domina.Sim.Tests;

/// <summary>The sim's <c>--ai-crowd</c>: off unless asked for, refused where it would half work, and seen when it is on.</summary>
[Collection(SharedImplementBench.Name)]
public class AiCrowdSwitchTests
{
    private static readonly string[] _season =
        ["--mode", "campaign", "--campaigns", "3", "--days", "30", "--offers", "on", "--accept-ratio", "2.0", "--seed", "5"];

    private static string Run(IFightRunner? fighter, params string[] more)
    {
        var output = new StringWriter();
        Assert.Equal(SimCli.ExitOk, SimCli.Run([.. _season, .. more], output, TextWriter.Null, fighter));
        return string.Join('\n', output.ToString().Split('\n').Where(l => !l.StartsWith("Wall clock", StringComparison.Ordinal)));
    }

    [Fact]
    public void ItIsOffUnlessAskedForAndOffIsTheOldReport()
    {
        Assert.False(SimArgs.Parse(_season).Options!.Campaign!.UseAudience);
        Assert.Equal(Run(null), Run(null, "--ai-crowd", "off"));
        Assert.DoesNotContain("artificial crowd", Run(null), StringComparison.Ordinal);
    }

    /// <summary>Off, nobody asks the fighter for the event stream either: that is what the bed's speed was read on.</summary>
    [Fact]
    public void OnItMovesTheSeasonAndSaysHow()
    {
        var off = new Counter();
        var on = new Counter();
        string quiet = Run(off);
        string judged = Run(on, "--ai-crowd", "on");

        Assert.Equal(0, off.Streams);
        Assert.Equal(on.Fights, on.Streams);
        Assert.Contains($"({on.Fights} fights)", judged, StringComparison.Ordinal);
        Assert.NotEqual(quiet, judged[..judged.IndexOf("\nThe artificial crowd", StringComparison.Ordinal)]);
        Assert.Equal(judged, Run(null, "--ai-crowd", "on"));
    }

    [Theory]
    [InlineData("--ai-crowd", "loud", "--mode", "campaign", "--offers", "on")]
    [InlineData("--ai-crowd", "on")]
    [InlineData("--ai-crowd", "on", "--mode", "campaign")]
    public void WhatWouldBeIgnoredIsRefused(params string[] args) => Assert.NotNull(SimArgs.Parse(args).Error);

    private sealed class Counter : IFightRunner
    {
        public int Fights { get; private set; }

        public int Streams { get; private set; }

        public BattleResult Fight(BattleSetup setup, IRandomSource random)
        {
            Fights++;
            Streams += setup.CollectEvents ? 1 : 0;
            return CoreFightRunner.Instance.Fight(setup, random);
        }
    }
}
