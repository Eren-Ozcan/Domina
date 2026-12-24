using Domina.Core.Model;

namespace Domina.Core.Campaign;

/// <summary>What kind of fight a party has walked out to.</summary>
public enum DepartureKind
{
    /// <summary>A posting off the board, or the raid standing in for it.</summary>
    Board,

    /// <summary>The bounty whose word was given.</summary>
    Bounty,

    /// <summary>A bout of the last night.</summary>
    FinalRound,
}

/// <summary>
/// A party that has left and whose books are not closed yet (docs/GDD.md §10, "The gate is a one-way door").
/// </summary>
/// <remarks>
/// It goes into the save as the party leaves, so closing the game in the middle of a fight does not take the
/// fight back: the load fights it to its end from these inputs. The enemies are not in it, for the reason an
/// offer is not in the save — they follow from the day and the seed.
/// </remarks>
/// <param name="Kind">What they left for.</param>
/// <param name="Posted">The posting's day, the contract's day, or the number of the bout.</param>
/// <param name="Party">The men, in the order they were ticked: the order decides where they stand.</param>
/// <param name="Seed">The fight's seed.</param>
/// <param name="Presses">The seconds the pull-out key was pressed at so far.</param>
public sealed record Departure(
    DepartureKind Kind,
    int Posted,
    IReadOnlyList<WarriorId> Party,
    ulong Seed,
    IReadOnlyList<double> Presses);
