using System.Globalization;
using Domina.Core.Combat;

namespace Domina.Presentation;

/// <summary>The current state of the "pull out" key.</summary>
/// <param name="Text">What the key says.</param>
/// <param name="Enabled">Can it be pressed?</param>
/// <param name="Locked">Should it stress that the command will be delayed for at least one warrior?</param>
/// <param name="Shut">
/// Will the press be <b>refused</b> because the fight has not started yet? The key stays pressable in
/// this state too — a refused press produces the text that teaches the rule; a key that cannot be
/// pressed would say nothing.
/// </param>
public readonly record struct RetreatPrompt(
    string Text,
    bool Enabled,
    bool Locked,
    bool Shut = false);

/// <summary>The kind of answer given to a press before contact.</summary>
public enum RetreatNoticeKind
{
    /// <summary>There is nothing to say.</summary>
    None,

    /// <summary>The text that teaches the rule. Shown a limited number of times at the start of the game.</summary>
    Teaching,

    /// <summary>The answer given to someone who keeps pressing. It also unlocks the achievement.</summary>
    Taunt,
}

/// <summary>The interface's answer to a refused press.</summary>
/// <param name="Kind">The kind of answer.</param>
/// <param name="Text">The text to show; empty if <see cref="RetreatNoticeKind.None"/>.</param>
/// <param name="AchievementId">The achievement unlocked, or null.</param>
public readonly record struct RetreatRefusalNotice(
    RetreatNoticeKind Kind,
    string Text,
    string? AchievementId);

/// <summary>One of the things the pull-out decides, stated before it is given.</summary>
/// <param name="Label">What is at stake.</param>
/// <param name="What">What happens to it.</param>
/// <param name="Clause">Why, or how badly.</param>
public readonly record struct PullCost(string Label, string What, string Clause);

/// <summary>
/// Works out what the interface should say. It produces text, it does not draw.
/// </summary>
public static class HudModel
{
    /// <summary>
    /// The state of the single key.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Surrender is the only intervention point in a fight (GDD §5) and it is <b>a single key</b>: the
    /// command pulls the whole team, no warrior is selected. Were it per-warrior, the right play would be
    /// "pull the wounded one, continue with the rest"; a single key makes the decision rare and heavy.
    /// </para>
    /// <para>
    /// The key shows <b>how many warriors the command will take effect on immediately</b>: the command is
    /// buffered for warriors locked into a strike and the escape only starts when the strike finishes.
    /// The player must see this before pressing, or the delay feels like a bug.
    /// </para>
    /// </remarks>
    public static RetreatPrompt DescribeRetreat(
        IReadOnlyList<CombatantSnapshot> snapshots,
        bool contactMade)
    {
        ArgumentNullException.ThrowIfNull(snapshots);

        int standing = 0;
        int locked = 0;
        int leaving = 0;

        foreach (CombatantSnapshot snapshot in snapshots)
        {
            if (snapshot.Team != Battle.PlayerTeam || !snapshot.IsActive)
            {
                continue;
            }

            if (snapshot.RetreatRequested || snapshot.State == CombatState.Retreating)
            {
                leaving++;
                continue;
            }

            standing++;

            if (!snapshot.CanCancel)
            {
                locked++;
            }
        }

        if (!contactMade)
        {
            // No pulling out before the fight starts (§5). The key stays visible but cannot be pressed:
            // hidden, the rule's existence would never be learnt.
            return new RetreatPrompt(
                "FIGHT NOT STARTED", Enabled: true, Locked: false, Shut: true);
        }

        if (standing == 0)
        {
            return new RetreatPrompt(leaving > 0 ? "PARTY PULLING OUT" : "—", Enabled: false, Locked: false);
        }

        string text = locked == 0
            ? $"PULL THE PARTY ({standing})"
            : $"PULL THE PARTY ({standing}) · {locked} locked";

        return new RetreatPrompt(text, Enabled: true, Locked: locked > 0);
    }

    /// <summary>
    /// What pulling the party costs, in the order it is weighed: the men, the work, their names.
    /// </summary>
    /// <remarks>
    /// <b>Nothing here promises a man's life.</b> Turning away opens him to a free blow from every enemy in
    /// reach (docs/GDD.md §4), and a party pulled in a bad moment dies to the last man. No figure is offered
    /// either: the game does not hold one.
    /// </remarks>
    /// <param name="lastNight">Is this a bout of the last night, where giving up loses more than a day?</param>
    /// <param name="judged">Does the crowd decide whether a man who got away lives (docs/GDD.md §6)?</param>
    public static IReadOnlyList<PullCost> PullCosts(bool lastNight, bool judged = false) =>
    [
        new("WHO GETS OUT", "not every man may",
            "Every enemy in reach gets a free blow at a man who turns away. It can kill him."),
        lastNight
            ? new("THE NIGHT", "is over, and lost", "No bout is fought after this one.")
            : new("THE WORK", "is given up, unpaid", "The day is spent and the reward is not taken."),
        new("HONOUR", "less for all who leave", judged
            ? "If most of the crowd is against them, a man who got away may still have to die."
            : "The crowd came to see it finished."),
    ];

