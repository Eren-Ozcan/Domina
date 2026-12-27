using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Model;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// The sentences of the roster screen that follow a rule: which one is said, and what fills it.
/// </summary>
/// <remarks>
/// They were put together on the screen, piece by piece, where no test could hear them and no other language could
/// order its words. The labels that never change the screen takes from <see cref="RosterText"/> itself.
/// </remarks>
public static class RosterLines
{
    /// <summary>Why no charm can be worn yet, and what opens them.</summary>
    public static string NoCharms(School school)
    {
        ArgumentNullException.ThrowIfNull(school);

        return school.UnderConstruction.TryGetValue(SchoolNodeId.Shrine, out int days)
            ? RosterText.ShrineGoingUp.With(("n", days))
            : RosterText.NoShrine.ToString();
    }

    /// <summary>The line at the head of the page.</summary>
    public static string Summary(int day, RosterSummary summary)
    {
        List<(string, object?)> holes =
        [
            ("day", day),
            ("living", summary.Living),
            ("beds", summary.Beds),
            ("fit", summary.Fit),
            ("hurt", summary.Recovering),
            ("dead", summary.Fallen),
            ("party", summary.PartyCapacity),
            ("band", Band(RosterModel.Band(summary.Morale))),
            ("morale", summary.Morale),
        ];
        if (summary.Freed <= 0)
        {
            return RosterText.Summary.With([.. holes]);
        }

        holes.Add(("freed", summary.Freed));
        return RosterText.SummaryWithFreed.With([.. holes]);
    }

    /// <summary>How a man is, with the days he is still down for if there are any.</summary>
    public static string Status(RosterStatus status, int daysLeft)
    {
        Phrase said = status switch
        {
            RosterStatus.Training => RosterText.Training,
            RosterStatus.Recovering => RosterText.Infirmary,
            RosterStatus.Fallen => RosterText.Dead,
            RosterStatus.Freed => RosterText.WalkedOutFree,
            RosterStatus.Master => RosterText.Master,
            _ => RosterText.Ready,
        };

        return daysLeft > 0 ? RosterText.StatusWithDays.With(("status", said), ("n", daysLeft)) : said.ToString();
    }

    /// <summary>The line under a man's bar on his card.</summary>
    /// <remarks>
    /// The twenty days a path costs stand on it until the path opens: the count used to live inside a refusal, and a
    /// man parked at sixteen looked exactly like a man at one.
    /// </remarks>
    public static string Card(RosterRow row)
    {
        bool counting = !row.PathUnlocked && row.Path == WarriorPath.None;
        (string, object?) morale = ("morale", row.Morale);
        (string, object?) days = ("days", row.TrainingDays);
        (string, object?) of = ("of", row.TrainingDays + row.TrainingDaysToPath);

        switch (row.Status)
        {
            case RosterStatus.Recovering:
                return RosterText.CardInfirmary.With(("n", row.RecoveryDaysRemaining), morale);
            case RosterStatus.Fallen:
                return RosterText.CardDead.ToString();
            case RosterStatus.Freed:
                return RosterText.CardFreed.ToString();
            case RosterStatus.Master:
                return RosterText.CardMaster.With(("n", row.Victories));
            case RosterStatus.Training:
                (string, object?) drill = ("drill", Drill(row.Drill));
                return counting
                    ? RosterText.CardTrainingDrilled.With(drill, days, of, morale)
                    : RosterText.CardTraining.With(drill, morale);
            default:
                return counting
                    ? RosterText.CardReadyDrilled.With(days, of, morale)
                    : RosterText.CardReady.With(morale);
        }
    }

    /// <summary>The word for a place on the spirits scale.</summary>
    public static string Band(MoraleBandName band) => (band switch
    {
        MoraleBandName.Broken => RosterText.Broken,
        MoraleBandName.Low => RosterText.Low,
        MoraleBandName.Good => RosterText.Good,
        MoraleBandName.High => RosterText.High,
        _ => RosterText.Steady,
    }).ToString();

    /// <summary>His spirits today: the word and the number behind it.</summary>
    public static string Spirits(double morale) =>
        RosterText.SpiritsFigure.With(("band", Band(RosterModel.Band(morale))), ("morale", morale));

    /// <summary>A drill, as it is picked and as the card names it.</summary>
    public static string Drill(Drill drill) => (drill switch
    {
        Core.Dojo.Drill.Guard => RosterText.GuardDrill,
        Core.Dojo.Drill.Footwork => RosterText.FootworkDrill,
        Core.Dojo.Drill.Conditioning => RosterText.Conditioning,
        _ => RosterText.StrikingDrill,
    }).ToString();

    /// <summary>A path's name.</summary>
    public static string Path(WarriorPath path) => (path switch
    {
        WarriorPath.Blade => RosterText.Blade,
        WarriorPath.Stone => RosterText.Stone,
        WarriorPath.Shadow => RosterText.Shadow,
        _ => RosterText.NoPath,
    }).ToString();

