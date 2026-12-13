using Domina.Core.Model;

namespace Domina.Chat;

/// <summary>The chat's minute on one man: who he is, and when it ends.</summary>
/// <param name="Warrior">The man standing before the tribunal.</param>
/// <param name="Name">His name when the vote opened.</param>
/// <param name="OpenedAt">When it opened, on the session's clock.</param>
/// <param name="ClosesAt">When it ends.</param>
public sealed record ChatVote(WarriorId Warrior, string Name, DateTimeOffset OpenedAt, DateTimeOffset ClosesAt);

/// <summary>How far the chat has got with the man standing before the tribunal.</summary>
public enum ChatVoteStage
{
    /// <summary>The chat has not been asked: it is off, not connected, or its minute has not begun.</summary>
    NotAsked,

    /// <summary>The vote is open.</summary>
    Open,

    /// <summary>The minute is over. What was said stands until the tribunal answers.</summary>
    Over,
}
