using Domina.Core.Combat;
using Domina.Core.Model;

namespace Domina.Core.Honor;

/// <summary>The artificial crowd's mood, in the five steps a screen has a word for.</summary>
public enum AudienceMood
{
    /// <summary>No blow has been struck yet: there is nothing to have an opinion of.</summary>
    Waiting,
    Scornful,
    Displeased,
    Indifferent,
    Pleased,
    Delighted,
}

/// <summary>The four things the crowd looks at (docs/GDD.md §9), each from 0 to 1 and all from our side.</summary>
/// <param name="Accuracy">The share of our blows that landed.</param>
/// <param name="Aggression">
/// Our share of the blows struck, a man against a man, less the men who turned their backs.
/// </param>
/// <param name="Damage">Of all the damage done, the share that was dealt and not taken.</param>
/// <param name="Show">How much of it was worth shouting for.</param>
public readonly record struct AudienceSignals(double Accuracy, double Aggression, double Damage, double Show);

/// <summary>What the artificial crowd makes of a fight.</summary>
/// <remarks>The figures are already rounded to what the journal writes, so that a screen and the books agree.</remarks>
/// <param name="BushiRatio">Its bushi/ronin ratio, as a chat's would be; a half is indifference.</param>
/// <param name="HonorDelta">What each man who comes back gains or loses.</param>
/// <param name="RewardMultiplier">What the fight's fee is multiplied by.</param>
/// <param name="Mood">The ratio in a word.</param>
/// <param name="Signals">What it was read from.</param>
public readonly record struct AudienceReading(
    double BushiRatio,
    double HonorDelta,
    double RewardMultiplier,
    AudienceMood Mood,
    AudienceSignals Signals)
{
    /// <summary>Has it seen anything?</summary>
    public bool HasOpinion => Mood != AudienceMood.Waiting;
}

/// <summary>
/// The artificial crowd: it watches a fight's event stream and gives the bushi/ronin ratio a chat would have
/// (docs/GDD.md §9).
/// </summary>
/// <remarks>
/// <para>
/// It reads events and nothing else, so the same events give the same ratio whichever resolver told them, and
/// whether they were read a frame at a time or all at once. It rolls no die: a fight is the same with it and
/// without it, and what it thinks can be explained by what was on the field.
/// </para>
/// <para>
/// It invents no viewers. There is one ratio, and no count of votes anywhere (docs/GDD.md §9).
/// </para>
/// </remarks>
public sealed class Audience
{
    private readonly HashSet<WarriorId> _ours;
    private readonly HashSet<WarriorId> _leftTheField = [];
    private readonly int _theirs;
    private readonly HonorEngine _honor;
    private readonly AudienceTuning _tuning;
    private int _read;
    private int _ourBlows;
    private int _theirBlows;
    private int _ourHits;
    private int _moments;
    private double _dealt;
    private double _taken;

    /// <summary>Seats the crowd before a fight.</summary>
    /// <param name="setup">The fight; only who stands on which side is read.</param>
    /// <param name="honor">What a ratio is worth; the watched fight's numbers if left out.</param>
    /// <param name="tuning">The crowd's own numbers.</param>
    public Audience(BattleSetup setup, HonorTuning? honor = null, AudienceTuning? tuning = null)
    {
        ArgumentNullException.ThrowIfNull(setup);

        _ours = [.. setup.PlayerSide.Select(man => man.Id)];
        _theirs = setup.EnemySide.Count;
        _honor = new HonorEngine(honor ?? HonorTuning.Watched);
        _tuning = tuning ?? AudienceTuning.Default;
    }

    /// <summary>What it thinks now; also what it would put into the books if the fight ended here.</summary>
    public AudienceReading Reading
    {
        get
        {
            AudienceSignals signals = Signals;
            int blows = _ourBlows + _theirBlows;
            if (blows == 0)
            {
                return new AudienceReading(0.5, 0, 1, AudienceMood.Waiting, signals);
            }

            double weights = _tuning.AccuracyWeight + _tuning.AggressionWeight
                + _tuning.DamageWeight + _tuning.ShowWeight;
            double lean = weights <= 0
                ? 0
                : ((_tuning.AccuracyWeight * Lean(signals.Accuracy, _tuning.AccuracyCentre, _tuning.AccuracyReach))
                    + (_tuning.AggressionWeight * Lean(signals.Aggression, _tuning.AggressionCentre, _tuning.AggressionReach))
                    + (_tuning.DamageWeight * Lean(signals.Damage, _tuning.DamageCentre, _tuning.DamageReach))
                    + (_tuning.ShowWeight * Lean(signals.Show, _tuning.ShowCentre, _tuning.ShowReach)))
                    / weights;

            // One lucky blow is not a performance: the opinion grows with what there was to see.
            double warmth = blows / (blows + Math.Max(0, _tuning.WarmingBlows));
            double ratio = Math.Round(Math.Clamp(0.5 + (0.5 * lean * warmth), 0, 1), 3);

            return new AudienceReading(
                ratio,
                Math.Round(_honor.LiveDelta(ratio), 3),
                Math.Round(_honor.Tuning.RewardMultiplierAt(ratio), 3),
                MoodOf(ratio),
                signals);
        }
    }

