using System.Globalization;
using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Presentation;

/// <summary>What the fight did to one man, as he stands once the books are closed.</summary>
/// <param name="Id">The man.</param>
/// <param name="Name">His name.</param>
/// <param name="Died">Did he die of it?</param>
/// <param name="Hurt">Was he put on the mats by it, for however long?</param>
/// <param name="DaysLeft">The days he is still down for. Zero is on his feet.</param>
/// <param name="Lost">What he lost for good in this fight, in words; empty for nothing.</param>
/// <param name="OfTheNight">
/// Was it a bout of the last night? Nobody lies in the hut between two of those: a hurt man goes into the
/// next one hurt, so his days on the mats are not what there is to say about him.
/// </param>
public readonly record struct HomecomingMan(
    WarriorId Id,
    string Name,
    bool Died,
    bool Hurt,
    int DaysLeft,
    string Lost,
    bool OfTheNight = false)
{
    /// <summary>What the crowd put into his honour, on the books; zero if it put nothing there.</summary>
    public double CrowdHonor { get; init; }

    /// <summary>Does his honour stand at its ceiling or at its floor, where some of a change is lost?</summary>
    public bool AtHonorsEnd { get; init; }

    /// <summary>He got off the field, and the crowd would not let him live (docs/GDD.md §6).</summary>
    public bool Condemned { get; init; }

    /// <summary>What became of him, in the one line his card has room for.</summary>
    public string Says
    {
        get
        {
            if (Died)
            {
                return Condemned ? "Got away. The crowd had him die for it." : "Did not come back.";
            }

            if (Condemned)
            {
                return OfTheNight
                    ? "The crowd wanted him dead; the physician kept him."
                    : $"The crowd wanted him dead; the physician kept him. {Words.Days(DaysLeft)} in the hut.";
            }

            string now = DaysLeft > 0 ? OfTheNight ? "hurt" : $"{Words.Days(DaysLeft)} in the hut" : "on his feet";

            return Lost.Length > 0
                ? $"{Lost} — {now}"
                : DaysLeft > 0
                    ? OfTheNight ? "Hurt, and stays hurt." : now
                    : Hurt ? "Patched up, and on his feet." : "Walked back unhurt.";
        }
    }

    /// <summary>The same, as a line that names him; <c>null</c> when there is nothing to tell.</summary>
    public string? Line => Died
        ? Condemned
            ? $"{Name} got off the field, but the crowd was against the party and would not let him live."
            : $"{Name} died."
        : Condemned
        ? $"{Name} got off the field, and the crowd would not let him live. The physician kept him alive."
        : Lost.Length > 0
            ? $"{Name} {Lost[..1].ToLowerInvariant()}{Lost[1..]}"
                + (DaysLeft > 0 && !OfTheNight ? $" and will spend {Words.Days(DaysLeft)} in the hut." : ".")
            : DaysLeft <= 0
                ? null
                : OfTheNight ? $"{Name} is hurt." : $"{Name} will spend {Words.Days(DaysLeft)} in the hut.";
}

/// <summary>
/// The report of a fight that is over: how it ended, what became of the men, and what the day came to.
/// </summary>
/// <remarks>
/// <para>
/// <b>There is one figure for a man's days on the mat, and it is the days he has left.</b> The fight writes
/// his wound down, and then the day it was fought on closes and he heals for it, with whatever the physician
/// and the medicine add. The report used to print the figure from between those two, and his card the one
/// after them, so one sheet said five days and three. What the player plans with is what is left, so the
/// roster is read once the books are closed and both lines come from that.
/// </para>
/// <para>
/// The three parts are kept apart because they are weighed in that order, and joined for the places that
/// print a report as a block of text.
/// </para>
/// </remarks>
/// <param name="Headline">How it ended, in a few words.</param>
/// <param name="Men">The men, the dead first, then the hurt, then the rest.</param>
/// <param name="Day">The money, the stores and the day's own news, a line each.</param>
public sealed record Homecoming(string Headline, IReadOnlyList<HomecomingMan> Men, IReadOnlyList<string> Day)
{
    /// <summary>The fee, where it is one the crowd can move; zero for a bounty's promised sum and for no fee.</summary>
    public int Fee { get; init; }

    /// <summary>A report with nothing in it but its headline.</summary>
    public static Homecoming Only(string headline) => new(headline, [], []);

    /// <summary>The lines about the men; one line when none of them has anything to tell.</summary>
    public IReadOnlyList<string> MenLines
    {
        get
        {
            List<string> lines = [.. Men.Select(man => man.Line).OfType<string>()];
            return lines.Count > 0 || Men.Count == 0 ? lines : ["The party came back on its feet."];
        }
    }

