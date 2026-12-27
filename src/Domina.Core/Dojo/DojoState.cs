using Domina.Core.Campaign;
using Domina.Core.Dojo.Journal;
using Domina.Core.Honor;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Core.Dojo;

/// <summary>The dojo's whole persistent state — this is what the save file is about.</summary>
/// <remarks>
/// <para>
/// It contains nothing engine-dependent and is <b>deterministic</b>: the same seed and the same day
/// give the same result. The two items that need randomness (the encounter offer and the day's event)
/// are pure functions of the day and <see cref="Seed"/> — no stream state is carried, neither is
/// written to the save, and neither can be changed by reloading the save.
/// </para>
/// </remarks>
public sealed class DojoState
{
    private readonly DojoTuning _baseTuning;
    private readonly EconomyTuning _baseEconomy;
    private EncounterOffer? _offer;
    private IReadOnlyList<EncounterOffer>? _board;

    /// <summary>
    /// The postings the dojo has already taken.
    /// </summary>
    /// <remarks>
    /// Only the day is kept, because the day is the posting's identity: the job itself is recomputed
    /// from the seed. Postings older than the board's life are dropped as the day closes so the set
    /// cannot grow with the season.
    /// </remarks>
    private readonly HashSet<int> _takenOffers = [];
    private readonly List<TermMark> _marks = [];
    private IReadOnlyList<RecruitOffer>? _recruits;
    private Save.RecruitStallSnapshot? _stallTerms;
    private BountyContract? _bounty;
    private bool _bountyRead;
    private readonly HashSet<int> _hiredToday = [];
    private CrowdReaction _crowdWaiting = CrowdReaction.None;
    private CrowdReaction _crowdOnTheBooks = CrowdReaction.None;
    private readonly HashSet<StaffRole> _staffHiredToday = [];
    private readonly Dictionary<OmamoriKind, int> _charms = [];

    /// <summary>
    /// Every move made on this dojo, in order — the run's own test data.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The core is seeded and deterministic, so the seed plus this journal <b>is</b> the run: a
    /// session that went wrong can be walked again in a test, without the engine
    /// (<see cref="MoveReplay"/>). Every public method on this class that changes something
    /// writes one line here, refusals included — "I pressed it and nothing happened" is the report a
    /// bug usually arrives as.
    /// </para>
    /// <para>
    /// Recording is on by default and costs one small record per player decision, which is nothing
    /// beside a day's work. The batch runner turns it off
    /// (<see cref="MoveJournal.Enabled"/>): a hundred thousand measured campaigns do not need
    /// a hundred thousand journals.
    /// </para>
    /// </remarks>
    public MoveJournal Journal { get; } = new();

    /// <summary>
    /// Where a fault may leave a file of its own; <c>null</c> — the default — means it may not.
    /// </summary>
    /// <remarks>
    /// A fault line is one line, and one line is not enough for the one fault that needs more: a fight
    /// that hits the stall guard is only debuggable blow by blow. The folder is <b>handed in</b> by
    /// whoever owns the disk — the game resolves Godot's <c>user://</c>, the tools pass a run folder —
    /// because the core does not decide where files live and must not reach for the engine to find out.
    /// A measurement run leaves it null and writes nothing.
    /// </remarks>
    public string? DiagnosticsFolder { get; set; }

    /// <summary>
    /// The move the day is closing <b>inside</b>, if it is closing inside one.
    /// </summary>
    /// <remarks>
    /// A fight and a declined offer both eat the day themselves, so the day's own line is a
    /// <b>consequence</b> of that move rather than a move of its own. The line is still written — it
    /// carries the bill, the drills and the wounds healed, which nothing else records — but it is
    /// stamped with the move it belongs to, and a replay compares such a line instead of acting on it.
    /// Without the stamp a replay would close the day twice and run a day ahead of the journal.
    /// </remarks>
    internal MoveKind? ClosingMove { get; set; }

    /// <summary>Writes one move down against this dojo's state as it stands.</summary>
    private void Note(Journal.MoveKind kind, bool ok, params MoveArg[] args) =>
        Record(kind, ok, args);

    /// <summary>
    /// The same, for the parts of the core that act <b>on</b> a dojo rather than inside it — the
    /// quartermaster's shop and the expedition's accounting.
    /// </summary>
    /// <remarks>
    /// It is internal rather than public: a move is written by the code that carries it out, so that
    /// the journal cannot drift from what actually happened. Nothing outside the core adds lines.
    /// </remarks>
    internal void Record(MoveKind kind, bool ok, params MoveArg[] args) =>
        Journal.Record(this, kind, ok, args);

    /// <summary>The same, with the move's line-by-line detail.</summary>
    internal void Record(
        MoveKind kind,
        bool ok,
        IReadOnlyList<MoveRow> detail,
        params MoveArg[] args) =>
        Journal.RecordDetailed(this, Day, kind, ok, detail, args);

    public DojoState(
        DojoTuning? tuning = null,
        EconomyTuning? economy = null,
        ulong seed = 1,
        EncounterTuning? encounters = null,
        EventTuning? events = null,
        MarketTuning? market = null,
        BountyTuning? bounties = null,
        SchoolTuning? school = null,
        StaffTuning? staff = null,
        SeasonTuning? season = null,
        Honor.HonorTuning? honor = null,
        ProvinceTuning? province = null,
        StandingTuning? standing = null,
        DifficultyTier difficulty = DifficultyTier.Master)
    {
        _baseTuning = tuning ?? new DojoTuning();
        _baseEconomy = economy ?? new EconomyTuning();
        School = new School(school);
        StaffTuning = staff ?? new StaffTuning();
        Encounters = new EncounterGenerator(encounters);
        Events = new DayEventTable(events);
        Market = new RecruitMarket(market);
        Bounties = new BountyBoard(bounties, encounters);
        Season = new Season(season);
        Tribunal = new Tribunal(honor);
        Honor = new Domina.Core.Honor.HonorEngine(honor);
        Province = new Province(province);
        Standing = new Standing(standing);
        Difficulty = difficulty;
        Seed = seed;
        Tuning = _baseTuning;
        Quartermaster = new Quartermaster(_baseEconomy);
        ApplySchool();
    }

    /// <summary>
    /// The day loop's settings — <b>with the school applied</b>.
    /// </summary>
    /// <remarks>
    /// Every read goes through here; the raw settings are not handed out. Otherwise one place would
    /// read the number with the facilities and another without, and the bonus would quietly half-work.
    /// </remarks>
    public DojoTuning Tuning { get; private set; }

    /// <summary>Prices and shopping. The economy numbers are read from here.</summary>
    public Quartermaster Quartermaster { get; private set; }

    /// <summary>
    /// The honour numbers this dojo runs on — the fight's deltas and the tribunal's, in one place.
    /// </summary>
    /// <remarks>
    /// The aftermath used to build its own engine on the defaults, so the dojo's honour settings
    /// reached the tribunal and <b>not</b> the fight: the retreat penalty and the performance swing
    /// could not be swept at all, and a sweep of them measured as exactly nothing. One engine now, held
    /// where every other tuning is held.
    /// </remarks>
    public Domina.Core.Honor.HonorEngine Honor { get; }

    /// <summary>The dojo's facilities — the investment that does not die (GDD §10).</summary>
    public School School { get; }

    /// <summary>
    /// The province: the twelve settlements and the rival's one stored number (GDD §10, #17).
    /// </summary>
    /// <remarks>
    /// It advances inside <see cref="AdvanceDay"/> on its own clock, which starts on the compulsory
    /// fight's: the week the dojo has to answer and the week he moves are deliberately the same week,
    /// so one counter on the screen answers both.
    /// </remarks>
    public Province Province { get; }

    /// <summary>
    /// What the clerk's office, the guild and the temple think of the dojo (GDD §10).
    /// </summary>
    /// <remarks>
    /// Three numbers, five tiers, and each tier buys something on its own axis — what the work pays,
    /// what the market asks, what the temple asks. They cannot all be courted at once, because the days
    /// that raise one are the days that neglect another.
    /// </remarks>
    public Standing Standing { get; }

    /// <summary>Who is on the payroll. A building is bought once; a person is paid every day.</summary>
    public Staff Staff { get; } = new();

    /// <summary>The wages and the numbers only a person produces.</summary>
    public StaffTuning StaffTuning { get; }

    public EconomyTuning Economy => Quartermaster.Economy;

    /// <summary>The wheel that produces the day's offer.</summary>
    public EncounterGenerator Encounters { get; }

    /// <summary>The table that draws the day's mishap (GDD §11: random events).</summary>
    public DayEventTable Events { get; }

    /// <summary>The warrior market.</summary>
    public RecruitMarket Market { get; }

    /// <summary>The board the bounty contracts are posted on.</summary>
    public BountyBoard Bounties { get; }

    /// <summary>The season's clock and its books — the countdown, the weekly tick and the gate.</summary>
    public Season Season { get; }

    /// <summary>The tribunal a dishonoured warrior is called before (docs/GDD.md §6).</summary>
    public Tribunal Tribunal { get; }

    /// <summary>The chat's shared goal. Empty while it is switched off, and then nothing of it is saved.</summary>
    public CommunityGoal Goal { get; } = new();

    /// <summary>
    /// The tier this run is played at (docs/GDD.md §10).
    /// </summary>
    /// <remarks>
    /// The tier itself is <b>the player's decision</b>, so it goes into the save the way the seed does;
    /// what it multiplies stays in the code, so a patch that retunes the balance reaches an old save.
    /// The numbers are already folded into this dojo's tuning — this field is what the screen reads and
    /// what the save writes down.
    /// </remarks>
    public DifficultyTier Difficulty { get; private set; }

    /// <summary>The day an accepted contract was posted, if there is one; otherwise <c>null</c>.</summary>
    /// <remarks>
    /// The contract itself is not stored — it is recomputed from the day and the seed. The only thing
    /// that must be stored is <b>whether a promise was given</b>, and that is a single number.
    /// </remarks>
    public int? AcceptedBountyDay { get; private set; }

    /// <summary>The day the contract whose head was taken was posted; otherwise <c>null</c>.</summary>
    /// <remarks>
    /// Because the board is pure, a contract is regenerated every day until it expires. Without this
    /// record the same target would appear posted again the next day and the same head would be sold
    /// twice — measured, 12.7 bounties per dojo in 60 days.
    /// </remarks>
    public int? ClaimedBountyDay { get; private set; }

    /// <summary>
    /// The expedition's seed. It lives in the save; offers are recomputed from it and the day.
    /// </summary>
    public ulong Seed { get; private set; }

    /// <summary>
    /// The days the term turned on, in the order they happened.
    /// </summary>
    /// <remarks>
    /// The day's report is printed once and thrown away, and the move journal keeps what the player
    /// did rather than what the term did to him. This keeps the handful of days a closing screen has
    /// to be able to point at — the week nothing was filed, the day the store could not feed everyone,
    /// the day the rival stood unanswered (design canvas → 9a, "where it turned").
    /// </remarks>
    public IReadOnlyList<TermMark> Marks => _marks;

    /// <summary>
    /// What the school is called — "the Ashigara dojo".
    /// </summary>
    /// <remarks>
    /// It decides nothing and is spent on one thing: telling two terms apart wherever they are listed
    /// beside each other, on the title screen and in a save. The player writes it when the term is
    /// opened; a term opened without one is called by the name below, which is what the master's own
    /// place was called before it was anybody's.
    /// </remarks>
    public string Name { get; set; } = "the dojo";

    /// <summary>
    /// What the instructor is called — the player's own name on the term.
    /// </summary>
    /// <remarks>
    /// It decides nothing, exactly as <see cref="Name"/> decides nothing, and it is spent on the two
    /// places the term addresses somebody rather than something: the letter the province writes when a
    /// term closes, and the card a save is listed by. The design canvas asks for it at 6b — the school
    /// is named and the man who keeps it is not — and a term opened without one is kept by the post
    /// rather than by a man.
    /// </remarks>
    public string Instructor { get; set; } = "the instructor";

    public Roster Roster { get; } = new();

    /// <summary>
    /// The treasury and the stores.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It can be read by anybody and written only by the core. Every purchase goes through a move that
    /// records what it cost, so a value assigned from outside would be a change nothing wrote down and
    /// the run would stop being replayable — which is the whole point of the journal.
    /// </para>
    /// <para>
    /// What the outside gets instead are two doors that are honest about themselves:
    /// <see cref="Purse"/>, which is the purse a dojo is <b>opened</b> with (part of the run's start,
    /// like its seed), and <see cref="SetPurse"/>, which is a move like any other and is written down.
    /// </para>
    /// </remarks>
    public Resources Resources { get; internal set; }

    /// <summary>
    /// The purse the dojo is opened with — settable only while it is being built.
    /// </summary>
    /// <remarks>
    /// A measurement bed and a test both start from a chosen purse, and that is not a move anybody
    /// made: it is part of the opening, like the seed and the tier. Being init-only, it cannot be used
    /// to reach into a running dojo, which is what the journal needs guaranteed.
    /// </remarks>
    public Resources Purse
    {
        init => Resources = value;
    }

    /// <summary>
    /// Puts gold and stores into a running dojo — and writes it down.
    /// </summary>
    /// <remarks>
    /// The one way the outside may change the purse of a dojo that is already being played. It is a
    /// move, it carries what was set and it replays, so a run topped up by a test or a tool stays as
    /// reproducible as one that earned every coin.
    /// </remarks>
    /// <param name="purse">What the treasury and the stores become.</param>
    public void SetPurse(Resources purse)
    {
        Resources = purse;

        Note(
            MoveKind.SetPurse,
            true,
            MoveArg.Of("gold", purse.Gold),
            MoveArg.Of("food", purse.Food),
            MoveArg.Of("water", purse.Water),
            MoveArg.Of("medicine", purse.Medicine),
            MoveArg.Of("sake", purse.Sake));
    }

    /// <summary>The balance trial's rules this term is played under; none unless whoever opened it asked.</summary>
    /// <remarks>
    /// It is part of the opening, like the seed, and goes into the journal's first line and the save. A running
    /// term changes it through <see cref="SetTrial"/>, which writes the change down.
    /// </remarks>
    public TrialRules Trial
    {
        get => _trial;
        init
        {
            _trial = value;
            Roster.CharmRules = value;
        }
    }

    private TrialRules _trial;

    /// <summary>Puts a running term under another set of the trial's rules, and writes it down.</summary>
    /// <remarks>
    /// The game does this once, to a term saved under another set than the build's. Nothing happens and nothing
    /// is written when the set is the one it already has. The board is read again: the jobs standing on it are
    /// the same jobs, only the ground some of them are on may change. A charm already worn takes its size
    /// under the new set.
    /// </remarks>
    public void SetTrial(TrialRules trial)
    {
        if (trial == Trial)
        {
            return;
        }

        _trial = trial;
        Roster.CharmRules = trial;
        _offer = null;
        _board = null;

        Note(MoveKind.SetTrial, true, MoveArg.Of(MoveReplay.TrialArg, TrialRulesText.Format(trial)));
    }

