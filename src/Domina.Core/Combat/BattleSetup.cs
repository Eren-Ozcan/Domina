using Domina.Core.Model;

namespace Domina.Core.Combat;

/// <summary>A fight's inputs.</summary>
/// <param name="PlayerSide">The 1-3 warriors the dojo sent on the expedition.</param>
/// <param name="EnemySide">The enemies on the other side.</param>
public sealed record BattleSetup(
    IReadOnlyList<Warrior> PlayerSide,
    IReadOnlyList<Warrior> EnemySide)
{
    public CombatTuning Tuning { get; init; } = CombatTuning.Default;

    /// <summary>
    /// Should the event stream be collected? Needed for visualisation; switched off in batch simulation
    /// (tens of thousands of fights) it avoids needless allocation.
    /// </summary>
    public bool CollectEvents { get; init; } = true;

    /// <summary>
    /// The policy that makes the retreat decision. In the game the player's key
    /// (<see cref="Battle.CommandRetreat"/>) is used; in simulation a policy is supplied. <c>null</c>
    /// means nobody pulls out on his own.
    /// </summary>
    public IRetreatPolicy? RetreatPolicy { get; init; }

    /// <summary>
    /// Is this a <b>match</b> — a bout fought before witnesses under an agreed form?
    /// </summary>
    /// <remarks>
    /// <para>
    /// It changes one rule, and only for the side that did not choose to be there: an adversary who
    /// breaks in a match <b>yields</b> instead of standing. Off a match he does neither — the rival's
    /// men do not run from the road (docs/GDD.md §5), because a collector who runs is a collector who
    /// answers to his school afterwards.
    /// </para>
    /// <para>
    /// The player's own key is untouched by this: pulling his men out is his decision in a match as
    /// anywhere else, and a warrior of his who breaks still runs rather than kneels.
    /// </para>
    /// </remarks>
    public bool Match { get; init; }

    /// <summary>What kind of ground the fight takes place on; the open plane if nobody says otherwise.</summary>
    /// <remarks>
    /// Its rules belong to the engine's fight. <see cref="Battle"/> refuses anything but
    /// <see cref="FieldFeature.Open"/>, so a field is never quietly fought as if it were not there.
    /// </remarks>
    public FieldFeature Field { get; init; }

    /// <summary>The balance trial's rules this fight is fought under; none if nobody says otherwise.</summary>
    /// <remarks>
    /// Only the fight's own (<see cref="TrialRulesText.InTheFight"/>). They belong to the engine's fight, like
    /// <see cref="Field"/>: <see cref="Battle"/> knows nothing of them, so the door to it refuses such a fight
    /// (<see cref="CoreFightRunner"/>).
    /// </remarks>
    public TrialRules Trial { get; init; }

    /// <summary>
    /// The share of his health a warrior walks onto the field with, when it is not all of it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A fight normally starts with everyone whole: between two expeditions a day passes, and what a
    /// wound costs is measured in <b>days</b> rather than in health carried over. The last night is the
    /// one place with no day in between (docs/GDD.md §10) — a man who took a beating in the second bout
    /// answers the bell for the third with what is left of him, and that is what makes the night a test
    /// of roster depth instead of five fresh fights.
    /// </para>
    /// <para>
    /// A warrior not named here starts whole. The share is clamped to (0, 1]; it scales the health he
    /// starts with, never his maximum, so nothing about the balance of his stats moves.
    /// </para>
    /// </remarks>
    public IReadOnlyDictionary<WarriorId, double>? StartingHealthShare { get; init; }
}