    /// <summary>Gives the order that pulls the party, if there is still a fight to be pulled out of.</summary>
    /// <remarks>
    /// There is nobody to pull once the fight is over, and a resolver that is asked anyway writes the
    /// winners coming off the field into the finished fight's own record. The order stops here.
    /// </remarks>
    /// <returns>Did the fight take the order?</returns>
    public static bool GivePull(ILiveFight fight)
    {
        ArgumentNullException.ThrowIfNull(fight);
        return !fight.IsFinished && fight.CommandRetreat();
    }

    /// <summary>What the order would do this instant: how many can leave now, and how many not yet.</summary>
    /// <remarks>It counts the same men the key counts (<see cref="DescribeRetreat"/>), so the two agree.</remarks>
    public static string DescribePull(IReadOnlyList<CombatantSnapshot> snapshots)
    {
        ArgumentNullException.ThrowIfNull(snapshots);

        int ready = 0;
        int held = 0;

        foreach (CombatantSnapshot man in snapshots)
        {
            if (man.Team == Battle.PlayerTeam && man.IsActive
                && !man.RetreatRequested && man.State != CombatState.Retreating)
            {
                ready += man.CanCancel ? 1 : 0;
                held += man.CanCancel ? 0 : 1;
            }
        }

        string after = held == 1 ? "after his strike" : "after their strike";

        return held == 0
            ? $"{ready} can leave now"
            : ready == 0
                ? $"{held} can leave, {after}"
                : $"{ready} can leave now, {held} {after}";
    }

