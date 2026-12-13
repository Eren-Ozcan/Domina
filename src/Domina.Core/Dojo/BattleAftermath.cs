using Domina.Core.Combat;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Core.Dojo;

/// <summary>Writes the fight's result onto the roster.</summary>
/// <remarks>
/// <para>
/// The core <b>does not touch</b> the persistent state: it says what happened, not what will happen.
/// Death, limb loss, broken armour and accumulated wear are <b>reports</b> in the fight summary;
/// turning them into something irreversible is this class's job. The reason for the separation is the
/// architecture rule — batch simulation runs the same roster tens of thousands of times and the
/// warrior's persistent state must not be corrupted in any of them.
/// </para>
/// <para>
/// Only the <b>dojo side's</b> summaries are processed. The enemies carry their own identities and those
/// identities can collide with the roster's; without the team filter, an arm lost by an enemy could be
/// written onto a warrior in the dojo.
/// </para>
/// </remarks>
public sealed class BattleAftermath(HonorEngine? honor = null)
{
    private readonly HonorEngine? _honor = honor;

    /// <summary>Applies the fight result to the roster and returns what changed.</summary>
    public AftermathReport Apply(DojoState state, BattleResult result)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(result);

        // Counted before the roster is written, because a man who dies in this fight still has to weigh
        // on the men who saw it (docs/GDD.md §3).
        bool won = result.Outcome == BattleOutcome.PlayerVictory;
        bool stalled = result.Outcome == BattleOutcome.Stalled;

        CrowdReaction crowd = state.TakeCrowd(stalled);
        int fallen = result.Summaries.Count(
            s => s.Team == Battle.PlayerTeam && (s.Died || Condemned(state, s, crowd)));

        List<WarriorAftermath> lines = [];
        foreach (WarriorBattleSummary summary in result.Summaries)
        {
            if (summary.Team != Battle.PlayerTeam)
            {
                continue;
            }

            RosterEntry? entry = state.Roster.Find(summary.Id);
            if (entry is null || !entry.Warrior.IsAlive)
            {
                continue;
            }

            lines.Add(ApplyTo(state, entry, summary, won, stalled, crowd));
        }

        SettleMorale(state, result, won, stalled, fallen);

