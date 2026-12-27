using System.Globalization;
using Domina.Chat;
using Domina.Core.Dojo;
using Domina.Core.Honor;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>One of the two ends a summons can have, as the hut prints it.</summary>
/// <param name="Name">What it is called — never "option A".</param>
/// <param name="What">What happens to the man.</param>
/// <param name="Cost">What it does to the dojo, in the dojo's own terms.</param>
/// <param name="Irreversible">Whether it is the end that cannot be undone.</param>
public readonly record struct TribunalEnd(string Name, string What, string Cost, bool Irreversible);

/// <summary>A man lying in the hut, and how long he is there for.</summary>
/// <param name="Name">His name.</param>
/// <param name="Line">What is wrong with him and when he is up.</param>
/// <param name="Face">The name his face is drawn from (<see cref="WarriorLook.FaceOf"/>).</param>
public readonly record struct AbedLine(string Name, string Line, string? Face = null);

/// <summary>What the hut is holding tonight.</summary>
/// <param name="Called">The man standing, if one is; <c>null</c> when nobody is called.</param>
/// <param name="Record">His line: his grade, his honour, how long he has been here.</param>
/// <param name="Tally">What the crowd has said so far, in words.</param>
/// <param name="Ends">The two ends, with what each costs.</param>
/// <param name="Abed">Who is lying in the hut.</param>
/// <param name="Face">The name the called man's face is drawn from (<see cref="WarriorLook.FaceOf"/>).</param>
public readonly record struct HutSheet(
    string? Called,
    string Record,
    string Tally,
    IReadOnlyList<TribunalEnd> Ends,
    IReadOnlyList<AbedLine> Abed,
    string? Face = null);

/// <summary>
/// The hut at dusk: who is called, what the yard is waiting to hear, and who is lying inside it.
/// </summary>
/// <remarks>
/// <para>
/// The design draws the tribunal as three ends the player presses (design canvas → 6f). The model does
/// not work that way and the difference is deliberate: GDD §6 gives the verdict to the crowd, with an
/// artificial crowd standing in when nobody is watching. So the ends are printed with what each would
/// cost — which is the part of the design that carries the weight — and the player's own act is to
/// send the yard to bed.
/// </para>
/// <para>
/// The two ends are named from the tuning rather than written out, so that a change to the pardoned
/// honour or the immunity does not leave the hut describing a rule the core no longer follows.
/// </para>
/// </remarks>
public static class TribunalModel
{
    /// <summary>Reads the hut off the dojo as it now stands.</summary>
    /// <param name="dojo">The dojo.</param>
    /// <param name="stage">How far the chat has got with the man.</param>
    /// <param name="ran">How long its vote has been open.</param>
    public static HutSheet Describe(
        DojoState dojo, ChatVoteStage stage = ChatVoteStage.NotAsked, TimeSpan ran = default)
    {
        ArgumentNullException.ThrowIfNull(dojo);

        Summons? standing = dojo.Tribunal.Standing;
        HonorTuning tuning = dojo.Tribunal.Tuning;

        List<AbedLine> abed = [];

        foreach (RosterEntry entry in dojo.Roster.Living)
        {
            if (entry.RecoveryDaysRemaining > 0)
            {
                Phrase up = entry.Warrior.Disabilities.Count > 0 ? TribunalText.AbedMaimed : TribunalText.Abed;
                abed.Add(new AbedLine(
                    entry.Name,
                    up.With(("n", entry.RecoveryDaysRemaining)),
                    WarriorLook.FaceOf(entry.Warrior)));
            }
        }

        if (standing is not Summons called)
        {
            return new HutSheet(null, string.Empty, string.Empty, [], abed);
        }

        return new HutSheet(
            called.Name,
            Record(called, dojo.Day),
            Tally(called.Tally, stage, ran),
            Ends(tuning),
            abed,
            dojo.Roster.Find(called.Warrior) is RosterEntry man ? WarriorLook.FaceOf(man.Warrior) : called.Name);
    }

