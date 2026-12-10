namespace Domina.Chat.Tests;

/// <summary>Reading a command out of a chat line (GDD §6, §8).</summary>
public class ChatCommandTests
{
    [Theory]
    [InlineData("!join", ChatVerb.Join)]
    [InlineData("!no", ChatVerb.No)]
    [InlineData("!bushi", ChatVerb.Bushi)]
    [InlineData("!ronin", ChatVerb.Ronin)]
    [InlineData("  !BuShI \t", ChatVerb.Bushi)]
    [InlineData("!RONIN what a coward", ChatVerb.Ronin)]
    [InlineData("!bushi \U000E0000", ChatVerb.Bushi)]
    [InlineData("\u200B!join\u200B", ChatVerb.Join)]
    public void ABareCommandIsRead(string text, ChatVerb verb)
    {
        Assert.True(ChatCommand.TryParse(text, out ChatCommand command));
        Assert.Equal(new ChatCommand(verb), command);
    }

    [Theory]
    [InlineData("!bushi-Kenji", ChatVerb.Bushi, "Kenji")]
    [InlineData("!RONIN-kenji", ChatVerb.Ronin, "kenji")]
    [InlineData("!ronin-  Kenji  ", ChatVerb.Ronin, "Kenji")]
    [InlineData("!bushi-Ito Kenji", ChatVerb.Bushi, "Ito Kenji")]
    [InlineData("!bushi-one-eye", ChatVerb.Bushi, "one-eye")]
    public void ATargetedCommandCarriesTheName(string text, ChatVerb verb, string target)
    {
        Assert.True(ChatCommand.TryParse(text, out ChatCommand command));
        Assert.Equal(new ChatCommand(verb, target), command);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!")]
    [InlineData("! bushi")]
    [InlineData("!!bushi")]
    [InlineData("bushi")]
    [InlineData("go !bushi")]
    [InlineData("!bushido")]
    [InlineData("!note")]
    [InlineData("!bushi-")]
    [InlineData("!bushi-   ")]
    [InlineData("!join-Kenji")]
    [InlineData("!no-Kenji")]
    public void AnythingElseIsNotACommand(string? text) =>
        Assert.False(ChatCommand.TryParse(text, out _));

    /// <summary>A slip while naming somebody must not become a voice against whoever is fighting.</summary>
    [Theory]
    [InlineData("!ronin -Kenji")]
    [InlineData("!ronin - Kenji")]
    public void AMistypedTargetDoesNotFallBackToTheBareCommand(string text) =>
        Assert.False(ChatCommand.TryParse(text, out _));
}
