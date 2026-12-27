using Domina.Core.Model;

namespace Domina.Presentation.Tests;

public class ArmouryLinesTests
{
    [Fact]
    public void ARefusedMendingNamesThePartItLeaves() => Assert.All(
        Enum.GetValues<HitLocation>(),
        part => Assert.Equal(
            $"He marches with the {ArmouryLines.Part(part).ToLowerInvariant()} as it is.", ArmouryLines.AsItIs(part)));

    [Fact]
    public void ThePartsAreNamed() => Assert.Equal(
        ["Head", "Torso", "Sword arm", "Off arm", "Right leg", "Left leg"],
        Enum.GetValues<HitLocation>().Select(ArmouryLines.Part));

    [Fact]
    public void ABarePartIsNotCalledByTheCoresNameForIt()
    {
        Assert.Equal("bare", ArmouryLines.Worn(ArmorPiece.Bare));
        Assert.Equal("Heavy kote", ArmouryLines.Worn(ArmorPiece.HeavyKote));
    }

    [Theory]
    [InlineData(12, CounterRefusal.None, "Mend (12)", null)]
    [InlineData(12, CounterRefusal.TooExpensive, "Mend (12)", "The purse will not cover it.")]
    [InlineData(0, CounterRefusal.Nothing, "Mend", "There is nothing to mend.")]
    public void MendingIsPricedAndRefused(int price, CounterRefusal refusal, string button, string? because)
    {
        ArmorSlotRow slot = new(HitLocation.Head, ArmorPiece.Kabuto, 3, price, refusal, []);

        Assert.Equal(button, ArmouryLines.Mend(price));
        Assert.Equal(because, ArmouryLines.MendRefusal(slot));
    }

    [Theory]
    [InlineData(CounterRefusal.None, "")]
    [InlineData(CounterRefusal.TooExpensive, "The purse will not cover it.")]
    [InlineData(CounterRefusal.AlreadyCarried, "He already has it.")]
    [InlineData(CounterRefusal.NeedsSmith, "Plate is fitted by a smith of your own, in a plate works.")]
    [InlineData(
        CounterRefusal.NeedsForge, "The sword forge and its smith — and a blade forged once is not forged twice.")]
    [InlineData(CounterRefusal.Nothing, "There is nothing to mend.")]
    public void EveryRefusalOfTheCounterHasItsSentence(CounterRefusal refusal, string said) =>
        Assert.Equal(said, ArmouryLines.Refusal(refusal));

    [Fact]
    public void TheThrowingSlotIsReadFullAndEmpty()
    {
        Assert.Equal("nothing to throw", ArmouryLines.Throws(null));
        Assert.Equal("Yumi", ArmouryLines.Throws("Yumi"));
        Assert.Equal("His throwing slot is empty.", ArmouryLines.Carrying(null));
        Assert.Equal(
            "He carries Poisoned shuriken — 2 throws of 12 damage.",
            ArmouryLines.Carrying(ThrownWeapon.PoisonedShuriken()));
    }

    [Fact]
    public void AnImplementThatHasToBeTaughtSaysSo()
    {
        Assert.Equal(
            "Throwing spear  ·  2 × 26 damage  ·  range 520",
            ArmouryLines.ThrownTerms(new ThrownOffer(ThrownWeapon.ThrowingSpear(), 40, CounterRefusal.None, false)));
        Assert.Equal(
            "Yumi  ·  10 × 26 damage  ·  range 1200  ·  wasted in an untrained hand",
            ArmouryLines.ThrownTerms(new ThrownOffer(ThrownWeapon.Yumi(), 40, CounterRefusal.None, true)));
    }

    [Theory]
    [InlineData(null, "Yumi bought for 90 gold.")]
    [InlineData("", "Yumi bought for 90 gold.")]
    [InlineData("Shuriken", "Yumi bought for 90 gold. What he carried (Shuriken) is gone.")]
    public void WhatItTookThePlaceOfIsNamed(string? had, string said) =>
        Assert.Equal(said, ArmouryLines.ThrownBought("Yumi", 90, had));
}
