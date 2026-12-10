using Domina.Chat;
using Domina.Core.Model;

namespace Domina.Presentation.Tests;

/// <summary>What the chat does between fights is told on one slip at a time, however much of it there is.</summary>
public class ChatTidingsTests
{
    private static readonly string[] Names = ["Ayame", "Goro", "Hana", "Kenji", "Ren"];

    private static string? NameOf(WarriorId id) => id.Value < Names.Length ? Names[id.Value] : null;

    private static NamedHonorSettled Spoke(int man, double honour = 0.4, int voices = 1) =>
        new(new WarriorId(man), honour, voices);

    private static HeroRefused Gave(int bits) => new(
        new ChatDonation(ChatPlatform.Fake, "Generous_1", DateTimeOffset.UnixEpoch, bits, string.Empty),
        HeroRefusal.NoScale);

    [Fact]
    public void AVoiceIsGatheredThenToldOnce()
    {
        ChatTidings tidings = new();
        tidings.Hear([Spoke(3)], NameOf, now: 10);
        tidings.Hear([Spoke(3)], NameOf, now: 10.5);

        Assert.Null(tidings.Next(11, seen: true));
        Assert.Equal(
            new ChatSlip("The chat spoke of Kenji", "Honour +0.8, from 2 voices."),
            tidings.Next(10 + ChatTidings.Gathers, seen: true));
        Assert.Null(tidings.Next(60, seen: true));
    }

    [Fact]
    public void AFloodIsOneSlipAndTheRestWaitsForItsTurn()
    {
        ChatTidings tidings = new();
        int slips = 0;

        // Two minutes of twenty voices a second, a frame at a time.
        for (int frame = 0; frame < 120 * 20; frame++)
        {
            double now = frame / 20.0;
            tidings.Hear([Spoke(frame % 5)], NameOf, now: now);
            slips += tidings.Next(now, seen: true) is null ? 0 : 1;
        }

        Assert.InRange(slips, 10, 120 / (int)ChatTidings.Stands);
    }

    [Fact]
    public void ManyMenAreCutToThreeNames()
    {
        ChatTidings tidings = new();
        tidings.Hear([Spoke(0), Spoke(1, -0.8, voices: 2), Spoke(2), Spoke(3), Spoke(4)], NameOf, now: 0);

        Assert.Equal(
            new ChatSlip("The chat spoke of 5 men", "Honour: Goro -0.8  ·  Ayame +0.4  ·  Hana +0.4  ·  and 2 others."),
            tidings.Next(5, seen: true));
    }

    [Fact]
    public void WhatIsSaidOutOfSightWaitsForTheYard()
    {
        ChatTidings tidings = new();
        tidings.Hear([Spoke(0)], NameOf, now: 0);

        Assert.Null(tidings.Next(50, seen: false));
        Assert.NotNull(tidings.Next(51, seen: true));
    }

    /// <summary>He is not named, and nothing is promised for it.</summary>
    [Fact]
    public void AGiftIsReportedWithoutTheGiver()
    {
        ChatTidings tidings = new();
        tidings.Hear([Gave(100), Gave(50)], NameOf, now: 0);

        ChatSlip slip = tidings.Next(5, seen: true)!.Value;

        Assert.Equal("150 Bits, in 2 gifts. It changes nothing in the yard.", slip.Line);
        Assert.DoesNotContain("Generous", slip.Title + slip.Line, StringComparison.Ordinal);
    }

    [Fact]
    public void AManWhoIsGoneAndAnotherTermAreNotTold()
    {
        ChatTidings tidings = new();
        tidings.Hear([Spoke(99)], NameOf, now: 0);
        Assert.Null(tidings.Next(5, seen: true));

        tidings.Hear([Spoke(1)], NameOf, now: 6);
        tidings.Forget();
        Assert.Null(tidings.Next(20, seen: true));
    }
}
