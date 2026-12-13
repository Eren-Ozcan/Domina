using Domina.Core.Honor;
using Domina.Core.Model;

namespace Domina.Chat;

/// <summary>The chat's open vote on one man. It has no end of its own: the player ends it.</summary>
/// <param name="Warrior">The man standing before the tribunal.</param>
/// <param name="Name">The name he goes by.</param>
/// <param name="Tally">What was said so far.</param>
/// <param name="Ran">
/// How long it has been open in this sitting. A term loaded in the middle of a vote counts from the loading: the
/// hours the game was closed were nobody's vote.
/// </param>
public sealed record ChatVote(WarriorId Warrior, string Name, CrowdVerdict Tally, TimeSpan Ran);

/// <summary>How far the chat has got with the man standing before the tribunal.</summary>
public enum ChatVoteStage
{
    /// <summary>The chat has not been asked: it is off, not connected, or the vote has not opened yet.</summary>
    NotAsked,

    /// <summary>The vote is open.</summary>
    Open,

    /// <summary>The vote was ended. What was said stands until the tribunal answers.</summary>
    Over,
}
