using Domina.Core.Combat;
using Domina.Core.Dojo;
using Domina.Core.Model;

namespace Domina.Core.Campaign;

/// <summary>The layer that accepts the offer and sets up the fight.</summary>
/// <remarks>
/// <para>
/// This is the only bridge between the dojo and the combat resolver. <see cref="DojoState"/> does not
/// set up the fight and <see cref="Battle"/> does not close the day — merging the two into one class
/// would break the separation that keeps the core runnable without the engine.
/// </para>
/// <para>
/// An expedition <b>eats a day</b> (GDD §10) and the day is eaten even if you flee. Closing the day is
/// not the caller's job: <see cref="Send"/> runs the fight, writes the result to the roster and closes
/// the day itself, because that is exactly the item that closes the "enter, look, run" loop.
/// </para>
/// </remarks>
/// <param name="aftermath">What writes the fight onto the roster; the default one if left out.</param>
/// <param name="fighter">
/// What fights the fights <see cref="Send"/> and <see cref="SendToBounty"/> run, and the stall report's
/// re-run; the engine-free resolver if left out (<see cref="IFightRunner"/>).
/// </param>
public sealed class Expedition(BattleAftermath? aftermath = null, IFightRunner? fighter = null)
{
    private readonly BattleAftermath _aftermath = aftermath ?? new BattleAftermath();
    private readonly IFightRunner _fighter = fighter ?? CoreFightRunner.Instance;

    /// <summary>Can the party be sent on the expedition — and if not, why?</summary>
    public static ExpeditionRefusal? Refuse(DojoState state, EncounterOffer offer, IReadOnlyList<RosterEntry> party)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(party);

        if (party.Count == 0)
        {
            return ExpeditionRefusal.EmptyParty;
        }

        // The board, not the calendar: a job posted two days ago is still a job until it expires
        // (docs/GDD.md §10). What is refused is a posting that was already taken or has run out.
        if (!state.IsOnTheBoard(offer))
        {
            return ExpeditionRefusal.StaleOffer;
        }

        if (!offer.Accepts(party.Count))
        {
            return ExpeditionRefusal.WrongPartySize;
        }

        foreach (RosterEntry entry in party)
        {
            if (state.Roster.Find(entry.Id) is null)
            {
                return ExpeditionRefusal.NotInRoster;
            }

            if (!entry.IsFitForCampaign)
            {
                return ExpeditionRefusal.Unfit;
            }
        }