    /// <summary>Which day it is. The game starts on day 1.</summary>
    public int Day { get; private set; } = 1;

    /// <summary>
    /// Closes a day and moves to the next.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Entering an encounter also takes <b>a full day</b> (GDD §10): the expedition layer makes this
    /// call when the fight ends, and a day spent in the dojo makes the same call. It is not called
    /// twice per day — this is the item that closes the "enter, look, run" loop.
    /// </para>
    /// <para>
    /// The dead are not touched: both honour and the infirmary work for the living.
    /// </para>
    /// </remarks>
    public DayReport AdvanceDay()
    {
        // The event is processed <b>before</b> upkeep: spoiled provisions should make that day's
        // shopping more expensive, stolen gold should strain the bill due that day. Processed after,
        // the mishap would be postponed to the next day and the pressure on the buffer would arrive a day late.
        DayEvent? happening = Events.Roll(this, Day);
        ApplyEvent(happening);

        UpkeepReport upkeep = PayUpkeep(happening);

        // The site burns its day whatever else happens: building time is the one cost in this economy
        // that gold cannot touch (GDD §10).
        IReadOnlyList<SchoolNodeId> opened = School.AdvanceConstruction();
        if (opened.Count > 0)
        {
            ApplySchool();
        }

        List<WarriorId> recovered = [];
        List<WarriorId> trained = [];

        // The day's detail is gathered while the day runs, because afterwards most of it is gone: what
        // a drill added is only visible as the difference across this loop, and who went hungry stops
        // being readable the moment the next morning opens.
        List<MoveRow> detail = [];

        foreach (RosterEntry entry in Roster.Living)
        {
            bool fed = !upkeep.Hungry.Contains(entry.Id);

            if (entry.Activity == DojoActivity.Training && fed)
            {
                entry.TrainingDays++;

                // Training writes the <b>raw</b> stat, not the effective one: a disability's multiplier
                // is permanent and is not taken back by training (GDD §7). A warrior who loses an arm
                // recovers by working, but he does not get the arm back.
                // Will is read off the effective stats and not off the raw ones: the charm he wears
                // and the spirits he is in are both part of how much of the day he can hold on to
                // (TrainingTuning.WillFocus).
                double will = entry.Warrior.EffectiveStats.Willpower;

                WarriorStats before = entry.Warrior.BaseStats;
                double masteryBefore = entry.Warrior.Mastery.Of(entry.Warrior.Weapon.Name);

                entry.Warrior.BaseStats = TrainingGround.After(
                    entry.Warrior.BaseStats,
                    entry.Drill,
                    entry.Warrior.Talent,
                    Tuning.Training,
                    will);

                // The weapon in his hand is learned on the same day, and only on a day he holds one:
                // meditation is the drill that does not touch a sword (docs/GDD.md §10). It is scaled
                // by the same will factor — one day, one rate.
                if (entry.Drill != Drill.Meditation && Tuning.Mastery.GainPerDay > 0)
                {
                    entry.Warrior.GainMastery(
                        Tuning.Mastery.GainPerDay * TrainingGround.WillFactor(will, Tuning.Training));
                }

                trained.Add(entry.Id);

                WarriorStats after = entry.Warrior.BaseStats;
                detail.Add(new MoveRow(
                    MoveArg.Of("what", "trained"),
                    MoveArg.Of("warrior", entry.Id.Value),
                    MoveArg.Of("name", entry.Name),
                    MoveArg.Of("drill", entry.Drill),
                    MoveArg.Of("health", after.MaxHealth - before.MaxHealth),
                    MoveArg.Of("aggression", after.Aggression - before.Aggression),
                    MoveArg.Of("defense", after.Defense - before.Defense),
                    MoveArg.Of("evasion", after.Evasion - before.Evasion),
                    MoveArg.Of("strength", after.Strength - before.Strength),
                    MoveArg.Of("accuracy", after.Accuracy - before.Accuracy),
                    MoveArg.Of("stamina", after.MaxStamina - before.MaxStamina),
                    MoveArg.Of("speed", after.Speed - before.Speed),
                    MoveArg.Of("willpower", after.Willpower - before.Willpower),
                    MoveArg.Of("weapon", entry.Warrior.Weapon.Name),
                    MoveArg.Of(
                        "mastery",
                        entry.Warrior.Mastery.Of(entry.Warrior.Weapon.Name) - masteryBefore),
                    MoveArg.Of("trainingDays", entry.TrainingDays)));
            }

            if (entry.RecoveryDaysRemaining > 0 && fed)
            {
                int days = Tuning.NaturalRecoveryPerDay
                    + (upkeep.Medicated.Contains(entry.Id) ? Economy.MedicineRecoveryDays : 0);

                entry.RecoveryDaysRemaining = Math.Max(0, entry.RecoveryDaysRemaining - days);

                detail.Add(new MoveRow(
                    MoveArg.Of("what", "healed"),
                    MoveArg.Of("warrior", entry.Id.Value),
                    MoveArg.Of("name", entry.Name),
                    MoveArg.Of("days", days),
                    MoveArg.Of("medicated", upkeep.Medicated.Contains(entry.Id)),
                    MoveArg.Of("left", entry.RecoveryDaysRemaining)));

                if (entry.RecoveryDaysRemaining == 0)
                {
                    entry.Activity = DojoActivity.Resting;
                    recovered.Add(entry.Id);
                }
            }

            entry.Warrior.Honor = DecayedHonor(entry.Warrior.Honor);
            entry.NamedToday = 0;
            SettleMorale(entry, fed);
        }

        // The order matters and it is the day's own order. A raid announced on an earlier evening is
        // <b>this</b> day's offer: if the day is closing and it is still standing, nobody met him in the
        // yard and the store pays for it. Only then does he move again.
        SackReport? sack = Province.RaidPending ? Sack() : null;
        ProvinceMove? move = Province.Advance(Day);

        // The promise is weighed at the end of the day: if the last day too closed without a fight, the contract is broken.
        bool broken = BreakBountyIfExpired();

        // The tribunal sits after the day's honour has moved and before the season is weighed: a verdict
        // can empty the roster, and the season has to close on the same day if it does.
        TribunalVerdict? verdict = HoldTribunal();

        // The season's tick is weighed last, after the day's own books: a warrior who died today does not
        // pay for the week he did not see, and a roster emptied today closes the dojo on the same day.
        // The parties are weighed on the same weekly tick as everything else: a week with nothing
        // filed for a party is the "never taking their offers" clause of GDD §10.
        if (Day % Math.Max(1, Season.Tuning.CompulsoryFightDays) == 0)
        {
            Standing.CloseWeek(Day);

            // The monk is the temple's hand inside the dojo, and this is the third thing GDD §10 gives
            // him: a standing kept up by the rite itself rather than by work taken from the temple.
            if (School.Has(SchoolNodeId.Shrine) && Staff.Has(StaffRole.Monk))
            {
                Standing.Keep(Patron.Temple, StaffTuning.MonkTempleRegardPerWeek);
            }

            ApplySchool();
        }

        Season.RecordStanding(Roster.FitForCampaign.Any());
        bool closes = Trial.Has(TrialRules.StrandedCloses) && Stranded;
        SeasonDayClose season = Season.Close(Day, Roster.Living.Any() && !closes);

        // A gate opened with nobody fit to answer the bell is a night lost before it starts: the same
        // rule FinalNight applies between bouts, applied at the door, so the screen never opens on a
        // night that cannot be fought.
        if (Season.Phase == SeasonPhase.FinalNight && !Roster.Living.Any(FinalNight.CanAnswerTheBell(this)))
        {
            Season.ForfeitNight();
        }
        if (season.HonorPenalty > 0)
        {
            // The penalty is written to the <b>whole</b> roster, like a broken promise: the week with no
            // fight filed is the dojo's week, not one warrior's. Written to a single man, the player would
            // dump it on someone he had already written off and hiding would cost nothing.
            foreach (RosterEntry entry in Roster.Living)
            {
                entry.Warrior.Honor = HonorScale.Clamp(entry.Warrior.Honor - season.HonorPenalty);
            }
        }

        int closed = Day;
        Day++;
        _crowdWaiting = CrowdReaction.None;
        _crowdOnTheBooks = CrowdReaction.None;
        _offer = null;
        _board = null;

        // Postings that can no longer be on the board are forgotten, so the ledger of taken jobs stays
        // the size of the board rather than the size of the season.
        _takenOffers.RemoveWhere(posted => Encounters.ExpiryOf(posted) < Day);
        _recruits = null;
        _stallTerms = null;
        _hiredToday.Clear();
        _staffHiredToday.Clear();
        _bounty = null;
        _bountyRead = false;

        // The day is written down under the day that was spent, not under the morning it opened onto.
        // What is kept beside it is what the closing itself decided — the mishap, the bill, who went
        // hungry, who walked out: a replay that drifts shows it here first, on the move every run makes
        // most often.
        // The bill is broken into its parts rather than kept as one figure: "where did the gold go" is
        // the question the economy is tuned against, and a single number cannot answer it.
        detail.Insert(
            0,
            new MoveRow(
                MoveArg.Of("what", "upkeep"),
                MoveArg.Of("gold", upkeep.GoldSpent),
                MoveArg.Of("wages", upkeep.Wages),
                MoveArg.Of("supplies", upkeep.GoldSpent - upkeep.Wages),
                MoveArg.Of("food", upkeep.Food),
                MoveArg.Of("water", upkeep.Water),
                MoveArg.Of("medicine", upkeep.Medicine)));

        foreach (WarriorId starved in upkeep.Hungry)
        {
            detail.Add(new MoveRow(
                MoveArg.Of("what", "hungry"),
                MoveArg.Of("warrior", starved.Value),
                MoveArg.Of("name", Roster.Find(starved)?.Name)));
        }

        foreach (StaffRole gone in upkeep.Walked ?? [])
        {
            detail.Add(new MoveRow(
                MoveArg.Of("what", "walkedOut"),
                MoveArg.Of("role", gone)));
        }

        foreach (SchoolNodeId built in opened)
        {
            detail.Add(new MoveRow(
                MoveArg.Of("what", "built"),
                MoveArg.Of("node", built)));
        }

        if (verdict is TribunalVerdict tried)
        {
            detail.Add(new MoveRow(
                MoveArg.Of("what", "tribunal"),
                MoveArg.Of("warrior", tried.Warrior.Value),
                MoveArg.Of("name", tried.Name),
                MoveArg.Of("outcome", tried.Outcome),
                MoveArg.Of("byAudience", tried.DecidedByAudience)));
        }

        if (sack is SackReport sacked)
        {
            detail.Add(new MoveRow(
                MoveArg.Of("what", "sacked"),
                MoveArg.Of("gold", -sacked.Gold),
                MoveArg.Of("food", -sacked.Food)));
        }

        if (happening is DayEvent mishap)
        {
            detail.Add(new MoveRow(
                MoveArg.Of("what", "mishap"),
                MoveArg.Of("description", mishap.Description)));
        }

        MoveKind? within = ClosingMove;
        ClosingMove = null;

        Journal.RecordDetailed(
            this,
            closed,
            MoveKind.AdvanceDay,
            true,
            detail,
            MoveArg.Of("within", within),
            MoveArg.Of("mishap", happening?.Description),
            MoveArg.Of("spent", upkeep.GoldSpent),
            MoveArg.Of("wages", upkeep.Wages),
            MoveArg.Of("hungry", upkeep.Hungry.Count),
            MoveArg.Of("recovered", recovered.Count),
            MoveArg.Of("trained", trained.Count),
            MoveArg.Of("verdict", verdict is null ? null : $"{verdict.Name}: {verdict.Outcome}"),
            MoveArg.Of("sacked", sack is not null));

        Mark(closed, season.MissedWeek, upkeep, broken, sack, verdict, move);

        return new DayReport(
            closed,
            recovered,
            trained,
            upkeep,
            happening,
            broken,
            opened,
            season.MissedWeek,
            season.Phase,
            season.HonorPenalty,
            verdict,
            move,
            sack);
    }

    /// <summary>
    /// Writes down the parts of the day a closing screen will have to be able to point at.
    /// </summary>
    /// <remarks>
    /// Nothing is judged here and nothing is worded: the day's facts are kept as facts, and what they
    /// are worth reading as is the closing screen's business (<c>Domina.Presentation</c>). Only the
    /// first of each kind of week is kept for the missed week, because a term that files nothing for a
    /// month would otherwise bury every other mark under itself.
    /// </remarks>
    private void Mark(
        int day,
        bool missedWeek,
        UpkeepReport upkeep,
        bool bountyBroken,
        SackReport? sack,
        TribunalVerdict? verdict,
        ProvinceMove? move)
    {
        if (missedWeek)
        {
            _marks.Add(new TermMark(day, TermMarkKind.MissedWeek));
        }

        if (upkeep.Hungry.Count > 0)
        {
            _marks.Add(new TermMark(day, TermMarkKind.WentHungry, Count: upkeep.Hungry.Count));
        }

        if (upkeep.Walked is IReadOnlyList<StaffRole> walked && walked.Count > 0)
        {
            _marks.Add(new TermMark(day, TermMarkKind.StaffWalked, walked[0].ToString(), walked.Count));
        }

        if (sack is not null)
        {
            _marks.Add(new TermMark(day, TermMarkKind.Sacked));
        }

        if (bountyBroken)
        {
            _marks.Add(new TermMark(day, TermMarkKind.BountyBroken));
        }

        if (move is ProvinceMove taken
            && taken.Kind == ProvinceMoveKind.Taken
            && taken.Settlement is int index
            && index >= 0
            && index < Province.Settlements.Count)
        {
            _marks.Add(new TermMark(day, TermMarkKind.VillageLost, Province.Settlements[index].Name));
        }

        if (verdict is not null)
        {
            _marks.Add(new TermMark(
                day,
                verdict.Outcome == Domina.Core.Honor.SeppukuOutcome.Seppuku
                    ? TermMarkKind.ManCondemned
                    : TermMarkKind.ManPardoned,
                verdict.Name));
        }
    }

    /// <summary>Puts the marks back as a save is loaded.</summary>
    internal void RestoreMarks(IEnumerable<TermMark>? marks)
    {
        _marks.Clear();

        if (marks is not null)
        {
            _marks.AddRange(marks);
        }
    }

