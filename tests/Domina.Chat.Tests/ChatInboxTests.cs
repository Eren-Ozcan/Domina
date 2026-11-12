using Domina.Chat;

namespace Domina.Chat.Tests;

/// <summary>
/// The queue between chat and the game loop: order kept, nothing lost across threads, bounded under a
/// flood, and a paid donation never dropped.
/// </summary>
public class ChatInboxTests
{
    private static ChatMessage Line(string user, string text) =>
        new(ChatPlatform.Fake, user, DateTimeOffset.UnixEpoch, text);

    [Fact]
    public void EventsAreDrainedOldestFirst()
    {
        ChatInbox inbox = new();
        inbox.Post(Line("a", "1"));
        inbox.Post(Line("b", "2"));
        inbox.Post(Line("c", "3"));

        IReadOnlyList<ChatEvent> taken = inbox.Drain();

        Assert.Equal(["1", "2", "3"], taken.Cast<ChatMessage>().Select(m => m.Text));
        Assert.Equal(0, inbox.Count);
    }

    [Fact]
    public void DrainTakesAtMostWhatItIsAskedFor()
    {
        ChatInbox inbox = new();
        for (int i = 0; i < 5; i++)
        {
            inbox.Post(Line("v", i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        Assert.Equal(2, inbox.Drain(max: 2).Count);
        Assert.Equal(3, inbox.Count);
    }

    [Fact]
    public void AnEventWithNoUserIsIgnored()
    {
        ChatInbox inbox = new();
        inbox.Post(Line("  ", "hello"));

        Assert.Equal(0, inbox.Count);
    }

    [Fact]
    public void AFloodDropsTheOldestMessagesAndCountsThem()
    {
        ChatInbox inbox = new(capacity: 3);
        for (int i = 0; i < 5; i++)
        {
            inbox.Post(Line("v", i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        Assert.Equal(["2", "3", "4"], inbox.Drain().Cast<ChatMessage>().Select(m => m.Text));
        Assert.Equal(2, inbox.Dropped);
    }

    /// <summary>A viewer paid for a donation; a flood of lines behind it must not erase it.</summary>
    [Fact]
    public void ADonationIsNeverDropped()
    {
        ChatInbox inbox = new(capacity: 2);
        inbox.Post(new ChatDonation(ChatPlatform.Fake, "patron", DateTimeOffset.UnixEpoch, 500, ""));
        for (int i = 0; i < 4; i++)
        {
            inbox.Post(Line("v", "spam"));
        }

        IReadOnlyList<ChatEvent> taken = inbox.Drain();

        Assert.Single(taken.OfType<ChatDonation>());
        Assert.Equal(3, inbox.Dropped);
    }

    [Fact]
    public void ProducersOnManyThreadsLoseNothingUnderCapacity()
    {
        ChatInbox inbox = new(capacity: 100_000);
        const int threads = 8;
        const int each = 2_000;

        Parallel.For(0, threads, t =>
        {
            for (int i = 0; i < each; i++)
            {
                inbox.Post(Line($"user{t}", "x"));
            }
        });

        Assert.Equal(threads * each, inbox.Drain().Count);
        Assert.Equal(0, inbox.Dropped);
    }

    [Fact]
    public async Task AnAttachedSourceDeliversAndADetachedOneDoesNot()
    {
        ChatInbox inbox = new();
        FakeChatSource chat = new();
        await chat.StartAsync(CancellationToken.None);

        inbox.Attach(chat);
        chat.Say("aoi", "!join");
        inbox.Detach(chat);
        chat.Say("aoi", "!bushi");

        ChatMessage only = Assert.IsType<ChatMessage>(Assert.Single(inbox.Drain()));
        Assert.Equal("!join", only.Text);
    }
}