        return null;
    }

    /// <summary>
    /// Sends the party against the offer: runs the fight, writes the result to the roster, pays the
    /// reward and closes the day.
    /// </summary>
    /// <remarks>
    /// This is the route that resolves a fight <b>unwatched</b> (batch simulation, tests). The arena
    /// steps the fight itself; in that case it is set up with <see cref="Prepare"/> and closed with
    /// <see cref="Settle"/>. Both do the same three steps — setup, fight, accounting — and the
    /// accounting lives in a single place.
    /// </remarks>
    /// <exception cref="InvalidOperationException">If the party is not fit for the expedition.</exception>
    public ExpeditionResult Send(
        DojoState state,
        EncounterOffer offer,
        IReadOnlyList<RosterEntry> party,
        Rng.IRandomSource random,
        CombatTuning? tuning = null,
        IRetreatPolicy? retreat = null,
        bool collectEvents = false,
        ulong? seed = null)
    {
        ArgumentNullException.ThrowIfNull(random);

        BattleSetup setup = Prepare(state, offer, party, tuning, retreat, collectEvents);
        return Settle(state, setup, _fighter.Fight(setup, random), offer, seed);
    }

    /// <summary>
    /// The same, from a seed rather than from a stream.
    /// </summary>
    /// <remarks>
    /// This is the overload a journal can replay. A fight is the one move whose outcome does not follow
    /// from the dojo's seed and the day — the stream is handed in from outside — so a run is only
    /// reproducible if the number that stream was built from is written down with the move. Handing in
    /// a seed rather than a stream is what lets that happen (<see cref="Dojo.Journal.MoveJournal"/>).
    /// </remarks>
    public ExpeditionResult Send(
        DojoState state,
        EncounterOffer offer,
        IReadOnlyList<RosterEntry> party,
        ulong seed,
        CombatTuning? tuning = null,
        IRetreatPolicy? retreat = null,
        bool collectEvents = false) =>
        Send(state, offer, party, new Rng.SeededRandom(seed), tuning, retreat, collectEvents, seed);

    /// <summary>
    /// Sets up the expedition's fight but <b>does not run it</b>.
    /// </summary>
    /// <remarks>
    /// Needed for the arena: because the player can intervene while watching the fight (the retreat
    /// command), the fight has to be stepped in real time rather than run in advance and replayed.
    /// Keeping the setup here guarantees that a watched fight and one resolved in the background come
    /// out of the <b>same</b> inputs.
    /// </remarks>
    /// <exception cref="InvalidOperationException">If the party is not fit for the expedition.</exception>
    public static BattleSetup Prepare(
        DojoState state,
        EncounterOffer offer,
        IReadOnlyList<RosterEntry> party,
        CombatTuning? tuning = null,
        IRetreatPolicy? retreat = null,
        bool collectEvents = false)
    {
        ArgumentNullException.ThrowIfNull(offer);
        ArgumentNullException.ThrowIfNull(party);

        if (Refuse(state, offer, party) is ExpeditionRefusal refusal)
        {
            throw new InvalidOperationException($"The party cannot be sent on the expedition: {refusal}.");
        }

        return new BattleSetup([.. party.Select(e => e.Warrior)], offer.Enemies)
        {
            Tuning = tuning ?? CombatTuning.Default,
            RetreatPolicy = retreat,
            CollectEvents = collectEvents,
            Field = offer.Field,
            Trial = state.Trial & TrialRulesText.InTheFight,
        };
    }

    /// <summary>
    /// Closes the books of a finished fight: writes to the roster, pays the reward, closes the day.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Where</b> the fight ran is of no concern here — it may have been watched in the arena or
    /// resolved inside <see cref="Send"/>. The accounting must live in one place: if the arena wrote its
    /// own books, a watched fight and a simulated one would leave different results and balance
    /// measurement would not be measuring what is on screen.
    /// </para>
    /// <para>
    /// <b>A fight that hit the stall guard</b> (<see cref="BattleOutcome.Stalled"/>) closes as an
    /// unresolved encounter: no reward, no honour and no morale swing (<see cref="BattleAftermath"/>),
    /// but the wounds, the wear and the lesson stand, and the day is eaten like any other. It still
    /// counts as a fight filed for the week — the party did take the field, and the guard is the
    /// resolver's failure, not theirs. In the sim the same fight is a counted anomaly; here it must
    /// simply not hang the game (docs/GDD.md §7, §10).
    /// </para>
    /// </remarks>
    /// <param name="state">The dojo.</param>
    /// <param name="setup">The fight as it was prepared.</param>
    /// <param name="battle">Its result.</param>
    /// <param name="taken">
    /// The posting the party was sent on; <c>null</c> for a fight that came from no posting. It has no default,
    /// because a screen that forgot it left the job standing on the board and paid other spoils than the card's.
    /// </param>
    /// <param name="seed">The fight's seed, for the journal.</param>
    public ExpeditionResult Settle(
        DojoState state,
        BattleSetup setup,
        BattleResult battle,
        EncounterOffer? taken,
        ulong? seed = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(battle);

        // The posting comes off the board: there is one of each job, and a party that has just come
        // back from it must not find it still standing there tomorrow.
        if (taken is not null)
        {
            state.TakeOffer(taken);
        }

        // Written before the books are closed: the re-run has to meet the men as they walked out, not with the
        // wounds this fight is about to write onto them.
        string? log = battle.Outcome == BattleOutcome.Stalled
            ? Dojo.Journal.StallReport.Write(state, setup, seed, "expedition", _fighter, battle.RetreatPresses)
            : null;

        AftermathReport aftermath = _aftermath.Apply(state, battle);

        // The stall guard is documented as <b>an anomaly, not a result</b> (docs/GDD.md §7): a fight
        // that reaches it is a bug to be reproduced from its seed. The sim counts it; here it is filed
        // as a fault, so the seed and the day are written down beside the fight that hung.
        if (battle.Outcome == BattleOutcome.Stalled)
        {
            state.RecordFault(
                "combat",
                $"the fight hit the stall guard after {battle.ElapsedSeconds:F0} s",
                [
                    $"seed {seed?.ToString() ?? "unrecorded"}",
                    $"day {state.Day}",
                    log is null ? "no blow-by-blow log was written" : $"blow by blow: {log}",
                ]);
        }

        // The posting is handed in with the books: a job that stood on the board pays its posting-day
        // fee less what the waiting cost it (docs/GDD.md §10).
        int reward = state.RewardFor(setup, battle.Outcome, taken);

        // The fee is the lord's; the stores are the field's. A beaten band's provisions go into the
        // dojo's own store, where they answer the calendar rather than the treasury.
        Resources spoils = state.SpoilsFor(setup, battle.Outcome, taken);
        state.Resources = state.Resources with
        {
            Gold = state.Resources.Gold + reward,
            Food = state.Resources.Food + spoils.Food,
            Water = state.Resources.Water + spoils.Water,
        };

        // Filed before the day closes: the week's compulsory fight is answered by the day the dojo took
        // the field, and the tick is weighed while that day is still the current one.
        state.RecordFight(battle.Outcome == BattleOutcome.PlayerVictory, aftermath.Dead.Count());

        // Written down before the day closes, so the journal reads in the order the day was played:
        // the fight, then the evening it was fought on. The seed is the move's own argument — a fight
        // is the one decision whose outcome does not follow from the dojo's seed and the day, because
        // the stream is handed in from outside. Without it the line can be read but not replayed.
        state.Record(
            Dojo.Journal.MoveKind.Fight,
            true,
            Dojo.Journal.FightDetail.Of(battle, aftermath),
            Dojo.Journal.MoveArg.Of("closesDay", true),
            Dojo.Journal.FightDetail.Presses(battle),
            Dojo.Journal.MoveArg.Of("posted", taken?.Day),
            Dojo.Journal.MoveArg.Of("seed", seed),
            Dojo.Journal.FightDetail.Resolver(battle),
            Dojo.Journal.FightDetail.Field(setup),
            Dojo.Journal.FightDetail.Trial(setup),
            Dojo.Journal.Move.List("party", setup.PlayerSide.Select(w => w.Id.Value)),
            Dojo.Journal.MoveArg.Of("enemies", setup.EnemySide.Count),
            Dojo.Journal.MoveArg.Of("outcome", battle.Outcome),
            Dojo.Journal.MoveArg.Of("seconds", battle.ElapsedSeconds),
            Dojo.Journal.MoveArg.Of("reward", reward),
            Dojo.Journal.MoveArg.Of("dead", aftermath.Dead.Count()),
            Dojo.Journal.MoveArg.Of("wounded", aftermath.Wounded.Count()));

        // The day the fight ate closes as part of the fight, not as a move beside it.
        state.ClosingMove = Dojo.Journal.MoveKind.Fight;

        DayReport day = state.AdvanceDay();
        return new ExpeditionResult(battle, aftermath, reward, day, spoils);
    }

    /// <summary>
    /// Sends the party against a bounty contract.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Three items differ from an ordinary expedition: the reward is the figure the contract
    /// <b>promised</b> (not one derived from the fight's health), the party earns honour when the
    /// contract is completed, and the promise is broken if they do not come back. The fight itself goes
    /// the same route — the target is handed to the expedition layer as a single enemy, because opening
    /// a second door into a fight would split the resolver in two.
    /// </para>
    /// <para>
    /// An unaccepted contract can be entered too: seeing the job on the board and going the same day is
    /// legitimate. Accepting does not buy a day — it buys <b>time</b>.
    /// </para>
    /// </remarks>
    /// <exception cref="InvalidOperationException">
    /// If the contract is not open today, or the party is not fit for the expedition.
    /// </exception>
    public BountyResult SendToBounty(
        DojoState state,
        BountyContract contract,
        IReadOnlyList<RosterEntry> party,
        Rng.IRandomSource random,
        CombatTuning? tuning = null,
        IRetreatPolicy? retreat = null,
        bool collectEvents = false,
        ulong? seed = null)
    {
        ArgumentNullException.ThrowIfNull(random);

        BattleSetup setup = PrepareBounty(state, contract, party, tuning, retreat, collectEvents);
        return SettleBounty(state, contract, party, setup, _fighter.Fight(setup, random), seed);
    }

    /// <summary>The same, from a seed rather than from a stream — see <see cref="Send"/>.</summary>
    public BountyResult SendToBounty(
        DojoState state,
        BountyContract contract,
        IReadOnlyList<RosterEntry> party,
        ulong seed,
        CombatTuning? tuning = null,
        IRetreatPolicy? retreat = null,
        bool collectEvents = false) =>
        SendToBounty(
            state,
            contract,
            party,
            new Rng.SeededRandom(seed),
            tuning,
            retreat,
            collectEvents,
            seed);

    /// <summary>Sets up the contract's fight but does not run it — see <see cref="Prepare"/>.</summary>
    /// <exception cref="InvalidOperationException">
    /// If the contract is not open today, or the party is not fit for the expedition.
    /// </exception>
    public static BattleSetup PrepareBounty(
        DojoState state,
        BountyContract contract,
        IReadOnlyList<RosterEntry> party,
        CombatTuning? tuning = null,
        IRetreatPolicy? retreat = null,
        bool collectEvents = false)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(contract);

        if (!contract.IsOpenOn(state.Day))
        {
            throw new InvalidOperationException("The contract is not open today.");
        }

        return Prepare(state, contract.AsOffer(state.Day), party, tuning, retreat, collectEvents);
    }

    /// <summary>Closes the books of a finished bounty hunt — see <see cref="Settle"/>.</summary>
    public BountyResult SettleBounty(
        DojoState state,
        BountyContract contract,
        IReadOnlyList<RosterEntry> party,
        BattleSetup setup,
        BattleResult battle,
        ulong? seed = null)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(party);
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(battle);

        // Written before the books are closed: the re-run has to meet the men as they walked out, not with the
        // wounds this fight is about to write onto them.
        string? log = battle.Outcome == BattleOutcome.Stalled
            ? Dojo.Journal.StallReport.Write(state, setup, seed, "bounty", _fighter, battle.RetreatPresses)
            : null;

        AftermathReport aftermath = _aftermath.Apply(state, battle);

        if (battle.Outcome == BattleOutcome.Stalled)
        {
            state.RecordFault(
                "combat",
                $"the hunt hit the stall guard after {battle.ElapsedSeconds:F0} s",
                [
                    $"seed {seed?.ToString() ?? "unrecorded"}",
                    $"day {state.Day}",
                    log is null ? "no blow-by-blow log was written" : $"blow by blow: {log}",
                ]);
        }

        bool claimed = battle.Outcome == BattleOutcome.PlayerVictory;
        // The contract's own figure is sweetened the same way an ordinary reward is: what the held
        // settlements buy is the rival's trade at his rates, and a contract is that trade.
        int reward = claimed
            ? state.Province.Sweeten(contract.Reward)
            : state.Quartermaster.Economy.LostBattleGold;

        // A hunted band is looted like any other: the head is the contract's business, the stores it
        // carried are the dojo's.
        Resources spoils = state.SpoilsFor(setup, battle.Outcome);
        state.Resources = state.Resources with
        {
            Gold = state.Resources.Gold + reward,
            Food = state.Resources.Food + spoils.Food,
            Water = state.Resources.Water + spoils.Water,
        };

        if (claimed)
        {
            // The honour is written to the party that <b>went</b> on the expedition, not to the whole
            // roster: they are the ones who brought the head. The penalty for a broken promise is written
            // to the whole roster, because the dojo gave the promise — the gain is personal, the debt shared.
            foreach (RosterEntry entry in party)
            {
                if (state.Roster.Find(entry.Id) is RosterEntry alive && alive.Warrior.IsAlive)
                {
                    alive.Warrior.Honor =
                        HonorScale.Clamp(alive.Warrior.Honor + contract.HonorReward);
                }
            }

            state.CloseBounty(contract.PostedDay);
        }

        state.RecordFight(
            battle.Outcome == BattleOutcome.PlayerVictory, aftermath.Dead.Count(), answersRaid: false);

        state.Record(
            Dojo.Journal.MoveKind.BountyFight,
            true,
            Dojo.Journal.FightDetail.Of(battle, aftermath),
            Dojo.Journal.MoveArg.Of("closesDay", true),
            Dojo.Journal.FightDetail.Presses(battle),
            Dojo.Journal.MoveArg.Of("posted", contract.PostedDay),
            Dojo.Journal.MoveArg.Of("seed", seed),
            Dojo.Journal.FightDetail.Resolver(battle),
            Dojo.Journal.FightDetail.Trial(setup),
            Dojo.Journal.Move.List("party", party.Select(e => e.Id.Value)),
            Dojo.Journal.MoveArg.Of("target", contract.Target.Name),
            Dojo.Journal.MoveArg.Of("outcome", battle.Outcome),
            Dojo.Journal.MoveArg.Of("seconds", battle.ElapsedSeconds),
            Dojo.Journal.MoveArg.Of("claimed", claimed),
            Dojo.Journal.MoveArg.Of("reward", reward),
            Dojo.Journal.MoveArg.Of("dead", aftermath.Dead.Count()));

        state.ClosingMove = Dojo.Journal.MoveKind.BountyFight;

        DayReport day = state.AdvanceDay();
        return new BountyResult(contract, battle, aftermath, reward, claimed, day, spoils);
    }
}