    private AudienceSignals Signals => new(
        Share(_ourHits, _ourBlows - _ourHits),
        Share((double)_ourBlows / Math.Max(1, _ours.Count), (double)_theirBlows / Math.Max(1, _theirs))
            * (1 - ((double)_leftTheField.Count / Math.Max(1, _ours.Count))),
        Share(_dealt, _taken),
        Share((double)_moments / Math.Max(1, _theirs), _tuning.ShowHalf));

    /// <summary>Reads what has happened since the last call. The stream only grows; it is handed over whole.</summary>
    public void Watch(IReadOnlyList<BattleEvent> events)
    {
        ArgumentNullException.ThrowIfNull(events);

        for (; _read < events.Count; _read++)
        {
            See(events[_read]);
        }
    }

    /// <summary>What it puts into the books of a finished fight.</summary>
    /// <returns>
    /// <c>null</c> if it puts nothing there: no blow was struck, or the fight hit the stall guard, which has no
    /// honour to give (docs/GDD.md §7).
    /// </returns>
    public AudienceReading? Judge(BattleResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        Watch(result.Events);
        AudienceReading reading = Reading;
        return result.Outcome != BattleOutcome.Stalled && reading.HasOpinion ? reading : null;
    }

    private void See(BattleEvent happened)
    {
        switch (happened)
        {
            case AttackLanded blow:
                Strike(blow.Attacker, landed: true, blow.Damage);
                break;
            case ProjectileHit shot:
                Strike(shot.Attacker, landed: true, shot.Damage);
                break;

            // The books count a blocked blow as one that landed, and so does the crowd.
            case AttackBlocked met:
                Strike(met.Attacker, landed: true, met.Damage);
                break;
            case AttackMissed miss:
                Strike(miss.Attacker, landed: false, 0);
                break;
            case ProjectileMissed wide:
                Strike(wide.Attacker, landed: false, 0);
                break;
            case AttackDodged slipped:
                Strike(slipped.Attacker, landed: false, 0);
                break;
            case AttackCaught held:
                Strike(held.Attacker, landed: false, 0);
                Moment(held.Defender);
                break;

            // Poison and a fall on the way out have nobody behind the blow; whose blood it is says enough.
            case PoisonTicked sick:
                Bleed(sick.Warrior, sick.Damage);
                break;
            case EscapeMishap fall:
                Bleed(fall.Warrior, fall.Damage);
                break;

            case ChargeConnected arrived:
                Moment(arrived.Warrior);
                break;
            case WarriorStunned stunned:
                Moment(stunned.Attacker);
                break;
            case WeaponDropped { Disarmer: WarriorId disarmer }:
                Moment(disarmer);
                break;
            case WarriorDismembered maimed when !_ours.Contains(maimed.Warrior):
                _moments++;
                break;

            // Ordered off, broken or on his knees: the crowd sees a back.
            case RetreatStarted leaving:
                Leave(leaving.Warrior);
                break;
            case WarriorPanicked broken:
                Leave(broken.Warrior);
                break;
            case WarriorYielded yielded:
                Leave(yielded.Warrior);
                break;
        }
    }

    private void Strike(WarriorId attacker, bool landed, double damage)
    {
        if (_ours.Contains(attacker))
        {
            _ourBlows++;
            _ourHits += landed ? 1 : 0;
            _dealt += damage;
        }
        else
        {
            _theirBlows++;
            _taken += damage;
        }
    }

    private void Bleed(WarriorId hurt, double damage)
    {
        if (_ours.Contains(hurt))
        {
            _taken += damage;
        }
        else
        {
            _dealt += damage;
        }
    }

    private void Moment(WarriorId whose) => _moments += _ours.Contains(whose) ? 1 : 0;

    private void Leave(WarriorId who)
    {
        if (_ours.Contains(who))
        {
            _leftTheField.Add(who);
        }
    }

    private AudienceMood MoodOf(double ratio)
    {
        double from = ratio - 0.5;
        return Math.Abs(from) < _tuning.MoodSwing
            ? AudienceMood.Indifferent
            : Math.Abs(from) < _tuning.MoodEnd
                ? from > 0 ? AudienceMood.Pleased : AudienceMood.Displeased
                : from > 0 ? AudienceMood.Delighted : AudienceMood.Scornful;
    }

    /// <summary>A part of a whole; a half when there is no whole yet.</summary>
    private static double Share(double part, double rest) => part + rest <= 0 ? 0.5 : part / (part + rest);

    private static double Lean(double signal, double centre, double reach) =>
        reach <= 0 ? 0 : Math.Clamp((signal - centre) / reach, -1, 1);
}