    /// <summary>
    /// Closes the day's food/water/medicine bill: what is missing is bought from the market, the rest
    /// is eaten from the store.
    /// </summary>
    /// <remarks>
    /// If the store is not enough, <b>those in the infirmary are fed first</b>. The order cannot be
    /// arbitrary: a warrior left hungry neither heals nor trains that day, and leaving the wounded
    /// hungry would turn scarcity into a punishment with no way back. The price of scarcity is
    /// <b>time</b>, not death.
    /// </para>
    /// <para>
    /// The treasury does not go negative: an item that cannot be paid for is not bought, it is reported as missing.
    /// </para>
    /// </remarks>
    /// <summary>
    /// Grows the per-head need by the event's multiplier.
    /// </summary>
    /// <remarks>
    /// It is rounded up: there is no such thing as half a measure of rice, and the mishap's price must
    /// not be lost in the rounding.
    /// </remarks>
    private static int Scaled(int perWarrior, double factor) =>
        (int)Math.Ceiling(perWarrior * Math.Max(1, factor));

    private void ApplyEvent(DayEvent? happening)
    {
        if (happening is null)
        {
            return;
        }

        if (happening.Gold > 0)
        {
            Resources = Resources with { Gold = Math.Max(0, Resources.Gold - happening.Gold) };
        }

        if (happening.Target is not WarriorId target)
        {
            return;
        }

        RosterEntry? entry = Roster.Find(target);
        if (entry is null || !entry.Warrior.IsAlive)
        {
            return;
        }

        if (happening.RecoveryDays > 0)
        {
            entry.Injure(happening.RecoveryDays);
        }
    }

    /// <summary>What one day draws out of the store, before anything is spent on it.</summary>
    /// <remarks>
    /// <para>
    /// Called with no argument this is <b>tomorrow at the ordinary rate</b>, which is the figure a screen
    /// wants: a store that says "96 rice" and not what melts a day hides the one pressure the season is
    /// built on. Called with the day's event it is what that day actually draws, and
    /// <see cref="PayUpkeep"/> calls it that way so there is one arithmetic rather than two that drift.
    /// </para>
    /// <para>
    /// It reads the dojo and changes nothing, so a screen may call it on every redraw.
    /// </para>
    /// </remarks>
    public Resources DailyDraw(DayEvent? happening = null)
    {
        int mouths = Roster.Living.Count();
        DayRates rates = RatesFor(happening);

        return new Resources(
            Gold: Staff.DailyWage(StaffTuning),
            Food: (int)Math.Ceiling(mouths * rates.FoodPer * rates.CookFactor),
            Water: mouths * rates.WaterPer,
            Medicine: rates.MedicineWorks ? rates.Wounded * Economy.MedicinePerInfirmaryDay : 0);
    }

    /// <summary>What the yard would eat today with one more man in it, and what there is to feed it with.</summary>
    /// <remarks>
    /// Nothing is bought by asking. The day itself buys the food that is missing, before it pays anybody
    /// (<see cref="PayUpkeep"/>), so gold in the purse is food as far as it goes: a yard that lives from hand to
    /// mouth is not a yard that cannot feed a man.
    /// </remarks>
    public OneMoreMouth FoodForOneMore()
    {
        DayRates rates = RatesFor(null);
        int needed = (int)Math.Ceiling((Roster.Living.Count() + 1) * rates.FoodPer * rates.CookFactor);
        int affords = Economy.FoodPrice <= 0 ? int.MaxValue : Math.Max(0, Resources.Gold) / Economy.FoodPrice;
        return new OneMoreMouth(needed, Resources.Food, affords);
    }

    /// <summary>What a day charges per head, once the cook and the day's weather are in.</summary>
    private DayRates RatesFor(DayEvent? happening)
    {
        // The cook does not produce, he cuts consumption — and he cuts it off the <b>kitchen's</b> total,
        // not off each man's bowl. Per head the saving would vanish in the rounding (one measure of rice
        // ×0.75 is still one measure), which is the same trap the steward's price floor guards against.
        double cookFactor = School.Has(SchoolNodeId.Kitchen)
            ? 1 - ((1 - StaffTuning.CookFoodFactor)
                   * School.Efficiency(SchoolNodeId.Kitchen, Staff, StaffTuning))
            : 1;

        return new DayRates(
            FoodPer: Scaled(Economy.FoodPerWarriorPerDay, happening?.FoodFactor ?? 1),
            CookFactor: cookFactor,
            WaterPer: Scaled(Economy.WaterPerWarriorPerDay, happening?.WaterFactor ?? 1),
            MedicineWorks: happening?.MedicineWorks ?? true,
            Wounded: Roster.Living.Count(e => e.RecoveryDaysRemaining > 0));
    }

    private readonly record struct DayRates(
        int FoodPer,
        double CookFactor,
        int WaterPer,
        bool MedicineWorks,
        int Wounded);

    private UpkeepReport PayUpkeep(DayEvent? happening)
    {
        List<RosterEntry> living = [.. Roster.Living];
        List<RosterEntry> queue =
        [
            .. living.Where(e => e.RecoveryDaysRemaining > 0),
            .. living.Where(e => e.RecoveryDaysRemaining == 0),
        ];

        DayRates rates = RatesFor(happening);
        int foodPer = rates.FoodPer;
        double cookFactor = rates.CookFactor;
        int waterPer = rates.WaterPer;
        bool medicineWorks = rates.MedicineWorks;
        int wounded = rates.Wounded;

        // The wage is paid separately below, so it is taken back off the shopping list here.
        Resources need = DailyDraw(happening) with { Gold = 0 };

        int spent = Quartermaster.Restock(this, need, journal: false);

        // Wages are paid before the stores are eaten but after the shopping: the payroll is the day's
        // first bill and the one the player can cut. A dojo that cannot meet it loses the people, never
        // the buildings — that is the gearbox GDD §10 asks for.
        int payroll = Staff.DailyWage(StaffTuning);
        int paid = Math.Min(payroll, Resources.Gold);
        List<StaffRole> left = [];
        if (payroll > Resources.Gold && Trial.Has(TrialRules.UnpaidLeave))
        {
            left = UnpaidPosts(Resources.Gold, out paid);
            Resources = Resources with { Gold = Resources.Gold - paid };
            foreach (StaffRole role in left)
            {
                Staff.Remove(role);
            }

            ApplySchool();
        }
        else if (payroll > 0)
        {
            Resources = Resources with { Gold = Resources.Gold - paid };
            if (paid < payroll)
            {
                left = [.. Staff.Hired];
                foreach (StaffRole role in left)
                {
                    Staff.Remove(role);
                }

                ApplySchool();
            }
        }

        int food = Math.Min(Resources.Food, need.Food);
        int water = Math.Min(Resources.Water, need.Water);
        // A fed mouth is measured against the ration the kitchen actually served: with a cook the day's
        // whole need is smaller, so the same store feeds the same men.
        double servedPer = Math.Max(foodPer * cookFactor, 0);
        int fedMouths = servedPer <= 0 ? living.Count : (int)Math.Floor(food / servedPer);
        int wateredMouths = waterPer <= 0 ? living.Count : water / waterPer;
        int served = Math.Min(fedMouths, wateredMouths);

        // The wounded eat first, so the ones who go without are the ones past the last ration. Medicine does
        // nothing for a man who has not eaten: under the trial it stays in the store for him.
        int treated = Trial.Has(TrialRules.UnpaidLeave) ? Math.Min(wounded, served) : wounded;
        int medicine = Math.Min(
            Resources.Medicine,
            treated == wounded ? need.Medicine : medicineWorks ? treated * Economy.MedicinePerInfirmaryDay : 0);

        Resources = Resources with
        {
            Food = Resources.Food - food,
            Water = Resources.Water - water,
            Medicine = Resources.Medicine - medicine,
        };

        int dosed = !medicineWorks
            ? 0
            : Economy.MedicinePerInfirmaryDay <= 0
                ? wounded
                : medicine / Economy.MedicinePerInfirmaryDay;

        HashSet<WarriorId> hungry = [.. queue.Skip(served).Select(e => e.Id)];
        HashSet<WarriorId> medicated =
            [.. queue.Where(e => e.RecoveryDaysRemaining > 0).Take(dosed).Select(e => e.Id)];
        medicated.ExceptWith(hungry);

        return new UpkeepReport(spent, food, water, medicine, hungry, medicated, paid, left);
    }

    /// <summary>The posts the purse does not reach (the balance trial's No. 28).</summary>
    /// <remarks>
    /// The posts are paid in full and in one fixed order, <see cref="StaffRole"/>'s own: the three teachers, the
    /// physician, the smith, the steward, the broker, the bard, the monk, the cook, the diviner. A post the purse
    /// cannot cover is passed over and a cheaper one behind it may still be paid; nobody is paid a part. The
    /// order the men were taken on in is not used, because a save does not keep it. A master of the house draws
    /// no wage and stays.
    /// </remarks>
    private List<StaffRole> UnpaidPosts(int purse, out int paid)
    {
        paid = 0;
        List<StaffRole> unpaid = [];

        foreach (StaffRole role in Staff.Hired.Where(role => !Staff.HeldByMaster(role)).Order())
        {
            int wage = StaffTuning.WageOf(role);
            if (paid + wage <= purse)
            {
                paid += wage;
            }
            else
            {
                unpaid.Add(role);
            }
        }

        return unpaid;
    }

    /// <summary>
    /// Is the term over in all but name: nobody can go out, and nobody can be brought back to it?
    /// </summary>
    /// <remarks>
    /// <para>All of these at once:</para>
    /// <list type="number">
    /// <item>the season is running and somebody is alive;</item>
    /// <item>nobody is fit to be sent out;</item>
    /// <item>one man's food and water for one day cannot be had: what the store is short of it is more than the
    /// gold left, counted at one gold a measure, the least the market ever asks;</item>
    /// <item>there is no charm to sell, in the store or on a living man;</item>
    /// <item>the last night is not waiting: the gate is shut, or nobody's wound is short enough to answer it.</item>
    /// </list>
    /// <para>
    /// Nothing else brings anything in without a man going out: a wounded man heals only on a day he eats, and
    /// nothing but charms can be sold back. Any single thing left keeps the doors open, until it is gone.
    /// A man a viewer sends is not waited for. The balance trial's No. 27 closes such a dojo.
    /// </para>
    /// </remarks>
    public bool Stranded
    {
        get
        {
            if (Season.Phase != SeasonPhase.Running
                || !Roster.Living.Any()
                || Roster.FitForCampaign.Any()
                || _charms.Values.Any(count => count > 0)
                || Roster.Living.Any(entry => entry.Warrior.Charms.Count > 0)
                || (Season.GateOpen && Roster.Living.Any(FinalNight.CanAnswerTheBell(this))))
            {
                return false;
            }

            DayRates rates = RatesFor(null);
            int food = Economy.FoodPrice <= 0 ? 0 : (int)Math.Ceiling(rates.FoodPer * rates.CookFactor);
            int water = Economy.WaterPrice <= 0 ? 0 : rates.WaterPer;
            int missing = Math.Max(0, food - Resources.Food) + Math.Max(0, water - Resources.Water);

            return missing > Resources.Gold;
        }
    }

    /// <summary>
    /// Today's encounter offer (GDD §10: one offer a day, take it or leave it).
    /// </summary>
    /// <remarks>
    /// Every read returns the same offer and nothing is stored: the generation is a pure function of
    /// the day and the seed. That is also why loading the save to change an offer you did not like
    /// does not work.
    /// </remarks>
    public EncounterOffer Offer => _offer ??= Province.RaidPending
        ? Encounters.Raid(Day, new SeededRandom(Seed + ((ulong)Day * 6_364_136_223_846_793_005UL)), Province.RaidSize)
        : OnItsGround(Encounters.Offer(Day, Seed));

    /// <summary>The posting with the ground it is fought on: the open field, but for a third of them under the trial.</summary>
    /// <remarks>A raid never comes through here: he is met in the yard. Nor does a contract, which is no posting.</remarks>
    private EncounterOffer OnItsGround(EncounterOffer posting) =>
        Trial.Has(TrialRules.BoardFields) && FieldDraw.Of(Seed, posting.Day) is var field && field != Combat.FieldFeature.Open
            ? posting with { Field = field }
            : posting;

    /// <summary>
    /// The jobs standing on the clerk's board today, the newest first.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The timed queue of docs/GDD.md §10: several jobs stand at once, each expiring on its own day, so
    /// the decision is not "take today's or lose it" but "which of these can I get to". Nothing about
    /// it is stored except <b>which postings were taken</b> — every job is still its posting day's own
    /// pure function of the seed, so a reload cannot reroll the board.
    /// </para>
    /// <para>
    /// A raid is the exception and stands <b>alone</b>: he is at the gate, and a board offering
    /// yesterday's patrol work beside him would be reading the day wrongly (see <see cref="UnderRaid"/>).
    /// </para>
    /// </remarks>
    public IReadOnlyList<EncounterOffer> Board => _board ??= BuildBoard();

    /// <summary>The last day this posting can be taken.</summary>
    public int ExpiryOf(EncounterOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        return UnderRaid ? Day : Encounters.ExpiryOf(offer.Day);
    }

    /// <summary>
    /// The share of its posting-day fee this posting pays today.
    /// </summary>
    /// <remarks>
    /// A standing job pays less the longer it has stood (docs/GDD.md §10): the queue is a board of work
    /// the dojo can still get to, not a larder to be filled and emptied once the roster is strong. A
    /// raid has no age — he is at the gate today — so it is always paid in full.
    /// </remarks>
    public double FeeScaleOf(EncounterOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        return UnderRaid ? 1 : Encounters.FeeScale(offer.Day, Day);
    }

    /// <summary>The gold this posting promises today, the standing job's lost fee counted in.</summary>
    public int PromisedRewardFor(EncounterOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);