        return new AftermathReport(result.Outcome, lines);
    }

    /// <summary>
    /// Does the infirmary keep the limb the fight took?
    /// </summary>
    /// <remarks>
    /// <para>
    /// The die is rolled <b>in the dojo, not in the fight</b>: the resolver still says the limb came
    /// off, and the event stream a viewer watches does not change. What changes is what the dojo writes
    /// down afterwards — which is the only place a physician could plausibly act anyway.
    /// </para>
    /// <para>
    /// It is the answer to the measured <b>infirmary trap</b>: the branch used to sell time, and time
    /// is what this economy has spare. Bound to limbs it sells the one loss training cannot undo. The
    /// gate needs <b>both</b> the bone setter's room and a physician in it — a share of a saved limb is
    /// meaningless, so half-efficiency does not apply.
    /// </para>
    /// <para>
    /// The seed is built from the dojo's own seed, the day and the warrior, so the same season replays
    /// identically and reloading the save cannot re-roll a lost arm.
    /// </para>
    /// </remarks>
    private static bool SavedByThePhysician(DojoState state, RosterEntry entry, BodyPart part)
    {
        if (!state.School.Has(SchoolNodeId.BoneSetter) || !state.Staff.Has(StaffRole.Physician))
        {
            return false;
        }

        ulong seed = state.Seed
            + ((ulong)state.Day * 7919UL)
            + ((ulong)entry.Warrior.Id.Value * 104_729UL)
            + (ulong)(part + 1);

        return new SeededRandom(seed).Chance(state.StaffTuning.LimbSaveChance);
    }

    /// <summary>
    /// Does the crowd let a man who fled live? (docs/GDD.md §6, <see cref="TrialRules.SurrenderJudged"/>)
    /// </summary>
    /// <remarks>
    /// <para>
    /// The ratio that moves the fee moves this chance too. It is asked of a man who <b>left the field</b>, on the
    /// player's order or on his own nerve ("an honourable withdrawal or a cowardly flight"). A man who yielded in
    /// a match is not asked: §4 has him out of the bout alive.
    /// </para>
    /// <para>
    /// Rolled in the dojo and not in the fight, so the resolver and its stream know nothing of it. The die is a
    /// function of the season's seed, the day and the man, like the physician's: a reload cannot roll it again,
    /// and the chance itself stands on the journal's line, so a replay gives the same answer.
    /// </para>
    /// </remarks>
    private static bool Condemned(DojoState state, WarriorBattleSummary summary, CrowdReaction crowd)
    {
        if (!summary.Escaped || crowd.Mercy is not double mercy || mercy >= 1)
        {
            return false;
        }

        ulong seed = state.Seed
            + ((ulong)state.Day * 49_979_687UL)
            + ((ulong)summary.Id.Value * 86_028_121UL);

        return !new SeededRandom(seed).Chance(mercy);
    }

    /// <summary>
    /// Writes the fight onto the morale of everyone who came back from it.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It runs after the roster is written, so it sees who actually lived — including a man the
    /// physician pulled back, who is a survivor and not a funeral. A warrior who broke and ran carries
    /// the defeat <b>and</b> his own panic; the rest carry only what the day did.
    /// </para>
    /// <para>
    /// A fight that hit the stall guard swings morale <b>neither way</b>: nobody won and nobody was
    /// beaten. What the men still carry is what actually happened to them on the field — a man who
    /// broke still panicked, and a comrade who fell is still a funeral.
    /// </para>
    /// </remarks>
    private static void SettleMorale(DojoState state, BattleResult result, bool won, bool stalled, int fallen)
    {
        MoraleTuning morale = state.Tuning.Morale;

        foreach (WarriorBattleSummary summary in result.Summaries)
        {
            if (summary.Team != Battle.PlayerTeam)
            {
                continue;
            }

            RosterEntry? entry = state.Roster.Find(summary.Id);
            if (entry is null || !entry.Warrior.IsAlive)
            {
                continue;
            }

            if (won)
            {
                MoraleLedger.Raise(entry.Warrior, morale.VictoryGain);
            }
            else if (!stalled)
            {
                MoraleLedger.Lower(entry.Warrior, morale.DefeatLoss, morale);
            }

            if (summary.Panicked)
            {
                MoraleLedger.Lower(entry.Warrior, morale.PanicLoss, morale);
            }

            // A comrade's death weighs once per man lost: two funerals hurt twice as much as one.
            if (fallen > 0)
            {
                MoraleLedger.Lower(entry.Warrior, morale.ComradeLoss * fallen * FuneralFactor(state), morale);
            }
        }
    }

    /// <summary>
    /// Does the temple collect the dead from a field the dojo did not hold?
    /// </summary>
    /// <remarks>
    /// A gate, so it needs the shrine <b>and</b> a monk in it — half a rite recovers half a body,
    /// which is nothing. This is what the post was rebound to after the morale side of it measured as
    /// exactly nothing on every bed it was swept on: morale is too weakly coupled to a season's
    /// outcome for a share of one loss to show up, and a post has to buy something that does.
    /// </remarks>
    private static bool RiteCollectsTheDead(DojoState state) =>
        state.School.Has(SchoolNodeId.Shrine) && state.Staff.Has(StaffRole.Monk);

    /// <summary>
    /// What a comrade's death is still worth once the rite has been said over him.
    /// </summary>
    /// <remarks>
    /// The monk's second job (docs/GDD.md §10), and the only place the shrine touches a fight. The
    /// half-efficiency rule applies to the <b>relief</b>, not to the loss: an empty shrine gives half
    /// of what the rite is worth, never half a funeral. It cannot take the whole blow away — a dojo
    /// that stops feeling its dead is a dojo with no spiral to answer, which is the one pressure the
    /// design has no rescue loan for.
    /// </remarks>
    private static double FuneralFactor(DojoState state)
    {
        if (!state.School.Has(SchoolNodeId.Shrine))
        {
            return 1;
        }

        double relief = Math.Clamp(state.StaffTuning.FuneralRelief, 0, 1)
            * state.School.Efficiency(SchoolNodeId.Shrine, state.Staff, state.StaffTuning);

        return 1 - relief;
    }

    /// <summary>
    /// Does the physician turn a mortal wound around?
    /// </summary>
    /// <remarks>
    /// The gate needs the infirmary <b>and</b> a physician in it: a building with nobody in it cannot
    /// half-save a life. Like the limb die it is rolled in the dojo and seeded from the season, so a
    /// reload cannot re-roll a death.
    /// </remarks>
    private static bool PulledBackFromDeath(DojoState state, RosterEntry entry)
    {
        if (!state.School.Has(SchoolNodeId.Infirmary) || !state.Staff.Has(StaffRole.Physician))
        {
            return false;
        }

        ulong seed = state.Seed
            + ((ulong)state.Day * 15_486_071UL)
            + ((ulong)entry.Warrior.Id.Value * 32_452_843UL);

        return new SeededRandom(seed).Chance(state.StaffTuning.MortalSaveChance);
    }

    private WarriorAftermath ApplyTo(
        DojoState state,
        RosterEntry entry,
        WarriorBattleSummary summary,
        bool won,
        bool stalled,
        CrowdReaction crowd)
    {
        Warrior warrior = entry.Warrior;

        List<BodyPart> lost = [];
        List<BodyPart> saved = [];
        foreach (BodyPart part in summary.LostParts.Parts())
        {
            if (SavedByThePhysician(state, entry, part))
            {
                saved.Add(part);
                continue;
            }

            if (warrior.AddDisability(part))
            {
                lost.Add(part);
            }
        }

        WearArmor(warrior, summary);

        List<HitLocation> shattered = [];
        foreach (HitLocation slot in summary.DestroyedArmor.Slots())
        {
            shattered.Add(slot);
            StripSlot(warrior, slot);
        }

        // One road for every death: the man the crowd would not let live meets the physician like any other.
        double? mercy = summary.Escaped ? crowd.Mercy : null;
        bool condemned = Condemned(state, summary, crowd);
        bool died = summary.Died || condemned;

        if (died && PulledBackFromDeath(state, entry))
        {
            // He does not come out of it whole: the wound is what a mortal wound is, only survived. The
            // fight's own lesson is skipped — a man carried off the field learns nothing that day.
            entry.Injure(state.StaffTuning.MortalWoundRecoveryDays);

            return new WarriorAftermath(
                warrior.Id,
                Died: false,
                lost,
                shattered,
                state.StaffTuning.MortalWoundRecoveryDays,
                HonorDelta: 0)
            {
                SavedParts = saved,
                PulledBack = true,
                MercyChance = mercy,
                Condemned = condemned,
            };
        }

        if (died)
        {
            state.Roster.Kill(warrior.Id);

            // The charms follow the kit's rule (docs/GDD.md §10): they come home if somebody won the
            // field and could carry the body. The <b>rite</b> is the exception, and it is the monk's
            // real job: the temple collects its dead whoever held the ground, so a dojo with a monk in
            // the shrine does not lose what the man was wearing on a night that went badly.
            IReadOnlyList<OmamoriKind> charms = warrior.StripCharms();
            if (won || RiteCollectsTheDead(state))
            {
                state.ReturnCharms(charms);
            }

            // The dead learn nothing: the lesson is applied only to a warrior who came off the field.
            return new WarriorAftermath(warrior.Id, Died: true, lost, shattered, RecoveryDays: 0, HonorDelta: 0)
            {
                SavedParts = saved,
                MercyChance = mercy,
                Condemned = condemned,
            };
        }

        // What the fight taught him. It is written before the infirmary days, because the lesson is the
        // fight's own return: a warrior who comes back wounded still comes back having learned.
        Drill? lesson = CombatSchooling.LessonOf(summary);
        if (lesson is not null)
        {
            // The raw stat is written, as in training: a disability's multiplier sits on top of it and
            // no amount of fighting takes an arm back (GDD §7).
            warrior.BaseStats = CombatSchooling.After(
                warrior.BaseStats,
                summary,
                warrior.Talent,
                state.Tuning.Training);

            entry.TrainingDays++;
        }

        // Mastery is paid for the fight itself, not for its lesson: a warrior who spent it being hit
        // still spent it holding his weapon. It is gated by the weapon master's hall like the drill's
        // share, so a dojo without one gains nothing here either.
        if (state.Tuning.Mastery.FightGain > 0)
        {
            warrior.GainMastery(state.Tuning.Mastery.FightGain);
        }

        // The fights he came back from: the number retirement is earned with (docs/GDD.md §10). It is
        // counted on the man who <b>returned</b>, so a warrior who fell in a won fight does not earn a
        // career he did not finish.
        if (won)
        {
            state.Roster.Credit(entry.Id);
        }

        // The dojo's own engine unless one was handed in: the fight's honour and the tribunal's have
        // to be the same numbers, or a sweep moves one of them and not the other.
        //
        // A fight that hit the stall guard writes no honour at all. The guard is an anomaly, not a
        // result (docs/GDD.md §7): the province never saw a fight it could read, so it cannot judge one.
        // Leaving the performance delta in would let a stalled fight push a man towards the tribunal's
        // threshold over something the resolver failed to finish.
        HonorEngine honor = _honor ?? state.Honor;
        double honorDelta = stalled
            ? 0
            : honor.PerformanceDelta(summary) + honor.RetreatDelta(summary) + crowd.HonorDelta;
        warrior.Honor = HonorScale.Clamp(warrior.Honor + honorDelta);

        int days = RecoveryDays(state.Tuning, warrior, summary, lost.Count);
        entry.Injure(days);

        return new WarriorAftermath(warrior.Id, Died: false, lost, shattered, days, honorDelta)
        {
            Lesson = lesson,
            SavedParts = saved,
            CrowdHonor = crowd.HonorDelta,
            MercyChance = mercy,
        };
    }

    /// <summary>
    /// Adds the damage absorbed in the fight to the warrior's permanent wear ledger.
    /// </summary>
    private static void WearArmor(Warrior warrior, WarriorBattleSummary summary)
    {
        ArmorWearSet total = warrior.ArmorWear;
        foreach (HitLocation slot in ArmorSlots.All)
        {
            double added = summary.ArmorWear.At(slot);
            if (added > 0)
            {
                total = total.With(slot, total.At(slot) + added);
            }
        }

        warrior.ArmorWear = total;
    }

    /// <summary>
    /// Removes a broken piece from the kit and resets that slot's wear.
    /// </summary>
    /// <remarks>
    /// The reset is required: wear belongs to <b>the piece</b>, not to the slot. If the counter stayed,
    /// the brand-new piece fitted in its place would inherit the broken piece's ledger and break on the
    /// first blow.
    /// </remarks>
    private static void StripSlot(Warrior warrior, HitLocation slot)
    {
        warrior.Armor = warrior.Armor.With(slot, ArmorPiece.Bare);
        warrior.ArmorWear = warrior.ArmorWear.With(slot, 0);
    }

    /// <summary>How many days the warrior cannot go on an expedition.</summary>
    /// <remarks>
    /// It comes from two items: the share of the damage taken and the number of limbs lost. The numbers
    /// are <b>not locked</b> — GDD §7 only says "according to the severity of the wound", the duration
    /// will be measured in the economy pass (Open Decision #5).
    /// </remarks>
    private static int RecoveryDays(
        DojoTuning tuning,
        Warrior warrior,
        WarriorBattleSummary summary,
        int lostLimbs)
    {
        double maxHealth = warrior.EffectiveStats.MaxHealth;
        double lostShare = maxHealth <= 0
            ? 0
            : Math.Clamp(1 - (summary.HealthRemaining / maxHealth), 0, 1);

        double free = Math.Clamp(tuning.RecoveryFreeDamageShare, 0, 0.99);
        double paid = Math.Max(0, lostShare - free) / (1 - free);

        int fromWounds = (int)Math.Ceiling(paid * tuning.RecoveryDaysAtFullDamage);
        return fromWounds + (lostLimbs * tuning.RecoveryDaysPerLostLimb);
    }
}