    /// <summary>All of it, one item a line.</summary>
    public string Text => string.Join('\n', [Headline, .. MenLines, .. Day]);

    /// <summary>An expedition that has come home. The day it was fought on has already closed.</summary>
    public static Homecoming Of(DojoState dojo, ExpeditionResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return new Homecoming(
            Ending(result.Aftermath.Outcome),
            MenOf(dojo, result.Aftermath),
            [Paid(result.Reward), .. DayLog.Lines(result.Day)])
        {
            Fee = result.Reward,
        };
    }

    /// <summary>A promise that was walked out on, kept or not.</summary>
    public static Homecoming Of(DojoState dojo, BountyResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return new Homecoming(
            Ending(result.Aftermath.Outcome),
            MenOf(dojo, result.Aftermath),
            [
                result.Claimed ? $"The head was taken: {result.Contract.Target.Name}." : "The head was not taken.",
                Paid(result.Reward),
                .. DayLog.Lines(result.Day),
            ]);
    }

    /// <summary>The bout that has been fought. No day closes on it, so what a man is hurt he stays hurt.</summary>
    public static Homecoming Of(DojoState dojo, FinalRoundResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        IReadOnlyList<HomecomingMan> men = MenOf(dojo, result.Aftermath, ofTheNight: true);
        List<string> told = [];

        if (result.Phase == SeasonPhase.Triumph)
        {
            told.Add("Five bouts, one night. The licensing of the province is yours.");
        }
        else if (result.Phase == SeasonPhase.FinalNight && men.Any(man => man.DaysLeft > 0))
        {
            told.Add("Nothing heals before the next bout. Whoever is hurt goes into it hurt.");
        }

        return new Homecoming(
            result.Won
                ? $"Bout {result.Round} is won"
                : result.Battle.PlayerYielded
                    ? $"Bout {result.Round} is yielded, and the night is over"
                    : $"Bout {result.Round} is lost, and the night is over",
            men,
            told);
    }

    /// <summary>The same report, told of a fight the game was closed on.</summary>
    public Homecoming FinishedUnwatched() =>
        this with { Day = ["The game was closed while they were out. They fought it to its end without you.", .. Day] };

    /// <summary>The men of a fight, the ones the player looks for first at the top.</summary>
    /// <param name="ofTheNight">Whether the fight was a bout of the last night.</param>
    public static IReadOnlyList<HomecomingMan> MenOf(
        DojoState dojo,
        AftermathReport aftermath,
        bool ofTheNight = false)
    {
        ArgumentNullException.ThrowIfNull(dojo);
        ArgumentNullException.ThrowIfNull(aftermath);

        return
        [
            .. aftermath.Warriors
                .Select(man =>
                {
                    RosterEntry? entry = dojo.Roster.Find(man.Id);
                    return new HomecomingMan(
                        man.Id,
                        entry?.Name ?? "Warrior",
                        man.Died,
                        man.RecoveryDays > 0,
                        man.Died ? 0 : entry?.RecoveryDaysRemaining ?? 0,
                        LostOf(man.LostParts),
                        ofTheNight)
                    {
                        CrowdHonor = man.CrowdHonor,
                        Condemned = man.Condemned,
                        AtHonorsEnd = entry?.Warrior.Honor is <= HonorScale.Min or >= HonorScale.Max,
                    };
                })
                .OrderBy(man => man.Died ? 0 : man.DaysLeft > 0 || man.Lost.Length > 0 ? 1 : 2),
        ];
    }

    /// <summary>What he lost, in words: "Lost an arm and an eye".</summary>
    private static string LostOf(IReadOnlyList<BodyPart> parts)
    {
        List<string> gone = [];
        Add("arm", parts.Count(part => part is BodyPart.SwordArm or BodyPart.OffArm));
        Add("leg", parts.Count(part => part is BodyPart.RightLeg or BodyPart.LeftLeg));
        Add("eye", parts.Count(part => part is BodyPart.Eye));
        return gone.Count == 0 ? string.Empty : $"Lost {string.Join(" and ", gone)}";

        void Add(string part, int many)
        {
            if (many > 0)
            {
                gone.Add(many > 1 ? $"both {part}s" : part[0] is 'a' or 'e' ? $"an {part}" : $"a {part}");
            }
        }
    }

    private static string Paid(int reward) => reward > 0
        ? $"{reward.ToString(CultureInfo.InvariantCulture)} gold went into the purse."
        : "Nothing went into the purse.";

    private static string Ending(BattleOutcome outcome) => outcome switch
    {
        BattleOutcome.PlayerVictory => "Victory",
        BattleOutcome.PlayerWithdrawal => "The party left the field",
        BattleOutcome.PlayerWipe => "The party was wiped out",
        _ => "The fight stalled and was broken off",
    };
}
