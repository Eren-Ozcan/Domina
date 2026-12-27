using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>The sentences of the strip and the yard that follow a rule: which one is said.</summary>
public static class HubLines
{
    /// <summary>What the hour is doing, or what it waits for.</summary>
    /// <param name="voting">Does an open vote hold the day? It is said before anything else that holds it.</param>
    /// <param name="held">Does anything hold it?</param>
    /// <param name="speed">The speed the player has chosen.</param>
    public static string Hour(bool voting, bool held, ClockSpeed speed) => (voting ? HubText.WaitsForVote
        : held ? HubText.WaitsForYou
        : speed switch
        {
            ClockSpeed.Normal => HubText.HourTurns,
            ClockSpeed.Fast => HubText.HourTurnsTwice,
            ClockSpeed.Fastest => HubText.HourTurnsFourfold,
            _ => HubText.HourHeld,
        }).ToString();

    /// <summary>How viewers vote, or that none of them can be heard.</summary>
    /// <param name="lost">Is the connection to the chat gone?</param>
    public static string Vote(bool lost) => (lost ? YardText.VoteWithoutChat : YardText.HowToVote).ToString();
}
