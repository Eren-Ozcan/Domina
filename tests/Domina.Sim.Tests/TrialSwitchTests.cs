using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;
using Domina.Sim;

namespace Domina.Sim.Tests;

/// <summary>The sim's <c>--trial</c>: off unless asked for, refused where it would be ignored, printed when used.</summary>
[Collection(SharedImplementBench.Name)]
public class TrialSwitchTests
{
    private static readonly string[] Season =
        ["--mode", "campaign", "--days", "25", "--campaigns", "12", "--accept-ratio", "2.0", "--offers", "on", "--market", "on", "--staff", "on"];

    [Fact]
    public void TheTrialAndItsNumberAreRead()
    {
        Assert.Equal(TrialRules.None, SimArgs.Parse([]).Options!.Trial);
        SimOptions options = SimArgs.Parse([.. Season, "--trial", "all", "--shoulder-block", "0.2"]).Options!;
        Assert.Equal(TrialRules.All, options.Trial);
        Assert.Equal(TrialRules.All, options.Campaign!.Trial);
        Assert.Equal(0.2, options.Tuning.ShoulderBlockBonus);
    }

    [Theory]
    [InlineData("--trial", "6")]
    [InlineData("--trial", "17")]
    [InlineData("--trial", "24")]
    [InlineData("--trial", "29")]
    [InlineData("--bridge-order", "tallest")]
    [InlineData("--trial", "3", "--shoulder-block", "0.2")]
    [InlineData("--trial", "2", "--shoulder-block", "2")]
    [InlineData("--mode", "campaign", "--trial", "17")]
    [InlineData("--mode", "campaign", "--offers", "on", "--trial", "17", "--ground", "kinematic")]
    public void WhatWouldBeIgnoredIsRefused(params string[] args) => Assert.NotNull(SimArgs.Parse(args).Error);

    [Theory]
    [InlineData("2")]
    [InlineData("5")]
    [InlineData("12a")]
    [InlineData("17")]
    [InlineData("19")]
    [InlineData("all")]
    public void TheSimOnTheCoreRefusesAFightsRule(string trial)
    {
        var error = new StringWriter();
        Assert.Equal(SimCli.ExitUsage, SimCli.Run([.. Season, "--trial", trial], TextWriter.Null, error));
        Assert.Contains("--fighter engine", error.ToString(), StringComparison.Ordinal);
    }

    /// <summary>The dojo's own rules run on the core, and the report names them.</summary>
    [Fact]
    public void TheDojosRulesRunOnTheCore()
    {
        var output = new StringWriter();
        Assert.Equal(SimCli.ExitOk, SimCli.Run([.. Season, "--trial", "27,28,29"], output, TextWriter.Null));
        Assert.Contains("Trial rules     : 27,28,29", output.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Asked for by name, none is what nobody asked for.</summary>
    [Fact]
    public void NoneIsTheReportAsItWas()
    {
        var plain = new StringWriter();
        var none = new StringWriter();
        SimCli.Run(Season, plain, TextWriter.Null);
        SimCli.Run([.. Season, "--trial", "none"], none, TextWriter.Null);

        static string Told(StringWriter report) => string.Join('\n', report.ToString().Split('\n').Where(l => !l.StartsWith("Wall clock", StringComparison.Ordinal)));
        Assert.Equal(Told(plain), Told(none));
        Assert.DoesNotContain("Trial", plain.ToString(), StringComparison.Ordinal);
    }

    /// <summary>A season hands the fight its rules and the board's fields.</summary>
    [Fact]
    public void TheFighterIsHandedTheRulesAndTheFields()
    {
        var runner = new Keeper();
        Assert.Equal(SimCli.ExitOk, SimCli.Run([.. Season, "--trial", "all"], TextWriter.Null, TextWriter.Null, runner));
        Assert.Equal([TrialRulesText.InTheFight], runner.Trials.Keys);
        Assert.True(runner.Fields.Count > 3, "The board dealt hardly any fields.");
    }

    /// <summary>Keeps what it is handed and fights it in the open under no rule.</summary>
    private sealed class Keeper : IFightRunner
    {
        public System.Collections.Concurrent.ConcurrentDictionary<TrialRules, bool> Trials { get; } = new();

        public System.Collections.Concurrent.ConcurrentDictionary<FieldFeature, bool> Fields { get; } = new();

        public BattleResult Fight(BattleSetup setup, IRandomSource random)
        {
            Trials[setup.Trial] = true;
            Fields[setup.Field] = true;
            return CoreFightRunner.Instance.Fight(setup with { Field = FieldFeature.Open, Trial = TrialRules.None }, random);
        }
    }
}
