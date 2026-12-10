using System.Text;

namespace Domina.Chat.Tests;

/// <summary>The Twitch connection against a server the test plays, on a clock the test moves.</summary>
public class TwitchChatSourceTests
{
    private static readonly TimeSpan JoinTimeout = TwitchConnectionTuning.Default.JoinTimeout;
    private static readonly TimeSpan SilenceTimeout = TwitchConnectionTuning.Default.SilenceTimeout;

    private static string Line(string text, string tags = "", string login = "aoi", string room = "#dojo") =>
        $"@room-id=1;{tags} :{login}!{login}@{login}.tmi.twitch.tv PRIVMSG {room} :{text}";

    // ------------------------------------------------------------------ channel name

    [Theory]
    [InlineData("Dojo", "dojo")]
    [InlineData(" #dojo_9 ", "dojo_9")]
    [InlineData("@DOJO", "dojo")]
    public void AChannelNameIsReadAsItIsTyped(string typed, string channel)
    {
        Assert.True(TwitchChatSource.TryReadChannel(typed, out string? read));
        Assert.Equal(channel, read);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("#")]
    [InlineData("two names")]
    [InlineData("one,two")]
    [InlineData("dojo\r\nQUIT")]
    [InlineData("侍")]
    [InlineData("abcdefghijklmnopqrstuvwxyz")]
    public void ANameThatIsNotAChannelIsRefused(string? typed)
    {
        Assert.False(TwitchChatSource.TryReadChannel(typed, out _));
        Assert.Throws<ArgumentException>(() => new TwitchChatSource(typed!));
    }

    // ------------------------------------------------------------------ connecting

    [Fact]
    public async Task ItIsConnectedOnlyOnceTheChannelIsJoined()
    {
        await using TwitchBench bench = new();
        Assert.Equal(ChatPlatform.Twitch, bench.Source.Platform);
        Assert.Equal(ChatConnectionState.Stopped, bench.Source.State);

        await bench.Source.StartAsync(CancellationToken.None);
        ScriptedTransport server = await bench.NextConnection();
        string nick = await TwitchBench.Welcome(server);
        Assert.Equal(ChatConnectionState.Connecting, bench.Source.State);

        server.Send($":{nick}.tmi.twitch.tv 366 {nick} #dojo :End of /NAMES list");
        await TwitchBench.Until(() => bench.Source.State == ChatConnectionState.Connected);
        await bench.Source.StopAsync();

        Assert.Equal(
            [ChatConnectionState.Connecting, ChatConnectionState.Connected, ChatConnectionState.Stopped],
            bench.States);
        Assert.Equal(TwitchChatProblem.None, bench.Source.Problem);
    }

    [Fact]
    public async Task StartingACancelledSourceThrows()
    {
        await using TwitchBench bench = new();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => bench.Source.StartAsync(new CancellationToken(canceled: true)));