/// <summary>A bounty hunt as it comes back to the dojo.</summary>
/// <param name="Contract">The contract entered.</param>
/// <param name="Battle">The fight's raw result.</param>
/// <param name="Aftermath">What was written to the roster.</param>
/// <param name="Reward">The gold that entered the treasury.</param>
/// <param name="Claimed">Was the head taken — was the contract completed.</param>
/// <param name="Day">The summary of the day the expedition ate.</param>
/// <param name="Spoils">The food and water taken from the beaten band.</param>
public sealed record BountyResult(
    BountyContract Contract,
    BattleResult Battle,
    AftermathReport Aftermath,
    int Reward,
    bool Claimed,
    DayReport Day,
    Resources Spoils = default);

/// <summary>An expedition as it comes back to the dojo.</summary>
/// <param name="Battle">The fight's raw result.</param>
/// <param name="Aftermath">What was written to the roster.</param>
/// <param name="Reward">The gold that entered the treasury (0 on a withdrawal or a rout).</param>
/// <param name="Day">The summary of the day the expedition ate.</param>
/// <param name="Spoils">The food and water taken from the beaten band.</param>
public sealed record ExpeditionResult(
    BattleResult Battle,
    AftermathReport Aftermath,
    int Reward,
    DayReport Day,
    Resources Spoils = default);

/// <summary>Seferin reddedilme sebebi.</summary>
public enum ExpeditionRefusal
{
    /// <summary>Nobody was selected.</summary>
    EmptyParty,

    /// <summary>The offer is not today's offer — an offer accepted yesterday cannot be entered.</summary>
    StaleOffer,

    /// <summary>The encounter imposes another number (a duel, say) or the upper limit was exceeded.</summary>
    WrongPartySize,

    /// <summary>The warrior is not on this roster.</summary>
    NotInRoster,

    /// <summary>The warrior is in the infirmary or dead.</summary>
    Unfit,
}
