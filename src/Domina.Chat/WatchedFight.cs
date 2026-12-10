using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Honor;
using Domina.Core.Model;

namespace Domina.Chat;

/// <summary>Who judged a fight and what they made of it: the chat, or the artificial crowd, never both.</summary>
/// <param name="Voices">The chat's voices; <c>null</c> if nobody in it spoke.</param>
/// <param name="Audience">The artificial crowd's reading; <c>null</c> when the chat spoke.</param>
public sealed record CrowdSaid(LiveHonorResult? Voices, AudienceReading? Audience);

/// <summary>
/// The crowd of one fight the player watches, and the rule for who that is (docs/GDD.md §9).
/// </summary>
/// <remarks>
/// <b>A real voice always wins.</b> One viewer is enough to silence the artificial crowd for the whole fight,
/// what it thought before he spoke included. With chat off, lost or quiet it speaks instead, through the same
/// door of the dojo and at the same prices.
/// </remarks>
public sealed class WatchedFight
{
    private readonly ChatSession _chat;
    private readonly DojoState _dojo;
    private readonly Audience _audience;
    private CrowdSaid? _closed;

    /// <summary>Opens the fight for the chat and seats the artificial crowd beside it.</summary>
    public WatchedFight(ChatSession chat, DojoState dojo, BattleSetup setup)
    {
        ArgumentNullException.ThrowIfNull(chat);
        ArgumentNullException.ThrowIfNull(dojo);
        ArgumentNullException.ThrowIfNull(setup);

        _chat = chat;
        _dojo = dojo;
        _audience = new Audience(setup);
        chat.BeginFight(setup.PlayerSide.Select(man => man.Id));
    }

    /// <summary>What the crowd makes of the fight so far; after its end, what the books were written with.</summary>
    /// <param name="events">The fight's whole event stream so far.</param>
    public CrowdSaid Now(IReadOnlyList<BattleEvent> events)
    {
        if (_closed is CrowdSaid closed)
        {
            return closed;
        }

        _audience.Watch(events);
        return _chat.Crowd is LiveHonorResult voices && voices.Verdict.HasVotes
            ? new CrowdSaid(voices, null)
            : new CrowdSaid(null, _audience.Reading);
    }

    /// <summary>
    /// The fight has ended. Call it <b>before</b> the fight is settled, as <see cref="ChatSession.EndFight"/>
    /// is.
    /// </summary>
    /// <returns>What went into the books; <c>null</c> if nothing did, as after a fight that stalled.</returns>
    public CrowdSaid? End(BattleResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        // The session reads the last lines typed as it closes, so a voice can still arrive here.
        LiveHonorResult? before = _chat.Crowd;
        if (_chat.EndFight(result) is LiveHonorResult voices)
        {
            return _closed = new CrowdSaid(voices, null);
        }

        // A chat that spoke over a fight that stalled: nothing is written, and the screen keeps its voices.
        if (before?.Verdict.HasVotes == true)
        {
            _closed = new CrowdSaid(before, null);
            return null;
        }

        AudienceReading? judged = _audience.Judge(result);
        _closed = new CrowdSaid(null, _audience.Reading);
        return judged is AudienceReading said
            && _dojo.HearCrowd(said.BushiRatio, said.HonorDelta, said.RewardMultiplier)
                ? _closed
                : null;
    }
}