        Assert.Equal(ChatConnectionState.Stopped, bench.Source.State);
        Assert.True(bench.OpenedNothingMore);
    }

    [Fact]
    public async Task StartingTwiceKeepsTheOneConnection()
    {
        await using TwitchBench bench = new();
        await bench.Join();

        await bench.Source.StartAsync(CancellationToken.None);

        Assert.True(bench.OpenedNothingMore);
        Assert.Equal(ChatConnectionState.Connected, bench.Source.State);
    }

    [Fact]
    public async Task APingIsAnsweredWithItsOwnText()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        server.Send("PING :tmi.twitch.tv");
        Assert.Equal("PONG :tmi.twitch.tv", await server.NextSent());

        server.Send("PING :two words");
        Assert.Equal("PONG :two words", await server.NextSent());
    }

    // ------------------------------------------------------------------ messages

    [Fact]
    public async Task AChatLineBecomesAMessage()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        server.Send(Line("!bushi-Kenji : well cut", "display-name=Aoi\\sSan"));

        Assert.Equal(
            new ChatMessage(ChatPlatform.Twitch, "Aoi San", bench.Clock.GetUtcNow(), "!bushi-Kenji : well cut"),
            await bench.NextEvent());
    }

    [Theory]
    [InlineData("display-name=")]
    [InlineData("display-name=\\s")]
    [InlineData("")]
    public async Task WithoutADisplayNameTheLoginIsUsed(string tags)
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        server.Send(Line("hello", tags, login: "hana"));

        Assert.Equal("hana", (await bench.NextEvent()).User);
    }

    [Fact]
    public async Task ACheerBecomesADonationAndNotAlsoAMessage()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        server.Send(Line("cheer100 for the dojo", "bits=100;display-name=Patron"), Line("next"));

        Assert.Equal(
            new ChatDonation(
                ChatPlatform.Twitch, "Patron", bench.Clock.GetUtcNow(), 100, "for the dojo"),
            await bench.NextEvent());
        Assert.Equal("next", Assert.IsType<ChatMessage>(await bench.NextEvent()).Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("many")]
    [InlineData("99999999999999999999")]
    public async Task BitsThatAreNotAnAmountLeaveAMessage(string bits)
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        server.Send(Line("cheer", $"bits={bits}"));

        Assert.IsType<ChatMessage>(await bench.NextEvent());
    }

    [Theory]
    [InlineData("Cheer100 !no", "!no")]
    [InlineData("cheer100  4Head50 !bushi-Kenji", "!bushi-Kenji")]
    [InlineData("cheer100", "")]
    [InlineData("!no cheer100", "!no cheer100")]
    [InlineData("100 years", "100 years")]
    public async Task ACommandBehindTheCheersIsStillACommand(string typed, string read)
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        server.Send(Line(typed, "bits=100"));

        Assert.Equal(read, Assert.IsType<ChatDonation>(await bench.NextEvent()).Text);
    }

    [Fact]
    public async Task WhatWasTypedAfterMeIsTheText()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        server.Send(Line("\u0001ACTION bows\u0001"));

        Assert.Equal("bows", Assert.IsType<ChatMessage>(await bench.NextEvent()).Text);
    }

    [Fact]
    public async Task ALineSentTwiceCountsOnceEvenAcrossAReconnection()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();
        string cheer = Line("cheer100", "bits=100;id=abc");

        server.Send(cheer, cheer);
        Assert.IsType<ChatDonation>(await bench.NextEvent());
        server.Close();
        await bench.PassWait(TimeSpan.FromSeconds(0.5));
        server = await bench.JoinNext();
        server.Send(cheer, Line("last", "id=def"));

        Assert.Equal("last", Assert.IsType<ChatMessage>(await bench.NextEvent()).Text);
    }

    [Fact]
    public async Task LinesFromOtherRoomsAreNotOurs()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        server.Send(
            Line("elsewhere", room: "#other"),
            Line("copied in by a shared chat", "bits=500;source-room-id=2"),
            Line("said here in a shared chat", "source-room-id=1"));

        Assert.Equal("said here in a shared chat", Assert.IsType<ChatMessage>(await bench.NextEvent()).Text);
        Assert.True(bench.ReceivedNothingMore);
    }

    [Fact]
    public async Task ALineCutInTheMiddleOfALetterArrivesWhole()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();
        byte[] bytes = Encoding.UTF8.GetBytes(Line("侍 stands") + "\r\n" + Line("second") + "\r\nPING :x\r\n");
        int cut = Array.IndexOf(bytes, Encoding.UTF8.GetBytes("侍")[0]) + 1;

        server.SendBytes(bytes[..cut]);
        server.SendBytes(bytes[cut..]);

        Assert.Equal("侍 stands", Assert.IsType<ChatMessage>(await bench.NextEvent()).Text);
        Assert.Equal("second", Assert.IsType<ChatMessage>(await bench.NextEvent()).Text);
        Assert.Equal("PONG :x", await server.NextSent());
    }

    [Fact]
    public async Task NonsenseIsPassedOverAndTheConnectionHolds()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        server.Send("@", ":", "@;;= :", "PRIVMSG", "PRIVMSG #dojo", ":x PRIVMSG #dojo :no login", "NOTICE", "CAP", "999 a b c");
        server.SendBytes([0xFF, 0xFE, 0x0D, 0x0A]);
        server.Send(Line("still here"));

        Assert.Equal("still here", Assert.IsType<ChatMessage>(await bench.NextEvent()).Text);
        Assert.Equal(ChatConnectionState.Connected, bench.Source.State);
        Assert.True(bench.OpenedNothingMore);
    }

    // ------------------------------------------------------------------ dropping and coming back

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ADroppedConnectionIsTakenAgainAndRejoined(bool broken)
    {
        await using TwitchBench bench = new();
        ScriptedTransport first = await bench.Join();

        if (broken)
        {
            first.Break();
        }
        else
        {
            first.Close();
        }

        await TwitchBench.Until(() => bench.Source.State == ChatConnectionState.Connecting);
        Assert.Equal(TwitchChatProblem.ConnectionLost, bench.Source.Problem);
        await bench.PassWait(TimeSpan.FromSeconds(0.5));
        ScriptedTransport second = await bench.JoinNext();

        Assert.True(first.Disposed);
        Assert.Equal(TwitchChatProblem.None, bench.Source.Problem);
        second.Send(Line("back"));
        Assert.Equal("back", Assert.IsType<ChatMessage>(await bench.NextEvent()).Text);
    }

    [Fact]
    public async Task OnReconnectItLeavesWithoutWaitingToBeHungUpOn()
    {
        await using TwitchBench bench = new();
        ScriptedTransport first = await bench.Join();

        first.Send(":tmi.twitch.tv RECONNECT", Line("sent with it"));

        Assert.Equal("sent with it", Assert.IsType<ChatMessage>(await bench.NextEvent()).Text);
        await bench.PassWait(TimeSpan.FromSeconds(0.5));
        await bench.JoinNext();
        Assert.True(first.Disposed);
        Assert.DoesNotContain(ChatConnectionState.Stopped, bench.States);
    }

    [Fact]
    public async Task TheWaitDoublesUpToItsCeiling()
    {
        // The draw is zero, so each wait is the lower half of its range.
        await using TwitchBench bench = new(make: () => new ScriptedTransport { Refusal = new IOException("no") });
        await bench.Source.StartAsync(CancellationToken.None);

        foreach (double seconds in new[] { 0.5, 1, 2, 4, 8, 16, 30, 30 })
        {
            await bench.NextConnection();
            await bench.PassWait(TimeSpan.FromSeconds(seconds));
        }
    }

    [Fact]
    public async Task TheWaitIsSpreadByTheDraw()
    {
        await using TwitchBench bench = new(
            random: 0.5, make: () => new ScriptedTransport { Refusal = new IOException("no") });
        await bench.Source.StartAsync(CancellationToken.None);

        await bench.NextConnection();
        await bench.PassWait(TimeSpan.FromSeconds(0.75));
        await bench.NextConnection();
        await bench.PassWait(TimeSpan.FromSeconds(1.5));
        await bench.NextConnection();
    }

    [Fact]
    public async Task TheWaitStartsOverOnlyAfterAConnectionThatHeld()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        server.Close();
        await bench.PassWait(TimeSpan.FromSeconds(0.5));
        server = await bench.JoinNext();
        server.Close();
        await bench.PassWait(TimeSpan.FromSeconds(1));
        server = await bench.JoinNext();

        await TwitchBench.Until(() => bench.Clock.Waits(SilenceTimeout));
        bench.Clock.Advance(TwitchConnectionTuning.Default.StableAfter);
        server.Close();
        await bench.PassWait(TimeSpan.FromSeconds(0.5));
        await bench.NextConnection();
    }

    [Fact]
    public async Task AServerThatFallsSilentIsTakenForDead()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();
        await TwitchBench.Until(() => bench.Clock.Waits(SilenceTimeout));

        // Any line at all puts the deadline off.
        bench.Clock.Advance(SilenceTimeout - TimeSpan.FromSeconds(1));
        server.Send("PING :a");
        await server.NextSent();
        server.Send("PING :b");
        await server.NextSent();
        bench.Clock.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(ChatConnectionState.Connected, bench.Source.State);

        bench.Clock.Advance(SilenceTimeout);
        await bench.PassWait(TimeSpan.FromSeconds(0.5));
        await bench.JoinNext();
        Assert.True(server.Disposed);
    }

    [Fact]
    public async Task AChannelThatNeverAnswersIsNamedAsTheProblem()
    {
        await using TwitchBench bench = new();
        await bench.Source.StartAsync(CancellationToken.None);
        await TwitchBench.Welcome(await bench.NextConnection());

        bench.Clock.Advance(JoinTimeout);
        await TwitchBench.Until(() => bench.Source.Problem != TwitchChatProblem.None);

        Assert.Equal(TwitchChatProblem.JoinTimedOut, bench.Source.Problem);
        Assert.Equal(ChatConnectionState.Connecting, bench.Source.State);
        await bench.PassWait(TimeSpan.FromSeconds(0.5));
        await bench.NextConnection();
    }

    // ------------------------------------------------------------------ refusals

    [Theory]
    [InlineData(":tmi.twitch.tv NOTICE * :Login authentication failed", TwitchChatProblem.LoginRefused)]
    [InlineData(":tmi.twitch.tv NOTICE * :Improperly formatted auth", TwitchChatProblem.LoginRefused)]
    [InlineData(
        "@msg-id=msg_channel_suspended :tmi.twitch.tv NOTICE #dojo :This channel does not exist or has been suspended.",
        TwitchChatProblem.ChannelUnavailable)]
    public async Task ARefusalThatWillNotChangeStopsTheSource(string notice, TwitchChatProblem problem)
    {
        await using TwitchBench bench = new();
        await bench.Source.StartAsync(CancellationToken.None);
        ScriptedTransport server = await bench.NextConnection();

        server.Send(notice);
        await TwitchBench.Until(() => bench.Source.State == ChatConnectionState.Stopped);

        Assert.Equal(problem, bench.Source.Problem);
        Assert.True(bench.OpenedNothingMore);

        // The streamer may try again by hand.
        await bench.Source.StartAsync(CancellationToken.None);
        await bench.JoinNext();
        Assert.Equal(TwitchChatProblem.None, bench.Source.Problem);
    }

    [Fact]
    public async Task AnOrdinaryNoticeStopsNothing()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        server.Send("@msg-id=slow_on :tmi.twitch.tv NOTICE #dojo :This room is now in slow mode.", Line("on"));
        await bench.NextEvent();

        Assert.Equal(ChatConnectionState.Connected, bench.Source.State);
    }

    [Fact]
    public async Task RefusedTagsAreReportedAndTheChatStillRead()
    {
        await using TwitchBench bench = new();
        await bench.Source.StartAsync(CancellationToken.None);
        ScriptedTransport server = await bench.NextConnection();

        server.Send(
            ":tmi.twitch.tv CAP * NAK :twitch.tv/tags twitch.tv/commands",
            ":tmi.twitch.tv 001 justinfan10000 :Welcome, GLHF!",
            ":justinfan10000!justinfan10000@justinfan10000.tmi.twitch.tv JOIN #dojo",
            ":ronni!ronni@ronni.tmi.twitch.tv PRIVMSG #dojo :Hello, chat!");

        Assert.Equal("ronni", (await bench.NextEvent()).User);
        Assert.Equal(TwitchChatProblem.TagsRefused, bench.Source.Problem);
    }

    // ------------------------------------------------------------------ stopping

    [Fact]
    public async Task NothingArrivesAfterStopAndItCanBeStartedAgain()
    {
        await using TwitchBench bench = new();
        ScriptedTransport server = await bench.Join();

        await bench.Source.StopAsync();
        server.Send(Line("too late"));

        Assert.True(server.Disposed);
        Assert.Equal(ChatConnectionState.Stopped, bench.Source.State);
        Assert.True(bench.ReceivedNothingMore);
        Assert.True(server.SentNothingMore);

        server = await bench.Join();
        server.Send(Line("again"));
        Assert.Equal("again", Assert.IsType<ChatMessage>(await bench.NextEvent()).Text);
    }

    [Fact]
    public async Task StoppingDuringAWaitEndsTheWait()
    {
        await using TwitchBench bench = new(make: () => new ScriptedTransport { Refusal = new IOException("no") });
        await bench.Source.StartAsync(CancellationToken.None);
        await TwitchBench.Until(() => bench.Clock.Waits(TimeSpan.FromSeconds(0.5)));

        await bench.Source.StopAsync().WaitAsync(TwitchBench.Patience);

        await bench.NextConnection();
        Assert.True(bench.OpenedNothingMore);
        Assert.False(bench.Clock.Waits(TimeSpan.FromSeconds(0.5)));
    }

    [Fact]
    public async Task StoppingAndDisposingTwiceIsHarmless()
    {
        TwitchBench bench = new();
        await bench.Source.StopAsync();
        await bench.Join();

        await Task.WhenAll(bench.Source.StopAsync(), bench.Source.StopAsync());
        await bench.DisposeAsync();
        await bench.DisposeAsync();

        Assert.Equal(ChatConnectionState.Stopped, bench.Source.State);
        Assert.Single(bench.States, ChatConnectionState.Stopped);
    }

    [Fact]
    public async Task ItFeedsTheInboxLikeAnyOtherSource()
    {
        await using TwitchBench bench = new();
        ChatInbox inbox = new();
        inbox.Attach(bench.Source);
        ScriptedTransport server = await bench.Join();

        server.Send(Line("!join"), Line("cheer5", "bits=5"));
        await TwitchBench.Until(() => inbox.Count == 2);

        Assert.Collection(
            inbox.Drain(),
            e => Assert.IsType<ChatMessage>(e),
            e => Assert.IsType<ChatDonation>(e));
    }
}
