using Domina.Core.Dojo;

namespace Domina.Chat;

/// <summary>Whether the chat's shared goal is played (<see cref="CommunityGoal"/>, docs/GDD.md §8).</summary>
/// <remarks>
/// <para>
/// <b>This is the one switch, and it is off.</b> The goal is built and tested; it waits for Twitch's written
/// answer on whether a channel's Bits may do this (the user's decision, 2026-12-23). Until then nothing given is
/// counted, no man comes for it, nothing of it is saved, and no screen has a word about it. There is no setting,
/// so that no streamer can turn on what has not been cleared.
/// </para>
/// <para>
/// It does not use <see cref="HeroScale"/>, the older rule by which one viewer's donation bought a man at a level
/// the amount decided. That rule was dropped the same day; its code stands without a scale and refuses every
/// donation, and what it refuses for want of a scale is what the goal takes in.
/// </para>
/// </remarks>
public static class BitsGoal
{
    /// <summary>Is the goal played?</summary>
    public const bool IsOn = false;
}
