using Domina.Core.Combat;
using Domina.Core.Rng;
using Domina.Sim;

namespace Domina.Sim.Tests;

/// <summary>The sim's <c>--field</c>: read, refused where it would be ignored, and printed when it is used.</summary>
[Collection(SharedImplementBench.Name)]
public class FieldSwitchTests
{
    private static SimOptions Parse(params string[] args)
    {
        ParsedArgs parsed = SimArgs.Parse(args);
        Assert.Null(parsed.Error);
        return parsed.Options!;
    }

    [Fact]
    public void TheFieldAndItsNumbersAreRead()
    {
        Assert.Equal(FieldFeature.Open, Parse().Field);
        Assert.Equal(FieldFeature.Bridge, Parse("--field", "bridge", "--bridge-width", "20").Field);

        CombatTuning mud = Parse("--field", "mud", "--mud-speed", "0.9", "--mud-armor", "0.3", "--mud-charge", "0.25").Tuning;
        Assert.Equal((0.9, 0.3, 0.25), (mud.MudSpeed, mud.MudArmorPenaltyAtFullWeight, mud.MudCharge));

        CombatTuning night = Parse("--field", "night", "--night-accuracy", "0.5", "--night-first-blow", "2").Tuning;
        Assert.Equal((0.5, 2.0), (night.NightAccuracy, night.NightFirstBlow));

        CombatTuning tate = Parse("--field", "tate", "--tate-width", "90", "--tate-cover", "70", "--tate-protection", "0.5").Tuning;
        Assert.Equal((90.0, 70.0, 0.5), (tate.TateWidth, tate.TateCover, tate.TateProtection));

        Assert.Equal(0.4, Parse("--field", "fog", "--fog-sight", "0.4").Tuning.FogSight);
        Assert.Equal(20, Parse("--field", "bridge", "--bridge-width", "20").Tuning.BridgeWidth);
    }

    [Theory]
    [InlineData("--field", "swamp")]
    [InlineData("--field", "7")]
    [InlineData("--field", "fog", "--fog-sight", "1.5")]
    [InlineData("--field", "mud", "--mud-speed", "0")]
    [InlineData("--field", "night", "--night-first-blow", "0.5")]
    [InlineData("--fog-sight", "0.5")]
    [InlineData("--field", "mud", "--bridge-width", "20")]
    [InlineData("--field", "fog", "--mode", "campaign")]
    [InlineData("--field", "bridge", "--ground", "kinematic")]
    public void WhatWouldBeIgnoredIsRefused(params string[] args) => Assert.NotNull(SimArgs.Parse(args).Error);

    /// <summary>The engine-free resolver has none of these rules, so the sim on it does not start.</summary>
    [Fact]
    public void TheSimOnTheCoreRefusesAField()
    {
        var error = new StringWriter();
        int exit = SimCli.Run(["--scenario", "duel", "--battles", "5", "--field", "fog"], TextWriter.Null, error);

        Assert.Equal(SimCli.ExitUsage, exit);
        Assert.Contains("--fighter engine", error.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Another fighter is handed the field, and the report names it; without one it says nothing new.</summary>
    [Fact]
    public void TheFighterIsHandedTheField()
    {
        var runner = new FieldKeeper();
        var output = new StringWriter();
        Assert.Equal(
            SimCli.ExitOk,
            SimCli.Run(["--scenario", "duel", "--battles", "5", "--field", "night"], output, TextWriter.Null, runner));
        Assert.Equal([FieldFeature.Night], runner.Seen);
        Assert.Contains("Field           : night", output.ToString(), StringComparison.Ordinal);

        var plain = new StringWriter();
        SimCli.Run(["--scenario", "duel", "--battles", "5"], plain, TextWriter.Null);
        Assert.DoesNotContain("Field ", plain.ToString(), StringComparison.Ordinal);
    }

    /// <summary>Keeps the fields it is handed and fights them in the open.</summary>
    private sealed class FieldKeeper : IFightRunner
    {
        public HashSet<FieldFeature> Seen { get; } = [];

        public BattleResult Fight(BattleSetup setup, IRandomSource random)
        {
            lock (Seen)
            {
                Seen.Add(setup.Field);
            }

            return CoreFightRunner.Instance.Fight(setup with { Field = FieldFeature.Open }, random);
        }
    }
}