    /// <summary>The line under his name: what he is worth and how far he has fallen.</summary>
    private static string Record(Summons called, int day)
    {
        (string, object?) honour = ("honour", called.Honor);
        (string, object?) will = ("will", called.Willpower);

        return Math.Max(0, day - called.OpenedDay) == 0
            ? TribunalText.RecordTonight.With(honour, will)
            : TribunalText.RecordSince.With(honour, will, ("day", called.OpenedDay));
    }

    /// <summary>What the crowd has said, said back in words rather than as a ratio.</summary>
    private static string Tally(CrowdVerdict verdict, ChatVoteStage stage, TimeSpan ran)
    {
        if (!verdict.HasVotes)
        {
            return stage switch
            {
                ChatVoteStage.Open => TribunalText.VotingSilent.With(("ran", Ran(ran))),
                ChatVoteStage.Over => TribunalText.AskedSilent.ToString(),
                _ => TribunalText.NotAsked.ToString(),
            };
        }

        (string, object?) bushi = ("bushi", verdict.Bushi);
        (string, object?) ronin = ("ronin", verdict.Ronin);

        if (stage == ChatVoteStage.Open)
        {
            return (verdict.FavorsMercy ? TribunalText.CallingBushi : TribunalText.CallingRonin)
                .With(bushi, ronin, ("ran", Ran(ran)));
        }

        return (verdict.FavorsMercy ? TribunalText.CalledBushi : TribunalText.CalledRonin).With(bushi, ronin);
    }

    /// <summary>How long a vote has been open, as a clock reads it: 0:07, 12:40, 1:02:09.</summary>
    public static string Ran(TimeSpan ran) => ran.TotalHours >= 1
        ? ran.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
        : ran.ToString(@"m\:ss", CultureInfo.InvariantCulture);

    /// <summary>The voices so far and how long they have been asked for, on the vote's slip in the yard.</summary>
    public static string Count(ChatVote vote)
    {
        ArgumentNullException.ThrowIfNull(vote);
        return TribunalText.Count.With(
            ("bushi", vote.Tally.Bushi), ("ronin", vote.Tally.Ronin), ("ran", Ran(vote.Ran)));
    }

    /// <summary>The open vote on the strip: how long it has run, and the count.</summary>
    /// <remarks>On whom is said in the yard, on the board and in the hut; the strip has no room for a long name.</remarks>
    public static string Strip(ChatVote vote)
    {
        ArgumentNullException.ThrowIfNull(vote);
        return TribunalText.Strip.With(
            ("ran", Ran(vote.Ran)), ("bushi", vote.Tally.Bushi), ("ronin", vote.Tally.Ronin));
    }

    /// <summary>The same for a strip with no room left: bushi first, as on the slip.</summary>
    public static string StripShort(ChatVote vote)
    {
        ArgumentNullException.ThrowIfNull(vote);
        return TribunalText.StripShort.With(("bushi", vote.Tally.Bushi), ("ronin", vote.Tally.Ronin));
    }

    /// <summary>The act that ends a vote, by the same words wherever it stands.</summary>
    public static string EndVote => TribunalText.EndVote.ToString();

    /// <summary>What ending the vote does, for the line under it.</summary>
    public static string Ending(CrowdVerdict verdict) =>
        (verdict.HasVotes ? TribunalText.EndingStands : TribunalText.EndingSilent).ToString();

    /// <summary>What the day waits for while the chat is voting, and how it goes on.</summary>
    public static string Waits(string name) => TribunalText.Waits.With(("name", name));

    /// <summary>Who gives the verdict, and what the yard goes by when it falls to the yard.</summary>
    public static string WhoDecides => TribunalText.WhoDecides.ToString();

    /// <summary>The two ends, each with what it costs.</summary>
    private static IReadOnlyList<TribunalEnd> Ends(HonorTuning tuning) =>
    [
        new TribunalEnd(
            TribunalText.Bushi.ToString(),
            TribunalText.BushiWhat.ToString(),
            TribunalText.BushiCost.With(("honour", tuning.PardonedHonor), ("n", tuning.PardonImmunityDays)),
            Irreversible: false),

        new TribunalEnd(
            TribunalText.Blade.ToString(),
            TribunalText.BladeWhat.ToString(),
            TribunalText.BladeCost.ToString(),
            Irreversible: true),
    ];
}