        int full = Quartermaster.PromisedReward(new Combat.BattleSetup([], offer.Enemies));
        return (int)Math.Round(full * FeeScaleOf(offer));
    }

    /// <summary>What a beaten band leaves behind, beyond its fee.</summary>
    /// <remarks>
    /// Only a victory is looted: a party that withdrew or was routed left the field to the enemy, and
    /// the same rule the reward follows (GDD §10) applies to the stores it did not carry off.
    /// </remarks>
    public Resources SpoilsFor(
        Combat.BattleSetup setup,
        Combat.BattleOutcome outcome,
        EncounterOffer? offer = null)
    {
        ArgumentNullException.ThrowIfNull(setup);

        return outcome == Combat.BattleOutcome.PlayerVictory
            ? Spoils(setup.EnemySide.Count, offer)
            : Resources.Empty;
    }

    /// <summary>What this posting promises to leave behind, before it is taken.</summary>
    /// <remarks>
    /// A promise the board can print. The spoils are drawn from the <b>posting's own stream</b> rather
    /// than rolled when the fight ends, so what is shown on the card is what is paid — a board that
    /// advertised one thing and paid another would be worse than one that said nothing.
    /// </remarks>
    public Resources PromisedSpoilsFor(EncounterOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        return Spoils(offer.Enemies.Count, offer);
    }

    private Resources Spoils(int enemies, EncounterOffer? offer)
    {
        EconomyTuning economy = Quartermaster.Economy;
        double food = enemies * economy.VictoryFoodPerEnemy;
        double water = enemies * economy.VictoryWaterPerEnemy;

        // Without a swing every posting leaves the same two numbers, and a number that never changes
        // is not read twice. The draw is keyed to the posting's own day so the same card always
        // carries the same promise, however often it is looked at.
        if (economy.SpoilsSwing > 0 && offer is not null)
        {
            Rng.SeededRandom stream = new(Seed ^ SpoilsSalt ^ (ulong)offer.Day);
            food *= Swing(stream, economy.SpoilsSwing);
            water *= Swing(stream, economy.SpoilsSwing);
        }

        return new Resources(Food: (int)Math.Round(food), Water: (int)Math.Round(water));
    }

    /// <summary>A multiplier centred on 1, so the swing changes the mix without changing the mean.</summary>
    private static double Swing(Rng.SeededRandom stream, double swing) =>
        Math.Max(0, 1 + (swing * ((stream.NextDouble() * 2) - 1)));

    /// <summary>Separates the spoils' stream from the day's own.</summary>
    private const ulong SpoilsSalt = 0x5E01_15A1_7C0F_FEE1;

    /// <summary>Is this posting still on the board — not taken, not expired?</summary>
    public bool IsOnTheBoard(EncounterOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        return Board.Any(o => o.Day == offer.Day);
    }

    /// <summary>Strikes a posting off the board: the job has been taken and there is only one of it.</summary>
    internal void TakeOffer(EncounterOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);

        // A raid is not a posting: it carries the day's date only because he came today. Marking it
        // taken would strike the ordinary job posted the same day off tomorrow's board.
        if (!UnderRaid)
        {
            _takenOffers.Add(offer.Day);
        }

        _board = null;
    }

    /// <summary>The party that is out and whose books are not closed; <c>null</c> while everybody is home.</summary>
    /// <remarks>
    /// It is in the save so that closing the game does not take a fight back (docs/GDD.md §10). It decides nothing
    /// by itself: who loads the term fights it to its end.
    /// </remarks>
    public Departure? Departed { get; private set; }

    /// <summary>A party walks out of the gate. Save after it.</summary>
    public void Depart(Departure departure)
    {
        ArgumentNullException.ThrowIfNull(departure);
        Departed = departure;
    }

    /// <summary>The pull-out key was pressed at this second of the fight the party is out on. Save after it.</summary>
    public void PressedAway(double second)
    {
        if (Departed is Departure away)
        {
            Departed = away with { Presses = [.. away.Presses, second] };
        }
    }

    /// <summary>The books of the fight are closed, or it cannot be fought: nobody is out any more.</summary>
    public void ComeHome() => Departed = null;

    /// <summary>The postings already taken — the one thing about the board that is written down.</summary>
    public IReadOnlyCollection<int> TakenOffers => _takenOffers;

    private IReadOnlyList<EncounterOffer> BuildBoard()
    {
        if (UnderRaid)
        {
            return [Offer];
        }

        return [.. Encounters.Board(Day, Seed).Where(o => !_takenOffers.Contains(o.Day)).Select(OnItsGround)];
    }

    /// <summary>Is today's offer him at the gate rather than work on the road?</summary>
    /// <remarks>
    /// A raid cannot be declined the way an offer can: declining spends the day in the dojo, and a day
    /// spent in the dojo with his men in the yard is the sack (<see cref="SackHonorPenalty"/>). The
    /// screen has to be able to say which of the two today is.
    /// </remarks>
    public bool UnderRaid => Province.RaidPending;

    /// <summary>
    /// The candidates standing in the market today.
    /// </summary>
    /// <remarks>
    /// It is <b>frozen</b> within the day. Because the market's level tracks the roster's average,
    /// without freezing, buying one candidate would instantly change the remaining ones: the player
    /// would take a cheap one and reroll the list to get the candidate he wanted.
    /// </remarks>
    public IReadOnlyList<RecruitOffer> Recruits
    {
        get
        {
            if (_recruits is null)
            {
                Save.RecruitStallSnapshot terms = _stallTerms ??= DrawStallTerms();
                _recruits = Market.Stock(
                    Day,
                    Seed,
                    new MarketAnchor(terms.Stats, terms.CeilingScore),
                    Economy.RecruitPrice,
                    terms.ExtraCandidates,
                    terms.ClassedChance);
            }

            return _recruits;
        }
    }

    /// <summary>The terms today's stall was drawn on, for the save; null when it was not opened today.</summary>
    internal Save.RecruitStallSnapshot? RecruitStallTerms => _stallTerms;

    private Save.RecruitStallSnapshot DrawStallTerms()
    {
        MarketAnchor anchor = Market.AnchorFor(Roster);
        int extra = BrokerReach(StaffTuning.BrokerExtraCandidates);
        double classed = Market.Tuning.ClassedChance
            + (extra > 0
                ? Market.Tuning.ClassedChance * School.Efficiency(SchoolNodeId.Broker, Staff, StaffTuning)
                : 0);

        return new Save.RecruitStallSnapshot(anchor.Stats, anchor.CeilingScore, extra, classed);
    }

    /// <summary>Restores the terms today's stall was drawn on, coming from the save.</summary>
    internal void RestoreRecruitStall(Save.RecruitStallSnapshot? terms)
    {
        _stallTerms = terms;
        _recruits = null;
    }

    /// <summary>
    /// What the broker adds to the stall — candidates, never prices (GDD §10).
    /// </summary>
    /// <remarks>
    /// He is deliberately kept off the price side: the steward owns the expense column, and a broker
    /// who also discounted would make one building answer two questions. What he changes is <b>what is
    /// standing there</b> — a longer list, and a better chance of a man who already carries a class.
    /// </remarks>
    private int BrokerReach(int full) =>
        (int)Math.Round(full * School.Efficiency(SchoolNodeId.Broker, Staff, StaffTuning));

    /// <summary>The indices of the candidates bought from the stall today.</summary>
    /// <remarks>
    /// It empties when the day closes — tomorrow other candidates stand at the stall
    /// (<see cref="MarketTuning.RefreshDays"/>) and the old mark would block the wrong man.
    /// </remarks>
    public IReadOnlyCollection<int> HiredToday => _hiredToday;

    /// <summary>
    /// Buys the candidate at the stall.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Buying does not eat the day:</b> the market is open all day, and as long as the treasury and
    /// the stall allow it more than one warrior can be bought. What eats the day is going on an
    /// expedition or spending the day in the dojo — with a separate cap on the number of purchases, it
    /// would be impossible to replace two dead warriors on the same day.
    /// </para>
    /// <para>
    /// A bought candidate <b>goes on the record</b> and comes off the stall. Because the stall is frozen
    /// within the day (<see cref="Recruits"/>), without this record the same candidate could be sold
    /// endlessly: one person would turn into the whole roster. It cannot be left to the screen's mark —
    /// reloading the save and buying the same man again is the same door.
    /// </para>
    /// </remarks>
    /// <param name="index">The candidate's index within <see cref="Recruits"/>.</param>
    /// <param name="weapon">The weapon to equip; the default if not given.</param>
    /// <param name="armor">The armour to equip; the default if not given.</param>
    /// <returns>The roster entry if he was hired; <c>null</c> if he is not at the stall, was already bought, or there is not enough gold.</returns>
    public RosterEntry? HireRecruit(int index, Weapon? weapon = null, Armor? armor = null)
    {
        if (index < 0 || index >= Recruits.Count || _hiredToday.Contains(index))
        {
            Note(
                MoveKind.HireRecruit,
                false,
                MoveArg.Of("index", index),
                MoveArg.Of("weapon", weapon?.Name),
                MoveArg.Of("armor", armor?.Name));
            return null;
        }

        string candidate = Recruits[index].Name;
        RosterEntry? entry = Quartermaster.Hire(this, Recruits[index], weapon, armor);
        if (entry is not null)
        {
            _hiredToday.Add(index);
        }

        // The candidate's name and the id he was given are notes rather than arguments: a replay hires
        // by index off the same regenerated stall, and the name is what makes the line readable — and
        // what proves the stall regenerated the way it did the first time.
        Note(
            MoveKind.HireRecruit,
            entry is not null,
            MoveArg.Of("index", index),
            MoveArg.Of("weapon", weapon?.Name),
            MoveArg.Of("armor", armor?.Name),
            MoveArg.Of("candidate", candidate),
            MoveArg.Of("warrior", entry?.Id.Value));

        return entry;
    }

    /// <summary>The contract posted on the board today; <c>null</c> if there is none.</summary>
    /// <remarks>
    /// Like the offer it is fixed within the day and not stored: the same day and the same seed always
    /// give the same contract. A contract <b>does not replace the daily offer</b>, it stands beside it —
    /// the day still takes one job, and which job you do is the decision.
    /// </remarks>
    public BountyContract? Bounty
    {
        get
        {
            if (!_bountyRead)
            {
                BountyContract? posted = Bounties.Posted(Day, Seed, Economy);
                _bounty = posted?.PostedDay == ClaimedBountyDay ? null : posted;
                _bountyRead = true;
            }

            return _bounty;
        }
    }

    /// <summary>Accepts today's contract — a promise is given.</summary>
    /// <remarks>
    /// Accepting does <b>not</b> eat the day: a contract can be accepted and another job done the same
    /// day. What it does eat is time — if you do not come back by the last day the roster loses honour
    /// (<see cref="BountyContract.BrokenHonorPenalty"/>).
    /// </remarks>
    /// <returns>The contract if it could be accepted, <c>null</c> if not.</returns>
    public BountyContract? AcceptBounty()
    {
        if (Bounty is not BountyContract open || AcceptedBountyDay is not null)
        {
            Note(MoveKind.AcceptBounty, false);
            return null;
        }

        AcceptedBountyDay = open.PostedDay;
        Note(
            MoveKind.AcceptBounty,
            true,
            MoveArg.Of("posted", open.PostedDay),
            MoveArg.Of("target", open.Target.Name),
            MoveArg.Of("reward", open.Reward));
        return open;
    }

    /// <summary>The head was taken: the promise closes and the contract comes off the board.</summary>
    internal void CloseBounty(int postedDay)
    {
        Season.RecordHead();

        // A contract is always filed <b>for</b> a settlement: that is how a village changes hands
        // (GDD §10). Which one is decided by the province rather than by the contract — the work
        // already begun, then the village he is pressing — because a village drawn at random per
        // contract made the thresholds unreachable (see <see cref="Province.ContractTarget"/>).
        if (Bounty is BountyContract filed)
        {
            Standing.Filed(filed.Party, Day);
            ApplySchool();
        }

        if (Province.ContractTarget is Settlement village)
        {
            LastGift = Province.FileContract(village.Index, Day);
            if (LastGift is SettlementGift gift)
            {
                ReceiveGift(gift);
            }
        }

        AcceptedBountyDay = null;
        ClaimedBountyDay = postedDay;
        _bounty = null;
        _bountyRead = false;
    }

    /// <summary>Restores the promise coming from the save.</summary>
    /// <remarks>
    /// The contract itself is not written to the save, it is recomputed from the day and the seed; the
    /// only thing written is whether a promise was given. Otherwise the player could escape his promise
    /// by reloading the save.
    /// </remarks>
    internal void RestoreBounty(int? acceptedDay, int? claimedDay)
    {
        AcceptedBountyDay = acceptedDay;
        ClaimedBountyDay = claimedDay;
        _bounty = null;
        _bountyRead = false;
    }

    /// <summary>
    /// Declines the offer: the day passes in the dojo.
    /// </summary>
    /// <remarks>
    /// There is <b>no</b> counterpart for accepting here: setting up the fight is the expedition layer's
    /// job (<see cref="Expedition"/>), and closing the day is again <see cref="AdvanceDay"/>. Merged
    /// into a single call, the core would be coupled to the combat resolver.
    /// </remarks>
    public DayReport Decline()
    {
        // Written down before the day closes, so the journal reads in the order the player acted:
        // first the job turned down, then the day it cost.
        Note(
            MoveKind.Decline,
            true,
            MoveArg.Of("closesDay", true),
            MoveArg.Of("posted", Offer.Day));
        ClosingMove = MoveKind.Decline;
        return AdvanceDay();
    }

    /// <summary>
    /// Buys a facility from the school.
    /// </summary>
    /// <remarks>
    /// A facility's price is <b>up front</b> and it is not sold back: the school is a permanent
    /// investment, and if it could be undone the player would rearrange the tree before every
    /// expedition. A node whose turn has not come or that cannot be paid for is not bought; the treasury does not go negative.
    /// </remarks>
    /// <returns><c>true</c> if it was bought.</returns>
    public bool BuySchoolNode(SchoolNodeId id)
    {
        SchoolNode node = SchoolTree.Find(id);
        int cost = School.PriceOf(node);
        if (School.Has(id) || School.IsBuilding(id) || cost > Resources.Gold || !School.Begin(id))
        {
            Note(MoveKind.BuySchoolNode, false, MoveArg.Of("node", id));
            return false;
        }

        Resources = Resources with { Gold = Resources.Gold - cost };
        ApplySchool();
        Note(
            MoveKind.BuySchoolNode,
            true,
            MoveArg.Of("node", id),
            MoveArg.Of("cost", cost),
            MoveArg.Of("days", node.BuildDays));
        return true;
    }

    /// <summary>
    /// Holds the day's tribunal: the standing man is answered, and the next dishonoured man is called.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The stream is built from the seed and the day rather than carried: a verdict must be the same
    /// verdict when the save is opened again, and a carried stream would let a reload reroll it — the
    /// same door the offer and the market close.
    /// </para>
    /// <para>
    /// A warrior condemned here dies <b>through the roster</b>, like every other death, so permadeath,
    /// the name going back into the pool and the closing screen's count all keep working.
    /// </para>
    /// </remarks>
    private TribunalVerdict? HoldTribunal()
    {
        // A man who fell in today's fight is off the books before the tribunal sits: otherwise the day's
        // report would read a verdict over a corpse.
        foreach (RosterEntry entry in Roster.Entries)
        {
            if (!entry.Warrior.IsAlive || entry.Released)
            {
                Tribunal.Forget(entry.Id);
            }
        }

        TribunalVerdict? verdict = Tribunal.Close(Day, new Rng.SeededRandom(TribunalSeed()));

        if (verdict is not null)
        {
            if (verdict.Outcome == Domina.Core.Honor.SeppukuOutcome.Seppuku)
            {
                Roster.Kill(verdict.Warrior);
                Tribunal.Forget(verdict.Warrior);
            }
            else if (Roster.Find(verdict.Warrior) is RosterEntry pardoned)
            {
                // A pardon is not an acquittal: he gets up in debt, a little above the threshold.
                pardoned.Warrior.Honor = HonorScale.Clamp(Tribunal.Tuning.PardonedHonor);
            }
        }

        foreach (RosterEntry entry in Roster.Living)
        {
            Tribunal.Summon(entry.Warrior, Day);
        }

        // The man called today is answered tomorrow: the day in between is the crowd's.
        Tribunal.CallNext(Day);

        return verdict;
    }

    /// <summary>The tribunal's stream for today — a function of the seed and the day, never carried.</summary>
    private ulong TribunalSeed()
    {
        ulong x = Seed ^ ((ulong)Day * 0xD1B54A32D192ED03);
        x ^= x >> 29;
        x *= 0x94D049BB133111EB;
        x ^= x >> 32;
        return x;
    }

    /// <summary>
    /// Files a fight for the season: the week's tick is answered and the books are written.
    /// </summary>
    /// <remarks>
    /// It is the <b>expedition layer</b> that calls this, not the resolver: what answers the compulsory
    /// week is a fight the dojo actually took the field for, and a fight simulated for measurement with
    /// no dojo behind it must not write a season it is not part of.
    /// </remarks>
    internal void RecordFight(bool victory, int dead, bool answersRaid = true)
    {
        Season.RecordFight(Day, victory, dead);

        // A raid that was met is over whichever way it went: he came, the school stood in its own yard,
        // and the bound that brought him is spent. Losing costs the fight's own price — the dead, the
        // wounded — not a second sacking on top of it. Only the day's own posting meets him: a party
        // that went out after a bounty left the gate open, and the evening's sack still comes.
        if (answersRaid && Province.RaidPending)
        {
            Province.RaidSettled();
        }

        // Hitting his men on the road is the other half of the map's tempo: it eases the settlement he
        // is pressing, puts his next move back, and spends the bound that keeps him off the dojo's own
        // gate (GDD §10). Only a win counts — he is not held back by a school he beat.
        if (victory)
        {
            Province.Answer(Day);
        }
    }

    /// <summary>
    /// The gold a finished fight pays, with the settlements that speak for the dojo counted in.
    /// </summary>
    /// <remarks>
    /// The single gate for the reward, so the map's share cannot be applied twice or missed in one of
    /// the two settle paths. A held settlement pays nothing itself: what it gives is the rival's own
    /// work, offered to the player at his rates.
    /// </remarks>
    public int RewardFor(Combat.BattleSetup setup, Combat.BattleOutcome outcome, EncounterOffer? taken = null)
    {
        int reward = Province.Sweeten(Quartermaster.RewardFor(setup, outcome));

        // A job left standing pays its posting-day fee less what the waiting cost it (FeeScaleOf).
        if (taken is not null)
        {
            reward = (int)Math.Round(reward * FeeScaleOf(taken));
        }


        // The clerk's office owns the queue, so its standing is what the work is worth — the map's
        // share is the rival's trade, this is the file the lord reads on his return.
        // The crowd colours the fee of the fight on the books, and only if somebody watched it.
        return (int)Math.Round(reward * Standing.ClerkReward * _crowdOnTheBooks.RewardMultiplier);
    }

    /// <summary>
    /// Sends a party a gift. Each one is worth less than the last.
    /// </summary>
    /// <returns><c>true</c> if it was sent.</returns>
    public bool SendGift(Patron patron)
    {
        int price = Standing.Tuning.GiftPrice;
        if (Resources.Gold < price)
        {
            Note(MoveKind.SendGift, false, MoveArg.Of("patron", patron));
            return false;
        }

        Resources = Resources with { Gold = Resources.Gold - price };
        Standing.Gift(patron);
        ApplySchool();
        Note(
            MoveKind.SendGift,
            true,
            MoveArg.Of("patron", patron),
            MoveArg.Of("cost", price));
        return true;
    }

    /// <summary>
    /// Ends the warrior's term — he walks out free and is counted on the closing screen.
    /// </summary>
    /// <remarks>
    /// The one release the day loop refuses is a man in the infirmary: sending a wounded man out of the
    /// gate to save his upkeep is exactly the move the fiction cannot carry, and it is the same door the
    /// hungry-day rule closes. He can be released the day he is on his feet again.
    /// </remarks>
    /// <returns><c>true</c> if he walked out.</returns>
    public bool Release(WarriorId id)
    {
        RosterEntry? entry = Roster.Find(id);
        if (entry is null || entry.RecoveryDaysRemaining > 0 || !Roster.Release(id))
        {
            Note(MoveKind.Release, false, MoveArg.Of("warrior", id.Value));
            return false;
        }

        // The charms are the dojo's, not his: they come off at the gate and go back into the store.
        ReturnCharms(entry.Warrior.StripCharms());

        // A man who has walked out of the gate is not tried the next morning.
        Tribunal.Forget(id);
        Note(
            MoveKind.Release,
            true,
            MoveArg.Of("warrior", id.Value),
            MoveArg.Of("name", entry.Name),
            MoveArg.Of("victories", entry.Victories));
        return true;
    }

    /// <summary>The closing screen's figures — what the season did (docs/GDD.md §10).</summary>
    /// <remarks>
    /// The freed are counted from <b>both</b> ends: those released while the season ran, and everyone
    /// still standing when it ended, whose term the season outlived. A run that closes early frees the
    /// second group too — the men are out of the dojo either way, and the ending that pretended
    /// otherwise would be punishing the player for the day the run stopped.
    /// </remarks>
    public SeasonSummary Summarise() => new(
        Season.Phase,
        Math.Min(Day, Season.Tuning.Days),
        Season.Battles,
        Season.Victories,
        Season.HeadsTaken,
        Season.MissedWeeks,
        [.. Roster.Entries.Where(e => !e.Warrior.IsAlive).Select(e => e.Name)],
        [.. Roster.Released.Concat(Roster.Living).Select(e => e.Name)],
        Province.YourHoldings,
        Province.HisHoldings,
        Sacks);

    /// <summary>
    /// How many men the dojo can house — the master's six plus whatever the quarters branch added.
    /// </summary>
    /// <remarks>
    /// The ceiling counts the <b>living</b>: the dead keep their record and the released have walked
    /// out, and neither of them sleeps here.
    /// </remarks>
    public int Capacity => Tuning.RosterCapacity;

    /// <summary>Is there a bed free today?</summary>
    public bool HasRoomForAnother => Roster.Living.Count() < Capacity;

    /// <summary>The day a feast was last called; <c>null</c> if the dojo has never held one.</summary>
    public int? LastFeastDay { get; private set; }

    /// <summary>Can a feast be called today — is there sake, and has the cooldown passed?</summary>
    public bool CanFeast =>
        Roster.Living.Any()
        && Resources.Sake >= FeastSake
        && (LastFeastDay is not int last || Day - last >= Tuning.Morale.FeastCooldownDays);

    /// <summary>The sake a feast would drink today.</summary>
    public int FeastSake => Roster.Living.Count() * Math.Max(0, Tuning.Morale.SakePerWarrior);

    /// <summary>
    /// Calls a feast: the sake goes, the whole roster's spirits come up.
    /// </summary>
    /// <remarks>
    /// This is Open Decision #14's whole point (closed 2026-09-10). Sake is not eaten day by day like
    /// food — it sits in the store until the player decides the roster needs a night, which makes it
    /// the one lever he has over morale that is not "win a fight". The cooldown is what keeps it a
    /// decision instead of a standing order.
    /// </remarks>
    /// <returns><c>true</c> if the feast was held.</returns>
    public bool Feast()
    {
        if (!CanFeast)
        {
            Note(MoveKind.Feast, false);
            return false;
        }

        int poured = FeastSake;
        Resources = Resources with { Sake = Resources.Sake - poured };
        LastFeastDay = Day;

        foreach (RosterEntry entry in Roster.Living)
        {
            MoraleLedger.Raise(entry.Warrior, Tuning.Morale.FeastGain);
        }

        Note(MoveKind.Feast, true, MoveArg.Of("poured", poured));
        return true;
    }

    /// <summary>Buys sake from the market — the day's bill never buys it by itself.</summary>
    /// <returns>How many measures were actually bought.</returns>
    public int BuySake(int measures)
    {
        if (measures <= 0 || Economy.SakePrice <= 0)
        {
            Note(MoveKind.BuySake, false, MoveArg.Of("measures", measures));
            return 0;
        }

        int affordable = Math.Min(measures, Resources.Gold / Economy.SakePrice);
        if (affordable <= 0)
        {
            Note(MoveKind.BuySake, false, MoveArg.Of("measures", measures));
            return 0;
        }

        Resources = Resources with
        {
            Gold = Resources.Gold - (affordable * Economy.SakePrice),
            Sake = Resources.Sake + affordable,
        };

        // What was asked for and what was afforded are both written down: the gap between them is the
        // day the purse said no, and that is the interesting half of a sake purchase.
        Note(
            MoveKind.BuySake,
            true,
            MoveArg.Of("measures", measures),
            MoveArg.Of("bought", affordable),
            MoveArg.Of("cost", affordable * Economy.SakePrice));

        return affordable;
    }

    /// <summary>
    /// The day's quiet movement of morale: the bard, the rest, and the hungry.
    /// </summary>
    /// <remarks>
    /// A hungry day is the only one of the three that Will brakes — the others are gains, and a
    /// stubborn man is not more cheerful, only harder to break (docs/GDD.md §3).
    /// </remarks>
    private void SettleMorale(RosterEntry entry, bool fed)
    {
        MoraleTuning morale = Tuning.Morale;

        // The day's own pull first: a victory's high and a defeat's hole both fade, so neither becomes a
        // permanent stat (the same shape as honour's decay).
        MoraleLedger.Drift(entry.Warrior, morale);

        if (!fed)
        {
            MoraleLedger.Lower(entry.Warrior, morale.HungerLoss, morale);
            return;
        }

        // A quiet day settles a man back toward the middle; it never lifts him above it. What is above
        // has to be bought — a victory, a feast, or the bard.
        MoraleLedger.Settle(entry.Warrior, morale.RestGain);

        if (School.Has(SchoolNodeId.BardHall))
        {
            MoraleLedger.Raise(
                entry.Warrior,
                morale.BardGain * School.Efficiency(SchoolNodeId.BardHall, Staff, StaffTuning));
        }
    }

    /// <summary>How deep the dojo can read an offer today (docs/GDD.md §10).</summary>
    /// <remarks>
    /// The hut alone reads who is out there; the diviner in it reads the numbers as well. It is the one
    /// place the half-efficiency rule is written as two <b>kinds</b> of answer rather than as a share:
    /// half a stat block is not a weaker reading, it is a wrong one.
    /// </remarks>
    public ReadingDepth ReadingDepth => !School.Has(SchoolNodeId.DivinerHut)
        ? ReadingDepth.None
        : Staff.Has(StaffRole.Diviner) ? ReadingDepth.Full : ReadingDepth.Partial;

    /// <summary>What the hut says about today's newest posting.</summary>
    public OfferReading Reading => ReadingOf(Board.Count > 0 ? Board[0] : Offer);

    /// <summary>What the hut says about one posting on the board.</summary>
    /// <remarks>
    /// The hut reads whatever the player is looking at: with several jobs standing at once, a reading
    /// tied to one of them would be the screen choosing which job is worth studying.
    /// </remarks>
    public OfferReading ReadingOf(EncounterOffer offer) => Divination.Read(offer, ReadingDepth);

    /// <summary>The gift the last settlement to come over gave; <c>null</c> if none has.</summary>
    public SettlementGift? LastGift { get; private set; }

    /// <summary>How many times he was left standing in the yard.</summary>
    /// <remarks>
    /// Counted because the closing screen has to be able to say it: a season can be lost on the map
    /// without a single bout going badly, and a run that ends with an emptied store and nothing in the
    /// fight record is otherwise unreadable.
    /// </remarks>
    public int Sacks { get; private set; }

    /// <summary>What a settlement hands over on the day it comes over.</summary>
    /// <remarks>
    /// One thing, once. The word — the name of his next target — is the only one that is not a store:
    /// it buys a turn of sight instead, which is worth more to a player who is behind than another
    /// bundle of rice would be.
    /// </remarks>
    private void ReceiveGift(SettlementGift gift) => Resources = gift switch
    {
        SettlementGift.Rice => Resources with { Food = Resources.Food + 10 },
        SettlementGift.Medicine => Resources with { Medicine = Resources.Medicine + 3 },
        SettlementGift.Sake => Resources with { Sake = Resources.Sake + 4 },
        _ => Resources,
    };

    /// <summary>
    /// What it costs to let him into the yard unanswered.
    /// </summary>
    /// <remarks>
    /// A raid cannot simply be declined the way an offer can — he is at the gate, not on the road. A
    /// dojo that spends that day on anything else wakes to an emptied store and a name worth less: the
    /// price is written to the <b>whole</b> roster's honour, because the province saw the whole school
    /// stand aside.
    /// </remarks>
    private SackReport Sack()
    {
        int gold = Resources.Gold / 3;
        int food = Resources.Food / 3;
        Resources = Resources with { Gold = Resources.Gold - gold, Food = Resources.Food - food };

        foreach (RosterEntry entry in Roster.Living)
        {
            entry.Warrior.Honor = Model.HonorScale.Clamp(entry.Warrior.Honor - SackHonorPenalty);
        }

        Province.RaidSettled();
        Sacks++;
        return new SackReport(gold, food);
    }

    /// <summary>The honour a sacked dojo loses, per warrior.</summary>
    /// <remarks>
    /// Deliberately heavier than a missed week's 5: a week with no fight filed is a school that did
    /// nothing, a sack is a school that was seen doing nothing while its own gate was forced.
    /// </remarks>
    public const double SackHonorPenalty = 10;

    /// <summary>The charms in the dojo's store, kind by kind.</summary>
    /// <remarks>
    /// A charm on a warrior is <b>not</b> here: a fitted charm belongs to the man until it is taken off
    /// him. Splitting the two is what makes the store's count mean "what I can fit today" rather than
    /// "what I own", which is the number the screen has to show.
    /// </remarks>
    public IReadOnlyDictionary<OmamoriKind, int> CharmStore => _charms;

    /// <summary>How many charms one warrior may wear today (docs/GDD.md §10).</summary>
    /// <remarks>
    /// Zero without the shrine: the omamori is the temple's supply, so a dojo that never builds one
    /// never sees the system. The monk opens the second slot.
    /// </remarks>
    public int OmamoriSlots => StaffTuning.OmamoriSlots(
        School.Has(SchoolNodeId.Shrine),
        Staff.Has(StaffRole.Monk));

    /// <summary>Buys a charm from the temple. It needs the shrine standing and the gold.</summary>
    /// <returns><c>true</c> if the charm went into the store.</returns>
    public bool BuyCharm(OmamoriKind kind)
    {
        int price = PriceOf(kind);
        if (!School.Has(SchoolNodeId.Shrine) || Resources.Gold < price)
        {
            Note(MoveKind.BuyCharm, false, MoveArg.Of("charm", kind));
            return false;
        }

        Resources = Resources with { Gold = Resources.Gold - price };
        _charms[kind] = _charms.GetValueOrDefault(kind) + 1;
        Note(
            MoveKind.BuyCharm,
            true,
            MoveArg.Of("charm", kind),
            MoveArg.Of("cost", price),
            MoveArg.Of("inStore", _charms[kind]));
        return true;
    }

    /// <summary>
    /// Sells a charm back to the temple, at a share of its price.
    /// </summary>
    /// <remarks>
    /// Only a charm sitting in the store can be sold — one hanging on a warrior has to be taken off
    /// him first. It is one click more, and it is the click that stops a bad week stripping the roster
    /// by accident.
    /// </remarks>
    /// <returns>The gold that came back; 0 if there was nothing to sell.</returns>
    public int SellCharm(OmamoriKind kind)
    {
        if (_charms.GetValueOrDefault(kind) <= 0)
        {
            Note(MoveKind.SellCharm, false, MoveArg.Of("charm", kind));
            return 0;
        }

        Take(kind);
        int gold = (int)Math.Floor(PriceOf(kind) * Math.Clamp(StaffTuning.OmamoriResaleShare, 0, 1));
        Resources = Resources with { Gold = Resources.Gold + gold };
        Note(
            MoveKind.SellCharm,
            true,
            MoveArg.Of("charm", kind),
            MoveArg.Of("paid", gold));
        return gold;
    }

    /// <summary>Hangs a charm from the store on a living warrior, if he has a slot left.</summary>
    public bool FitCharm(WarriorId id, OmamoriKind kind)
    {
        RosterEntry? entry = Roster.Find(id);
        if (entry is null
            || !entry.Warrior.IsAlive
            || entry.Released
            || entry.Warrior.Charms.Count >= OmamoriSlots
            || _charms.GetValueOrDefault(kind) <= 0)
        {
            Note(
                MoveKind.FitCharm,
                false,
                MoveArg.Of("warrior", id.Value),
                MoveArg.Of("charm", kind));
            return false;
        }

        Take(kind);
        entry.Warrior.Wear(kind);
        Note(
            MoveKind.FitCharm,
            true,
            MoveArg.Of("warrior", id.Value),
            MoveArg.Of("charm", kind),
            MoveArg.Of("name", entry.Name),
            MoveArg.Of("worn", entry.Warrior.Charms.Count));
        return true;
    }

    /// <summary>Takes a charm off a warrior and puts it back in the store.</summary>
    public bool UnfitCharm(WarriorId id, OmamoriKind kind)
    {
        RosterEntry? entry = Roster.Find(id);
        if (entry is null || !entry.Warrior.Remove(kind))
        {
            Note(
                MoveKind.UnfitCharm,
                false,
                MoveArg.Of("warrior", id.Value),
                MoveArg.Of("charm", kind));
            return false;
        }

        _charms[kind] = _charms.GetValueOrDefault(kind) + 1;
        Note(
            MoveKind.UnfitCharm,
            true,
            MoveArg.Of("warrior", id.Value),
            MoveArg.Of("charm", kind),
            MoveArg.Of("name", entry.Name));
        return true;
    }

    /// <summary>Puts charms back into the store — a released man's, or a dead man's brought home.</summary>
    internal void ReturnCharms(IEnumerable<OmamoriKind> charms)
    {
        foreach (OmamoriKind kind in charms)
        {
            _charms[kind] = _charms.GetValueOrDefault(kind) + 1;
        }
    }

    /// <summary>Restores the store coming from the save.</summary>
    internal void RestoreCharms(IEnumerable<KeyValuePair<OmamoriKind, int>> store)
    {
        _charms.Clear();
        foreach ((OmamoriKind kind, int count) in store)
        {
            if (count > 0)
            {
                _charms[kind] = count;
            }
        }
    }

    /// <summary>What the temple asks for this charm today.</summary>
    public int PriceOf(OmamoriKind kind) => Math.Max(
        1,
        (int)Math.Round(Omamori.Find(kind).Price * Math.Max(0, Economy.CharmPriceFactor)));

    private void Take(OmamoriKind kind)
    {
        int left = _charms.GetValueOrDefault(kind) - 1;
        if (left > 0)
        {
            _charms[kind] = left;
        }
        else
        {
            _charms.Remove(kind);
        }
    }

    /// <summary>
    /// Fills a post. The building must be standing; the wage starts the next time the day closes.
    /// </summary>
    /// <remarks>
    /// Hiring costs no gold up front — the price of staff is the <b>wage</b>, and a joining fee would
    /// only blunt the one gear the economy has: letting someone go on a bad day (GDD §10).
    /// </remarks>
    /// <returns><c>true</c> if the post was taken.</returns>
    public bool Hire(StaffRole role)
    {
        if (!School.HasPostFor(role) || !Staff.Add(role))
        {
            Note(MoveKind.HireStaff, false, MoveArg.Of("role", role));
            return false;
        }

        _staffHiredToday.Add(role);
        ApplySchool();
        Note(MoveKind.HireStaff, true, MoveArg.Of("role", role));
        return true;
    }

    /// <summary>The paid posts filled today; one let go the same day still owes the day's wage.</summary>
    public IReadOnlyCollection<StaffRole> StaffHiredToday => _staffHiredToday;

    /// <summary>Restores the posts filled today, coming from the save.</summary>
    internal void RestoreStaffHiredToday(IEnumerable<StaffRole>? roles)
    {
        _staffHiredToday.Clear();
        foreach (StaffRole role in roles ?? [])
        {
            _staffHiredToday.Add(role);
        }
    }

    /// <summary>
    /// Puts a master of the house into a post. He draws no wage (docs/GDD.md §10).
    /// </summary>
    /// <remarks>
    /// The three barred roles refuse him outright — a physician, a cook and a diviner are trades, not
    /// things a swordsman picks up — and that bar is what keeps wages a real pressure: if free
    /// retirees could fill every building, no building would ever stand empty. One man holds one post for
    /// the same reason: a single retiree in five of them was that same free school.
    /// </remarks>
    /// <returns><c>true</c> if he took the post.</returns>
    public bool Appoint(WarriorId id, StaffRole role)
    {
        RosterEntry? entry = Roster.Find(id);
        if (entry is null
            || !entry.Retired
            || !entry.Warrior.IsAlive
            || !School.HasPostFor(role)
            || !StaffTuning.MasterMayHold(role)
            || Staff.PostOf(id) is not null
            || !Staff.Add(role, id))
        {
            Note(
                MoveKind.AppointStaff,
                false,
                MoveArg.Of("warrior", id.Value),
                MoveArg.Of("role", role));
            return false;
        }

        ApplySchool();
        Note(
            MoveKind.AppointStaff,
            true,
            MoveArg.Of("warrior", id.Value),
            MoveArg.Of("role", role),
            MoveArg.Of("name", entry.Name));
        return true;
    }

    /// <summary>
    /// Takes a warrior off the field for good: he becomes a master of the house.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The gate is what GDD §10 names — a man with many victories behind him, or one the field has
    /// already taken a limb from. Both are the same statement said twice: retirement is what a career
    /// ends in, not a way to dodge a bad week.
    /// </para>
    /// <para>
    /// It is irreversible, like every other way off the roster. What the dojo gets back is a man who
    /// eats nothing, draws no wage and can hold a post; what it loses is a sword.
    /// </para>
    /// </remarks>
    /// <returns><c>true</c> if he retired.</returns>
    public bool Retire(WarriorId id)
    {
        RosterEntry? entry = Roster.Find(id);
        if (entry is null || !CanRetire(entry) || !Roster.Retire(id))
        {
            Note(MoveKind.Retire, false, MoveArg.Of("warrior", id.Value));
            return false;
        }

        // The charms are the dojo's and he is not going to the field again.
        ReturnCharms(entry.Warrior.StripCharms());
        Tribunal.Forget(id);
        Note(
            MoveKind.Retire,
            true,
            MoveArg.Of("warrior", id.Value),
            MoveArg.Of("name", entry.Name),
            MoveArg.Of("victories", entry.Victories));
        return true;
    }

    /// <summary>Has he earned the right to leave the field?</summary>
    public bool CanRetire(RosterEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        return entry.Warrior.IsAlive
            && !entry.Released
            && !entry.Retired
            && (entry.Victories >= Tuning.VictoriesForRetirement
                || entry.Warrior.Disabilities.Count > 0);
    }

    /// <summary>Lets the person go. The building stays and drops to half efficiency.</summary>
    public bool Dismiss(StaffRole role)
    {
        // The wage is charged on the posts held when the day closes. A man hired and let go inside one
        // day would otherwise lend his discount for nothing, so he is paid for the day as he leaves.
        bool owesTheDay = _staffHiredToday.Contains(role)
            && Staff.Posts.TryGetValue(role, out Model.WarriorId? master)
            && master is null;

        if (!Staff.Remove(role))
        {
            Note(MoveKind.DismissStaff, false, MoveArg.Of("role", role));
            return false;
        }

        if (owesTheDay)
        {
            _staffHiredToday.Remove(role);
            Resources = Resources with
            {
                Gold = Math.Max(0, Resources.Gold - StaffTuning.WageOf(role)),
            };
        }

        ApplySchool();
        Note(MoveKind.DismissStaff, true, MoveArg.Of("role", role));
        return true;
    }

    /// <summary>
    /// Trains a warrior into a class — the hall must be standing and his body must allow it.
    /// </summary>
    /// <remarks>
    /// The facility is the price (GDD §10): the hall is what was bought, so the training itself costs
    /// no further gold. A class is <b>not</b> final the way a path is — losing an arm closes some of
    /// them and reopens the choice, which is why this refuses only a warrior who already has a class he
    /// can still practise.
    /// </remarks>
    /// <returns><c>true</c> if he could be trained into it.</returns>
    public bool TrainClass(WarriorId id, WarriorClass klass)
    {
        RosterEntry? entry = Roster.Find(id);
        if (entry is null
            || klass == WarriorClass.None
            || !entry.Warrior.IsAlive
            || !School.UnlockedClasses().Contains(klass)
            || !ClassAptitude.IsPossibleFor(klass, entry.Warrior.Disabilities))
        {
            Note(
                MoveKind.TrainClass,
                false,
                MoveArg.Of("warrior", id.Value),
                MoveArg.Of("class", klass));
            return false;
        }

        // A class he can still practise is not re-chosen; one his body has closed is.
        if (entry.Warrior.Class != WarriorClass.None
            && ClassAptitude.IsPossibleFor(entry.Warrior.Class, entry.Warrior.Disabilities))
        {
            Note(
                MoveKind.TrainClass,
                false,
                MoveArg.Of("warrior", id.Value),
                MoveArg.Of("class", klass),
                MoveArg.Of("had", entry.Warrior.Class));
            return false;
        }

        WarriorClass before = entry.Warrior.Class;
        entry.Warrior.Class = klass;
        Note(
            MoveKind.TrainClass,
            true,
            MoveArg.Of("warrior", id.Value),
            MoveArg.Of("class", klass),
            MoveArg.Of("name", entry.Name),
            MoveArg.Of("had", before));
        return true;
    }

    /// <summary>
    /// Chooses the warrior's path — once, with no way back.
    /// </summary>
    /// <remarks>
    /// What unlocks it is training days (<see cref="TrainingTuning.PathTrainingDays"/>): a path should
    /// be something <b>earned by working</b>, not something bought.
    /// </remarks>
    /// <returns><c>true</c> if it could be chosen.</returns>
    public bool ChoosePath(WarriorId id, WarriorPath path)
    {
        RosterEntry? entry = Roster.Find(id);
        if (entry is null
            || path == WarriorPath.None
            || !entry.Warrior.IsAlive
            || entry.Warrior.Path != WarriorPath.None
            || entry.TrainingDays < Tuning.Training.PathTrainingDays)
        {
            Note(
                MoveKind.ChoosePath,
                false,
                MoveArg.Of("warrior", id.Value),
                MoveArg.Of("path", path));
            return false;
        }

        entry.Warrior.Path = path;
        Note(
            MoveKind.ChoosePath,
            true,
            MoveArg.Of("warrior", id.Value),
            MoveArg.Of("path", path),
            MoveArg.Of("name", entry.Name),
            MoveArg.Of("trainingDays", entry.TrainingDays));
        return true;
    }

    /// <summary>
    /// Puts a warrior on the training ground, with a drill if one is named.
    /// </summary>
    /// <remarks>
    /// <see cref="RosterEntry.Train"/> does the work and is still the place the rule lives; this is the
    /// way in that goes <b>through the dojo</b>, so the decision is written into the journal. Which
    /// drill a man spent his days on decides what he is worth by the season's end, so a journal that
    /// skipped it would replay a different warrior under the same name.
    /// </remarks>
    /// <param name="id">Whose day it is.</param>
    /// <param name="drill">The drill to set; the one he is already on continues if nothing is named.</param>
    /// <returns><c>true</c> if he went to the ground — a man in the infirmary does not.</returns>
    public bool SetDrill(WarriorId id, Drill? drill = null)
    {
        RosterEntry? entry = Roster.Find(id);
        bool ok = entry?.Train(drill) ?? false;

        Note(
            MoveKind.SetDrill,
            ok,
            MoveArg.Of("warrior", id.Value),
            MoveArg.Of("drill", drill),
            MoveArg.Of("name", entry?.Name),
            MoveArg.Of("onDrill", entry is null ? null : entry.Drill.ToString()));

        return ok;
    }

    /// <summary>
    /// Gives a warrior a new name.
    /// </summary>
    /// <remarks>
    /// <see cref="Roster.Rename"/> holds the rule — a living warrior's name is his alone (GDD §6) —
    /// and this is the way in that goes <b>through the dojo</b>, so the choice reaches the journal.
    /// Naming the men is one of the few marks the player leaves on a roster the market dealt him, and
    /// a replay that skipped it would walk the run with strangers in it.
    /// </remarks>
    /// <param name="id">Whose name is changing.</param>
    /// <param name="name">The new name.</param>
    /// <param name="viewers">Is it a viewer's name, taken from the live chat?</param>
    /// <returns><c>true</c> if he was renamed; <c>false</c> if he is not on the roster or the name is taken.</returns>
    public bool RenameWarrior(WarriorId id, string name, bool viewers = false)
    {
        RosterEntry? entry = Roster.Find(id);
        string? before = entry?.Name;

        bool ok = false;
        if (entry is not null && !string.IsNullOrWhiteSpace(name))
        {
            bool taken = !string.Equals(entry.Name, name, StringComparison.OrdinalIgnoreCase)
                && Roster.IsNameTaken(name);

            if (!taken)
            {
                bool wasViewers = entry.ViewerNamed;
                Roster.Rename(id, name);
                entry.ViewerNamed = viewers;
                Tribunal.Rename(id, name);

                // A viewer's name taken off a man goes off the term's list of days as well: the closing screen
                // would otherwise print the very name the player struck.
                if (wasViewers && before is not null)
                {
                    RenameInMarks(before, name);
                }

                ok = true;
            }
        }

        Note(
            MoveKind.Rename,
            ok,
            [
                MoveArg.Of("warrior", id.Value),
                MoveArg.Of("name", name),
                MoveArg.Of("was", before),
                .. ViewersName(viewers),
            ]);

        return ok;
    }

    /// <summary>The flag of a line that puts a viewer's name on a man; nothing for any other line.</summary>
    private static MoveArg[] ViewersName(bool viewers) =>
        viewers ? [MoveArg.Of(MoveReplay.ViewerArg, true)] : [];

    private void RenameInMarks(string was, string name)
    {
        for (int i = 0; i < _marks.Count; i++)
        {
            if (_marks[i] is { Kind: TermMarkKind.ManCondemned or TermMarkKind.ManPardoned } mark && mark.Subject == was)
            {
                _marks[i] = mark with { Subject = name };
            }
        }
    }

    /// <summary>Asks the live chat about the man standing before the tribunal.</summary>
    /// <remarks>
    /// The verdict does not need it, the save does: a term closed in the middle of a vote opens again with it, and
    /// a journal that did not say the vote was opened would replay into another file.
    /// </remarks>
    /// <returns><c>true</c> if a vote opened.</returns>
    public bool OpenVote()
    {
        bool ok = Tribunal.OpenVote();
        Note(MoveKind.OpenVote, ok, MoveArg.Of("standing", Tribunal.Standing?.Name));
        return ok;
    }

    /// <summary>Ends the chat's vote. What was said stands, and the verdict still falls when the day closes.</summary>
    /// <returns><c>true</c> if a vote was open.</returns>
    public bool EndVote()
    {
        bool ok = Tribunal.EndVote();
        Note(
            MoveKind.EndVote,
            ok,
            MoveArg.Of("standing", Tribunal.Standing?.Name),
            MoveArg.Of("bushi", Tribunal.Standing?.Tally.Bushi),
            MoveArg.Of("ronin", Tribunal.Standing?.Tally.Ronin));
        return ok;
    }

    /// <summary>Puts Bits on the chat's shared goal.</summary>
    /// <returns><c>false</c> if the term is not running, or the goal has sent every man it may.</returns>
    public bool RaiseGoal(int bits)
    {
        bool ok = Season.Phase == SeasonPhase.Running && Goal.Raise(bits);
        Note(MoveKind.GoalBits, ok, MoveArg.Of("bits", bits), MoveArg.Of("bar", Goal.Bits));
        return ok;
    }

    /// <summary>
    /// The goal is full: one ordinary recruit, drawn as the stall's are, comes to the gate and stands there.
    /// </summary>
    /// <remarks>
    /// His stream is the term's seed and which of the goal's men he is. How much was given, by whom and how
    /// far past the mark is no part of it.
    /// </remarks>
    /// <returns>The man, or <c>null</c> if it is not full, or too soon, or there is no bed.</returns>
    public RecruitOffer? CallGoalRecruit()
    {
        bool ok = Season.Phase == SeasonPhase.Running && HasRoomForAnother && Goal.IsDue(Day);
        if (ok)
        {
            Rng.SeededRandom stream = new(CommunityGoal.SeedOf(Seed, Goal.Came + 1));
            Goal.Send(Market.Stock(stream, Market.AnchorFor(Roster), Economy.RecruitPrice)[0], Day);
        }

        Note(MoveKind.GoalCame, ok, MoveArg.Of("man", Goal.Came), MoveArg.Of("name", Goal.Man?.Name));
        return ok ? Goal.Man : null;
    }

    /// <summary>Lets the goal's recruit in.</summary>
    /// <param name="name">The name he goes in under; his own if left out.</param>
    /// <param name="viewers">Is that a viewer's name?</param>
    /// <returns>The man, or <c>null</c> if nobody stands there or there is no bed; he then goes on standing.</returns>
    public RosterEntry? LetGoalRecruitIn(string? name = null, bool viewers = false)
    {
        RosterEntry? entry = Goal.Man is RecruitOffer man
            ? Admit(string.IsNullOrWhiteSpace(name) ? man : man with { Name = name }, viewers)
            : null;

        if (entry is not null)
        {
            Goal.Answered();
        }

        Note(
            MoveKind.GoalAnswered,
            entry is not null,
            [
                MoveArg.Of("in", true),
                MoveArg.Of("name", name),
                MoveArg.Of("warrior", entry?.Id.Value),
                .. ViewersName(viewers),
            ]);
        return entry;
    }

    /// <summary>Sends the goal's recruit away. What was given for him is spent.</summary>
    /// <returns><c>false</c> if nobody stood there.</returns>
    public bool SendGoalRecruitAway()
    {
        bool ok = Goal.Man is not null;
        Goal.Answered();
        Note(MoveKind.GoalAnswered, ok, MoveArg.Of("in", false));
        return ok;
    }

    /// <summary>
    /// Counts a voice at the tribunal — chat speaking for or against the man standing.
    /// </summary>
    /// <remarks>
    /// <see cref="Dojo.Tribunal.Vote"/> holds the rule (one voice per user, only while a summons is
    /// standing); this is the way in that goes through the dojo, so the voice reaches the journal. It
    /// has to: a verdict decided by the crowd is not a function of the seed and the day, so a run whose
    /// votes were not written down would come out differently the second time.
    /// </remarks>
    /// <param name="user">Who spoke.</param>
    /// <param name="bushi">Were they for the man (<c>true</c>) or against him?</param>
    /// <returns><c>true</c> if the voice was counted.</returns>
    public bool CastVote(string user, bool bushi)
    {
        bool ok = !string.IsNullOrWhiteSpace(user) && Tribunal.Vote(user, bushi);

        Note(
            MoveKind.CastVote,
            ok,
            MoveArg.Of("user", user),
            MoveArg.Of("bushi", bushi),
            MoveArg.Of("standing", Tribunal.Standing?.Name));

        return ok;
    }

    /// <summary>
    /// What the crowd made of the fight that has just ended and is about to be settled.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Call it <b>before</b> the fight is settled. The settling pays the reward and closes the day, so a
    /// reaction written after it would reach neither, nor the tribunal that sits that evening.
    /// </para>
    /// <para>
    /// It is a move of its own on the line before the fight's: what a crowd did is not a function of the
    /// seed. It waits for the next fight to be settled and is dropped when a day closes without one, so
    /// it can never be paid on a later fight. It is not in the save, because nothing is saved between it
    /// and the settling.
    /// </para>
    /// <para>
    /// The numbers are rounded to what the journal writes, before they are used: a replay then applies
    /// the same number and not a near one.
    /// </para>
    /// </remarks>
    /// <param name="verdict">The voices, for the record.</param>
    /// <param name="honorDelta">What each man who comes back gains or loses.</param>
    /// <param name="rewardMultiplier">What the fight's fee is multiplied by.</param>
    /// <param name="mercy">
    /// The chance of living it leaves a man who fled, as a replay's line gives it; reckoned from the voices when
    /// left out (<see cref="TrialRules.SurrenderJudged"/>).
    /// </param>
    /// <returns><c>false</c> if nobody spoke or the numbers mean nothing.</returns>
    public bool HearCrowd(CrowdVerdict verdict, double honorDelta, double rewardMultiplier, double? mercy = null)
    {
        bool ok = verdict.HasVotes && Hear(verdict.BushiRatio, honorDelta, rewardMultiplier, mercy);
        CrowdReaction reaction = ok ? _crowdWaiting : CrowdReaction.None;

        Note(
            MoveKind.CrowdSpoke,
            ok,
            MoveArg.Of("bushi", verdict.Bushi),
            MoveArg.Of("ronin", verdict.Ronin),
            MoveArg.Of("honor", reaction.HonorDelta),
            MoveArg.Of("reward", reaction.RewardMultiplier),
            MoveArg.Of(MoveReplay.MercyArg, reaction.Mercy));

        return ok;
    }

    /// <summary>
    /// The same door for the artificial crowd, when no viewer spoke (<see cref="Domina.Core.Honor.Audience"/>,
    /// docs/GDD.md §9).
    /// </summary>
    /// <remarks>
    /// The line says who it was and carries a ratio and no votes, because there were none. The effect is on it
    /// as on a chat's: a replay applies what was written and never asks the crowd again, so its numbers can be
    /// tuned without an old journal coming out differently.
    /// </remarks>
    /// <param name="bushiRatio">Its ratio, for the record.</param>
    /// <param name="honorDelta">What each man who comes back gains or loses.</param>
    /// <param name="rewardMultiplier">What the fight's fee is multiplied by.</param>
    /// <param name="mercy">As the other door's.</param>
    /// <returns><c>false</c> if the numbers mean nothing.</returns>
    public bool HearCrowd(double bushiRatio, double honorDelta, double rewardMultiplier, double? mercy = null)
    {
        bool ok = bushiRatio is >= 0 and <= 1 && Hear(bushiRatio, honorDelta, rewardMultiplier, mercy);
        CrowdReaction reaction = ok ? _crowdWaiting : CrowdReaction.None;

        Note(
            MoveKind.CrowdSpoke,
            ok,
            MoveArg.Of("by", ByAudience),
            MoveArg.Of("ratio", ok ? bushiRatio : 0),
            MoveArg.Of("honor", reaction.HonorDelta),
            MoveArg.Of("reward", reaction.RewardMultiplier),
            MoveArg.Of(MoveReplay.MercyArg, reaction.Mercy));

        return ok;
    }

    /// <summary>What the journal calls the artificial crowd; a line that names nobody is a chat's.</summary>
    internal const string ByAudience = "audience";

    /// <summary>Holds a crowd's effect for the next fight settled, if its numbers mean something.</summary>
    private bool Hear(double bushiRatio, double honorDelta, double rewardMultiplier, double? mercy)
    {
        if (!double.IsFinite(honorDelta) || !double.IsFinite(rewardMultiplier) || rewardMultiplier < 0)
        {
            return false;
        }

        double? lives = Trial.Has(TrialRules.SurrenderJudged)
            ? Math.Round(Math.Clamp(mercy ?? Honor.Tuning.SurrenderMercyAt(bushiRatio), 0, 1), 3)
            : null;
        _crowdWaiting = new CrowdReaction(Math.Round(honorDelta, 3), Math.Round(rewardMultiplier, 3), lives);
        return true;
    }

    /// <summary>
    /// Hands the waiting reaction to the fight being settled; every fight's books pass here once.
    /// </summary>
    /// <remarks>
    /// A stalled fight takes it and uses none of it: its honour stays as it was, in either direction
    /// (docs/GDD.md §7).
    /// </remarks>
    internal CrowdReaction TakeCrowd(bool stalled)
    {
        _crowdOnTheBooks = stalled ? CrowdReaction.None : _crowdWaiting;
        _crowdWaiting = CrowdReaction.None;
        return _crowdOnTheBooks;
    }

    /// <summary>
    /// The crowd spoke for or against a man by name (<c>!bushi-&lt;name&gt;</c>, docs/GDD.md §6).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Who spoke is not written down, only how many: the journal is a file on disk, and what the replay
    /// needs is the change.
    /// </para>
    /// <para>
    /// The day's ceiling is the caller's to keep (<see cref="HonorEngine.NamedWithinTheDay"/> over
    /// <see cref="RosterEntry.NamedToday"/>). It is not applied here, because a journal from before the ceiling
    /// holds changes past it and must still replay to the dojo that was played.
    /// </para>
    /// </remarks>
    /// <param name="id">The man.</param>
    /// <param name="honorDelta">The change, all the voices together.</param>
    /// <param name="voices">How many voices it is made of, for the record.</param>
    /// <returns><c>false</c> if he is not a living man of this dojo.</returns>
    public bool HearNamed(WarriorId id, double honorDelta, int voices = 1)
    {
        RosterEntry? entry = Roster.Find(id);
        bool ok = entry is not null
            && entry.Warrior.IsAlive
            && !entry.Released
            && double.IsFinite(honorDelta);
        double delta = ok ? Math.Round(honorDelta, 3) : 0;

        if (ok)
        {
            double before = entry!.Warrior.Honor;
            entry.Warrior.Honor = HonorScale.Clamp(before + delta);
            entry.NamedToday = Math.Round(entry.NamedToday + entry.Warrior.Honor - before, 3);
        }

        Note(
            MoveKind.CrowdNamed,
            ok,
            MoveArg.Of("warrior", id.Value),
            MoveArg.Of("honor", delta),
            MoveArg.Of("voices", voices),
            MoveArg.Of("name", entry?.Name));

        return ok;
    }

    /// <summary>
    /// Takes a man in for nothing: one who stood at the gate, or one a viewer sent.
    /// </summary>
    /// <remarks>
    /// <para>
    /// He needs a bed like anybody else, and a name somebody living already has gets the suffix a bought
    /// recruit's would (<see cref="Quartermaster.Hire(DojoState, RecruitOffer, Weapon?, Armor?)"/>).
    /// </para>
    /// <para>
    /// The whole man goes on the line, his numbers in full. A bought recruit is found again by his place
    /// at the stall; this one was drawn at a moment the replay has no line for.
    /// </para>
    /// </remarks>
    /// <param name="man">The man. His price is not asked.</param>
    /// <param name="viewers">Is the name on him a viewer's?</param>
    /// <returns>The roster entry, or <c>null</c> if there is no bed for him.</returns>
    public RosterEntry? TakeIn(RecruitOffer man, bool viewers = false)
    {
        ArgumentNullException.ThrowIfNull(man);

        RosterEntry? entry = Admit(man, viewers);

        Note(
            MoveKind.TakeIn,
            entry is not null,
            [
                MoveArg.Of("name", man.Name),
                MoveArg.Exact("health", man.Stats.MaxHealth),
                MoveArg.Exact("aggression", man.Stats.Aggression),
                MoveArg.Exact("defense", man.Stats.Defense),
                MoveArg.Exact("evasion", man.Stats.Evasion),
                MoveArg.Exact("strength", man.Stats.Strength),
                MoveArg.Exact("accuracy", man.Stats.Accuracy),
                MoveArg.Exact("stamina", man.Stats.MaxStamina),
                MoveArg.Exact("speed", man.Stats.Speed),
                MoveArg.Exact("willpower", man.Stats.Willpower),
                MoveArg.Exact("talent", man.Talent),
                MoveArg.Of("class", man.Class),
                MoveArg.Of("warrior", entry?.Id.Value),
                .. ViewersName(viewers),
            ]);

        return entry;
    }

    /// <summary>Gives a man a bed if there is one, and a name nobody living has.</summary>
    private RosterEntry? Admit(RecruitOffer man, bool viewers)
    {
        if (!HasRoomForAnother)
        {
            return null;
        }

        string name = man.Name;
        for (int suffix = 2; Roster.IsNameTaken(name); suffix++)
        {
            name = $"{man.Name} {suffix}";
        }

        RosterEntry entry = Roster.Recruit(name, man.Stats, talent: man.Talent);
        entry.Warrior.Class = man.Class;
        entry.ViewerNamed = viewers;
        return entry;
    }

    /// <summary>
    /// Writes a fault into the run's journal: something went wrong here.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The journal keeps what the player did; this keeps what broke while he was doing it, in the same
    /// file and in the same order. That order is the whole value: a caught exception on its own says
    /// almost nothing, and the same exception with the four moves before it is a test case.
    /// </para>
    /// <para>
    /// It is written by whoever catches the trouble — the engine layer around a screen, the resolver
    /// when a fight hits the stall guard, the loader when a save came back incomplete. A replay reads
    /// it and walks on: a fault is a record, never an instruction.
    /// </para>
    /// </remarks>
    /// <param name="where">Where it happened — a screen, a system, a file.</param>
    /// <param name="what">What went wrong, in one line.</param>
    /// <param name="detail">Anything worth keeping beside it: a stack, the offending values.</param>
    public void RecordFault(string where, string what, IEnumerable<string>? detail = null)
    {
        List<MoveRow> rows = [];
        foreach (string line in detail ?? [])
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                rows.Add(new MoveRow(MoveArg.Of("line", line.Trim())));
            }
        }

        Record(
            MoveKind.Fault,
            false,
            rows,
            MoveArg.Of("where", where),
            MoveArg.Of("what", what));
    }

    /// <summary>The same, for an exception that was caught.</summary>
    /// <remarks>
    /// The type and the message go on the line and the stack goes into the detail, trimmed to the
    /// frames that say something: a journal is read by a person, and forty frames of engine plumbing
    /// bury the three that matter.
    /// </remarks>
    /// <param name="where">Where it was caught.</param>
    /// <param name="problem">The exception itself.</param>
    /// <param name="frames">How many stack frames to keep.</param>
    public void RecordFault(string where, Exception problem, int frames = 8)
    {
        ArgumentNullException.ThrowIfNull(problem);

        IEnumerable<string> stack = (problem.StackTrace ?? string.Empty)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Take(Math.Max(0, frames));

        RecordFault(where, $"{problem.GetType().Name}: {problem.Message}", stack);
    }

    /// <summary>Restores the facilities coming from the save.</summary>
    /// <summary>Restores the "candidates bought today" mark coming from the save.</summary>
    /// <remarks>
    /// The candidates themselves are not written to the save (they are regenerated from the day and the
    /// seed), the only thing written is <b>which indices</b> were bought. Without it the player could
    /// buy the same candidate over and over by reloading the save.
    /// </remarks>
    internal void RestoreHiredToday(IEnumerable<int> indexes)
    {
        ArgumentNullException.ThrowIfNull(indexes);

        _hiredToday.Clear();
        foreach (int index in indexes)
        {
            _hiredToday.Add(index);
        }
    }

    /// <summary>Restores the posts coming from the save; a post with no building is dropped.</summary>
    internal void RestoreStaff(IEnumerable<(StaffRole Role, WarriorId? Master)> posts)
    {
        Staff.Restore(posts, School);
        ApplySchool();
    }

    /// <summary>Restores the day of the last feast, so a reload cannot buy a second night in a row.</summary>
    internal void RestoreFeast(int? day) => LastFeastDay = day;

    internal void RestoreSchool(
        IEnumerable<SchoolNodeId> owned,
        IEnumerable<Save.BuildSiteSnapshot>? sites = null)
    {
        School.Restore(
            owned,
            (sites ?? []).Select(s => new KeyValuePair<SchoolNodeId, int>(s.Id, s.DaysLeft)));
        ApplySchool();
    }

    /// <summary>
    /// Drops any post whose master is not a retired man of this dojo.
    /// </summary>
    /// <remarks>
    /// The save restores the posts before the roster, so a corrupted or hand-edited file could leave a
    /// post held by somebody who is dead, gone, or never existed. Merge-on-load's rule applies: what
    /// cannot hold is dropped in silence rather than throwing. A man standing in several posts, which a term
    /// from before 2026-12-24 could have, keeps the first of them, and the player is told which he lost.
    /// </remarks>
    /// <param name="warnings">Where the loader tells the player what was dropped.</param>
    internal void VerifyPosts(ICollection<Save.LoadWarning> warnings)
    {
        HashSet<WarriorId> placed = [];
        foreach ((StaffRole role, WarriorId? master) in Staff.Posts.ToList())
        {
            if (master is not WarriorId id)
            {
                continue;
            }

            RosterEntry? entry = Roster.Find(id);
            if (entry is null || !entry.Retired || !entry.Warrior.IsAlive)
            {
                Staff.Remove(role);
            }
            else if (!placed.Add(id))
            {
                Staff.Remove(role);
                warnings.Add(new Save.LoadWarning(Save.LoadTrouble.PostEmptied) { Name = entry.Name, Post = role });
            }
        }

        ApplySchool();
    }

    /// <summary>Applies the facilities to the settings — after a purchase and after loading a save.</summary>
    private void ApplySchool()
    {
        Tuning = School.Apply(_baseTuning, Staff, StaffTuning);

        // The guild and the temple are read on the <b>prices</b>, so they enter here with the school:
        // one gate, so a price can never be computed with the school and without the standing.
        EconomyTuning economy = School.Apply(_baseEconomy, Staff, StaffTuning);
        Quartermaster = new Quartermaster(economy with
        {
            FoodPrice = Priced(economy.FoodPrice),
            WaterPrice = Priced(economy.WaterPrice),
            MedicinePrice = Priced(economy.MedicinePrice),
            SakePrice = Priced(economy.SakePrice),
            RecruitPrice = Priced(economy.RecruitPrice),
            ArmorGoldPerDurability = economy.ArmorGoldPerDurability * Standing.GuildPrice,
            RepairGoldPerWear = economy.RepairGoldPerWear * Standing.GuildPrice,
            CharmPriceFactor = economy.CharmPriceFactor * Standing.TempleCharmPrice,
        });

        // A price the school has already taken to zero — the physician's medicine — stays zero: the
        // guild cannot charge for what the dojo no longer buys.
        int Priced(int price) => price <= 0 ? 0 : Math.Max(1, (int)Math.Round(price * Standing.GuildPrice));
    }

    /// <summary>Restores the three parties' numbers coming from the save.</summary>
    internal void RestoreStanding(IEnumerable<Save.StandingSnapshot> records)
    {
        ArgumentNullException.ThrowIfNull(records);

        Standing.Restore(records.Select(r => (r.Patron, r.Value, r.Gifts, r.LastFiled)));
        ApplySchool();
    }

    /// <summary>Restores the province coming from the save.</summary>
    internal void RestoreProvince(Save.ProvinceSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        Province.Restore(
            (snapshot.Settlements ?? []).Select(s => (s.Index, s.Held, s.Warning, s.Contracts, s.ChangedDay)),
            snapshot.NextMoveDay,
            snapshot.Deniability,
            snapshot.RaidPending,
            snapshot.TargetKnownUntil,
            snapshot.AnsweredForMoveDay);

        Sacks = Math.Max(0, snapshot.Sacks);
    }

    /// <summary>Restores the season's books coming from the save.</summary>
    /// <remarks>
    /// The clock goes into the file because it is state the <b>player produced</b> — which weeks he
    /// answered, which heads he brought in. Without it a reload would hand back a fresh week and the
    /// compulsory fight would cost nothing.
    /// </remarks>
    internal void RestoreSeason(Save.SeasonSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        Season.Restore(
            snapshot.Phase,
            snapshot.LastFightDay,
            snapshot.MissedWeeks,
            snapshot.HeadsTaken,
            snapshot.Battles,
            snapshot.Victories,
            snapshot.Dead,
            snapshot.FinalRound,
            snapshot.MissedStreak,
            snapshot.FitDaysThisWeek);
    }

    /// <summary>Restores the tribunal's books coming from the save.</summary>
    internal void RestoreTribunal(Save.TribunalSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        Tribunal.Restore(
            snapshot.Standing is Save.SummonsSnapshot standing ? Rebuild(standing) : null,
            (snapshot.Queue ?? []).Select(Rebuild),
            (snapshot.Immunity ?? []).Select(
                i => new KeyValuePair<WarriorId, int>(new WarriorId(i.Warrior), i.UntilDay)),
            snapshot.Voters);
    }

    private static Summons Rebuild(Save.SummonsSnapshot snapshot) => new(
        new WarriorId(snapshot.Warrior),
        string.IsNullOrWhiteSpace(snapshot.Name) ? $"Warrior {snapshot.Warrior}" : snapshot.Name,
        HonorScale.Clamp(snapshot.Honor),
        Math.Clamp(snapshot.Willpower, 0, 100),
        Math.Max(1, snapshot.OpenedDay))
    {
        Tally = new CrowdVerdict(Math.Max(0, snapshot.Bushi), Math.Max(0, snapshot.Ronin)),
        Vote = snapshot.Vote,
    };

    /// <summary>Restores the tier coming from the save.</summary>
    internal void RestoreDifficulty(DifficultyTier tier) => Difficulty = tier;

    /// <summary>Restores the day counter coming from the save.</summary>
    internal void RestoreDay(int day)
    {
        Day = Math.Max(1, day);
        _offer = null;
        _board = null;
        _recruits = null;
        _stallTerms = null;
        _hiredToday.Clear();
        _staffHiredToday.Clear();
        _bounty = null;
        _bountyRead = false;
    }

    /// <summary>Restores the postings already taken, coming from the save.</summary>
    internal void RestoreTakenOffers(IEnumerable<int>? taken)
    {
        _takenOffers.Clear();
        foreach (int day in taken ?? [])
        {
            _takenOffers.Add(day);
        }

        _board = null;
    }

    /// <summary>Restores the expedition seed coming from the save.</summary>
    internal void RestoreSeed(ulong seed)
    {
        Seed = seed;
        _offer = null;
        _board = null;
        _recruits = null;
        _bounty = null;
        _bountyRead = false;
    }

    /// <summary>
    /// Deducts the price of a contract that was accepted and whose last day has passed.
    /// </summary>
    /// <remarks>
    /// The penalty is written to <b>the whole roster</b>, not to the one who would have gone on the
    /// expedition: the dojo gave the promise, not a warrior. Written to one person, the player would
    /// dump the penalty on a warrior he had already written off and the promise would cost nothing —
    /// the price of pulling out is written to the whole team for the same reason (GDD §5).
    /// </remarks>
    private bool BreakBountyIfExpired()
    {
        if (AcceptedBountyDay is not int accepted)
        {
            return false;
        }

        // The measure is not today's state but <b>tomorrow's</b>: if the last day too closed without a
        // fight, the promise is broken. Looking at today, the penalty would land a day late and on the
        // evening of the last day the player would still count as "my promise stands".
        BountyContract? open = Bounty;
        if (open is not null && open.PostedDay == accepted && Day < open.Deadline)
        {
            return false;
        }

        double penalty = open?.PostedDay == accepted
            ? open.BrokenHonorPenalty
            : Bounties.Tuning.BrokenHonorPenalty;

        foreach (RosterEntry entry in Roster.Living)
        {
            entry.Warrior.Honor = HonorScale.Clamp(entry.Warrior.Honor - penalty);
        }

        // A broken promise eats from two places at once (docs/GDD.md §10): the roster's honour, and the
        // standing of the party whose word the dojo gave. Taking a contract is giving your word.
        Standing.Broke(open?.PostedDay == accepted ? open.Party : Patron.Clerk);
        ApplySchool();

        AcceptedBountyDay = null;
        return true;
    }

    /// <summary>Pulls honour one day's worth toward neutral; it does not cross the threshold to the other side.</summary>
    private double DecayedHonor(double honor)
    {
        double step = Tuning.HonorDecayPerDay;
        if (step <= 0)
        {
            return honor;
        }

        double distance = HonorScale.Starting - honor;
        if (Math.Abs(distance) <= step)
        {
            return HonorScale.Starting;
        }

        return HonorScale.Clamp(honor + Math.Sign(distance) * step);
    }
}

