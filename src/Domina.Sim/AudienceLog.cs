using System.Globalization;
using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Sim;

/// <summary>One fight the artificial crowd judged.</summary>
/// <param name="Reading">What it made of it.</param>
/// <param name="Won">Did the dojo win it?</param>
/// <param name="ArmorWeight">The average weight of the party's kit, as it walked out.</param>
/// <param name="Day">The day it was fought on.</param>
internal readonly record struct AudienceSample(AudienceReading Reading, bool Won, double ArmorWeight, int Day);

/// <summary>
/// Seats the artificial crowd at every fight of a campaign, as if the player had watched them all.
/// </summary>
/// <remarks>
/// It stands in the runner's place because the crowd has to speak between the fight and its books, and the
/// expedition does both in one call. The crowd needs the event stream, so it is asked for here; a fight ends the
/// same with it and without it.
/// </remarks>
internal sealed class WatchingRunner(IFightRunner inner, DojoState dojo, List<AudienceSample> log) : IFightRunner
{
    public BattleResult Fight(BattleSetup setup, IRandomSource random)
    {
        double weight = setup.PlayerSide.Average(man => man.Armor.Weight);
        Audience audience = new(setup);
        BattleResult result = inner.Fight(setup with { CollectEvents = true }, random);

        if (audience.Judge(result) is AudienceReading said
            && dojo.HearCrowd(said.BushiRatio, said.HonorDelta, said.RewardMultiplier))
        {
            log.Add(new AudienceSample(said, result.Outcome == BattleOutcome.PlayerVictory, weight, dojo.Day));
        }

        return result;
    }
}

/// <summary>How the artificial crowd's ratio is spread over a measured season.</summary>
internal static class AudienceReport
{
    public static void Write(TextWriter writer, IReadOnlyList<AudienceSample> log)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(log);

        writer.WriteLine();
        writer.WriteLine("The artificial crowd (bushi ratio: mean, 5-50-95%, and the mean fee multiplier)");
        Line(writer, "every fight", log);
        Line(writer, "won", [.. log.Where(s => s.Won)]);
        Line(writer, "not won", [.. log.Where(s => !s.Won)]);

        // A keikogi weighs 1, a dō-maru 7 and an ō-yoroi 16 (Model/Equipment.cs); these are averages of a party.
        Line(writer, "kit under 4", [.. log.Where(s => s.ArmorWeight < 4)]);
        Line(writer, "kit 4 to 10", [.. log.Where(s => s.ArmorWeight is >= 4 and < 10)]);
        Line(writer, "kit 10 and up", [.. log.Where(s => s.ArmorWeight >= 10)]);
        Line(writer, "days 1-60", [.. log.Where(s => s.Day <= 60)]);
        Line(writer, "days 61-120", [.. log.Where(s => s.Day is > 60 and <= 120)]);
        Line(writer, "days 121 on", [.. log.Where(s => s.Day > 120)]);

        if (log.Count == 0)
        {
            return;
        }

        Signal(writer, "accuracy", log, s => s.Accuracy);
        Signal(writer, "aggression", log, s => s.Aggression);
        Signal(writer, "damage", log, s => s.Damage);
        Signal(writer, "show", log, s => s.Show);

        writer.WriteLine("  Moods                  " + string.Join(
            "  ",
            Enum.GetValues<AudienceMood>().Where(m => m != AudienceMood.Waiting).Select(m => string.Create(
                CultureInfo.InvariantCulture,
                $"{m.ToString().ToLowerInvariant()} {100.0 * log.Count(s => s.Reading.Mood == m) / log.Count:F1}%"))));
    }

    private static void Line(TextWriter writer, string label, IReadOnlyList<AudienceSample> of)
    {
        if (of.Count == 0)
        {
            writer.WriteLine($"  {label,-22} no fights");
            return;
        }

        double[] ratios = [.. of.Select(s => s.Reading.BushiRatio).Order()];
        writer.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"  {label,-22} {ratios.Average():F3}  {At(ratios, 0.05):F3} {At(ratios, 0.5):F3} {At(ratios, 0.95):F3}"
            + $"  fee {of.Average(s => s.Reading.RewardMultiplier):F3}  ({of.Count} fights)"));
    }

    private static void Signal(
        TextWriter writer, string label, IReadOnlyList<AudienceSample> log, Func<AudienceSignals, double> read)
    {
        double[] all = [.. log.Select(s => read(s.Reading.Signals)).Order()];
        double won = log.Where(s => s.Won).Select(s => read(s.Reading.Signals)).DefaultIfEmpty().Average();
        writer.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"  signal {label,-15} {all.Average():F3}  {At(all, 0.05):F3} {At(all, 0.5):F3} {At(all, 0.95):F3}  won {won:F3}"));
    }

    private static double At(double[] sorted, double share) => sorted[(int)(share * (sorted.Length - 1))];
}
