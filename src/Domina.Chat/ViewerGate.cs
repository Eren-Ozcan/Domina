using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Chat;

/// <summary>A viewer standing in the gateway, asking to be let in.</summary>
/// <param name="Viewer">
/// The name the viewer types with — the account, not the man. <c>null</c> when no viewer's name is on him: the
/// player struck it, or he is the goal's man and nobody who gave could lend him one.
/// </param>
/// <param name="Man">The man the game drew for him, with the viewer's name on him.</param>
/// <param name="OfTheGoal">Did the chat's shared goal send him (<see cref="CommunityGoal"/>)?</param>
/// <param name="Struck">Did a viewer's name stand on him and get taken off?</param>
public readonly record struct GateArrival(
    string? Viewer, RecruitOffer Man, bool OfTheGoal = false, bool Struck = false);

/// <summary>
/// The queue of viewers asking to be let into the yard (docs/GDD.md §9; design canvas → 9b).
/// </summary>
/// <remarks>
/// <para>
/// A viewer who asks is given <b>a man</b>, not a badge: the game draws a warrior from the term's own
/// seed and the viewer's name, puts the viewer's name on him, and stands him in the gateway. Whether he
/// is taken in is the player's decision, and if he is taken in he can die in the yard like anybody else.
/// </para>
/// <para>
/// One per viewer per term. The rule lives here rather than in the transport, so that Twitch, Kick and a
/// test all obey it — the transport's only job is to call <see cref="Ask"/> with a name.
/// </para>
/// <para>
/// <see cref="ChatSession.CallToGate"/> draws the viewer and calls <see cref="Ask"/>; how often that
/// happens is the game's to decide, and nothing else in it knows where the name came from.
/// </para>
/// </remarks>
public sealed class ViewerGate
{
    /// <summary>The mixer that keeps a viewer's man off the market's own stream.</summary>
    private const ulong GateSalt = 0x5EED_9A7E_0F7A_1D01;

    private readonly Queue<GateArrival> _waiting = new();
    private readonly HashSet<string> _asked = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>How many are standing in the gateway.</summary>
    public int Waiting => _waiting.Count;

    /// <summary>Whether this viewer has already had his one man this term.</summary>
    public bool HasAsked(string viewer) =>
        !string.IsNullOrWhiteSpace(viewer) && _asked.Contains(viewer.Trim());

    /// <summary>
    /// A viewer asks to be let in, and a man is drawn for him.
    /// </summary>
    /// <returns><c>false</c> if he has already asked this term, or gave no name.</returns>
    public bool Ask(string viewer, DojoState dojo)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        if (string.IsNullOrWhiteSpace(viewer))
        {
            return false;
        }

        string name = viewer.Trim();

        if (!_asked.Add(name))
        {
            return false;
        }

        // The man is a function of the term's seed and the viewer's name, so the same viewer asking in
        // the same term is the same man however often the save is reopened.
        SeededRandom stream = new(dojo.Seed ^ GateSalt ^ ViewerName.Hash(name));
        RecruitOffer drawn = dojo.Market
            .Stock(stream, dojo.Market.AnchorFor(dojo.Roster), dojo.Economy.RecruitPrice)[0];

        _waiting.Enqueue(new GateArrival(name, drawn with { Name = name }));
        return true;
    }

    /// <summary>The next man in the gateway, or nothing when nobody is asking.</summary>
    public GateArrival? Next() => _waiting.Count == 0 ? null : _waiting.Peek();

    /// <summary>The goal's man takes his place in the gateway.</summary>
    /// <param name="man">The man, by his own name.</param>
    /// <param name="viewer">Whose name he carries; <c>null</c> for his own.</param>
    internal void Stand(RecruitOffer man, string? viewer) =>
        _waiting.Enqueue(new GateArrival(viewer, viewer is null ? man : man with { Name = viewer }, OfTheGoal: true));

    /// <summary>Does a man of this name stand here?</summary>
    internal bool Any(string name) =>
        _waiting.Any(arrival => string.Equals(arrival.Man.Name, name, StringComparison.OrdinalIgnoreCase));

    /// <summary>Is the goal's man standing here?</summary>
    internal bool HoldsTheGoals => _waiting.Any(arrival => arrival.OfTheGoal);

    /// <summary>Takes a viewer's name off every man here who carries it; the men go on standing.</summary>
    /// <param name="isStruck">Is it this viewer's name that goes?</param>
    /// <param name="newName">A name for the man.</param>
    /// <returns>How many men it was taken off.</returns>
    internal int Unname(Func<string, bool> isStruck, Func<string> newName)
    {
        GateArrival[] standing = [.. _waiting];
        _waiting.Clear();
        int unnamed = 0;

        foreach (GateArrival arrival in standing)
        {
            if (arrival.Viewer is string viewer && isStruck(viewer))
            {
                unnamed++;
                _waiting.Enqueue(arrival with
                {
                    Viewer = null,
                    Struck = true,
                    Man = arrival.Man with { Name = newName() },
                });
            }
            else
            {
                _waiting.Enqueue(arrival);
            }
        }

        return unnamed;
    }

    /// <summary>Takes a viewer's man out of the queue: he said <c>!no</c> while the man stood there.</summary>
    /// <remarks>The goal's man is everybody's who gave, so he stays; <see cref="Unname"/> takes the name off him.</remarks>
    public void Withdraw(string viewer)
    {
        GateArrival[] standing = [.. _waiting];
        _waiting.Clear();

        foreach (GateArrival arrival in standing)
        {
            if (arrival.OfTheGoal
                || !string.Equals(arrival.Viewer, viewer.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                _waiting.Enqueue(arrival);
            }
        }
    }

    /// <summary>Takes the next man off the gate — he was let in, or sent away.</summary>
    public GateArrival? Take() => _waiting.Count == 0 ? null : _waiting.Dequeue();
}
