using Domina.Core.Model;

namespace Domina.Game.Combat;

/// <summary>What a man's missing parts leave him with, in this fight.</summary>
/// <remarks>
/// <para>
/// With the balance trial off this is <c>Combatant.Stats</c> and nothing beside it: his stats as he
/// walked on, the parts he lost in earlier fights in them. Two of the trial's rules live here.
/// </para>
/// <para>
/// <see cref="TrialRules.EyeHitRate"/>: the eye's share is taken off the hit chance (<see cref="HitShare"/>)
/// instead of off the Accuracy the chance is reckoned from. Accuracy is only a part of that chance, so a
/// quarter of it was worth about 7% of the hits. The catch die goes on reading the lowered Accuracy: the table
/// of docs/GDD.md §7 speaks of the hit rate and of nothing else.
/// </para>
/// <para>
/// <see cref="TrialRules.LimbAtOnce"/>: a part that comes off is missed from that moment on, by the same
/// multipliers the next fight would have read.
/// </para>
/// </remarks>
internal sealed class Losses
{
    private readonly TrialRules _trial;

    /// <param name="stats">His stats as he walked on, what he lost in earlier fights already taken off them.</param>
    /// <param name="missing">The parts he lost in earlier fights.</param>
    /// <param name="trial">The balance trial's rules the fight is under.</param>
    public Losses(WarriorStats stats, IReadOnlyList<Disability> missing, TrialRules trial)
    {
        _trial = trial;
        Stats = stats;

        if (!trial.Has(TrialRules.EyeHitRate))
        {
            return;
        }

        foreach (Disability lost in missing)
        {
            HitShare *= lost.AccuracyMultiplier;
        }
    }

    /// <summary>His stats as the parts he is missing leave them.</summary>
    public WarriorStats Stats { get; private set; }

    /// <summary>What a lost eye leaves of his chance to hit. 1 = nothing taken off it here.</summary>
    public double HitShare { get; private set; } = 1;

    /// <summary>The Accuracy his own blows and throws are reckoned from: what <see cref="HitShare"/> takes is not taken twice.</summary>
    public double HitAccuracy => HitShare < 1 ? Stats.Accuracy / HitShare : Stats.Accuracy;

    /// <summary>A part has just come off.</summary>
    /// <returns>True if he misses it from now on, false if it waits for the next fight.</returns>
    public bool Suffer(BodyPart part)
    {
        if (!_trial.Has(TrialRules.LimbAtOnce))
        {
            return false;
        }

        Disability lost = new(part);
        Stats = Stats with
        {
            Strength = Stats.Strength * lost.StrengthMultiplier,
            Evasion = Stats.Evasion * lost.EvasionMultiplier,
            Accuracy = Stats.Accuracy * lost.AccuracyMultiplier,
            Speed = Stats.Speed * lost.SpeedMultiplier,
        };

        if (_trial.Has(TrialRules.EyeHitRate))
        {
            HitShare *= lost.AccuracyMultiplier;
        }

        return true;
    }
}