/// <summary>The summary of the day that closed — it feeds the interface's "what happened today" screen.</summary>
/// <param name="Day">The day that closed (the new day is one more than this).</param>
/// <param name="Recovered">The warriors who left the infirmary that day.</param>
/// <param name="Trained">The warriors who spent that day on the training ground.</param>
/// <param name="Upkeep">The day's food/water/medicine bill.</param>
/// <param name="Event">That day's mishap; <c>null</c> if a quiet day passed.</param>
/// <param name="Opened">The buildings that finished going up today.</param>
/// <param name="MissedWeek">
/// The compulsory-fight tick landed on a week with no fight filed, and the roster paid for it in honour.
/// </param>
/// <param name="Phase">Where the run stands after the day closed.</param>
/// <param name="Tribunal">The verdict the tribunal gave today; <c>null</c> if it gave none.</param>
/// <param name="HonorLost">
/// What the missed week cost every living warrior. It is <c>0</c> for the first missed week of a
/// streak — that one is free (<see cref="SeasonTuning.GraceWeeks"/>).
/// </param>
public sealed record DayReport(
    int Day,
    IReadOnlyList<WarriorId> Recovered,
    IReadOnlyList<WarriorId> Trained,
    UpkeepReport Upkeep,
    DayEvent? Event = null,
    bool BountyBroken = false,
    IReadOnlyList<SchoolNodeId>? Opened = null,
    bool MissedWeek = false,
    SeasonPhase Phase = SeasonPhase.Running,
    double HonorLost = 0,
    TribunalVerdict? Tribunal = null,
    ProvinceMove? RivalMove = null,
    SackReport? Sacked = null);

