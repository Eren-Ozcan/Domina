using Domina.Chat;

namespace Domina.Presentation.Tests;

/// <summary>What the game says about the connection: nothing with chat off, and never "live" when it is not.</summary>
public class ChatStandingTests
{
    private static readonly ChatSettings On = new() { Enabled = true, Channel = "dojo" };

    [Fact]
    public void WithChatOffTheStripSaysNothing()
    {
        ChatStanding standing = new();

        Assert.Null(standing.Read(ChatSettings.Off, ChatConnectionState.Stopped, null));
        Assert.Null(standing.Read(On with { Enabled = false }, ChatConnectionState.Stopped, "something"));
    }

    [Fact]
    public void AChatThatWasThereAndIsGoneIsLostAndNotConnecting()
    {
        ChatStanding standing = new();

        Assert.Equal(ChatMood.Waiting, standing.Read(On, ChatConnectionState.Connecting, null)!.Value.Mood);
        Assert.Equal(ChatMood.Live, standing.Read(On, ChatConnectionState.Connected, null)!.Value.Mood);
        Assert.Equal("chat is lost", standing.Read(On, ChatConnectionState.Connecting, null)!.Value.Text);
        Assert.Equal(ChatMood.Live, standing.Read(On, ChatConnectionState.Connected, null)!.Value.Mood);
    }

    [Fact]
    public void AnotherChannelBeginsWithNothingLost()
    {
        ChatStanding standing = new();
        standing.Read(On, ChatConnectionState.Connected, null);

        Assert.Equal(
            "chat is connecting",
            standing.Read(On with { Channel = "other" }, ChatConnectionState.Connecting, null)!.Value.Text);
    }

    [Fact]
    public void AChannelThatDoesNotAnswerIsNotCalledLost() => Assert.Equal(
        "no chat yet",
        new ChatStanding().Read(On, ChatConnectionState.Connecting, "no answer")!.Value.Text);

    [Fact]
    public void AConnectionThatEndedIsOffAndNotLost() => Assert.Equal(
        "chat is off",
        new ChatStanding().Read(On, ChatConnectionState.Stopped, "refused")!.Value.Text);

    [Theory]
    [InlineData(true, "", ChatConnectionState.Stopped, null, "No channel yet. Write its name above.")]
    [InlineData(false, "", ChatConnectionState.Stopped, null, "Off. Nothing is read.")]
    [InlineData(false, "dojo", ChatConnectionState.Stopped, null, "Off. Nothing is read.")]
    [InlineData(true, "@Dojo", ChatConnectionState.Connected, null, "Live. Reading dojo.")]
    [InlineData(true, "dojo", ChatConnectionState.Connecting, null, "Connecting to dojo.")]
    [InlineData(true, "dojo", ChatConnectionState.Connecting, "It was lost.", "It was lost.")]
    [InlineData(true, "dojo", ChatConnectionState.Stopped, "Refused.", "Refused. Turn it off and on to try again.")]
    public void TheSheetSaysHowItStands(
        bool on, string channel, ChatConnectionState state, string? problem, string said) =>
        Assert.Equal(said, ChatStanding.Explain(new ChatSettings { Enabled = on, Channel = channel }, state, problem));

    /// <summary>The name is judged before chat is turned on: a typing error is not a network failure.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ABadNameIsRefusedWhetherChatIsOnOrOff(bool on) => Assert.StartsWith(
        "That is not a channel name.",
        ChatStanding.Explain(
            new ChatSettings { Enabled = on, Channel = "twitch.tv/dojo" }, ChatConnectionState.Stopped, null),
        StringComparison.Ordinal);

    [Fact]
    public void TroubleThatPassedIsStillTold()
    {
        Assert.Equal(string.Empty, ChatStanding.Trouble(On, null, null, 0));
        Assert.Equal(string.Empty, ChatStanding.Trouble(On, "It was lost.", "It was lost.", 0));
        Assert.Equal("Earlier: It was lost.", ChatStanding.Trouble(On, null, "It was lost.", 0));
        Assert.Equal("1 line came too fast to be read.", ChatStanding.Trouble(On, null, null, 1));
        Assert.Equal(
            "Earlier: It was lost. 40 lines came too fast to be read.",
            ChatStanding.Trouble(On, null, "It was lost.", 40));
        Assert.Equal(string.Empty, ChatStanding.Trouble(ChatSettings.Off, null, "It was lost.", 40));
    }

    /// <summary>The list is what the game answers to: every word on it is a command the parser knows.</summary>
    [Fact]
    public void EveryWordOnTheListIsACommand()
    {
        List<string> words = [.. ChatWords.All.SelectMany(w => w.Typed.Split(' ', StringSplitOptions.RemoveEmptyEntries))];

        List<ChatVerb> verbs = [];
        foreach (string word in words)
        {
            Assert.True(ChatCommand.TryParse(word, out ChatCommand command), word);
            verbs.Add(command.Verb);
        }

        Assert.Equal(Enum.GetValues<ChatVerb>().Order(), verbs.Distinct().Order());
    }

    /// <summary>Every word but <c>!no</c> has a switch, and it is the switch the engine asks about that word.</summary>
    [Fact]
    public void EveryWordButNoHasItsSwitch()
    {
        foreach (ChatWord word in ChatWords.All)
        {
            foreach (string typed in word.Typed.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                Assert.True(ChatCommand.TryParse(typed, out ChatCommand command));
                Assert.Equal(ChatCommandSwitches.Of(command), word.Switch);
            }
        }

        Assert.Equal(ChatCommandSwitches.Each, ChatWords.All.Select(w => w.Switch).OfType<ChatCommands>());
        Assert.Equal("!no", Assert.Single(ChatWords.All, w => w.Switch is null).Typed);
    }

    /// <summary>The list says which words are off and what happens without them; with all on it is as it was.</summary>
    [Fact]
    public void TheListSaysWhatIsOff()
    {
        Assert.Equal("What viewers can type", ChatWords.Title(ChatCommands.All));
        Assert.All(ChatWords.All, word => Assert.Equal(word.Does, word.Says(ChatCommands.All)));

        Assert.Equal("What viewers can type · 3 off", ChatWords.Title(ChatCommands.None));
        foreach (ChatWord word in ChatWords.All)
        {
            string said = word.Says(ChatCommands.None);
            Assert.Equal(word.Switch is null, said == word.Does);
            Assert.Equal(word.Switch is not null, said.StartsWith("Switched off", StringComparison.Ordinal) && word.Instead.Length > 0);
        }
    }
}
