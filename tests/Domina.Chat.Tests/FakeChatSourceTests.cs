using Domina.Chat;

namespace Domina.Chat.Tests;

/// <summary>The fake chat behaves like a connection: silent until started, silent again once stopped.</summary>
public class FakeChatSourceTests
{
    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task NothingIsDeliveredBeforeStartOrAfterStop()
    {
        FakeChatSource chat = new();
        List<ChatEvent> seen = [];
        chat.Received += seen.Add;

        chat.Say("aoi", "before");
        await chat.StartAsync(CancellationToken.None);
        chat.Say("aoi", "during");
        await chat.StopAsync();
        chat.Say("aoi", "after");

        Assert.Equal("during", Assert.IsType<ChatMessage>(Assert.Single(seen)).Text);
        Assert.Equal(ChatConnectionState.Stopped, chat.State);
    }

    [Fact]
    public async Task ADonationCarriesItsAmountAndTheSourcesTime()
    {
        DateTimeOffset when = new(2026, 12, 9, 15, 0, 0, TimeSpan.Zero);
        FakeChatSource chat = new(new FixedTime(when));
        ChatEvent? seen = null;
        chat.Received += e => seen = e;
        await chat.StartAsync(CancellationToken.None);

        chat.Donate("patron", 300, "for the dojo");

        ChatDonation donation = Assert.IsType<ChatDonation>(seen);
        Assert.Equal(300, donation.Amount);
        Assert.Equal(when, donation.At);
        Assert.Equal(ChatPlatform.Fake, donation.Platform);
    }

    [Fact]
    public void ADonationOfNothingIsRefused()
    {
        FakeChatSource chat = new();

        Assert.Throws<ArgumentOutOfRangeException>(() => chat.Donate("patron", 0));
    }

    [Fact]
    public async Task StartingACancelledSourceThrows()
    {
        FakeChatSource chat = new();
        using CancellationTokenSource cancelled = new();
        await cancelled.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => chat.StartAsync(cancelled.Token));
        Assert.Equal(ChatConnectionState.Stopped, chat.State);
    }
}
