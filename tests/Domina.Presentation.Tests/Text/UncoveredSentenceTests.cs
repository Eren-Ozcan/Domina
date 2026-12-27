using Domina.Chat;
using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation.Text;

namespace Domina.Presentation.Tests.Text;

/// <summary>The sentences the English baseline never comes to, held here to the letter.</summary>
public class UncoveredSentenceTests
{
    private static string? Said(BattleEvent happening) => FightLog.Tell(
        happening, new Dictionary<WarriorId, string>(), new HashSet<WarriorId>())?.Text;

    [Fact]
    public void TheFightStillHasWordsForWhatItCannotName()
    {
        Assert.Equal("a man is killed.", Said(new WarriorDied(1, new WarriorId(1), default)));
        Assert.Equal("a man loses a limb.", Said(new WarriorDismembered(1, new WarriorId(1), (BodyPart)99)));
        Assert.Equal("It is over.", Said(new BattleEnded(1, (BattleOutcome)99)));
    }

    [Theory]
    [InlineData("Lost both eyes", "Ayame lost both eyes.")]
    [InlineData("Lost an arm and a leg and an eye", "Ayame lost an arm and a leg and an eye.")]
    [InlineData("A finger short", "Ayame — A finger short.")]
    public void ALossIsSaidAfterHisName(string lost, string line) =>
        Assert.Equal(line, new HomecomingMan(new WarriorId(1), "Ayame", false, true, 0, lost).Line);

    [Fact]
    public void NobodyFitOnTheLastDayOfTheWeek()
    {
        SeasonBanner banner = new(
            Day: 7, Days: 180, DaysLeft: 174, DaysToTick: 0, FiledThisWeek: false, AtRisk: false,
            Heads: 0, Gate: 10, Phase: SeasonPhase.Running);

        Assert.Equal(
            "nobody fit to send — today is the last day",
            SeasonModel.Slips(banner).Single(slip => slip.Kind == SeasonSlipKind.Fight).Text);
    }

    [Theory]
    [InlineData(ChatTrouble.BadChannelName, "That is not a channel name. It is the last part of the channel's address.")]
    [InlineData(ChatTrouble.NotStarted, "Chat could not be started.")]
    [InlineData(ChatTrouble.ConnectionLost, "The connection to chat was lost. Trying again.")]
    [InlineData(ChatTrouble.JoinTimedOut, "The channel did not answer. Check its name; trying again.")]
    [InlineData(ChatTrouble.LoginRefused, "Twitch refused the connection. Chat is off.")]
    [InlineData(ChatTrouble.ChannelUnavailable, "The channel is suspended or closed. Chat is off.")]
    [InlineData(ChatTrouble.TagsRefused, "Chat is connected, but Bits cannot be seen.")]
    [InlineData(ChatTrouble.Unknown, "Something is wrong with the chat connection.")]
    public void EveryTroubleOfTheConnectionHasItsSentence(ChatTrouble trouble, string said) =>
        Assert.Equal(said, ChatStanding.Say(trouble));

    [Fact]
    public void AWordSwitchedOffSaysWhatHappensWithoutIt() => Assert.Equal(
        [
            "Switched off, and nobody is told so. The game's own onlookers judge the fights, and the yard judges a man who is called to the hut.",
            "Switched off, and nobody is told so. No viewer moves the honour of a man who is not fighting.",
            "Switched off, and nobody is told so. The name is drawn from everybody who speaks, with nobody first in line.",
        ],
        ChatWords.All.Where(word => word.Switch is not null).Select(word => word.Says(ChatCommands.None)));

    [Fact]
    public void TheGoreLevelsAreNamed() => Assert.Equal(
        ["as drawn", "no blood", "no blood, no cut limbs"],
        new[] { GoreLevel.AsDrawn, GoreLevel.NoBlood, GoreLevel.NoSeveredLimbs }.Select(GoreModel.NameOf));

    [Fact]
    public void ASilentChatAndOnlookersWhoMovedNothing() => Assert.Equal(
        "Nobody in the chat spoke, so the game's own onlookers judged. They went home unmoved. It changed nothing.",
        CrowdText.SilentChatUnmoved.With(("mood", CrowdText.Unmoved)));

    [Fact]
    public void WhatNoSeededTermComesTo()
    {
        Assert.Equal("empty, and nothing drawing on it", NewTermText.EmptyStore.ToString());
        Assert.Equal(
            "honour 12 of 100 · will 40 · called at dusk tonight",
            TribunalText.RecordTonight.With(("honour", 12.2), ("will", 40.0)));
    }
}