/// <summary>A fight's result.</summary>
public sealed record BattleResult(
    BattleOutcome Outcome,
    double ElapsedSeconds,
    IReadOnlyList<WarriorBattleSummary> Summaries)
{
    /// <summary>
    /// The seconds the player pressed the pull-out key at, refused presses included.
    /// </summary>
    /// <remarks>
    /// Empty for a fight nobody watched. It is on the result because the dojo layer writes it into the
    /// move journal: everything else about a fight follows from its seed, the presses do not, and a
    /// watched fight has to be replayable like any other move.
    /// </remarks>
    public IReadOnlyList<double> RetreatPresses { get; init; } = [];

    /// <summary>
    /// The fight's event stream, blow by blow.
    /// </summary>
    /// <remarks>
    /// Empty unless <see cref="BattleSetup.CollectEvents"/> asked for it. It travels on the result so that
    /// a fight asked for through <see cref="IFightRunner"/> comes back with its stream: the result and the
    /// stream are the contract a resolver owes, whichever resolver it is.
    /// </remarks>
    public IReadOnlyList<BattleEvent> Events { get; init; } = [];

    /// <summary>
    /// Which resolver fought it (<see cref="FightResolver"/>).
    /// </summary>
    /// <remarks>
    /// A seed is only half of "the same fight again": the two resolvers part on the rules one of them fixes. The
    /// move journal writes this beside the seed so a replay can go back to the resolver the fight was fought on.
    /// </remarks>
    public string Resolver { get; init; } = FightResolver.Core;

    /// <summary>
    /// Did the player's side end the fight by yielding — nobody left on the field, nobody got off it, and at
    /// least one man threw his weapon down?
    /// </summary>
    /// <remarks>
    /// Such a match is filed as <see cref="BattleOutcome.PlayerWithdrawal"/>, because the men are out of it
    /// alive (docs/GDD.md §5). The outcome is right and the word is not: nobody was pulled out. The screens ask
    /// here before they say which it was.
    /// </remarks>
    public bool PlayerYielded => Outcome == BattleOutcome.PlayerWithdrawal
        && Summaries.Any(s => s.Team == Battle.PlayerTeam && s.FinalState == CombatState.Yielded)
        && !Summaries.Any(s => s.Team == Battle.PlayerTeam && s.Escaped);

    public WarriorBattleSummary SummaryFor(WarriorId id) =>
        Summaries.First(s => s.Id == id);
}

/// <summary>The resolvers' names, as the move journal writes them (<see cref="BattleResult.Resolver"/>).</summary>
public static class FightResolver
{
    /// <summary>The engine-free resolver, <see cref="Battle"/>. The journal leaves this one unsaid.</summary>
    public const string Core = "core";

    /// <summary>The engine's fight, which the game's screens fight on.</summary>
    public const string Engine = "engine";
}