/// <summary>What a raid left behind on a day nobody answered it.</summary>
/// <param name="Gold">The gold taken out of the chest.</param>
/// <param name="Food">The food taken out of the store.</param>
public readonly record struct SackReport(int Gold, int Food);

/// <summary>One day's store and treasury movement.</summary>
/// <param name="GoldSpent">The gold paid that day for stock bought from the market.</param>
/// <param name="Food">The food eaten.</param>
/// <param name="Water">The water drunk.</param>
/// <param name="Medicine">The medicine used.</param>
/// <param name="Hungry">The warriors who got no share — they do not heal or train that day.</param>
/// <param name="Medicated">The warriors given medicine — they burn extra infirmary days that day.</param>
/// <param name="Wages">The wages actually paid that day.</param>
/// <param name="Walked">
/// The staff who left because the payroll could not be met. The buildings stay; the people do not.
/// </param>
public sealed record UpkeepReport(
    int GoldSpent,
    int Food,
    int Water,
    int Medicine,
    IReadOnlySet<WarriorId> Hungry,
    IReadOnlySet<WarriorId> Medicated,
    int Wages = 0,
    IReadOnlyList<StaffRole>? Walked = null)
{
    /// <summary><c>true</c> if the whole roster was fed.</summary>
    public bool Fed => Hungry.Count == 0;
}
