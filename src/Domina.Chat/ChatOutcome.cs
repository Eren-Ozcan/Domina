using Domina.Core.Model;

namespace Domina.Chat;

/// <summary>
/// Something the chat did that the game has to act on, show or answer.
/// </summary>
/// <remarks>
/// The chat layer changes no warrior and no dojo itself. Everything that touches the term goes through
/// the dojo's own doors, where it reaches the journal: what a crowd did is not a function of the seed.
/// </remarks>
public abstract record ChatOutcome;

/// <summary>A viewer moved himself up with <c>!join</c>.</summary>
/// <param name="User">Who.</param>
public sealed record PoolJoined(string User) : ChatOutcome;

/// <summary>A viewer left the pool with <c>!no</c>.</summary>
/// <param name="User">Who.</param>
public sealed record PoolLeft(string User) : ChatOutcome;

/// <summary>A voice was counted in the live fight.</summary>
/// <param name="User">Who spoke.</param>
/// <param name="Bushi">For the men fighting, or against them.</param>
public sealed record LiveVoiceCounted(string User, bool Bushi) : ChatOutcome;

/// <summary>A targeted command reached a warrior outside the fight; <see cref="NamedHonorSettled"/> says what it came to.</summary>
/// <param name="User">Who spoke.</param>
/// <param name="Warrior">Whom he named.</param>
/// <param name="HonorDelta">The change in honour, small and signed.</param>
public sealed record TargetedHonor(string User, WarriorId Warrior, double HonorDelta) : ChatOutcome;

/// <summary>
/// What the voices on one man came to when the dojo heard them: they are gathered and carried in together,
/// honour stops at its ends and one day moves a man only so far, so this is not the sum of the voices.
/// </summary>
/// <param name="Warrior">Who.</param>
/// <param name="Change">How far his honour moved.</param>
/// <param name="Voices">How many voices.</param>
public sealed record NamedHonorSettled(WarriorId Warrior, double Change, int Voices) : ChatOutcome;

/// <summary>A vote was counted in the open seppuku vote.</summary>
/// <param name="User">Who voted.</param>
/// <param name="Warrior">The man being judged.</param>
/// <param name="Bushi">For a pardon, or for the sword.</param>
public sealed record SeppukuVoteCounted(string User, WarriorId Warrior, bool Bushi) : ChatOutcome;

/// <summary>A seppuku vote closed.</summary>
/// <param name="Result">How it ended, and who decided it.</param>
public sealed record SeppukuDecided(SeppukuVoteResult Result) : ChatOutcome;

/// <summary>A donation bought a place on the roster.</summary>
/// <param name="Request">What was bought.</param>
public sealed record HeroSummoned(HeroRequest Request) : ChatOutcome;

/// <summary>A donation came in and summoned nobody. Reported, because a viewer paid for it.</summary>
/// <param name="Donation">The donation.</param>
/// <param name="Reason">Why not.</param>
public sealed record HeroRefused(ChatDonation Donation, HeroRefusal Reason) : ChatOutcome;

/// <summary>Bits went onto the chat's shared goal (<see cref="BitsGoal"/>).</summary>
/// <param name="Bits">How many.</param>
/// <param name="Bar">What is on the bar now.</param>
public sealed record GoalRaised(int Bits, int Bar) : ChatOutcome;

/// <summary>Why a well-formed command did nothing.</summary>
public enum IgnoredReason
{
    /// <summary>There is neither a fight nor a vote for it to count towards.</summary>
    NothingToJudge,

    /// <summary>It was typed before the fight or the vote opened, or after the vote was ended.</summary>
    OutsideWindow,

    /// <summary>This viewer has already been counted.</summary>
    AlreadySpoken,

    /// <summary>No living warrior has the name.</summary>
    TargetNotFound,

    /// <summary>The warrior named is in the fight, where only the bare command speaks to him.</summary>
    TargetInFight,

    /// <summary>The viewer's last targeted command was too recent.</summary>
    TooSoon,

    /// <summary>The viewer is out of the pool and <c>!join</c> does not bring him back.</summary>
    OptedOut,
}

/// <summary>
/// A command that did nothing. Nothing is said to chat from here; whether the bot answers is its call.
/// </summary>
/// <param name="User">Who typed it.</param>
/// <param name="Command">What he typed.</param>
/// <param name="Reason">Why it did nothing.</param>
public sealed record CommandIgnored(string User, ChatCommand Command, IgnoredReason Reason) : ChatOutcome;
