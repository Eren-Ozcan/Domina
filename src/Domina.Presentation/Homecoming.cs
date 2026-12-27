using Domina.Core.Campaign;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation.Text;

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
                return (Condemned ? HomecomingText.DiedCondemned : HomecomingText.DidNotComeBack).ToString();
            }

            if (Condemned)
            {
                return OfTheNight
                    ? HomecomingText.Kept.ToString()
                    : HomecomingText.KeptInHut.With(("n", DaysLeft));
            }

            if (Lost.Length > 0)
            {
                return DaysLeft <= 0 ? HomecomingText.LostOnHisFeet.With(("lost", Lost))
                    : OfTheNight ? HomecomingText.LostHurt.With(("lost", Lost))
                    : HomecomingText.LostInHut.With(("lost", Lost), ("n", DaysLeft));
            }

            return DaysLeft > 0
                ? OfTheNight ? HomecomingText.StaysHurt.ToString() : HomecomingText.InHut.With(("n", DaysLeft))
                : (Hurt ? HomecomingText.PatchedUp : HomecomingText.Unhurt).ToString();
        }
    }

    /// <summary>The same, as a line that names him; <c>null</c> when there is nothing to tell.</summary>
    public string? Line
    {
        get
        {
            if (Died)
            {
                return (Condemned ? HomecomingText.NameDiedCondemned : HomecomingText.NameDied).With(("name", Name));
            }

            if (Condemned)
            {
                return HomecomingText.NameKept.With(("name", Name));
            }

            if (Lost.Length > 0)
            {
                return WhatOf(Lost) is not string what
                    ? HomecomingText.NameAndLost.With(("name", Name), ("lost", Lost))
                    : DaysLeft > 0 && !OfTheNight
                        ? HomecomingText.NameLostInHut.With(("name", Name), ("what", what), ("n", DaysLeft))
                        : HomecomingText.NameLost.With(("name", Name), ("what", what));
            }

            return DaysLeft <= 0 ? null
                : OfTheNight ? HomecomingText.NameHurt.With(("name", Name))
                : HomecomingText.NameInHut.With(("name", Name), ("n", DaysLeft));
        }
    }

    /// <summary>The limbs he lost, in words: "an arm and an eye"; empty for none.</summary>
    internal static string Limbs(int arms, int legs, int eyes)
    {
        List<string> said = [];
        Add(arms, HomecomingText.AnArm, HomecomingText.BothArms);
        Add(legs, HomecomingText.ALeg, HomecomingText.BothLegs);
        Add(eyes, HomecomingText.AnEye, HomecomingText.BothEyes);

        return said.Count == 0
            ? string.Empty
            : said.Aggregate((first, last) => HomecomingText.And.With(("first", first), ("last", last)));

        void Add(int many, Phrase one, Phrase both)
        {
            if (many > 0)
            {
                said.Add((many > 1 ? both : one).ToString());
            }
        }
    }

    /// <summary>The limbs alone of <see cref="Lost"/>, for the sentences that open with his name.</summary>
    /// <remarks>
    /// The words are not taken apart: every loss there can be is written again, and the one that comes out the same
    /// is the one this is. <c>null</c> for words the report did not write.
    /// </remarks>
    private static string? WhatOf(string lost)
    {
        for (int arms = 0; arms <= 2; arms++)
        {
            for (int legs = 0; legs <= 2; legs++)
            {
                for (int eyes = 0; eyes <= 2; eyes++)
                {
                    string what = Limbs(arms, legs, eyes);
                    if (what.Length > 0 && HomecomingText.Lost.With(("what", what)) == lost)
                    {
                        return what;
                    }
                }
            }
        }

        return null;
    }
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
            return lines.Count > 0 || Men.Count == 0 ? lines : [HomecomingText.AllOnFeet.ToString()];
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
            [Paid(result.Reward), .. Spoils(result.Spoils), .. DayLog.Lines(result.Day)])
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
                result.Claimed
                    ? HomecomingText.HeadTaken.With(("target", Names.Enemy(result.Contract.Target.Name)))
                    : HomecomingText.HeadNotTaken.ToString(),
                Paid(result.Reward),
                .. Spoils(result.Spoils),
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
            told.Add(HomecomingText.Triumph.ToString());
        }
        else if (result.Phase == SeasonPhase.FinalNight && men.Any(man => man.DaysLeft > 0))
        {
            told.Add(HomecomingText.NothingHeals.ToString());
        }

        return new Homecoming(
            (result.Won
                ? HomecomingText.BoutWon
                : result.Battle.PlayerYielded ? HomecomingText.BoutYielded : HomecomingText.BoutLost)
                .With(("round", result.Round)),
            men,
            told);
    }

    /// <summary>The same report, told of a fight the game was closed on.</summary>
    public Homecoming FinishedUnwatched() =>
        this with { Day = [HomecomingText.Unwatched.ToString(), .. Day] };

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
                        entry?.Name ?? HomecomingText.NoName.ToString(),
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
        string what = HomecomingMan.Limbs(
            parts.Count(part => part is BodyPart.SwordArm or BodyPart.OffArm),
            parts.Count(part => part is BodyPart.RightLeg or BodyPart.LeftLeg),
            parts.Count(part => part is BodyPart.Eye));

        return what.Length == 0 ? string.Empty : HomecomingText.Lost.With(("what", what));
    }

    private static string Paid(int reward) => reward > 0
        ? HomecomingText.Paid.With(("gold", reward))
        : HomecomingText.NotPaid.ToString();

    /// <summary>What the beaten band had with it; nothing is said of an empty field.</summary>
    private static IReadOnlyList<string> Spoils(Resources taken) => taken.Food > 0 || taken.Water > 0
        ? [HomecomingText.Spoils.With(("food", taken.Food), ("water", taken.Water))]
        : [];

    private static string Ending(BattleOutcome outcome) => (outcome switch
    {
        BattleOutcome.PlayerVictory => HomecomingText.Victory,
        BattleOutcome.PlayerWithdrawal => HomecomingText.Withdrawal,
        BattleOutcome.PlayerWipe => HomecomingText.Wipe,
        _ => HomecomingText.Stalled,
    }).ToString();
}
