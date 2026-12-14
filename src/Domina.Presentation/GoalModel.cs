using System.Globalization;
using Domina.Core.Dojo;

namespace Domina.Presentation;

/// <summary>The chat's shared goal as the yard prints it.</summary>
/// <param name="Title">What it is.</param>
/// <param name="Count">What is on the bar, out of what it takes.</param>
/// <param name="Line">What it brings, or what it waits for.</param>
/// <param name="Filled">How much of the bar is full, from 0 to 1.</param>
public readonly record struct GoalSheet(string Title, string Count, string Line, double Filled);

/// <summary>
/// Reads the chat's shared goal (<see cref="CommunityGoal"/>).
/// </summary>
/// <remarks>
/// The words keep to what the bar is and what comes of it: a man at the gate, whom the player can turn away. They
/// set no gold beside the Bits, and they never call giving a purchase or a donation.
/// </remarks>
public static class GoalModel
{
    /// <summary>The goal as it stands today.</summary>
    /// <param name="goal">The goal; <c>null</c> while it is not played, and then there is nothing to print.</param>
    /// <param name="day">Today.</param>
    /// <param name="freeBed">Is there a bed for another man?</param>
    public static GoalSheet? Describe(CommunityGoal? goal, int day, bool freeBed)
    {
        if (goal is null)
        {
            return null;
        }

        int left = CommunityGoal.MostATerm - goal.Came;
        string line = goal.Man is not null ? "Its recruit stands at the gate."
            : goal.IsOver ? "It has sent every man it may this term."
            : goal.Bits < CommunityGoal.Needed
                ? $"Full, it sends an ordinary recruit to the gate. {Words.Count(left, "more man", "more men")} this term at most."
            : day < goal.NextDay ? $"Full. Its recruit comes in {Words.Days(goal.NextDay - day)}."
            : !freeBed ? "Full. Its recruit waits for a free bed."
            : "Full. Its recruit is on the road.";

        return new GoalSheet(
            "The chat's goal",
            goal.IsOver ? "done" : $"{Figure(goal.Bits)} of {Figure(CommunityGoal.Needed)} Bits",
            line,
            goal.IsOver ? 1 : Math.Min(1, goal.Bits / (double)CommunityGoal.Needed));
    }

    /// <summary>A number of Bits, in words.</summary>
    public static string Bits(long bits) =>
        $"{bits.ToString(CultureInfo.InvariantCulture)} {(bits == 1 ? "Bit" : "Bits")}";

    private static string Figure(int value) => value.ToString(CultureInfo.InvariantCulture);
}