/// <summary>A fight as written onto the roster.</summary>
/// <param name="Outcome">The fight's result.</param>
/// <param name="Warriors">The books of every warrior on the dojo side.</param>
public sealed record AftermathReport(BattleOutcome Outcome, IReadOnlyList<WarriorAftermath> Warriors)
{
    public IEnumerable<WarriorAftermath> Dead => Warriors.Where(w => w.Died);

    /// <summary>The warriors put in the infirmary.</summary>
    public IEnumerable<WarriorAftermath> Wounded => Warriors.Where(w => !w.Died && w.RecoveryDays > 0);
}

/// <param name="Id">The warrior.</param>
/// <param name="Died">Did he fail to come out of the fight alive — there is no way back.</param>
/// <param name="LostParts">The limbs permanently lost in this fight.</param>
/// <param name="ShatteredArmor">The armour slots that broke and were removed from the kit.</param>
/// <param name="RecoveryDays">How many days he cannot go on an expedition.</param>
/// <param name="HonorDelta">The fight's effect on honour, the crowd's share included.</param>
public sealed record WarriorAftermath(
    WarriorId Id,
    bool Died,
    IReadOnlyList<BodyPart> LostParts,
    IReadOnlyList<HitLocation> ShatteredArmor,
    int RecoveryDays,
    double HonorDelta)
{
    /// <summary>
    /// What the fight taught him — <c>null</c> if it taught nothing, and always <c>null</c> for the dead.
    /// </summary>
    /// <remarks>
    /// The victory screen shows this: the day's return is not only gold, and a warrior who came back
    /// wounded still came back having learned something (docs/COMPARISON-DOMINA.md, section 3).
    /// </remarks>
    public Drill? Lesson { get; init; }

    /// <summary>
    /// The crowd's share of <see cref="HonorDelta"/>; 0 if nobody watched, or nobody spoke.
    /// </summary>
    public double CrowdHonor { get; init; }

    /// <summary>
    /// The limbs the fight took and the infirmary kept. The day's report should say so out loud — it is
    /// the whole return of the health branch.
    /// </summary>
    public IReadOnlyList<BodyPart> SavedParts { get; init; } = [];

    /// <summary>
    /// Was he carried off the field as a dead man and kept alive by the physician? The day's report has
    /// to say so — it is the single most valuable thing the dojo's gold buys.
    /// </summary>
    public bool PulledBack { get; init; }

    /// <summary>
    /// The chance of living the crowd left him when he fled; <c>null</c> if it was not asked about him.
    /// </summary>
    public double? MercyChance { get; init; }

    /// <summary>
    /// He got off the field and the crowd did not let him live (docs/GDD.md §6). <see cref="Died"/> and
    /// <see cref="PulledBack"/> say what became of him; the fight's own books still have him as escaped.
    /// </summary>
    public bool Condemned { get; init; }
}
