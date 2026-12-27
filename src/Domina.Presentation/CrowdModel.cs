using System.Globalization;
using Domina.Chat;
using Domina.Core.Honor;
using Domina.Presentation.Text;

namespace Domina.Presentation;

/// <summary>
/// What the artificial crowd makes of the fight being watched: one mood and what it is worth, never a count.
/// </summary>
/// <param name="Mood">The mood in a word, with the multiplier in force where a fee follows it: "displeased ×0.82".</param>
/// <param name="Effect">What it does to the men's honour if the fight ended now, and how a viewer overrules it.</param>
/// <param name="Leaning">Which way it leans: above zero is for our men, below is against them.</param>
public readonly record struct AudienceLine(string Mood, string Effect, int Leaning);

/// <summary>What the chat makes of the fight being watched, as the field prints it.</summary>
/// <param name="Bushi">The voices for our men: "12 bushi".</param>
/// <param name="Ronin">The voices against them: "5 ronin".</param>
/// <param name="Share">The part of the voices that is for them, 0 to 1; a half in silence.</param>
/// <param name="Effect">What it comes to if the fight ended now, or how to speak while nobody has.</param>
/// <param name="Spoken">Has anybody spoken?</param>
public readonly record struct CrowdReading(string Bushi, string Ronin, double Share, string Effect, bool Spoken);

/// <summary>
/// Puts what the chat, or the artificial crowd in its place, did to a fight into words and figures, while it is
/// fought and after it.
/// </summary>
/// <remarks>
/// The artificial crowd is called the onlookers and nothing else: no screen says that the chat, or anybody by
/// name, thought what the game thought (docs/GDD.md §9).
/// The figures are the ones the books are written with. The fee is named only where a fee follows the crowd: a
/// bounty pays the sum it promised, and a bout of the last night pays nothing.
/// </remarks>
public static class CrowdModel
{
    /// <summary>The reading over the field.</summary>
    /// <param name="crowd">The voices so far.</param>
    /// <param name="paysFee">Does this fight pay a fee the crowd can move?</param>
    public static CrowdReading Live(LiveHonorResult crowd, bool paysFee)
    {
        ArgumentNullException.ThrowIfNull(crowd);

        bool spoken = crowd.Verdict.HasVotes;
        string effect = !spoken
            ? CrowdText.HowToSpeak.ToString()
            : paysFee
                ? CrowdText.HonourAndFee.With(("honour", Honour(crowd.HonorDelta)), ("times", crowd.RewardMultiplier))
                : Honour(crowd.HonorDelta);

        return new CrowdReading(
            CrowdText.Bushi.With(("n", crowd.Verdict.Bushi)),
            CrowdText.Ronin.With(("n", crowd.Verdict.Ronin)),
            spoken ? crowd.Verdict.BushiRatio : 0.5,
            effect,
            spoken);
    }

    /// <summary>The artificial crowd's reading over the field.</summary>
    /// <param name="reading">What it thinks now.</param>
    /// <param name="paysFee">Does this fight pay a fee the crowd can move?</param>
    /// <param name="canSpeak">Is there a chat that could still speak?</param>
    /// <param name="stalled">Has the fight stalled? Nobody gains or loses by it then.</param>
    public static AudienceLine Live(AudienceReading reading, bool paysFee, bool canSpeak, bool stalled = false)
    {
        string mood = paysFee && reading.HasOpinion
            ? CrowdText.MoodAndFee.With(("mood", Mood(reading.Mood)), ("times", reading.RewardMultiplier))
            : Mood(reading.Mood).ToString();
        string effect = stalled ? CrowdText.Stalled.ToString()
            : !reading.HasOpinion ? canSpeak ? CrowdText.HowToSpeak.ToString() : string.Empty
            : canSpeak ? CrowdText.HonourAndHow.With(("honour", Honour(reading.HonorDelta)))
            : Honour(reading.HonorDelta);

        return new AudienceLine(mood, effect, stalled || !reading.HasOpinion ? 0 : reading.Mood switch
        {
            AudienceMood.Pleased or AudienceMood.Delighted => 1,
            AudienceMood.Displeased or AudienceMood.Scornful => -1,
            _ => 0,
        });
    }

    /// <summary>The same voices once the fight has stalled: nobody gains or loses by them.</summary>
    public static CrowdReading Dropped(CrowdReading reading) =>
        reading.Spoken ? reading with { Effect = CrowdText.Stalled.ToString() } : reading;

