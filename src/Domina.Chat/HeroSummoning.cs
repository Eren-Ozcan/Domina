namespace Domina.Chat;

/// <summary>
/// What a donation buys on one platform (docs/GDD.md §8, "Summon a Hero").
/// </summary>
/// <remarks>
/// There is <b>no default</b>: Bits and Kicks are not worth the same and their scale is undecided
/// (docs/ROADMAP.md 5.4). The level is the number of steps the amount reaches, so the list's length is
/// the upper bound the GDD asks for and no donation can pass it.
/// </remarks>
public sealed class HeroScale
{
    private readonly int[] _steps;

    /// <summary>Creates a scale.</summary>
    /// <param name="minimum">The smallest donation that summons anybody; at level 0 if it reaches no step.</param>
    /// <param name="steps">The amounts at which levels 1, 2, 3 … begin, rising.</param>
    public HeroScale(int minimum, params int[] steps)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(minimum, 1);
        ArgumentNullException.ThrowIfNull(steps);

        int previous = minimum - 1;
        foreach (int step in steps)
        {
            if (step <= previous)
            {
                throw new ArgumentException("The steps must rise and not start below the minimum.", nameof(steps));
            }

            previous = step;
        }

        Minimum = minimum;
        _steps = [.. steps];
    }

    /// <summary>The smallest donation that summons a hero.</summary>
    public int Minimum { get; }

    /// <summary>The upper bound: no donation gives more than this.</summary>
    public int MaxLevel => _steps.Length;

    /// <summary>The starting training level an amount gives.</summary>
    public int LevelFor(int amount) => _steps.Count(step => amount >= step);
}

/// <summary>Can the hero carry his donor's name?</summary>
public enum HeroNameState
{
    /// <summary>Yes.</summary>
    Free,

    /// <summary>The username filter refused it.</summary>
    Filtered,

    /// <summary>A living warrior already has it, and a name belongs to one living man at a time.</summary>
    Taken,
}

/// <summary>
/// A guaranteed place on the roster, bought by a donation.
/// </summary>
/// <remarks>
/// A request, not a warrior: the dojo turns the level into a man. From then on he is like any other and
/// can be maimed or killed as usual.
/// </remarks>
/// <param name="Donation">The donation behind it. Its user name is raw: show <paramref name="Name"/>.</param>
/// <param name="Name">
/// The name he enters with; <c>null</c> if the donor's cannot be used, and the dojo then names him from
/// its own pool. The place is guaranteed either way.
/// </param>
/// <param name="NameState">Why the name can or cannot be used.</param>
/// <param name="Level">The starting training level, from 0 to the scale's upper bound.</param>
public sealed record HeroRequest(ChatDonation Donation, string? Name, HeroNameState NameState, int Level);

/// <summary>Why a donation summoned nobody.</summary>
public enum HeroRefusal
{
    /// <summary>No scale was given for the platform.</summary>
    NoScale,

    /// <summary>It is under the scale's minimum.</summary>
    BelowMinimum,

    /// <summary>The donor said <c>!no</c> this session: his name is not to be used.</summary>
    OptedOut,
}