    /// <summary>The short form of a man's name, for the mark over his head.</summary>
    /// <remarks>
    /// The first word, cut at a length a plate can carry; the full name is on his card. A number at the end of it
    /// stays: it is all that tells the second Kaede from the first.
    /// </remarks>
    public static string CallName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);

        string[] words = name.Split(' ');
        string first = words[0].Length <= 11 ? words[0] : words[0][..10] + "…";
        return words.Length > 1 && words[^1].All(char.IsAsciiDigit) ? $"{first} {words[^1]}" : first;
    }

    /// <summary>An enemy's name, or as much of it as tells him from the others when the whole is too long.</summary>
    /// <remarks>
    /// His school comes first and what he is called by last ("Senior Student — Two-Faced", "Kurogane Headman"), so
    /// cutting the end off would leave the part he shares with the rest.
    /// </remarks>
    /// <param name="name">His full name.</param>
    /// <param name="fits">Is there room for this text?</param>
    public static string NameThatFits(string name, Func<string, bool> fits)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(fits);

        if (fits(name))
        {
            return name;
        }

        string called = name[(name.LastIndexOf('—') + 1)..].Trim();
        while (!fits(called) && called.IndexOf(' ', StringComparison.Ordinal) is > 0 and int first)
        {
            called = called[(first + 1)..];
        }

        return called;
    }

    /// <summary>Counts a side: how many of it are still on the field, out of how many came.</summary>
    public static string DescribeSide(IReadOnlyList<CombatantSnapshot> snapshots, bool ours)
    {
        ArgumentNullException.ThrowIfNull(snapshots);

        int all = 0;
        int standing = 0;
        int away = 0;

        foreach (CombatantSnapshot snapshot in snapshots)
        {
            if (snapshot.Team == Battle.PlayerTeam == ours)
            {
                all++;
                standing += snapshot.IsActive ? 1 : 0;
                away += snapshot.State == CombatState.Escaped ? 1 : 0;
            }
        }

        // A man off the field is counted apart from a man down: "1 of 3" would bury the two who got out.
        return away == 0
            ? $"{standing} of {all} standing"
            : $"{standing} of {all} standing, {away} got out";
    }

    /// <summary>
    /// The status shown on the warrior's panel.
    /// </summary>
    /// <remarks>
    /// A warrior whose command is buffered is written separately. Before the key is pressed it says how
    /// many are locked; after it is pressed it must still be readable which ones are still waiting, or
    /// during the delay the panel says "attacking" and the command looks swallowed.
    /// </remarks>
    public static string DescribeState(in CombatantSnapshot snapshot)
    {
        // Poison is not a state but a mark laid on top of the state: a poisoned warrior keeps walking,
        // striking and pulling out. That is why the panel writes it as an addition rather than a separate
        // line — and what the player needs to see is exactly "still fighting but losing health".
        string mark = snapshot.Poisoned && snapshot.IsActive ? " · poisoned" : string.Empty;

        // Being unarmed is a mark of the same kind: the warrior keeps fighting, only with his fists — and
        // while walking to the weapon on the ground. Both must be readable at once; a poisoned and
        // unarmed warrior is the player's decision to press the key itself.
        if (snapshot.Disarmed && snapshot.IsActive)
        {
            mark += " · unarmed";
        }

        if (snapshot.RetreatRequested && snapshot.IsActive && snapshot.State != CombatState.Retreating)
        {
            return "pulling out · when the strike ends" + mark;
        }

        string label = snapshot.State switch
        {
            CombatState.Idle => "waiting",
            CombatState.AttackWindup => "attacking",
            CombatState.AttackRecovery => "recovering",
            CombatState.ChargeWindup => "gathering",
            CombatState.Charging => "charging",
            CombatState.Stunned => "stunned",
            CombatState.WeaponBound => "weapon caught",
            CombatState.Retreating => "pulling out",
            CombatState.Escaped => "escaped",
            CombatState.Yielded => "yielded",
            CombatState.Dead => "dead",
            _ => string.Empty,
        };

        return label.Length == 0 ? label : label + mark;
    }

    /// <summary>
    /// The top line: the seed and the time.
    /// </summary>
    /// <remarks>
    /// The seed must stay permanently visible — it is the only way to reopen a fight and find its
    /// counterpart in batch simulation (see <c>Domina.Sim</c>).
    /// </remarks>
    public static string DescribeStatus(long seed, double elapsedSeconds, BattleOutcome? outcome) =>
        Status(seed, elapsedSeconds, outcome is null ? null : DescribeOutcome(outcome.Value));

    /// <summary>The same line for a fight in hand, which can tell a yield from a withdrawal.</summary>
    /// <param name="result">The finished fight; <c>null</c> while it runs.</param>
    /// <param name="field">The ground it is fought on; the open field goes unsaid.</param>
    public static string DescribeStatus(
        long seed, double elapsedSeconds, BattleResult? result, FieldFeature field = FieldFeature.Open)
    {
        string status = Status(seed, elapsedSeconds, result is null ? null : DescribeOutcome(result));
        return Words.Ground(field) is string ground ? $"{ground}  ·  {status}" : status;
    }

    private static string Status(long seed, double elapsedSeconds, string? ending)
    {
        string head = string.Create(
            CultureInfo.InvariantCulture,
            $"seed {seed}  ·  {elapsedSeconds:F1} s");

        return ending is null ? head : $"{head}  ·  {ending}";
    }

    /// <summary>The fight's ending in a word.</summary>
    /// <remarks>
    /// A match our men yielded is filed as a withdrawal, and nobody withdrew them: the word is theirs
    /// (<see cref="BattleResult.PlayerYielded"/>).
    /// </remarks>
    public static string DescribeOutcome(BattleResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.PlayerYielded ? "YIELDED" : DescribeOutcome(result.Outcome);
    }

    public static string DescribeOutcome(BattleOutcome outcome) => outcome switch
    {
        BattleOutcome.PlayerVictory => "VICTORY",
        BattleOutcome.PlayerWithdrawal => "WITHDREW",
        BattleOutcome.PlayerWipe => "ROUT",
        _ => "STALLED",
    };

    /// <summary>What is shown for a press waiting for the first hit before contact.</summary>
    private const string TeachingText =
        "There is no pulling out before the fight starts. The key opens when first blood is drawn.";

    private const string TauntText =
        "Nobody has touched you yet. Do not be such a coward.";

    /// <summary>The achievement that answers an insistent press.</summary>
    public const string CowardAchievementId = "dont-roll-up-your-trousers-before-you-see-the-stream";

    /// <summary>The maximum number of times the teaching text is shown over the game.</summary>
    public const int TeachingNoticeLimit = 3;

    /// <summary>The number of consecutive presses that triggers the mocking answer.</summary>
    public const int TauntPressCount = 11;

    /// <summary>
    /// What answer to give to a key pressed before contact.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The rule is not explained again in every fight: it is shown <see cref="TeachingNoticeLimit"/>
    /// times, then falls silent. Saying it again is repeating to the player what he knows.
    /// </para>
    /// <para>
    /// How many times it has been shown is information belonging to <b>the save</b>, not to the fight —
    /// which is why it is supplied from outside. The number of consecutive presses is in-fight and comes
    /// from the core with <c>RetreatRefused</c>.
    /// </para>
    /// </remarks>
    /// <param name="consecutivePresses">The number of consecutive refused presses in this fight.</param>
    /// <param name="teachingNoticesShown">How many times the teaching text has been shown so far.</param>
    public static RetreatRefusalNotice DescribeRefusal(
        int consecutivePresses,
        int teachingNoticesShown)
    {
        if (consecutivePresses == TauntPressCount)
        {
            return new RetreatRefusalNotice(RetreatNoticeKind.Taunt, TauntText, CowardAchievementId);
        }

        if (teachingNoticesShown < TeachingNoticeLimit)
        {
            return new RetreatRefusalNotice(RetreatNoticeKind.Teaching, TeachingText, null);
        }

        return new RetreatRefusalNotice(RetreatNoticeKind.None, string.Empty, null);
    }
}