    /// <summary>What the crowd put into the books, a line each; empty when it put nothing there.</summary>
    /// <param name="told">What the session wrote down, or <c>null</c> if nobody spoke.</param>
    /// <param name="home">The report of the fight, with its books closed.</param>
    public static IReadOnlyList<string> Aftermath(LiveHonorResult? told, Homecoming home)
    {
        ArgumentNullException.ThrowIfNull(home);

        if (told is null || !told.Verdict.HasVotes)
        {
            return [];
        }

        int bushi = told.Verdict.Bushi;
        int ronin = told.Verdict.Ronin;

        (string, object?)[] count = [("bushi", bushi), ("ronin", ronin)];
        if (bushi == ronin)
        {
            return [CrowdText.ChatSplit.With(count)];
        }

        List<string> lines = [(bushi > ronin ? CrowdText.CalledBushi : CrowdText.CalledRonin).With(count)];

        lines.AddRange(Books(told.RewardMultiplier, home));
        return lines;
    }

    /// <summary>What the artificial crowd put into the books, a line each.</summary>
    /// <param name="told">What was written down.</param>
    /// <param name="home">The report of the fight, with its books closed.</param>
    /// <param name="chatIsOn">Was there a chat that said nothing?</param>
    public static IReadOnlyList<string> Aftermath(AudienceReading told, Homecoming home, bool chatIsOn)
    {
        ArgumentNullException.ThrowIfNull(home);

        (string, object?) mood = ("mood", Mood(told.Mood));
        if (told.HonorDelta == 0 && told.RewardMultiplier == 1)
        {
            return [(chatIsOn ? CrowdText.SilentChatUnmoved : CrowdText.WentHomeUnmoved).With(mood)];
        }

        return
        [
            (chatIsOn ? CrowdText.SilentChat : CrowdText.WentHome).With(mood),
            .. Books(told.RewardMultiplier, home),
        ];
    }

    /// <summary>What stands over those lines: whose opinion they are.</summary>
    public static string Heading(CrowdSaid? told) =>
        (told?.Voices is null ? CrowdText.HeadingOnlookers : CrowdText.HeadingChat).ToString();

    /// <summary>What a crowd's word came to: the men's honour, and the fee where one followed it.</summary>
    private static List<string> Books(double multiplier, Homecoming home)
    {
        List<string> lines = [];
        double honour = home.Men.Select(man => man.CrowdHonor).FirstOrDefault(change => change != 0);
        if (honour == 0)
        {
            lines.Add(CrowdText.NobodyToCarry.ToString());
        }
        else
        {
            double told = Math.Round(honour, 1);
            Phrase sentence = !home.Men.Any(man => man.CrowdHonor != 0 && man.AtHonorsEnd) ? CrowdText.ForEach
                : honour > 0 ? CrowdText.ForEachUpTo
                : CrowdText.ForEachDownTo;
            lines.Add(sentence.With(("honour", HonourFirst(told))));
        }

        if (home.Fee > 0)
        {
            lines.Add(CrowdText.Fee.With(("times", multiplier), ("gold", home.Fee)));
        }

        return lines;
    }

    private static Phrase Mood(AudienceMood mood) => mood switch
    {
        AudienceMood.Waiting => CrowdText.Watching,
        AudienceMood.Scornful => CrowdText.Scornful,
        AudienceMood.Displeased => CrowdText.Displeased,
        AudienceMood.Pleased => CrowdText.Pleased,
        AudienceMood.Delighted => CrowdText.Delighted,
        _ => CrowdText.Unmoved,
    };

    /// <summary>"honour +4.8", "honour -12", "honour unchanged".</summary>
    public static string Honour(double change)
    {
        double told = Math.Round(change, 1);
        return told == 0
            ? CrowdText.HonourUnchanged.ToString()
            : CrowdText.Honour.With(("change", WithSign(told)));
    }

    /// <summary>The same words where they open a sentence.</summary>
    internal static string HonourFirst(double change)
    {
        double told = Math.Round(change, 1);
        return told == 0
            ? CrowdText.HonourUnchangedFirst.ToString()
            : CrowdText.HonourFirst.With(("change", WithSign(told)));
    }

    /// <summary>"+4.8", "-0.4", "0".</summary>
    public static string WithSign(double change) =>
        Math.Round(change, 1).ToString("+0.#;-0.#;0", CultureInfo.InvariantCulture);

}
