namespace Domina.Core.Dojo;

/// <summary>
/// The chat's shared goal: what the whole channel gives fills one bar, and a full bar sends one ordinary recruit
/// to the gate (docs/GDD.md §8).
/// </summary>
/// <remarks>
/// <para>
/// <b>How much was given decides that a man comes and nothing about him.</b> He is drawn like any man at the
/// recruit's stall, and the player still decides at the gate.
/// </para>
/// <para>
/// <b>Nothing given is lost to a wait.</b> What is over the mark stays on the bar, and the bar goes on filling
/// through the days in which no other man may come. The one end is the sixth man of the term: from then on the
/// bar takes nothing, and what is left on it goes with the term.
/// </para>
/// <para>
/// It counts and it holds the calendar; whether the game listens at all is the chat layer's one switch.
/// </para>
/// </remarks>
public sealed class CommunityGoal
{
    /// <summary>What a man takes off the bar.</summary>
    public const int Needed = 150;

    /// <summary>The least days between two of the goal's men.</summary>
    public const int DaysBetween = 7;

    /// <summary>The most men it sends in one term.</summary>
    public const int MostATerm = 6;

    /// <summary>The mixer that keeps these men off the market's stream and off the gate's.</summary>
    private const ulong Salt = 0x60A1_5EED_C0A7_B175;

    /// <summary>What is on the bar now. It can stand over <see cref="Needed"/>.</summary>
    public int Bits { get; private set; }

    /// <summary>How many men it has sent this term, those turned away included.</summary>
    public int Came { get; private set; }

    /// <summary>The day the last of them came; <c>0</c> if none has.</summary>
    public int LastDay { get; private set; }

    /// <summary>The man standing at the gate for it; <c>null</c> if none is.</summary>
    public RecruitOffer? Man { get; private set; }

    /// <summary>Has it sent every man it may send this term?</summary>
    public bool IsOver => Came >= MostATerm;

    /// <summary>Has nothing ever been given in this term?</summary>
    public bool IsUntouched => Bits == 0 && Came == 0 && Man is null;

    /// <summary>The first day another man may come.</summary>
    public int NextDay => LastDay == 0 ? 1 : LastDay + DaysBetween;

    /// <summary>Is a man to come today?</summary>
    public bool IsDue(int day) => Bits >= Needed && !IsOver && Man is null && day >= NextDay;

    /// <summary>The stream one of its men is drawn from.</summary>
    internal static ulong SeedOf(ulong seed, int man) => seed ^ Salt ^ unchecked((ulong)man * 0x9E37_79B9_7F4A_7C15);

    internal bool Raise(int bits)
    {
        if (bits <= 0 || IsOver)
        {
            return false;
        }

        Bits = (int)Math.Min(int.MaxValue, (long)Bits + bits);
        return true;
    }

    internal void Send(RecruitOffer man, int day)
    {
        Bits -= Needed;
        Came++;
        LastDay = day;
        Man = man;
    }

    internal void Answered() => Man = null;

    internal void Restore(int bits, int came, int lastDay, RecruitOffer? man)
    {
        Bits = Math.Max(0, bits);
        Came = Math.Clamp(came, 0, MostATerm);
        LastDay = Math.Max(0, lastDay);
        Man = man is { Name.Length: > 0, Stats.MaxHealth: > 0 } ? man : null;
    }
}