/// <summary>The books a single warrior came out of the fight with.</summary>
public sealed record WarriorBattleSummary(
    WarriorId Id,
    string Name,
    int Team,
    CombatState FinalState,
    double HealthRemaining,
    int AttacksMade,
    int HitsLanded,
    int TimesHit,
    int DodgesPerformed,
    double DamageDealt,
    double DamageTaken,
    bool LostLimb)
{
    /// <summary>
    /// The limbs lost in this fight. The meta layer turns them into permanent disabilities.
    /// </summary>
    /// <remarks>
    /// There can be more than one: a surrounded warrior takes an opportunity attack from every enemy in
    /// reach while fleeing (§5) and each can cost a separate limb.
    /// </remarks>
    public BodyPartSet LostParts { get; init; } = BodyPartSet.None;

    /// <summary>
    /// Did he leave the field on his own nerve rather than on the player's order?
    /// </summary>
    /// <remarks>
    /// The dojo reads it: a man who broke comes home with his morale further down, and the roster's
    /// honour knows the difference between an order obeyed and a line that came apart (docs/GDD.md §3).
    /// </remarks>
    public bool Panicked { get; init; }

    /// <summary>How many blows were met with a block.</summary>
    /// <remarks>
    /// It stands apart from the evasion counter: evasion erases the blow, a block <b>takes</b> it. The
    /// Defence stat's return can only be measured when the two are counted separately.
    /// </remarks>
    public int BlocksPerformed { get; init; }

    /// <summary>How many times he was stunned and frozen in this fight.</summary>
    /// <remarks>
    /// The blunt weapon's return can only be measured with this: a cutting weapon is rewarded with limb
    /// loss, a blunt one with this counter (docs/GDD.md §7).
    /// </remarks>
    public int TimesStunned { get; init; }

    /// <summary>How many enemies were stunned.</summary>
    public int StunsInflicted { get; init; }

    /// <summary>The cause of death if he died; null if he survived.</summary>
    /// <remarks>
    /// If death by poison and death by a blow were put in the same box, poison could not be measured:
    /// the poisoned weapon's claim is not "it kills more" but that it kills <b>differently</b>.
    /// </remarks>
    public DeathCause? DeathCause { get; init; }

    /// <summary>How many poisoned strikes were taken.</summary>
    /// <remarks>
    /// Poison's return is read from two numbers at once: this counter says how often the weapon
    /// <b>connects</b>, while <see cref="PoisonDamageTaken"/> says how much work the dose really did
    /// (docs/GDD.md §7).
    /// </remarks>
    public int TimesPoisoned { get; init; }

    /// <summary>How many enemies were poisoned.</summary>
    public int PoisonsInflicted { get; init; }

    /// <summary>The total damage taken from poison — the only damage armour never reduces.</summary>
    public double PoisonDamageTaken { get; init; }

    /// <summary>Zehirle verilen toplam hasar.</summary>
    public double PoisonDamageDealt { get; init; }

    /// <summary>How many incoming weapons were caught.</summary>
    /// <remarks>
    /// The jitte/sai's return can only be measured with this: the catching implement loses on damage and
    /// takes its gain back in this counter and in the free hits during the window the enemy stays bound
    /// (docs/GDD.md §7).
    /// </remarks>
    public int CatchesMade { get; init; }

    /// <summary>How many times his own weapon was caught and left him exposed.</summary>
    public int TimesCaught { get; init; }

    /// <summary>Did his weapon fall out of his hand in this fight?</summary>
    /// <remarks>
    /// Disarming's return shows up in neither damage nor limb loss: a warrior who loses his weapon
    /// finishes the fight with his fists — his reach, his damage and his right to catch all go at once
    /// (docs/GDD.md §7).
    /// </remarks>
    public bool Disarmed { get; init; }

    /// <summary>The damage the kit absorbed in this fight — the dojo adds it to the permanent wear.</summary>
    /// <remarks>
    /// Armour is not used up in a single fight; it wears across expeditions. How many fights a kit lasts
    /// is only known when this number is put next to the piece's durability.
    /// </remarks>
    public ArmorWearSet ArmorWear { get; init; }

    /// <summary>The armour pieces broken in this fight — a <b>permanent</b> loss.</summary>
    /// <remarks>
    /// It is reported the same way as limb loss (<see cref="LostParts"/>): the core does not touch the
    /// persistent state, it says what happened. Armour's real price only shows here — even a won fight
    /// can take a piece off the kit.
    /// </remarks>
    public HitLocationSet DestroyedArmor { get; init; } = HitLocationSet.None;

    /// <summary>How many times a weapon fell out of the hand in this fight.</summary>
    /// <remarks>
    /// <see cref="Disarmed"/> says the state at the <b>end</b> of the fight; only this counter says how
    /// many times the rule bit.
    /// </remarks>
    public int TimesDisarmed { get; init; }

    /// <summary>How many weapons were picked up from the ground.</summary>
    /// <remarks>
    /// It is read together with <see cref="Disarmed"/>: one says the price was incurred, this counter
    /// says whether it was settled.
    /// </remarks>
    public int WeaponsPickedUp { get; init; }

    /// <summary>How many enemy weapons were knocked out — the counter for armour and the catching implement.</summary>
    public int DisarmsInflicted { get; init; }

    /// <summary>How many charges were launched in this fight.</summary>
    /// <remarks>
    /// The charge's numbers can only be measured with these two counters: the threshold and the
    /// probability say how often a charge <b>starts</b>, while the arrival rate says whether what was
    /// started collected its return (docs/GDD.md Open Decision 11).
    /// </remarks>
    public int ChargesStarted { get; init; }

    /// <summary>How many of the charges launched reached the target.</summary>
    public int ChargesConnected { get; init; }

    /// <summary>The free hits taken during his charges — the charge's price promised in §4.</summary>
    public int ChargeOpportunitiesTaken { get; init; }

    /// <summary>The number of charges scattered by a hit during the windup.</summary>
    public int ChargesBroken { get; init; }

    /// <summary>The sum of the charge launch moments — it gives the average launch moment.</summary>
    public double ChargeStartSecondsSum { get; init; }

    /// <summary>The moment of the latest charge launched in this fight.</summary>
    public double LastChargeStartSeconds { get; init; }

    public bool Died => FinalState == CombatState.Dead;

    public bool Escaped => FinalState == CombatState.Escaped;

    /// <summary>How many of the attacks landed — the main input of the honour calculation.</summary>
    public double Accuracy => AttacksMade == 0 ? 0 : (double)HitsLanded / AttacksMade;
}