    /// <summary>The limbs a man is without, listed.</summary>
    public static string Lost(BodyPartSet lost)
    {
        (BodyPartSet Part, Phrase Name)[] limbs =
        [
            (BodyPartSet.SwordArm, RosterText.SwordArm),
            (BodyPartSet.OffArm, RosterText.OffArm),
            (BodyPartSet.RightLeg, RosterText.RightLeg),
            (BodyPartSet.LeftLeg, RosterText.LeftLeg),
            (BodyPartSet.Eye, RosterText.Eye),
        ];
        List<string> said = [.. limbs.Where(limb => lost.HasFlag(limb.Part)).Select(limb => limb.Name.ToString())];

        return said.Count == 0
            ? RosterText.NoneLost.ToString()
            : said.Aggregate((first, last) => RosterText.AndAlso.With(("first", first), ("last", last)));
    }

    /// <summary>What the feast's line shows: the wait if it is too soon, what is in store otherwise.</summary>
    public static string FeastNotice(RosterSummary summary) => !summary.CanFeast && summary.DaysToFeast > 0
        ? RosterText.FeastTooRecent.With(("n", summary.DaysToFeast))
        : RosterText.SakeInStore.With(("sake", summary.Sake));

    /// <summary>Why the feast cannot be held; <c>null</c> when it can.</summary>
    public static string? FeastRefusal(RosterSummary summary) =>
        summary.CanFeast ? null
        : summary.DaysToFeast > 0 ? FeastNotice(summary)
        : RosterText.SakeShort.With(("sake", summary.Sake), ("wanted", summary.FeastSake));

    /// <summary>What he holds, above the rack, with what a change of weapon would leave behind.</summary>
    /// <param name="weapon">The core's name of it.</param>
    /// <param name="mastery">What he has learned of it, 0-1.</param>
    public static string Carrying(string weapon, double mastery)
    {
        (string, object?) named = ("weapon", Names.Weapon(weapon));
        return mastery > 0
            ? RosterText.HeCarriesMastered.With(named, ("share", mastery * 100))
            : RosterText.HeCarries.With(named);
    }

    /// <summary>What a weapon on the rack does, and whether this man's hand wastes it.</summary>
    public static string WeaponTerms(double damage, double seconds, bool wasted) =>
        (wasted ? RosterText.WeaponTermsWasted : RosterText.WeaponTerms)
            .With(("damage", damage), ("seconds", seconds));

    /// <summary>Why the rack will not sell; empty where there is nothing to say.</summary>
    public static string RackRefusal(CounterRefusal refusal) => refusal switch
    {
        CounterRefusal.TooExpensive => RosterText.PurseShort.ToString(),
        CounterRefusal.AlreadyCarried => RosterText.AlreadyInHand.ToString(),
        _ => string.Empty,
    };

    /// <summary>What a charm blesses and by how much, and how many are in the store.</summary>
    public static string CharmTerms(OmamoriKind kind, double bonus, int held)
    {
        object stat = kind switch
        {
            OmamoriKind.SteadyHand => RosterText.Accuracy,
            OmamoriKind.IronGate => RosterText.Defence,
            OmamoriKind.LongBreath => RosterText.Stamina,
            OmamoriKind.QuietMind => RosterText.Will,
            OmamoriKind.SwiftFoot => RosterText.Evasion,
            _ => "—",
        };

        return RosterText.CharmTerms.With(("bonus", bonus), ("stat", stat), ("held", held));
    }

    /// <summary>What stands by the retirement button.</summary>
    public static string Retirement(RosterRow row)
    {
        if (row.Status == RosterStatus.Master)
        {
            return row.Post is StaffRole post
                ? RosterText.HoldsPost.With(("role", SchoolModel.RoleName(post)))
                : RosterText.MayHoldPost.ToString();
        }

        // Nobody weighs the career of a man who is dead or gone.
        if (!row.IsAlive || row.Status == RosterStatus.Freed)
        {
            return string.Empty;
        }

        return (row.CanRetire ? RosterText.FightsBehind : RosterText.NotACareer).With(("n", row.Victories));
    }

    /// <summary>The button that takes a master out of the post he holds, by the building that carries it.</summary>
    public static string LeavePost(StaffRole role) => (role switch
    {
        StaffRole.DrillMaster => RosterText.LeaveTrainingGround,
        StaffRole.KataMaster => RosterText.LeaveKataHall,
        StaffRole.WeaponMaster => RosterText.LeaveArmoury,
        StaffRole.Physician => RosterText.LeaveInfirmary,
        StaffRole.Smith => RosterText.LeaveForge,
        StaffRole.Steward => RosterText.LeaveSteward,
        StaffRole.Broker => RosterText.LeaveBroker,
        StaffRole.Bard => RosterText.LeaveBardHall,
        StaffRole.Monk => RosterText.LeaveShrine,
        StaffRole.Cook => RosterText.LeaveKitchen,
        _ => RosterText.LeaveDivinerHut,
    }).ToString();

    /// <summary>The head of the question asked before a man is retired.</summary>
    /// <param name="name">His name; <c>null</c> if the roster no longer knows him.</param>
    public static string Retiring(string? name) => name is null
        ? RosterText.RetiringUnnamed.ToString()
        : RosterText.Retiring.With(("name", name));

    /// <summary>The head of the question asked before a man's term is ended.</summary>
    /// <param name="name">His name; <c>null</c> if the roster no longer knows him.</param>
    public static string EndingTerm(string? name) => name is null
        ? RosterText.EndingTermUnnamed.ToString()
        : RosterText.EndingTermOf.With(("name", name));
}
