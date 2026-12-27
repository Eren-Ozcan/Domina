using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Presentation.Text;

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

/// <summary>What one part of the status line is.</summary>
public enum StatusPartKind
{
    Ground,
    Seed,
    Time,
    Ending,
}

/// <summary>One part of the status line at the top of a fight.</summary>
/// <param name="Kind">What it is; the screen sets the seed apart by this.</param>
/// <param name="Text">The words as printed.</param>
public readonly record struct StatusPart(StatusPartKind Kind, string Text);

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
                HudText.NotStarted.ToString(), Enabled: true, Locked: false, Shut: true);
        }

        if (standing == 0)
        {
            return new RetreatPrompt(leaving > 0 ? HudText.PullingOut.ToString() : "—", Enabled: false, Locked: false);
        }

        string text = locked == 0
            ? HudText.Pull.With(("standing", standing))
            : HudText.PullLocked.With(("standing", standing), ("locked", locked));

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
        Cost(HudText.WhoGetsOut, HudText.NotEveryMan, HudText.FreeBlow),
        lastNight
            ? Cost(HudText.TheNight, HudText.NightLost, HudText.NoBoutAfter)
            : Cost(HudText.TheWork, HudText.WorkGivenUp, HudText.DaySpent),
        Cost(HudText.Honour, HudText.HonourLess, judged ? HudText.MayStillDie : HudText.SeeItFinished),
    ];

    private static PullCost Cost(Phrase label, Phrase what, Phrase clause) =>
        new(label.ToString(), what.ToString(), clause.ToString());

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

        return held == 0
            ? HudText.CanLeaveNow.With(("ready", ready))
            : ready == 0
                ? HudText.CanLeaveAfter.With(("held", held))
                : HudText.SomeNowSomeAfter.With(("ready", ready), ("held", held));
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
    /// <param name="name">His full name, as the core has it. What comes back is what the screen calls him.</param>
    /// <param name="fits">Is there room for this text?</param>
    public static string NameThatFits(string name, Func<string, bool> fits)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(fits);

        string full = Names.Enemy(name);
        if (fits(full))
        {
            return full;
        }

        string called = BountyName.TryRead(name, out _, out string epithet) ? Names.Epithet(epithet) : full;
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
            ? HudText.Standing.With(("standing", standing), ("all", all))
            : HudText.StandingAndOut.With(("standing", standing), ("all", all), ("away", away));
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
        bool poisoned = snapshot.Poisoned && snapshot.IsActive;

        // Being unarmed is a mark of the same kind: the warrior keeps fighting, only with his fists — and
        // while walking to the weapon on the ground. Both must be readable at once; a poisoned and
        // unarmed warrior is the player's decision to press the key itself.
        bool unarmed = snapshot.Disarmed && snapshot.IsActive;

        Phrase? marked = poisoned
            ? unarmed ? HudText.PoisonedUnarmed : HudText.Poisoned
            : unarmed ? HudText.Unarmed : null;

        if (snapshot.RetreatRequested && snapshot.IsActive && snapshot.State != CombatState.Retreating)
        {
            return Marked(HudText.PullingWhenStruck);
        }

        Phrase? label = snapshot.State switch
        {
            CombatState.Idle => HudText.Waiting,
            CombatState.AttackWindup => HudText.Attacking,
            CombatState.AttackRecovery => HudText.Recovering,
            CombatState.ChargeWindup => HudText.Gathering,
            CombatState.Charging => HudText.Charging,
            CombatState.Stunned => HudText.Stunned,
            CombatState.WeaponBound => HudText.WeaponCaught,
            CombatState.Retreating => HudText.Pulling,
            CombatState.Escaped => HudText.Escaped,
            CombatState.Yielded => HudText.Yielded,
            CombatState.Dead => HudText.Dead,
            _ => null,
        };

        return label is null ? string.Empty : Marked(label);

        string Marked(Phrase state) => marked?.With(("state", state)) ?? state.ToString();
    }

    /// <summary>
    /// The top line: the seed and the time.
    /// </summary>
    /// <remarks>
    /// The seed must stay permanently visible — it is the only way to reopen a fight and find its
    /// counterpart in batch simulation (see <c>Domina.Sim</c>).
    /// </remarks>
    public static string DescribeStatus(long seed, double elapsedSeconds, BattleOutcome? outcome) =>
        Joined(Parts(seed, elapsedSeconds, outcome is null ? null : DescribeOutcome(outcome.Value)));

    /// <summary>The same line for a fight in hand, which can tell a yield from a withdrawal.</summary>
    /// <param name="result">The finished fight; <c>null</c> while it runs.</param>
    /// <param name="field">The ground it is fought on; the open field goes unsaid.</param>
    public static string DescribeStatus(
        long seed, double elapsedSeconds, BattleResult? result, FieldFeature field = FieldFeature.Open) =>
        Joined(StatusParts(seed, elapsedSeconds, result, field));

    /// <summary>The same line a part at a time, for a screen that sets one of them apart.</summary>
    public static IReadOnlyList<StatusPart> StatusParts(
        long seed, double elapsedSeconds, BattleResult? result, FieldFeature field = FieldFeature.Open)
    {
        List<StatusPart> parts = Parts(seed, elapsedSeconds, result is null ? null : DescribeOutcome(result));

        if (Words.Ground(field) is string ground)
        {
            parts.Insert(0, new StatusPart(StatusPartKind.Ground, ground));
        }

        return parts;
    }

    private static List<StatusPart> Parts(long seed, double elapsedSeconds, string? ending)
    {
        List<StatusPart> parts =
        [
            new(StatusPartKind.Seed, HudText.Seed.With(("seed", seed))),
            new(StatusPartKind.Time, HudText.Seconds.With(("seconds", elapsedSeconds))),
        ];

        if (ending is not null)
        {
            parts.Add(new StatusPart(StatusPartKind.Ending, ending));
        }

        return parts;
    }

    private static string Joined(IEnumerable<StatusPart> parts) => string.Join("  ·  ", parts.Select(part => part.Text));

    /// <summary>The fight's ending in a word.</summary>
    /// <remarks>
    /// A match our men yielded is filed as a withdrawal, and nobody withdrew them: the word is theirs
    /// (<see cref="BattleResult.PlayerYielded"/>).
    /// </remarks>
    public static string DescribeOutcome(BattleResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        return result.PlayerYielded ? HudText.EndYielded.ToString() : DescribeOutcome(result.Outcome);
    }

    public static string DescribeOutcome(BattleOutcome outcome) => (outcome switch
    {
        BattleOutcome.PlayerVictory => HudText.EndVictory,
        BattleOutcome.PlayerWithdrawal => HudText.EndWithdrew,
        BattleOutcome.PlayerWipe => HudText.EndRout,
        _ => HudText.EndStalled,
    }).ToString();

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
            return new RetreatRefusalNotice(RetreatNoticeKind.Taunt, HudText.Taunt.ToString(), CowardAchievementId);
        }

        if (teachingNoticesShown < TeachingNoticeLimit)
        {
            return new RetreatRefusalNotice(RetreatNoticeKind.Teaching, HudText.Teaching.ToString(), null);
        }

        return new RetreatRefusalNotice(RetreatNoticeKind.None, string.Empty, null);
    }
}
