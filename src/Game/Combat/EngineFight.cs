using Domina.Core.Combat;
using Domina.Core.Model;
using Domina.Core.Rng;

namespace Domina.Game.Combat;

/// <summary>
/// The engine's fight: the resolver that Phase C of docs/PLAN-ENGINE-RESOLUTION.md moves into Godot,
/// decision by decision.
/// </summary>
/// <remarks>
/// <para>
/// <b>It began as a copy of <see cref="Battle"/>, line for line</b> (Phase C, slice 0), standing on
/// <see cref="GodotArenaSpace"/>; the bed showed the copy to fight every seed exactly as
/// <see cref="Battle"/> over the same space does. Each later slice moves one decision out of this copy
/// into the engine's structure, and is read on the bed against the slide baseline
/// (docs/baselines/2026-10-slide/) and against the speed gate; the slices and their readings are under
/// docs/engine-bed/. <see cref="Battle"/> stays the reference resolver until a later release deletes it.
/// The two part on the five rules of <see cref="ResolverFixes"/> and nowhere else: with those switched off
/// this is still <see cref="Battle"/> line for line.
/// </para>
/// <para>
/// The contract is the core's: <see cref="BattleSetup"/> in, <see cref="BattleResult"/> and the
/// <see cref="BattleEvent"/> stream out, one seeded random source a fight.
/// </para>
/// <para>
/// It advances step by step (<see cref="Step"/>). The Godot layer steps it in sync with
/// animation; batch simulation runs it to the end with <see cref="Run"/>.
/// Same seed + same input = same result.
/// </para>
/// <para>
/// <b>It does NOT change the warriors' persistent state.</b> Death and maiming outcomes are
/// reported inside <see cref="BattleResult"/>; writing them into persistent state is the meta
/// layer's job. Otherwise tens of thousands of fights could not be simulated with the same warrior object.
/// </para>
/// </remarks>
internal sealed class EngineFight : ILiveFight
{
    private readonly List<Combatant> _combatants = [];

    /// <summary>The men in the battle's order, carrying the decisions Phase C has moved onto them.</summary>
    private readonly Fighter[] _fighters;
    private readonly List<BattleEvent> _events = [];
    private readonly BattleSetup _setup;
    private readonly CombatTuning _tuning;
    private readonly IRandomSource _rng;

    /// <summary>What the ground the fight takes place on does to its rules; on the open field, nothing.</summary>
    private readonly FieldRules _field;

    /// <summary>Which of the reference resolver's bugs are fixed: all of them, unless the bed measures.</summary>
    private readonly ResolverFixes _fixes;

    /// <summary>The balance trial's rules this fight is under (<see cref="BattleSetup.Trial"/>); none as a rule.</summary>
    private readonly TrialRules _trial;

    /// <summary>
    /// Where the men stand and what stops them: the core's slide in C#, or Godot's physics server when the
    /// bed measures it (<see cref="EngineGround"/>).
    /// </summary>
    private readonly IArenaSpace _space;

    /// <summary>The men whose bodies have been taken out of <see cref="_space"/>, in the battle's order.</summary>
    private readonly bool[] _leftTheSpace;

    /// <summary>
    /// The resolver's fighters in the battle's order, beside <see cref="_fighters"/>: the readings that start
    /// from a <see cref="Combatant"/> find their man here (<see cref="FighterOf"/>).
    /// </summary>
    /// <remarks>
    /// The limbs lost in the fight, which were kept here per warrior, are each man's own since slice 7
    /// (<see cref="Striking.LostParts"/>) — still a <b>set</b>, not a single part: a surrounded warrior
    /// takes an opportunity attack from every enemy in reach while fleeing (§5), so he can lose more than one
    /// limb in a single fight (measured once with a single part kept: 22 severings on one warrior).
    /// </remarks>
    private readonly Combatant[] _cores;

    /// <summary>
    /// Projectiles in the air. They stay in the order they were thrown and resolve in order.
    /// </summary>
    /// <remarks>
    /// The ordering is required for determinism: if two projectiles arrive on the same tick,
    /// which one resolves first must be fixed, or the same seed does not give the same fight.
    /// </remarks>
    private readonly List<Projectile> _projectiles = [];

    /// <summary>
    /// Weapons that fell out of a hand and lie in the arena.
    /// </summary>
    /// <remarks>
    /// A dropped weapon does not leave the fight, it only leaves <b>its owner</b>; anyone left
    /// unarmed can walk to it (see <see cref="GroundWeapon"/>).
    /// </remarks>
    private readonly List<GroundWeapon> _dropped = [];

    /// <summary>The same weapons, for whoever draws the field. Nothing in the fight reads it.</summary>
    internal IReadOnlyList<GroundWeapon> OnTheGround => _dropped;

    /// <summary>
    /// Has the first hit landed? This is the threshold that unlocks the flee key.
    /// </summary>
    /// <remarks>
    /// The threshold is a <b>hit</b>, not a move: the fight does not count as begun because a
    /// sword went up, it counts as begun because blood was drawn. Through missed moves the team
    /// can still be pulled out cheaply — that is what armour buys (see docs/GDD.md §5).
    /// </remarks>
    private bool _contactMade;

    /// <summary>Consecutive refused "pull out" presses before contact.</summary>
    private int _refusedRetreatPresses;

    /// <summary>
    /// The seconds at which the pull-out command was given.
    /// </summary>
    /// <remarks>
    /// A watched fight is the one place the player reaches inside the resolver, so the presses are the
    /// only part of a fight that the seed does not decide. They are kept so that the fight can be
    /// written into the move journal and fought again exactly
    /// (<see cref="ScriptedRetreat"/>); without them a watched fight would be a hole in the run.
    /// </remarks>
    private List<double>? _retreatPresses;

    /// <summary>The recorded presses still to be handed over, when this fight is a replay.</summary>
    private readonly ScriptedRetreat? _script;

    /// <summary>How many of <see cref="_script"/>'s presses have been handed over.</summary>
    private int _scriptedPresses;

    /// <summary>Builds a fight carried out in <paramref name="space"/>.</summary>
    /// <param name="space">
    /// Where the men stand and what stops them. A space is the fight's for as long as it runs: it is
    /// begun afresh here, so one instance can serve fight after fight, but never two at once.
    /// </param>
    /// <param name="fixes">The bed's measuring switch; a fight that is not being measured leaves it alone.</param>
    public EngineFight(
        BattleSetup setup, IRandomSource rng, IArenaSpace space, ResolverFixes fixes = ResolverFixes.All)
    {
        ArgumentNullException.ThrowIfNull(setup);
        ArgumentNullException.ThrowIfNull(rng);
        ArgumentNullException.ThrowIfNull(space);

        if (setup.PlayerSide.Count == 0 || setup.EnemySide.Count == 0)
        {
            throw new ArgumentException("Both sides must have at least one warrior.", nameof(setup));
        }

        _setup = setup;
        _tuning = setup.Tuning;
        _rng = rng;
        _field = FieldRules.Of(setup);
        _script = setup.RetreatPolicy as ScriptedRetreat;
        _space = space;
        _fixes = fixes;
        _trial = setup.Trial;

        foreach (Warrior w in setup.PlayerSide)
        {
            Combatant combatant = new(w, PlayerTeam, _tuning.ClassProfiles);

            // A warrior who comes to the field already hurt starts with what is left of him.
            if (setup.StartingHealthShare?.TryGetValue(w.Id, out double share) == true)
            {
                combatant.Health *= Math.Clamp(share, 0.01, 1);
            }

            _combatants.Add(combatant);
        }

        foreach (Warrior w in setup.EnemySide)
        {
            _combatants.Add(new Combatant(w, EnemyTeam, _tuning.ClassProfiles));
        }

        _leftTheSpace = new bool[_combatants.Count];
        _fighters = new Fighter[_combatants.Count];
        _cores = [.. _combatants];
        for (int body = 0; body < _fighters.Length; body++)
        {
            _fighters[body] = new Fighter(_combatants[body], body, _tuning, _field, _trial);
        }

        PlaceCombatants();

        foreach (Combatant c in _combatants)
        {
            c.BeginState(CombatState.Idle, SpacingSeconds(c));
        }

        Emit(new BattleStarted(0));
    }

    public const int PlayerTeam = 0;
    public const int EnemyTeam = 1;

    public double ElapsedSeconds { get; private set; }

    public bool IsFinished { get; private set; }

    /// <summary>Filled in when the fight ends.</summary>
    public BattleResult? Result { get; private set; }

    /// <summary>
    /// The event stream produced. Empty if <see cref="BattleSetup.CollectEvents"/> is off.
    /// </summary>
    public IReadOnlyList<BattleEvent> Events => _events;

    /// <summary>
    /// True if the first hit has landed — that is, <see cref="CommandRetreat"/> is now accepted.
    /// </summary>
    /// <remarks>
    /// The interface draws the key inactive before that. It is a <b>fight-level</b> flag, not a
    /// per-warrior one: it does not matter which side struck, first blood starts the fight.
    /// </remarks>
    public bool ContactMade => _contactMade;

    /// <summary>How many times in a row the key was pressed before contact.</summary>
    public int RefusedRetreatPresses => _refusedRetreatPresses;

    /// <summary>The seconds the pull-out command was given at, refused presses included.</summary>
    public IReadOnlyList<double> RetreatPresses => _retreatPresses ?? (IReadOnlyList<double>)[];

    /// <summary>
    /// The warriors' current state. The Godot layer prints it to the HUD (health/stamina bars,
    /// which warrior the "pull out" key is active for).
    /// </summary>
    public IReadOnlyList<CombatantSnapshot> Snapshots() => Array.ConvertAll(_fighters, Snapshot);

    /// <summary>The current state of a single warrior.</summary>
    public CombatantSnapshot SnapshotOf(WarriorId id)
    {
        Combatant c = _combatants.Find(x => x.Id == id)
                      ?? throw new ArgumentException($"No such warrior in the fight: {id}", nameof(id));

        return Snapshot(FighterOf(c));
    }

    private static CombatantSnapshot Snapshot(Fighter f) => Snapshot(f.Core, f.Armour, f.Poison, f.Disarming, f.Targeting);

    private static CombatantSnapshot Snapshot(Combatant c, Armour armour, Poison poison, Disarming grip, Targeting targeting) => new(
        c.Id,
        c.Team,
        c.State,
        Math.Max(0, c.Health),
        c.Stamina,
        c.Stats.MaxHealth,
        c.Stats.MaxStamina,
        c.RetreatRequested,
        c.StateProgress,
        c.IsCancellable,
        targeting.Current?.Id,
        c.Position,
        c.Facing,
        c.SpeedThisTick,
        poison.IsPoisoned,
        grip.Disarmed || grip.HandFailed,
        armour.Destroyed);

    /// <summary>
    /// The player's "pull out" key — it pulls <b>the whole team</b>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A single warrior cannot be pulled out separately (see docs/GDD.md §5). Were it
    /// per-warrior, the right play would be "pull the moment someone is wounded, continue with
    /// the rest" — a small, losslessly repeatable optimisation. A team-level command makes the
    /// decision rare and heavy.
    /// </para>
    /// <para>
    /// The command is resolved <b>separately</b> for each warrior: the one with his sword in the air
    /// is buffered, the one who is idle starts fleeing immediately. So one key press can take effect at three different moments.
    /// </para>
    /// </remarks>
    /// <returns>True if at least one warrior accepted the command.</returns>
    public bool CommandRetreat()
    {
        if (IsFinished)
        {
            // Nobody is left to pull out of anything: not an order, so not in the books either.
            return false;
        }

        // The list is made on the first press: a measured batch never presses at all, and ten thousand
        // empty lists a run is exactly the allocation the throughput test exists to catch.
        (_retreatPresses ??= []).Add(ElapsedSeconds);

        if (!_contactMade)
        {
            // The fight has not begun: no pulling out before anyone is touched (§5).
            _refusedRetreatPresses++;
            Emit(new RetreatRefused(ElapsedSeconds, _refusedRetreatPresses));
            return false;
        }

        bool accepted = false;

        foreach (Combatant c in _combatants)
        {
            if (c.Team == PlayerTeam)
            {
                accepted |= CommandRetreat(c);
            }
        }

        return accepted;
    }

    private bool CommandRetreat(Combatant c)
    {
        if (!c.IsActive || c.State == CombatState.Retreating || c.RetreatRequested)
        {
            return false;
        }

        c.RetreatRequested = true;
        Emit(new RetreatCommanded(ElapsedSeconds, c.Id));

        if (c.IsCancellable)
        {
            BeginRetreat(c);
        }
        else
        {
            // Sword in the air — he cannot flee before the current strike finishes.
            Emit(new RetreatBuffered(ElapsedSeconds, c.Id));
        }

        return true;
    }

    /// <summary>Advances one step.</summary>
    /// <returns>True if the fight continues, false if it has ended.</returns>
    public bool Step()
    {
        if (IsFinished)
        {
            return false;
        }

        PressScriptedKeys();

        ElapsedSeconds += _tuning.TickSeconds;

        Move();

        // Projectiles advance before the warriors: after movement, before moves.
        // A projectile in the air finds where it arrives this tick from the target's NEW position.
        AdvanceProjectiles();

        if (Finish())
        {
            return false;
        }

        foreach (Fighter f in _fighters)
        {
            Combatant c = f.Core;
            if (!c.IsActive)
            {
                continue;
            }

            TickPoison(f);

            if (!c.IsActive)
            {
                // If poison finished him, this warrior's turn closes here; the remaining moves
                // would be the moves of a dead warrior.
                if (Finish())
                {
                    return false;
                }

                continue;
            }

            RegenerateStamina(c);
            CheckPanic(f);
            ConsultRetreatPolicy(c);
            AdvanceState(c);

            if (Finish())
            {
                return false;
            }
        }

        if (ElapsedSeconds >= _tuning.StallGuardSeconds)
        {
            // The guard, not a rule: nobody could close or finish. See CombatTuning.StallGuardSeconds.
            Complete(BattleOutcome.Stalled);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Hands a replay's presses over where the player's own landed: between two steps, before this one begins.
    /// </summary>
    /// <remarks>
    /// The key is pressed while the fight stands still, so the press belongs to the tick that has just ended
    /// and carries its second. Asked inside the step, as a policy is, the same press would act one tick late
    /// and after some of the men had moved.
    /// </remarks>
    private void PressScriptedKeys()
    {
        if (_script is null)
        {
            return;
        }

        while (_script.IsDue(_scriptedPresses, ElapsedSeconds))
        {
            _scriptedPresses++;
            CommandRetreat();
        }
    }

    /// <summary>Runs the fight to the end.</summary>
    public BattleResult Run()
    {
        while (Step())
        {
            // Step() checks the end condition itself.
        }

        return Result!;
    }

    // -------------------------------------------------------------- movement

    /// <summary>
    /// Starting formation: the two sides facing each other, each spread out in depth — or, on a bridge, in file
    /// behind its first man, no further to the side than the bridge is wide.
    /// </summary>
    /// <remarks>
    /// The bridge has no depth to spread out in, so the formation's spacing runs along the line as well: the first
    /// man of each roster stands as far forward as anyone would, and the file is the roster's order.
    /// </remarks>
    private void PlaceCombatants()
    {
        double centerX = _tuning.ArenaWidth / 2;
        double centerY = _tuning.ArenaDepth / 2;

        int player = 0;
        int enemy = 0;
        int[]? file = _field.Bridge ? BridgeFile() : null;

        _space.Begin(_combatants.Count);
        if (_field.Bridge)
        {
            _space.Narrow(NearEdge, FarEdge);
        }

        for (int body = 0; body < _combatants.Count; body++)
        {
            Combatant c = _combatants[body];
            bool isPlayer = c.Team == PlayerTeam;
            int index = isPlayer ? file?[player++] ?? player++ : enemy++;
            int count = isPlayer ? _setup.PlayerSide.Count : _setup.EnemySide.Count;

            // Centres the roster in depth: 3 people spread over the range -1, 0, +1.
            double lane = index - ((count - 1) / 2.0);
            double depth = centerY + (lane * _tuning.StartSpacingY);
            double offset = _tuning.StartOffsetX;

            if (_field.Bridge)
            {
                depth = Math.Clamp(depth, NearEdge, FarEdge);
                offset += index * _tuning.StartSpacingY;
            }

            c.Position = _space.Enter(body, new ArenaPoint(centerX + (isPlayer ? -offset : offset), depth));

            c.Facing = isPlayer ? 1 : -1;
        }
    }

    /// <summary>
    /// Each man of the player's side's place in the file on the bridge; <c>null</c> for the roster's own order.
    /// </summary>
    private int[]? BridgeFile()
    {
        // An order the bed names goes before the rule; with neither, the roster's stands.
        BridgeOrder order = _tuning.BridgeOrder is BridgeOrder.Roster && _trial.Has(TrialRules.BridgeHealthFirst)
            ? BridgeOrder.Healthiest
            : _tuning.BridgeOrder;
        if (order is BridgeOrder.Roster)
        {
            return null;
        }

        int[] places = new int[_setup.PlayerSide.Count];
        int place = 0;
        foreach (int man in Enumerable.Range(0, places.Length).OrderBy(i => FrontKey(_combatants[i], order)))
        {
            places[man] = place++;
        }

        return places;
    }

    /// <summary>The lower the nearer the front.</summary>
    private double FrontKey(Combatant c, BridgeOrder order)
    {
        WarriorStats s = c.Stats;
        double score = s.MaxHealth + s.Strength + s.Accuracy + s.Defense + s.Evasion + s.Speed + s.Aggression;
        return order switch
        {
            BridgeOrder.Strongest => -score,
            BridgeOrder.Weakest => score,
            BridgeOrder.Healthiest => -c.Health,
            BridgeOrder.Armoured => -FighterOf(c).Armour.Weight,
            BridgeOrder.ShortestReach => WeaponOf(c).Reach + (FighterOf(c).Throwing.Weapon is null ? 0 : 10_000),
            _ => 0,
        };
    }

    /// <summary>
    /// Advances everyone by one tick: closing on the target, fleeing, and what stops the step.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>A warrior locked into an attack does not walk.</b> That is the price of committing to a
    /// strike: once you have started the move you are nailed in place even if the target flees.
    /// </para>
    /// <para>
    /// This method decides where each man <b>means</b> to go; <see cref="_space"/> says where he
    /// ends up — the push that prevents overlap and the arena's edge are its business. A man who
    /// means to stay still is settled too: someone may have walked into him.
    /// </para>
    /// </remarks>
    private void Move()
    {
        // Who left the field happened outside this method, so the space hears of it before anyone
        // moves: a man settled early in the loop must not be stopped by a body that is no longer there.
        for (int body = 0; body < _combatants.Count; body++)
        {
            if (!_leftTheSpace[body] && !_combatants[body].IsActive)
            {
                _space.Leave(body);
                _leftTheSpace[body] = true;
            }
        }

        for (int body = 0; body < _combatants.Count; body++)
        {
            Combatant c = _combatants[body];
            ArenaPoint before = c.Position;

            if (!c.IsActive)
            {
                c.SpeedThisTick = 0;
                continue;
            }

            double step = StepFor(c);

            if (c.State is CombatState.Retreating)
            {
                // The destination is beyond the exit threshold too, so the warrior does not stop on it.
                double exitX = c.Team == PlayerTeam
                    ? -(_tuning.ExitMargin * 2)
                    : _tuning.ArenaWidth + (_tuning.ExitMargin * 2);

                c.Position = c.Position.MovedToward(new ArenaPoint(exitX, c.Position.Y), step);
            }
            else if (c.State is CombatState.Backstep)
            {
                // He keeps his eyes on the man he poisoned and walks backwards out of his reach. The
                // step stops at the distance it is for: past it he would only be running away, and
                // the dose wants him near enough to strike again the moment the enemy arrives.
                if (NearestEnemy(c) is Combatant near)
                {
                    FaceToward(c, near);

                    double want = WeaponOf(c).Reach * _tuning.PreferredReachFraction
                                  * (1 + _tuning.PoisonBackstepReachShare);
                    double gap = c.Position.DistanceTo(near.Position);

                    if (gap < want)
                    {
                        c.Position = c.Position.MovedAwayFrom(near.Position, Math.Min(step, want - gap));
                    }
                }
            }
            else if (FighterOf(c).Disarming.Unarmed && !c.RetreatRequested && NearestDropped(c) is GroundWeapon dropped)
            {
                // An empty-handed warrior's first job is to find a weapon: instead of fighting with
                // his fists he walks to the blade on the ground. While walking he is not defenceless,
                // but he does not strike either — this walk is where the price is paid.
                if (c.State is CombatState.Idle)
                {
                    c.Position = c.Position.MovedToward(dropped.Position, step);
                }
                else if (c.State is CombatState.Charging && _trial.Has(TrialRules.UnarmedNoCharge))
                {
                    // He was running before there was anything to fetch, or lost the use of the hand on the way.
                    CloseIn(c, step);
                }

                TryPickUp(c);
            }
            else
            {
                CloseIn(c, step);
            }

            c.Position = _space.Settle(body, c.Position, passing: c.State is CombatState.Retreating);
            c.SpeedThisTick = before.DistanceTo(c.Position) / _tuning.TickSeconds;
        }
    }

    /// <summary>A step towards the man he is after, up to his weapon's reach.</summary>
    private void CloseIn(Combatant c, double step)
    {
        if (FindTarget(c) is Combatant target && CanAdvanceOn(c, target))
        {
            FaceToward(c, target);

            double reach = WeaponOf(c).Reach * _tuning.PreferredReachFraction;
            double gap = c.Position.DistanceTo(target.Position);

            if (gap > reach)
            {
                c.Position = c.Position.MovedToward(target.Position, Math.Min(step, gap - reach));
            }
        }
    }

    /// <summary>
    /// The accidental wound taken while leaving the arena.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Fleeing is never entirely clean: a twisted ankle, a branch taken in the dark, a wound
    /// bleeding on the way back. It <b>never kills</b> anyone — it does not push health below 1.
    /// Its purpose is not death but removing the case of "I got out without paying anything".
    /// </para>
    /// <para>
    /// This is the only non-spatial source of injury: on screen it is not a strike but a stumble.
    /// The other two sources (the enemy catching up, a throw from behind) are spatial.
    /// </para>
    /// </remarks>
    private void RollEscapeMishap(Combatant c)
    {
        if (!_rng.Chance(_tuning.EscapeMishapChance))
        {
            return;
        }

        double damage = Lerp(
            _tuning.EscapeMishapMinDamage,
            _tuning.EscapeMishapMaxDamage,
            _rng.NextDouble());

        damage = Math.Min(damage, Math.Max(0, c.Health - 1));
        if (damage <= 0)
        {
            return;
        }

        c.Health -= damage;
        FighterOf(c).Striking.Take(damage);
        Emit(new EscapeMishap(ElapsedSeconds, c.Id, damage, c.Health));
    }

    /// <summary>
    /// Can this warrior advance toward his target this tick?
    /// </summary>
    /// <remarks>
    /// <para>
    /// The rule is normally "if you are locked into a move you cannot walk" — the price of
    /// committing to a strike. <b>Against a fleeing target this rule is suspended:</b> the chaser
    /// keeps running while he swings his sword.
    /// </para>
    /// <para>
    /// The reason was measured. The rule was written for the case of two warriors standing and
    /// trading blows; in a chase, the hunter catches up and starts a move, freezes for the whole
    /// move, the fleer leaves reach in the meantime, and the sword landed on empty air <b>every
    /// single time</b>. So the enemy who caught up could never land a hit, and GDD §5's promise
    /// that "he stays defenceless throughout the escape" had no equivalent.
    /// </para>
    /// </remarks>
    /// <remarks>
    /// <para>
    /// Only during the <b>move</b>; not during recovery. With both open, the chaser never stops,
    /// his net speed stays above the fleer's the whole time and escape collapsed (measured: when
    /// outnumbered, 76% of the team that pulled out was wiped out entirely, instead of 30%).
    /// Stopping during recovery lets the chaser breathe and gives the fleer a chance to open the
    /// gap — the pursuit becomes a chase, not an execution.
    /// </para>
    /// </remarks>
    private static bool CanAdvanceOn(Combatant c, Combatant target) =>
        c.State is CombatState.Idle or CombatState.Charging
        || (target.State is CombatState.Retreating && c.State is CombatState.AttackWindup);

    /// <summary>
    /// The nearest weapon this warrior can pick up; <c>null</c> if there is none.
    /// </summary>
    /// <remarks>
    /// <b>A warrior with a weapon in hand does not search.</b> The caller already checks for being
    /// unarmed; the only filter here is that a warrior who has lost an arm cannot pick up a two-handed
    /// weapon — if he could, the weapon he picked up would turn into a fist in his hand and the walk would be wasted.
    /// On a bridge a weapon he cannot get to is not looked for either (<see cref="IsBarred"/>).
    /// </remarks>
    private GroundWeapon? NearestDropped(Combatant c)
    {
        Disarming grip = FighterOf(c).Disarming;
        GroundWeapon? best = null;
        double bestDistance = double.MaxValue;

        foreach (GroundWeapon g in _dropped)
        {
            if (!grip.CanWield(g.Weapon) || (_field.Bridge && IsBarred(c, g.Position)))
            {
                continue;
            }

            double distance = c.Position.SquaredDistanceTo(g.Position);
            if (distance < bestDistance)
            {
                best = g;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>On a bridge: does somebody stand in the way of the weapon on the ground?</summary>
    /// <remarks>
    /// Nobody gets past anybody there, so a weapon beyond another man — or so close to his feet that he keeps
    /// the seeker out of the pick-up radius — is out of the fight until he falls. Without this two empty-handed
    /// men at the head of their files each walk back into their own comrades for the weapon behind them, and
    /// the fight stands still until the stall guard (seed 8227 of the demo roster did).
    /// </remarks>
    private bool IsBarred(Combatant c, ArenaPoint weapon)
    {
        int side = Math.Sign(weapon.X - c.Position.X);
        double beyond = weapon.X + (side * (_tuning.PersonalSpace - _tuning.WeaponPickupRadius));

        foreach (Combatant other in _combatants)
        {
            if (other != c
                && other.IsActive
                && (other.Position.X - c.Position.X) * side > 0
                && (beyond - other.Position.X) * side > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>On a bridge: does a comrade stand between him and the enemy's end?</summary>
    private bool IsBehindAComrade(Combatant c)
    {
        int forward = c.Team == PlayerTeam ? 1 : -1;
        foreach (Combatant mate in _combatants)
        {
            if (mate.Team == c.Team && mate.IsActive && (mate.Position.X - c.Position.X) * forward > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Where the dropped weapon is flung: <b>behind</b> the other man.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The direction was decided by measurement and it carries the rule's cost <b>on its own</b>.
    /// If the weapon falls behind its owner, the walk to pick it up pulls the warrior back out of
    /// the fight and, in front of a slow enemy, disarming becomes a free breather — measured, the
    /// player's victory <b>rose</b> as the distance grew (94.30% → 94.55%; 94.25% without the
    /// rule). Flinging it sideways comes to the same thing (94.4%): a slow enemy cannot punish the
    /// warrior who leaves the line.
    /// </para>
    /// <para>
    /// When it falls behind the other man the cost is real: going to the weapon means going
    /// through the enemy, and personal space does not allow that. In a duel the weapon is
    /// effectively gone (7% pickup), in a crowd it can be recovered because the target is split
    /// (41%) — this is exactly where the rule bites.
    /// </para>
    /// </remarks>
    private ArenaPoint DropPoint(Combatant owner, Combatant past) =>
        past.Position.MovedAwayFrom(
            owner.Position,
            _trial.Has(TrialRules.DropDistance) ? _tuning.WeaponDropDistanceByTheBook : _tuning.WeaponDropDistance);

    /// <summary>Pulls a point inside the arena bounds — a weapon does not fall off the field.</summary>
    private ArenaPoint Clamped(ArenaPoint point) => new(
        Math.Clamp(point.X, 0, _tuning.ArenaWidth),
        Math.Clamp(point.Y, NearEdge, FarEdge));

    /// <summary>The field's edge at the smaller depth: the arena's, or the bridge's.</summary>
    private double NearEdge => _field.Bridge ? (_tuning.ArenaDepth - _tuning.BridgeWidth) / 2 : 0;

    /// <summary>The field's edge at the greater depth.</summary>
    private double FarEdge => _tuning.ArenaDepth - NearEdge;

    /// <summary>Picks up the weapon at his feet.</summary>
    /// <remarks>
    /// The moment of picking up has no duration of its own: the price is already paid — the warrior
    /// <b>walked</b> to the weapon and for that whole span he had nothing but his fists. Adding a
    /// separate window for bending down would charge the same price twice.
    /// </remarks>
    private void TryPickUp(Combatant c)
    {
        // Whether he can wield it and the count are the man's (Disarming, Phase C slice 6); the ground, and
        // whether he stands within the radius, are the fight's read.
        Disarming grip = FighterOf(c).Disarming;
        for (int i = 0; i < _dropped.Count; i++)
        {
            GroundWeapon g = _dropped[i];

            if (!grip.CanWield(g.Weapon)
                || c.Position.DistanceTo(g.Position) > _tuning.WeaponPickupRadius)
            {
                continue;
            }

            _dropped.RemoveAt(i);

            grip.PickUp(g.Weapon);

            Emit(new WeaponPickedUp(ElapsedSeconds, c.Id, g.Weapon.Name));
            return;
        }
    }

    /// <summary>
    /// The distance a warrior covers this tick.
    /// </summary>
    /// <remarks>
    /// Speed differs from warrior to warrior; that is what decides the outcome of a chase. The fleer
    /// also slows down: someone running with his back turned cannot go faster than the man facing him.
    /// </remarks>
    private double StepFor(Combatant c)
    {
        double speed = BaseMoveSpeed(c);

        if (c.State is CombatState.Retreating)
        {
            speed *= _tuning.RetreatSpeedMultiplier;
        }
        else if (c.State is CombatState.Charging)
        {
            speed *= FighterOf(c).Charging.SpeedMultiplier;
        }

        return speed * _tuning.TickSeconds;
    }

    private static double Lerp(double from, double to, double t) => from + ((to - from) * t);

    private static void FaceToward(Combatant c, Combatant target)
    {
        double dx = target.Position.X - c.Position.X;
        if (Math.Abs(dx) > double.Epsilon)
        {
            c.Facing = dx >= 0 ? 1 : -1;
        }
    }

    /// <summary>Is the attacker behind the defender?</summary>
    /// <remarks>
    /// The mechanical meaning of encircling: when you are surrounded someone is necessarily
    /// behind you, and his strike is both more accurate and heavier.
    /// </remarks>
    private static bool IsFlanking(Combatant attacker, Combatant defender)
    {
        double dx = attacker.Position.X - defender.Position.X;
        return Math.Abs(dx) > double.Epsilon && Math.Sign(dx) != defender.Facing;
    }

    /// <summary>Is the warrior close enough to strike his target?</summary>
    private bool InReach(Combatant attacker, Combatant target) =>
        attacker.Position.DistanceTo(target.Position) <= WeaponOf(attacker).Reach;

    /// <summary>
    /// The weapon in his hand right now — the man's (<see cref="Disarming"/>, Phase C slice 6). Every read of
    /// the weapon in a hand goes through here, never through <c>Combatant.Weapon</c>, whose disarm state the
    /// engine's fight no longer keeps.
    /// </summary>
    private Weapon WeaponOf(Combatant c) => FighterOf(c).Disarming.Weapon;

    /// <summary>The engine's man a resolver fighter belongs to.</summary>
    /// <remarks>
    /// A scan of the battle's few men by reference rather than a dictionary: it is read many times a tick
    /// (every weapon in a hand, every strike and blow), and slice 6 measured the dictionary at about 15-20% of
    /// the fight's wall clock. The answer is the same man either way.
    /// </remarks>
    private Fighter FighterOf(Combatant c)
    {
        Combatant[] cores = _cores;
        for (int i = 0; i < cores.Length; i++)
        {
            if (ReferenceEquals(cores[i], c))
            {
                return _fighters[i];
            }
        }

        throw new ArgumentException("Not a man of this fight.", nameof(c));
    }

    /// <summary>
    /// Has the fleeing warrior really left the arena? The edge of the frame is not enough — he
    /// has to go a little further to disappear from the screen.
    /// </summary>
    private bool HasLeftArena(Combatant c) =>
        c.Team == PlayerTeam
            ? c.Position.X <= -_tuning.ExitMargin
            : c.Position.X >= _tuning.ArenaWidth + _tuning.ExitMargin;

    // ------------------------------------------------------------------ state

    private void AdvanceState(Combatant c)
    {
        c.StateTimer -= _tuning.TickSeconds;

        // The step back is only worth walking while the dose is ticking. If the man he poisoned is
        // clean again — the dose ran out, he died, or someone nearer took his place — the walk turns
        // into plain retreat and ends here, mid-step.
        if (c.State is CombatState.Backstep && !WantsBackstep(c))
        {
            c.BeginState(CombatState.Idle, 0);
            return;
        }

        if (c.StateTimer > 0)
        {
            return;
        }

        switch (c.State)
        {
            case CombatState.Idle:
                if (c.RetreatRequested)
                {
                    BeginRetreat(c);
                    return;
                }

                StartAttack(c);
                break;

            case CombatState.AttackWindup:
                ResolveWindupEnd(c);
                break;

            case CombatState.ThrowWindup:
                ReleaseThrow(c);
                break;

            case CombatState.AttackRecovery:
            case CombatState.ThrowRecovery:
                // Recovery is over — a buffered flee command is processed now.
                if (c.RetreatRequested)
                {
                    BeginRetreat(c);
                    return;
                }

                if (WantsBackstep(c))
                {
                    c.BeginState(CombatState.Backstep, _tuning.PoisonBackstepSeconds);
                    return;
                }

                c.BeginState(CombatState.Idle, SpacingSeconds(c));
                break;

            case CombatState.Backstep:
                // The step is over: back into the decision loop, and the spacing he owes is already
                // paid — he spent it walking.
                if (c.RetreatRequested)
                {
                    BeginRetreat(c);
                    return;
                }

                StartAttack(c);
                break;

            case CombatState.Blocking:
                // The stance is over: the warrior returns to the decision loop and chooses again —
                // holding the block is one option, but the die is rolled anew every time.
                if (c.RetreatRequested)
                {
                    BeginRetreat(c);
                    return;
                }

                StartAttack(c);
                break;

            case CombatState.ChargeWindup:
                LaunchCharge(c);
                break;

            case CombatState.Charging:
                AdvanceCharge(c);
                break;

            case CombatState.Stunned:
            case CombatState.WeaponBound:
                // The stun or the bind is over: the warrior returns to the normal decision loop.
                // A flee command given in the meantime is not swallowed, it is processed here.
                if (c.RetreatRequested)
                {
                    BeginRetreat(c);
                    return;
                }

                // Whoever was caught serves his swing's recovery on top of the bind; a stun that came in
                // between has shaken him out of it.
                if (c.State is CombatState.WeaponBound && FighterOf(c).Catching.OwedRecovery is > 0 and double owed)
                {
                    FighterOf(c).Catching.OwedRecovery = 0;
                    c.BeginState(CombatState.AttackRecovery, owed);
                    return;
                }

                c.BeginState(CombatState.Idle, SpacingSeconds(c));
                break;

            case CombatState.Retreating:
                // The escape now ends by distance, not by a timer: he really has to leave the
                // arena.
                if (HasLeftArena(c))
                {
                    RollEscapeMishap(c);
                    c.BeginState(CombatState.Escaped, 0);
                    Emit(new WarriorEscaped(ElapsedSeconds, c.Id));
                }
                else
                {
                    c.BeginState(CombatState.Retreating, _tuning.TickSeconds);
                }

                break;

            case CombatState.Escaped:
            case CombatState.Dead:
            default:
                break;
        }
    }

    /// <summary>Does he step back out of reach now, instead of standing in it?</summary>
    /// <remarks>
    /// <para>
    /// The question is not "is my man poisoned" but <b>"would another strike be wasted"</b>. Poison
    /// stops at <see cref="CombatTuning.PoisonMaxDose"/>: once the man in front of him carries that
    /// much, the next strike's dose goes nowhere and all the strike buys is the blade's own damage —
    /// seven points, on a knife built to be a delivery and not a weapon. That is the moment the walk
    /// is worth taking, and the moment it stops being worth it is when the dose has burned down far
    /// enough for a fresh one to land. He is not counting seconds; he is waiting for his poison to be
    /// worth something again, and <see cref="CombatTuning.PoisonBackstepSeconds"/> is only the ceiling
    /// on how long he will wait before going back in regardless.
    /// </para>
    /// <para>
    /// It reads <b>his own target</b> and not the nearest body. On a crowded field the nearest man is
    /// often a teammate's fight, and a poisoner who stepped back because someone else's opponent was
    /// dosed would be walking away from a fresh man he could have poisoned.
    /// </para>
    /// </remarks>
    private bool WantsBackstep(Combatant c)
    {
        if (_tuning.PoisonBackstepSeconds <= 0 || !WeaponOf(c).IsPoisoned || _tuning.PoisonMaxDose <= 0)
        {
            return false;
        }

        Combatant? target = FindTarget(c);
        if (target is null)
        {
            return false;
        }

        Poison dose = FighterOf(target).Poison;
        if (!dose.IsPoisoned)
        {
            return false;
        }

        return dose.Dose >= _tuning.PoisonMaxDose * _tuning.PoisonBackstepHeadroom;
    }

    /// <summary>The nearest enemy still on the field, or <c>null</c>.</summary>
    /// <remarks>
    /// A plain loop for the same reason the two helpers below are: this is read on the hot path and
    /// the hot path must not allocate.
    /// </remarks>
    private Combatant? NearestEnemy(Combatant c)
    {
        Combatant? best = null;
        double bestDistance = double.MaxValue;

        foreach (Combatant other in _combatants)
        {
            if (other.Team == c.Team || !other.IsActive || other.State is CombatState.Retreating)
            {
                continue;
            }

            double distance = c.Position.DistanceTo(other.Position);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = other;
            }
        }

        return best;
    }

    private void StartAttack(Combatant attacker)
    {
        // The decision step: the target is weighed again here. An enemy who is wounded, whose
        // armour has broken, or on whom teammates have piled up is only noticed here.
        Combatant? target = ChooseTarget(FighterOf(attacker));

        if (target is null)
        {
            Wait(attacker);
            return;
        }

        // The opening is refreshed at every decision step — even while in reach. There is no
        // opening while in reach, so when he leaves the fight and distance opens again, that
        // counts as a new opening and the warrior makes his decision anew.
        // The room to gather is the fight's read; whether the opening is new is the man's (Charging, slice 8).
        Charging charge = FighterOf(attacker).Charging;
        bool openingIsNew = charge.SeeOpening(HasRoomToGather(attacker));

        // If out of reach he keeps closing — but if he has something to throw, he throws it.
        // Throwing's real job is filling this gap: closing and fleeing are no longer free.
        if (!InReach(attacker, target))
        {
            if (InThrowRange(attacker, target))
            {
                BeginThrow(attacker, target);
            }
            else if (ShouldCharge(attacker, charge, target, openingIsNew) && !FetchesInstead(attacker))
            {
                BeginCharge(attacker, charge, target);
            }
            else
            {
                Wait(attacker);
            }

            return;
        }

        // The third option of a warrior in reach: waiting instead of striking. The decision comes
        // out of the Defence stat — the way the charge comes out of Aggression (docs/GDD.md §5).
        Guard guard = FighterOf(attacker).Guard;
        if (ShouldBlock(attacker, guard))
        {
            guard.Raise();
            attacker.BeginState(CombatState.Blocking, _tuning.BlockSeconds);
            Emit(new BlockRaised(ElapsedSeconds, attacker.Id));
            return;
        }

        guard.Strike();

        attacker.BeginState(
            CombatState.AttackWindup,
            AttackCycleSeconds(attacker) * _tuning.WindupFraction);

        Emit(new AttackStarted(ElapsedSeconds, attacker.Id, target.Id));
    }

    /// <summary>Does the warrior go into a block stance at this decision step?</summary>
    /// <remarks>
    /// <para>
    /// The condition for taking the stance is not a threat but a <b>move that is read</b>: an
    /// enemy being in reach is not enough, that enemy's sword must be gathered. Had the condition
    /// been proximity alone, the stance would be taken blindly — measured, it met only 0.20 blows
    /// per warrior; the remaining stances ate the attack cycle without stopping anything. In that
    /// form the block was the Defence stat's punishment, not its return.
    /// </para>
    /// <para>
    /// The condition is read not from his own reach but from <b>the larger of the two</b>: the
    /// warrior with a short knife standing against a long-hafted enemy is under threat too, and he
    /// is the one who most needs to block. A running charge counts as gathering — the arrival blow is a strike too.
    /// </para>
    /// <para>
    /// A warrior who wants to pull out does not block: the key is an order to leave, and taking
    /// the stance would delay it (docs/GDD.md §5 interruption table).
    /// </para>
    /// <para>
    /// The read of the incoming swing is the fight's; the rhythm and the die are the man's
    /// (<see cref="Guard"/>, Phase C slice 4).
    /// </para>
    /// </remarks>
    private bool ShouldBlock(Combatant c, Guard guard)
    {
        if (!guard.MayRaise(c.RetreatRequested))
        {
            return false;
        }

        bool swingIncoming = false;

        foreach (Combatant enemy in _combatants)
        {
            if (enemy.Team == c.Team || !enemy.IsActive || enemy.State is CombatState.Retreating)
            {
                continue;
            }

            // What is read is the gathering window: the sword went back and has not come down yet.
            if (enemy.State is not (CombatState.AttackWindup or CombatState.Charging))
            {
                continue;
            }

            if (c.Position.DistanceTo(enemy.Position) <= Math.Max(WeaponOf(c).Reach, WeaponOf(enemy).Reach))
            {
                swingIncoming = true;
                break;
            }
        }

        return swingIncoming && guard.Rises(c.Stats, _rng);
    }

    private void ResolveWindupEnd(Combatant attacker)
    {
        Combatant? target = FindTarget(attacker);
        if (target is not null)
        {
            // The cost and the count are the man's (Striking, Phase C slice 7); the reach is the fight's read.
            Striking strikes = FighterOf(attacker).Striking;
            attacker.Stamina = Math.Max(0, attacker.Stamina - strikes.StaminaCost);
            strikes.Attack();

            // If the target left reach during the move, the sword lands on empty air. The price of
            // committing to a strike: while the target flees you are nailed in place.
            if (InReach(attacker, target))
            {
                ResolveStrike(attacker, target);
            }
            else
            {
                Emit(new AttackMissed(ElapsedSeconds, attacker.Id, target.Id));
            }
        }

        // A man whose strike was caught is bound for the lock's whole length (docs/GDD.md §7): the bind takes
        // the recovery's place, and he goes back to the decision loop when it lets him go. With
        // TrialRules.BindThenRecovery the recovery is owed, and he serves it after the bind.
        bool bound = attacker.State is CombatState.WeaponBound && Fixes(ResolverFixes.Bind);

        if (bound && _trial.Has(TrialRules.BindThenRecovery))
        {
            FighterOf(attacker).Catching.OwedRecovery =
                AttackCycleSeconds(attacker) * (1 - _tuning.WindupFraction);
        }

        if (attacker.State != CombatState.Dead && !bound)
        {
            attacker.BeginState(
                CombatState.AttackRecovery,
                AttackCycleSeconds(attacker) * (1 - _tuning.WindupFraction));
        }
    }

    // ---------------------------------------------------------------- charge

    /// <summary>
    /// Does the warrior launch a charge at this decision moment?
    /// </summary>
    /// <remarks>
    /// <para>
    /// Only if the opening has <b>just appeared</b> and the die holds (docs/GDD.md §4). A warrior
    /// under a flee command does not charge — we do not want him caught between two commitments.
    /// </para>
    /// <para>
    /// <b>The die is rolled per opening, not per second.</b> If it were rolled again at every
    /// decision step for as long as the opening lasted, charge frequency would depend on how long
    /// the warrior loitered in the opening; and loitering time is the speed at which he closes
    /// distance. Measured: such a warrior charged <b>less often</b> the faster he was (2.20 per
    /// fight at Speed 0, 1.20 at Speed 100) and that fall exactly cancelled the damage increase
    /// tied to speed — the <c>Speed</c> axis measured as inert. Deciding once when he sees the
    /// opportunity is both more believable and independent of speed.
    /// </para>
    /// <para>
    /// <b>A fleeing target is not charged</b>, and if the target starts fleeing during the charge
    /// the move is wasted. Measured: otherwise the charge is not a move but a <b>chasing tool</b>,
    /// the 1.6x speed disables escape's only tuning knob (<c>RetreatSpeedMultiplier</c>) and
    /// docs/GDD.md §5's ladder <b>inverted</b> — pressing early became more lethal than pressing
    /// late.
    /// </para>
    /// <para>
    /// <b>Throwing takes priority:</b> a warrior with a projectile throws it, he does not charge.
    /// Closing distance is not the ranged warrior's problem to solve; the charge is the answer
    /// given to distance by the one who cannot hit from afar.
    /// </para>
    /// <para>
    /// The rule, the chance and the die are the man's (<see cref="Charging.Launches"/>, Phase C slice 8).
    /// </para>
    /// </remarks>
    private bool ShouldCharge(Combatant c, Charging charge, Combatant target, bool openingIsNew) =>
        charge.Launches(c.Stats, c.RetreatRequested, target.State is CombatState.Retreating, openingIsNew, _rng);

    /// <summary>
    /// Empty-handed with a weapon to fetch: he does what he would have done had the charge's die said no.
    /// </summary>
    /// <remarks>
    /// <see cref="TrialRules.UnarmedNoCharge"/>. <see cref="Move"/> walks such a man to the weapon, and only from
    /// <see cref="CombatState.Idle"/>, so without the rule his run stood still until its limit. It is asked after
    /// the die, which is rolled as before. With nothing to fetch he still charges with his fists.
    /// </remarks>
    private bool FetchesInstead(Combatant c) =>
        _trial.Has(TrialRules.UnarmedNoCharge)
        && FighterOf(c).Disarming.Unarmed
        && NearestDropped(c) is not null;

    /// <summary>
    /// Is there enough room to finish the windup?
    /// </summary>
    /// <remarks>
    /// <para>
    /// The charge's trigger is <b>not a fixed distance threshold but an assessment of the
    /// opportunity</b> (docs/GDD.md §4): "nobody can hit me right now and I have time to finish my
    /// windup." What is asked of every active enemy is how long it would take him to become able
    /// to strike: <c>(distance − his reach) ÷ his speed</c>. If anyone can do that in less than the
    /// windup, there is no opening.
    /// </para>
    /// <para>
    /// The distance needed is thus <b>derived</b>: <c>reach + speed × windup</c>. No hand-picked
    /// threshold is needed, and no separate crowd restriction either — if three enemies can reach
    /// you there is no opening anyway. Measured: the old hand-locked 320 was the middle of the
    /// 287-327 band this formula produces for the current roster.
    /// </para>
    /// <para>
    /// <b>A deliberate blind spot:</b> the calculation only sees threats that come on foot. An
    /// enemy with a projectile can break the windup regardless of distance, and we do not want the
    /// warrior to know that in advance — this is what makes the ranged enemy the charge's natural counter.
    /// </para>
    /// </remarks>
    private bool HasRoomToGather(Combatant c)
    {
        // In a file there is only a comrade's back to run at; his turn comes when the man in front is gone.
        if (_field.Bridge && IsBehindAComrade(c))
        {
            return false;
        }

        foreach (Combatant enemy in _combatants)
        {
            // Someone fleeing is not a threat: he is going to the exit, not to you.
            if (enemy.Team == c.Team || !enemy.IsActive || enemy.State is CombatState.Retreating)
            {
                continue;
            }

            double gap = c.Position.DistanceTo(enemy.Position) - WeaponOf(enemy).Reach;

            if (gap <= 0 || gap / BaseMoveSpeed(enemy) <= _tuning.ChargeWindupSeconds)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>This warrior's travel per second without state multipliers, on the ground he is on.</summary>
    private double BaseMoveSpeed(Combatant c) => Footing(c) * Lerp(
        _tuning.MoveSpeedAtZeroSpeed,
        _tuning.MoveSpeedAtMaxSpeed,
        Math.Clamp(FighterOf(c).Losses.Stats.Speed / 100.0, 0, 1))
        * (1 - (PoisonGrip(c) * _tuning.PoisonSlowAtMaxDose));

    /// <summary>What the ground leaves of his walk: mud slows everyone, and heavy kit again on top.</summary>
    /// <remarks>The weight is only read where it matters: this is asked for every man on every tick.</remarks>
    private double Footing(Combatant c) => _field.ArmorPenalty > 0
        ? _field.Speed * Math.Max(0, 1 - (ArmorLoad(c) * _field.ArmorPenalty))
        : _field.Speed;

    /// <summary>
    /// The attack cycle stretched by the weight of the armour — which mud makes heavier — and by the sickness.
    /// </summary>
    private double AttackCycleSeconds(Combatant c) => WeaponOf(c).AttackSeconds
        * (1 + (ArmorLoad(c) * (_tuning.ArmorAttackSlowdownAtFullWeight + _field.ArmorPenalty)))
        * (1 + (PoisonGrip(c) * _tuning.PoisonSlowAtMaxDose));

    /// <summary>How far the dose in this warrior's blood has gone, as a share of the cap (0-1).</summary>
    /// <remarks>
    /// The one reading the three affliction shares are taken from; the rule is <see cref="Poison.Grip"/>.
    /// </remarks>
    private double PoisonGrip(Combatant c) => FighterOf(c).Poison.Grip;

    /// <summary>His Accuracy as the dose and the dark leave it.</summary>
    private double SickenedAccuracy(Combatant c) => SickenedAccuracy(FighterOf(c));

    /// <inheritdoc cref="SickenedAccuracy(Combatant)"/>
    private double SickenedAccuracy(Fighter f) => Sickened(f, f.Losses.Stats.Accuracy);

    /// <summary>The same, for the hit die of his own blows and throws (<see cref="Losses.HitAccuracy"/>).</summary>
    private double HitAccuracy(Fighter f) => Sickened(f, f.Losses.HitAccuracy);

    private double Sickened(Fighter f, double accuracy) =>
        accuracy * (1 - (f.Poison.Grip * _tuning.PoisonAccuracyPenaltyAtMaxDose)) * _field.Accuracy;

    /// <summary>His Evasion as the dose leaves it.</summary>
    private double SickenedEvasion(Fighter f) =>
        f.Losses.Stats.Evasion * (1 - (f.Poison.Grip * _tuning.PoisonEvasionPenaltyAtMaxDose));

    /// <summary>The armour's ratio to full weight (0-1). All penalties are read from this.</summary>
    private double ArmorLoad(Combatant c) => _tuning.ArmorWeightAtFullPenalty <= 0
        ? 0
        : Math.Clamp(FighterOf(c).Armour.Weight / _tuning.ArmorWeightAtFullPenalty, 0, 1);

    /// <summary>
    /// The charge starts: the man commits to the target and counts it (<see cref="Charging.Begin"/>); the fight
    /// turns him, sets his state and tells it.
    /// </summary>
    private void BeginCharge(Combatant c, Charging charge, Combatant target)
    {
        FaceToward(c, target);
        charge.Begin(target.Id, ElapsedSeconds);

        if (charge.WindupSeconds > 0)
        {
            c.BeginState(CombatState.ChargeWindup, charge.WindupSeconds);
            Emit(new ChargeStarted(ElapsedSeconds, c.Id, target.Id));
            return;
        }

        c.BeginState(CombatState.Charging, _tuning.TickSeconds);
        Emit(new ChargeStarted(ElapsedSeconds, c.Id, target.Id));
        Emit(new ChargeLaunched(ElapsedSeconds, c.Id, target.Id));
    }

    /// <summary>
    /// The windup is full: the run starts. If the target was lost in the meantime the move is wasted.
    /// </summary>
    private void LaunchCharge(Combatant c)
    {
        Charging charge = FighterOf(c).Charging;
        Combatant? target = ChargeTargetOf(charge);

        if (target is null || !target.IsActive || target.State is CombatState.Retreating)
        {
            EndCharge(c, charge, connected: false);
            return;
        }

        FaceToward(c, target);
        c.BeginState(CombatState.Charging, _tuning.TickSeconds);
        Emit(new ChargeLaunched(ElapsedSeconds, c.Id, target.Id));
    }

    /// <summary>
    /// A heavy blow scatters the windup: the run never starts, the damage multiplier is not earned.
    /// </summary>
    /// <remarks>
    /// <b>No threshold: every blow that lands scatters it.</b> The heavy-blow threshold
    /// (<see cref="CombatTuning.GrievousSeverityThreshold"/>) was tried first and measured at
    /// <b>0.0%</b> — blows landing on a fresh warrior almost never reach that threshold, so the
    /// rule was written down and never fired. With the hit criterion, 23.6% of windups scatter.
    /// The warrior cannot evade during it anyway, so "was he hit, then it scattered" reads as a
    /// single rule and spawns no new balance number.
    /// </remarks>
    private void BreakChargeWindup(Combatant c)
    {
        FighterOf(c).Charging.Break();
        Emit(new ChargeBroken(ElapsedSeconds, c.Id));

        if (c.RetreatRequested)
        {
            BeginRetreat(c);
            return;
        }

        c.BeginState(CombatState.Idle, SpacingSeconds(c));
    }

    /// <summary>
    /// Advances a charge by one tick: the free hits taken along the way, arrival, and missing.
    /// </summary>
    /// <remarks>
    /// Like pulling out, it is rebuilt tick by tick; what decides when the charge ends is not
    /// duration but <b>distance</b>.
    /// </remarks>
    private void AdvanceCharge(Combatant c)
    {
        Charging charge = FighterOf(c).Charging;
        RollChargeOpportunities(c, charge);

        if (!c.IsActive || c.State != CombatState.Charging)
        {
            return;
        }

        Combatant? target = ChargeTargetOf(charge);

        if (target is null || !target.IsActive || target.State is CombatState.Retreating)
        {
            EndCharge(c, charge, connected: false);
            return;
        }

        if (InReach(c, target))
        {
            // The momentum is caught at the moment of impact, on the man (Charging.Arrive); the walk is
            // the fight's read.
            charge.Arrive(BaseMoveSpeed(c));
            Emit(new ChargeConnected(ElapsedSeconds, c.Id, target.Id));

            c.BeginState(
                CombatState.AttackWindup,
                AttackCycleSeconds(c) * _tuning.WindupFraction);

            Emit(new AttackStarted(ElapsedSeconds, c.Id, target.Id));
            return;
        }

        if (charge.RunsOut())
        {
            EndCharge(c, charge, connected: false);
            return;
        }

        c.BeginState(CombatState.Charging, _tuning.TickSeconds);
    }

    /// <summary>
    /// The free hit of the enemies the charging warrior runs past.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The same mechanic as the escape window (see <see cref="BeginRetreat"/>): a warrior who
    /// drops his defence owes a hit to everyone whose reach he enters. <b>Once</b> per enemy per
    /// charge — otherwise the enemy run past would strike on every tick.
    /// </para>
    /// <para>
    /// <b>The target is separate.</b> An enemy passed on the way always gets his hit; the charge's
    /// target can only answer if <see cref="CombatTuning.ChargeTargetCounterChance"/> holds.
    /// Hitting a body going past you is easy, meeting a body coming at you at exactly the right
    /// moment is hard (docs/GDD.md §4). The die is rolled once per charge: a target who misses it
    /// finds no second chance in the same run.
    /// </para>
    /// <para>
    /// A man who cannot strike (<see cref="CanTakeFreeHit"/>) does not spend his hit by it: if he recovers
    /// while the runner is still in his reach, it is still owed.
    /// </para>
    /// </remarks>
    private void RollChargeOpportunities(Combatant c, Charging charge)
    {
        foreach (Combatant hunter in _combatants)
        {
            if (hunter.Team == c.Team
                || !hunter.IsActive
                || !CanTakeFreeHit(hunter)
                || !InReach(hunter, c)
                || !charge.PassesBy(hunter.Id))
            {
                continue;
            }

            // Meeting it head-on is hard: the target's counter-hit is rare, the passers-by's is not.
            if (charge.IsTarget(hunter.Id) && !charge.Countered(_rng))
            {
                continue;
            }

            Emit(new OpportunityAttack(ElapsedSeconds, hunter.Id, c.Id));
            FighterOf(hunter).Striking.Attack();
            charge.OweHit();
            ResolveStrike(hunter, c);

            if (!c.IsActive)
            {
                return;
            }
        }
    }

    /// <summary>Is he in a state to take a free hit at a man who flees or charges past?</summary>
    /// <remarks>
    /// "Every enemy in range" (docs/GDD.md §4, §5) is every enemy who can strike at all: a stunned man and a
    /// man whose weapon is caught do not (§7), and a man running for the exit has his back turned (§5). They
    /// are the three states in which he cannot defend himself either (<see cref="Combatant.CanDefend"/>).
    /// Whatever else he is doing, his blade is his own and the hit stands.
    /// </remarks>
    private bool CanTakeFreeHit(Combatant hunter) => hunter.CanDefend || !Fixes(ResolverFixes.FreeHits);

    /// <summary>The target the charge committed to — returned even if dead, so the caller can report the miss.</summary>
    private Combatant? ChargeTargetOf(Charging charge)
    {
        if (charge.Target is not WarriorId id)
        {
            return null;
        }

        foreach (Combatant other in _combatants)
        {
            if (other.Id == id)
            {
                return other;
            }
        }

        return null;
    }

    /// <summary>The charge ended without reaching the target — the bonus is not spent, the warrior is left exposed.</summary>
    private void EndCharge(Combatant c, Charging charge, bool connected)
    {
        charge.Clear();

        if (!connected)
        {
            Emit(new ChargeMissed(ElapsedSeconds, c.Id));
        }

        if (c.RetreatRequested)
        {
            BeginRetreat(c);
            return;
        }

        c.BeginState(CombatState.Idle, SpacingSeconds(c));
    }

    /// <summary>
    /// The escape begins; <b>every enemy in reach</b> earns a free hit.
    /// </summary>
    /// <remarks>
    /// It existed so that "I pressed the key = I am safe" would not hold; with space it gained its
    /// real meaning: <b>if you are surrounded, the price of fleeing is three free hits.</b> Pulling
    /// out before being encircled is now a real decision.
    /// </remarks>
    private void BeginRetreat(Combatant c)
    {
        Charging charge = FighterOf(c).Charging;
        if (c.State is CombatState.Charging or CombatState.ChargeWindup)
        {
            // The move was cut short: the bonus is not spent, the hits taken do not come back.
            charge.Clear();
            Emit(new ChargeMissed(ElapsedSeconds, c.Id));
        }

        charge.Clear();
        c.BeginState(CombatState.Retreating, _tuning.TickSeconds);
        Emit(new RetreatStarted(ElapsedSeconds, c.Id));

        foreach (Combatant hunter in _combatants)
        {
            if (hunter.Team == c.Team || !hunter.IsActive || !CanTakeFreeHit(hunter) || !InReach(hunter, c))
            {
                continue;
            }

            Emit(new OpportunityAttack(ElapsedSeconds, hunter.Id, c.Id));
            FighterOf(hunter).Striking.Attack();

            // The count is the charge's price (docs/GDD.md §4); what a retreat costs is not part of it.
            if (!Fixes(ResolverFixes.ChargeCount))
            {
                charge.OweHit();
            }

            ResolveStrike(hunter, c);

            if (!c.IsActive)
            {
                return;
            }
        }
    }

    /// <summary>There is nobody to strike — he waits a short while and looks again.</summary>
    private static void Wait(Combatant c) => c.BeginState(CombatState.Idle, 0.2);

    // -------------------------------------------------------------- throwing

    /// <summary>Is the target outside melee reach but inside throwing range?</summary>
    /// <remarks>The ammunition and the range are the man's (<see cref="Throwing"/>, Phase C slice 7).</remarks>
    private bool InThrowRange(Combatant attacker, Combatant target) =>
        FighterOf(attacker).Throwing.InRange(attacker.Position, target.Position);

    private void BeginThrow(Combatant attacker, Combatant target)
    {
        Throwing throwing = FighterOf(attacker).Throwing;
        ThrownWeapon thrown = throwing.Weapon!;

        FaceToward(attacker, target);
        attacker.BeginState(CombatState.ThrowWindup, throwing.WindupSeconds(thrown));
        Emit(new AttackStarted(ElapsedSeconds, attacker.Id, target.Id));
    }

    /// <summary>The move is over: the projectile takes off. From here on it is the flight's job.</summary>
    private void ReleaseThrow(Combatant attacker)
    {
        // The ammunition, the count and the throw's timings are the man's (Throwing, Striking, Phase C slice 7);
        // the projectile in the air is the fight's.
        Fighter f = FighterOf(attacker);
        Throwing throwing = f.Throwing;
        ThrownWeapon? thrown = throwing.Weapon;
        Combatant? target = FindTarget(attacker);

        if (thrown is not null && target is not null && throwing.CanThrow)
        {
            throwing.Release();
            f.Striking.Attack();

            double distance = attacker.Position.DistanceTo(target.Position);
            double flight = throwing.FlightSeconds(thrown, distance);

            _projectiles.Add(new Projectile(attacker, target, thrown, attacker.Position, flight));
            Emit(new ProjectileLaunched(
                ElapsedSeconds,
                attacker.Id,
                target.Id,
                thrown.Name,
                attacker.Position,
                target.Position,
                flight));
        }

        if (attacker.State != CombatState.Dead)
        {
            attacker.BeginState(CombatState.ThrowRecovery, throwing.RecoverySeconds(thrown));
        }
    }

    /// <summary>
    /// Advances the projectiles in the air by one tick and resolves the ones that arrive.
    /// </summary>
    /// <remarks>
    /// The list order is preserved: if two projectiles arrive on the same tick, which is handled
    /// first depends on the order they were thrown. Were it random, the same seed would not give the same fight.
    /// </remarks>
    private void AdvanceProjectiles()
    {
        if (_projectiles.Count == 0)
        {
            return;
        }

        for (int i = 0; i < _projectiles.Count; i++)
        {
            Projectile p = _projectiles[i];
            p.SecondsToImpact -= _tuning.TickSeconds;

            if (p.SecondsToImpact > 0)
            {
                continue;
            }

            ResolveProjectile(p);
            _projectiles.RemoveAt(i--);
        }
    }

    /// <summary>
    /// The outcome of an arriving projectile.
    /// </summary>
    /// <remarks>
    /// During the flight the target may have died, fled or left range — the projectile is then
    /// wasted. There is no evasion: a warrior who cannot see what is coming cannot slip it, his
    /// defence is only his armour and the distance.
    /// </remarks>
    private void ResolveProjectile(Projectile p)
    {
        Combatant attacker = p.Attacker;
        Combatant target = p.Target;

        Fighter thrower = FighterOf(attacker);
        if (!target.IsActive
            || attacker.Position.DistanceTo(target.Position) > thrower.Throwing.RangeOf(p.Weapon))
        {
            Emit(new ProjectileMissed(ElapsedSeconds, attacker.Id, target.Id));
            return;
        }

        // The planted shield stops the throw before it is asked whether it was a good one (docs/GDD.md §4).
        if (_field.Covers(p.Origin, target.Position) && _rng.Chance(_tuning.TateProtection))
        {
            Emit(new ProjectileMissed(ElapsedSeconds, attacker.Id, target.Id));
            return;
        }

        // The hit die is the thrower's (Throwing, Phase C slice 7); the distances are the fight's read.
        if (!thrower.Throwing.Lands(
                p.Weapon,
                HitAccuracy(thrower),
                attacker.Position.DistanceTo(target.Position),
                target.CanDefend,
                _rng,
                thrower.Losses.HitShare))
        {
            Emit(new ProjectileMissed(ElapsedSeconds, attacker.Id, target.Id));
            return;
        }

        // Strength does not enter into throwing: what drives the javelin is the throw itself, not the arm.
        ApplyBlow(
            thrower,
            FighterOf(target),
            p.Weapon.Damage,
            p.Weapon.DismembermentFactor,
            p.Weapon.StunFactor,
            p.Weapon.Poison,
            BlowSource.Projectile);
    }

    // ------------------------------------------------------------- resolution

    private void ResolveStrike(Combatant attacker, Combatant defender)
    {
        if (!defender.IsActive)
        {
            return;
        }

        // The hit die, the damage and the stamina factor are the striker's (Striking, Phase C slice 7); the
        // flank is the fight's read; the charge's momentum is the striker's (Charging, slice 8).
        Fighter striker = FighterOf(attacker);
        Fighter struck = FighterOf(defender);
        Striking strikes = striker.Striking;
        double staminaFactor = strikes.StaminaFactor(attacker.Stamina, attacker.Stats.MaxStamina);

        // The charge bonus is spent even on a miss: momentum is used once. It is never applied to
        // a target who has started fleeing — momentum comes from crashing into an enemy who stands
        // his ground, not into one who turns his back. Measured: with the bonus applying to fleers
        // too, the charge made the key pressed at first contact more lethal than pressing late and
        // inverted GDD §5's ladder.
        double chargeMultiplier = striker.Charging.SpendMomentum(defender.State is CombatState.Retreating);

        // 1) Hit
        bool flanking = IsFlanking(attacker, defender);
        if (!strikes.Lands(
                HitAccuracy(striker), staminaFactor, defender.CanDefend, flanking, _rng, striker.Losses.HitShare))
        {
            Emit(new AttackMissed(ElapsedSeconds, attacker.Id, defender.Id));
            return;
        }

        // 2) Catching — tried BEFORE evasion. Catching is committed defence: the warrior goes into
        // the incoming weapon. Had it come after evasion the rule would never bite; evasion would
        // already have held and the jitte would stay "the last resort of the one who cannot evade" —
        // whereas its real return is locking the attacker down.
        if (TryCatch(attacker, defender, flanking))
        {
            return;
        }

        // 3) Block — a warrior in the stance does not evade, he meets the blow. It comes BEFORE
        // evasion because a block is not a die but a commitment: the warrior has already chosen his
        // move. Placed after, evasion would already have erased some of the blows the block holds
        // and the stance's measured value would fall below its own cost.
        bool blocking = !flanking && defender.State is CombatState.Blocking;

        // 4) Evasion — no evading while pulling out, and no evading a strike from behind. The rule and
        // its count are the man's (Dodge, Phase C slice 5); the flank is the fight's read.
        Dodge dodge = struck.Dodge;
        bool gathering = defender.State is CombatState.ChargeWindup && _trial.Has(TrialRules.NoWindupDodge);
        if (!gathering
            && dodge.MayTry(blocking, flanking, defender.CanDefend, defender.Stamina)
            && dodge.Slips(SickenedEvasion(struck), _rng))
        {
            dodge.Slip();
            defender.Stamina -= dodge.StaminaCost;
            Emit(new AttackDodged(ElapsedSeconds, attacker.Id, defender.Id));
            return;
        }

        // 5) Damage — the blow first lands on a region (armour and dismemberment are read from it)
        Weapon weapon = striker.Disarming.Weapon;
        double raw = strikes.Damage(weapon, striker.Losses.Stats.Strength, staminaFactor, flanking, chargeMultiplier)
                     * struck.Striking.Surprise;

        // How much the stance holds is read from the weapon in the warrior's hand: a long haft meets
        // the blow with its shaft, a fist meets almost nothing.
        double dismemberment = weapon.DismembermentFactor;
        double stun = weapon.StunFactor;

        if (blocking)
        {
            Guard guard = struck.Guard;
            double shoulders = _trial.Has(TrialRules.ShoulderBlock) ? struck.Armour.Shoulders : 0;
            guard.Meet(struck.Disarming.Weapon, ref raw, ref dismemberment, ref stun, shoulders);

            defender.Stamina = Math.Max(0, defender.Stamina - guard.StaminaCost);
        }

        ApplyBlow(
            striker,
            struck,
            raw,
            dismemberment,
            stun,
            weapon.Poison,
            BlowSource.Melee,
            blocking);
    }

    /// <summary>
    /// Rolls the catch die; if it holds, it erases the strike and binds the attacker.
    /// </summary>
    /// <returns>True if the strike was caught — the caller stops there.</returns>
    /// <remarks>
    /// <para>
    /// This is the gap GDD §4 left when it rejected the shield: a hand-carried shield was not common
    /// in Japanese warfare, but there was an implement that <b>stopped</b> the incoming sword. The die
    /// feeds on three things — the grip of the defender's implement (<c>CatchSkill</c>), how catchable
    /// the attacker's weapon is (<c>CatchFactor</c>) and the defender's <b>Accuracy</b>. Evasion hangs
    /// on Evasion while catching hangs on Accuracy deliberately: if both defensive axes fed off the
    /// same stat, the equipment decision would be a copy of the stat decision.
    /// </para>
    /// <para>
    /// There are three protective rules. <b>Only melee is caught</b> — a projectile in the air does
    /// not seat in the hook. <b>A strike from behind is not caught</b>: a weapon you cannot see cannot
    /// be held, and if the rule worked here too the price of being encircled (§5) would be erased.
    /// <b>A warrior pulling out does not catch</b> — someone running with his back turned does not go
    /// into the other man's weapon, and as with stun no new die is placed on top of the escape promise.
    /// </para>
    /// </remarks>
    private bool TryCatch(Combatant attacker, Combatant defender, bool flanking)
    {
        // The rule, its die and its counts are the men's (Catching, Phase C slice 5); the flank is the
        // fight's read. The class is the system's one hard zero: a warrior with no class does not catch
        // even with a jitte in his hand, while a torite holding the wrong thing still catches, badly.
        Catching catching = FighterOf(defender).Catching;
        if (!catching.MayTry(
                flanking,
                defender.CanDefend,
                defender.RetreatRequested,
                defender.Warrior.Class,
                defender.Stamina))
        {
            return false;
        }

        Weapon caught = WeaponOf(attacker);
        if (!catching.Holds(WeaponOf(defender), caught, SickenedAccuracy(defender), _rng))
        {
            return false;
        }

        defender.Stamina -= catching.StaminaCost;
        catching.Hold(FighterOf(attacker).Catching);

        // The warrior who is caught loses his charge too — a bound arm carries no momentum.
        FighterOf(attacker).Charging.Clear();

        // The hook does not only hold: it levers the weapon out of the palm. Disarming does not stack
        // ON TOP OF the bind, it takes its PLACE — with the weapon gone the bind is released too, and
        // the attacker is free but unarmed. Stacked, the catching implement would take both the window
        // and the weapon on a single die, and what it loses in damage would be more than repaid.

        double disarmChance = catching.LeverChance(caught);
        if (disarmChance > 0 && _rng.Chance(Math.Clamp(disarmChance, 0, 1)))
        {
            DropWeapon(attacker, defender, past: defender);
            return true;
        }

        // A free hit caught while he was still recovering from his last swing cuts into that recovery.
        FighterOf(attacker).Catching.OwedRecovery =
            attacker.State is CombatState.AttackRecovery && _trial.Has(TrialRules.BindThenRecovery)
                ? attacker.StateTimer
                : 0;

        attacker.BeginState(CombatState.WeaponBound, catching.BindSeconds);
        Emit(new AttackCaught(
            ElapsedSeconds, attacker.Id, defender.Id, catching.BindSeconds));

        return true;
    }

    /// <summary>The source of the blow — it only decides which event is emitted.</summary>
    private enum BlowSource
    {
        Melee,
        Projectile,
    }

    /// <summary>
    /// Applies the outcome of a blow that has landed: region, armour, damage, dismemberment tree.
    /// </summary>
    /// <remarks>
    /// Melee and throwing go through the <b>same</b> path. Written separately, reading armour by
    /// region or the heavy-blow tree would need maintenance in two places and one of them would
    /// quietly fall behind.
    /// </remarks>
    private void ApplyBlow(
        Fighter striker,
        Fighter struck,
        double rawDamage,
        double dismembermentFactor,
        double stunFactor,
        double poison,
        BlowSource source,
        bool blocked = false)
    {
        // Where it lands, what Defence and the piece leave of it, the dice and the counts are the men's
        // (Striking, Phase C slice 7); the order of the dice, the health and the events are the fight's.
        Combatant attacker = striker.Core;
        Combatant defender = struck.Core;
        Striking taken = struck.Striking;
        HitLocation location = taken.Location(_rng);
        Armour armour = struck.Armour;
        ArmorPiece struckPiece = armour.At(location);

        double afterDefense = taken.AfterDefense(rawDamage, defender.Stats.Defense);
        double damage = taken.Through(afterDefense, struckPiece);

        // A piece wears as much as it stops. No die: every point it absorbs comes off its pool, and
        // when the pool runs out the piece breaks and is gone PERMANENTLY (docs/GDD.md §7).
        WearArmor(defender, armour, location, struckPiece, afterDefense - damage);

        defender.Health -= damage;
        striker.Striking.Land(taken, damage);

        double remaining = Math.Max(0, defender.Health);

        // A blocked blow is a separate event, not a "hit": the presentation layer has to tell a
        // shaken stance from a bloody hit. The counters still rise — the blow landed.
        Emit(blocked
            ? new AttackBlocked(ElapsedSeconds, attacker.Id, defender.Id, damage)
            : source == BlowSource.Melee
                ? new AttackLanded(ElapsedSeconds, attacker.Id, defender.Id, damage, remaining)
                : new ProjectileHit(ElapsedSeconds, attacker.Id, defender.Id, damage, remaining));

        // The first hit unlocks the flee key; whichever side strikes.
        _contactMade = true;

        // A hit scatters a gathering charge (docs/GDD.md §4). It is checked before the dismemberment
        // die: even if the blow kills, the scattering has already happened, and the death state
        // overrides the Idle set here.
        if (defender.State is CombatState.ChargeWindup)
        {
            BreakChargeWindup(defender);
        }

        // A hit does not scatter a charge already running — but the rare counter-hit of the target
        // meeting it head-on KILLS THE MOMENTUM: the arrival blow drops to an ordinary strike.
        // A passer-by's blow cannot do this; both the difficulty and the value are in meeting it in time.
        if (defender.State is CombatState.Charging && struck.Charging.IsTarget(attacker.Id))
        {
            struck.Charging.LoseMomentum();
        }

        // Heavy blow → dismemberment die (low health is NOT A PRECONDITION)
        bool grievous = TryGrievousBlow(struck, damage, location, struckPiece, dismembermentFactor);

        if (!grievous && defender.Health <= 0)
        {
            Die(defender, DeathCause.Wounds);
        }

        // Poison does not go through a die: if the blade scratched skin, the dose is in. Poison is not
        // applied to a dying warrior — poison's currency is time, and the dead have none.
        if (defender.IsActive && defender.Health > 0 && poison > 0)
        {
            ApplyPoison(attacker, defender, poison);
        }

        // The stun die comes last: a warrior who is not on his feet has nothing left to freeze.
        // It is rolled AFTER the dismemberment die so that the two outcomes of the same heavy blow
        // resolve in a fixed order — with the same seed, the fight stays the same.
        if (defender.IsActive && defender.Health > 0)
        {
            TryStun(striker, struck, damage, location, struckPiece, stunFactor);
        }

        // The disarm die comes last and only in melee: what breaks the grip is the weapon striking
        // plate and bouncing back. A projectile has already left the hand.
        if (source == BlowSource.Melee)
        {
            TryDisarmOnArmor(attacker, defender, struckPiece);
        }
    }

    /// <summary>
    /// Wears the struck piece; if its pool is spent, breaks the piece.
    /// </summary>
    /// <remarks>
    /// The difference from the weapon is deliberate: a dropped weapon comes back at the end of the
    /// fight, a broken armour piece does not. Armour is the game's consumable — and the armour that
    /// absorbs the most is the one that runs out the fastest.
    /// </remarks>
    private void WearArmor(
        Combatant defender,
        Armour armour,
        HitLocation location,
        ArmorPiece struckPiece,
        double absorbed)
    {
        if (!armour.Absorb(location, absorbed))
        {
            return;
        }

        Emit(new ArmorDestroyed(ElapsedSeconds, defender.Id, location, struckPiece.Name));
    }

    /// <summary>
    /// Rolls the die for the attacker's own weapon being knocked out of his hand on a strike that lands on armour.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is armour's second answer. A strike landing on a bare region <b>never</b> disarms:
    /// hardness is read from the struck piece's dismemberment resistance
    /// (<see cref="CombatTuning.ArmorHardnessShare"/>), and a bare region's resistance is zero. The
    /// rule thus limits itself — a warrior fighting an unarmoured enemy never loses his weapon.
    /// </para>
    /// <para>
    /// The die is rolled on the <b>attacker's</b> weapon, not the defender's: what breaks the grip is
    /// the blow bouncing off plate. The blunt class's third gain is here — a club that rebounds stays
    /// in the palm.
    /// </para>
    /// </remarks>
    private void TryDisarmOnArmor(Combatant attacker, Combatant defender, ArmorPiece struckPiece)
    {
        // The rule and the die are the man's (Disarming, Phase C slice 6).
        if (!FighterOf(attacker).Disarming.LosesOnArmour(attacker.IsActive, struckPiece, _rng))
        {
            return;
        }

        DropWeapon(attacker, disarmer: null, past: defender);
    }

    /// <summary>
    /// Drops the weapon out of the hand: the warrior spends the rest of the fight with his fists.
    /// </summary>
    /// <remarks>
    /// Falling back on fists is not only a loss of damage — reach drops from 150/130 to 100, the
    /// attack cycle shortens, a fist cannot be caught. The size of the loss therefore differs from
    /// weapon to weapon: a warrior who drops his nodachi loses his distance too. The loss is not
    /// permanent: the weapon lies on the ground and he can walk to it (see <see cref="TryPickUp"/>).
    /// </remarks>
    /// <param name="past">
    /// The warrior the weapon is flung past — it falls <b>behind him</b>.
    /// </param>
    /// <remarks>
    /// The importance of the direction came out of measurement: if the weapon falls behind its owner,
    /// the walk to pick it up pulls the warrior <b>back</b> out of the fight and, in front of a slow
    /// enemy, disarming becomes not a cost but a free breather (measured: the player's victory
    /// <b>rose</b> as the distance grew). When it falls behind the other man the cost is real: going
    /// to his weapon means going through the enemy.
    /// </remarks>
    private void DropWeapon(Combatant owner, Combatant? disarmer, Combatant past)
    {
        // The grip and the counts are the men's (Disarming, Phase C slice 6); where the weapon falls is the
        // fight's read.
        Weapon lost = FighterOf(owner).Disarming.Drop(disarmer is null ? null : FighterOf(disarmer).Disarming);
        string name = lost.Name;

        // The weapon is not destroyed, it falls to the ground: anyone left unarmed — the disarmer, a
        // teammate, an enemy — can walk to it. That is what choosing dropping over breaking buys.
        _dropped.Add(new GroundWeapon(lost, Clamped(DropPoint(owner, past))));

        Emit(new WeaponDropped(ElapsedSeconds, owner.Id, name, disarmer?.Id));
    }

    /// <summary>
    /// Applies the dose of a poisoned strike to the defender.
    /// </summary>
    /// <remarks>
    /// <para>
    /// No die is rolled: the poison is on the blade, and if the strike scratched skin the dose is in.
    /// Armour does nothing here either — the whole rule is built on that
    /// (<see cref="CombatTuning.PoisonDamagePerTick"/>).
    /// </para>
    /// <para>
    /// The dose <b>accumulates</b> (capped by <see cref="CombatTuning.PoisonMaxDose"/>), while the
    /// timer is restarted on every strike. Were the timer to accumulate, a poisoned weapon would
    /// produce an endlessly extending damage tail in a single fight; were the dose not to accumulate,
    /// the poison of every strike after the first would be worth nothing.
    /// </para>
    /// </remarks>
    private void ApplyPoison(Combatant attacker, Combatant defender, double potency)
    {
        // The class half of the product (docs/GDD.md §4). Poison is not zeroed for the classless —
        // the dose is on the blade and whoever scratches skin with it delivers something; what the
        // poison class buys is the difference between something and the full dose.
        double dose = potency * ClassAptitude.PoisonFactor(
            attacker.Warrior.Class, _tuning.UnclassedPoisonFactor);

        Poison blood = FighterOf(defender).Poison;
        blood.Take(dose, FighterOf(attacker));

        Emit(new WarriorPoisoned(
            ElapsedSeconds,
            attacker.Id,
            defender.Id,
            blood.Dose,
            blood.SecondsLeft));
    }

    /// <summary>
    /// Advances poison's clock and applies the damage when its turn comes.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Poison damage goes through <b>neither armour nor the Defence stat</b>: the dose is in the
    /// blood, there is no plate in between. The poisoned weapon's low damage in an open fight is the price.
    /// </para>
    /// <para>
    /// Poison neither takes limbs nor stuns — both are outcomes of a <b>blow</b>, and here nobody is
    /// striking. It can kill; the cause of death is kept separate (<see cref="DeathCause.Poison"/>)
    /// because no strike on the field brought the warrior down.
    /// </para>
    /// <para>
    /// <b>The poison of a warrior pulling out does not stop.</b> Stun and catching do not apply to a
    /// fleeing warrior so that no new die is placed on top of the escape promise; poison is not a new
    /// die but the continuation of a price already paid — the key is not an antidote.
    /// </para>
    /// </remarks>
    private void TickPoison(Fighter f)
    {
        if (!f.Poison.Advance(out double damage, out Fighter? source))
        {
            return;
        }

        Combatant c = f.Core;
        c.Health -= damage;
        f.Striking.Take(damage);
        source?.Striking.Deal(damage);

        Emit(new PoisonTicked(ElapsedSeconds, c.Id, damage, Math.Max(0, c.Health)));

        if (c.Health <= 0)
        {
            Die(c, DeathCause.Poison);
        }
    }

    /// <summary>
    /// Rolls the stun die and, if it holds, freezes the warrior.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The rule is the blunt weapon's reason to exist: a blade takes limbs, a blunt weapon lands the
    /// blow that freezes the warrior (docs/GDD.md §7). As with dismemberment, resistance is read from
    /// the armour of the region the blow <b>landed on</b> — but not all of it, only a share
    /// (<see cref="CombatTuning.ArmorStunResistanceShare"/>): plate does not stop blunt force the way
    /// it stops a cut.
    /// </para>
    /// <para>
    /// <b>A warrior pulling out is not stunned.</b> Since a stun would freeze him, an enemy with a
    /// blunt weapon could cancel the player's only intervention (docs/GDD.md §5) with a single die;
    /// the "Flee" key's promise to reduce death cannot bear that. Because a stunned warrior is already
    /// defenceless there is no stun stacking either — the duration is not refreshed.
    /// </para>
    /// </remarks>
    private void TryStun(
        Fighter striker,
        Fighter struck,
        double damage,
        HitLocation location,
        ArmorPiece struckPiece,
        double stunFactor)
    {
        // The rule, the die and the counts are the men's (Striking, Phase C slice 7).
        Combatant attacker = striker.Core;
        Combatant defender = struck.Core;
        Striking taken = struck.Striking;
        if (!taken.Stuns(
                defender.State,
                defender.RetreatRequested,
                damage,
                defender.Stats.MaxHealth,
                location,
                struckPiece,
                stunFactor,
                _rng))
        {
            return;
        }

        // A stunned warrior loses his charge too: a run is cut short, a windup scatters. The counters
        // are not kept here rather than in BreakChargeWindup — that is the rule about a hit scattering
        // a charge, this is the rule about a blow freezing the warrior.
        struck.Charging.Clear();

        taken.Stun(striker.Striking);
        defender.BeginState(CombatState.Stunned, taken.StunSeconds);
        Emit(new WarriorStunned(ElapsedSeconds, attacker.Id, defender.Id, taken.StunSeconds));

        TryDropOnStun(attacker, defender);
    }

    /// <summary>
    /// Rolls the die for the weapon slipping out of a <b>stunned</b> warrior's hand.
    /// </summary>
    /// <remarks>
    /// The third trigger of dropping, and the only one that spends the defender's weapon rather than
    /// the striker's (docs/GDD.md §7). The die is read from the stunned warrior's own weapon, so a
    /// blunt weapon resists here as well; the weapon falls <b>behind the man who landed the blow</b>,
    /// which is what makes fetching it expensive — the measured lesson of the disarm round was that
    /// the direction, not the distance, carries the cost.
    /// </remarks>
    private void TryDropOnStun(Combatant attacker, Combatant defender)
    {
        // The rule and the die are the man's (Disarming, Phase C slice 6).
        if (!FighterOf(defender).Disarming.LosesOnStun(defender.IsActive, _rng))
        {
            return;
        }

        DropWeapon(defender, disarmer: attacker, past: attacker);
    }

    /// <summary>
    /// Resolves the outcome of a heavy blow.
    /// </summary>
    /// <returns>True if a heavy blow was triggered (death or limb loss).</returns>
    /// <remarks>
    /// Resistance is read from the armour of the region the blow <b>landed on</b> — not of the limb
    /// that comes off. The die asks "did this strike cut through"; a kote covering the arm cannot stop
    /// a blow landing on the torso. A torso hit still costing a limb is a separate rule
    /// (see <see cref="Striking.SeverablePart"/>).
    /// </remarks>
    private bool TryGrievousBlow(
        Fighter struck,
        double damage,
        HitLocation location,
        ArmorPiece struckPiece,
        double dismembermentFactor)
    {
        // The die is the struck man's (Striking, Phase C slice 7); the outcome tree is the fight's.
        Combatant defender = struck.Core;
        if (!struck.Striking.Grievous(damage, defender.Stats.MaxHealth, struckPiece, dismembermentFactor, _rng))
        {
            return false;
        }

        // The outcome tree (docs/GDD.md §7): what decides is whether the blow was lethal.
        bool severed = TrySever(struck, location);

        // A heavy blow that does not kill: the limb goes, the warrior stays on the field and keeps
        // fighting. No key is needed — which makes WINNING while losing a limb possible.
        if (defender.Health > 0)
        {
            return true;
        }

        // A lethal blow: pressing the key turns death into limb loss. If there is no limb left to
        // take there is nothing to turn either — the warrior dies.
        if (defender.PlayerIntervened && severed)
        {
            defender.Health = _tuning.SurvivalHealthAfterIntervention;
            return true;
        }

        Die(defender, DeathCause.GrievousBlow);
        return true;
    }

    /// <summary>Takes a limb if there is one that can be taken.</summary>
    /// <returns>True if a limb came off.</returns>
    /// <remarks>
    /// Which limb, and the limbs already lost, are the man's (<see cref="Striking.SeverablePart"/>, Phase C
    /// slice 7): even a torso blow takes a limb, so the "pull out" key is never free (docs/GDD.md §7).
    /// </remarks>
    private bool TrySever(Fighter struck, HitLocation location)
    {
        if (struck.Striking.SeverablePart(location, _rng) is not BodyPart part)
        {
            return false;
        }

        struck.Striking.Sever(part);
        Emit(new WarriorDismembered(ElapsedSeconds, struck.Core.Id, part));

        if (struck.Losses.Suffer(part) && part.IsArm())
        {
            struck.Disarming.LoseArm();
        }

        return true;
    }

    private void Die(Combatant c, DeathCause cause)
    {
        c.BeginState(CombatState.Dead, 0);
        c.Health = 0;
        c.DeathCause = cause;
        Emit(new WarriorDied(ElapsedSeconds, c.Id, cause));
    }

    // ------------------------------------------------------------------ helpers

    /// <summary>Is this one of the reference resolver's bugs fixed in this fight?</summary>
    private bool Fixes(ResolverFixes fix) => (_fixes & fix) != 0;

    private void RegenerateStamina(Combatant c)
    {
        double max = c.Stats.MaxStamina;
        c.Stamina = Math.Min(max, c.Stamina + (_tuning.StaminaRegenPerSecond * _tuning.TickSeconds));
    }

    /// <summary>
    /// Rolls a warrior's own nerve — the only decision to leave the field that is not the player's.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Two things put a man to the check: his own health falling under
    /// <see cref="CombatTuning.PanicHealthShare"/>, and a comrade going down beside him. The die is
    /// then bent by <b>Will</b> (his nerve) and by <b>morale</b> (his condition today) — GDD §3's
    /// two-way bond, seen from the field side.
    /// </para>
    /// <para>
    /// A warrior who breaks leaves <b>alone</b>. The player's key is a team order and stays one; this
    /// is the line coming apart at one end, and the difference has to be visible both in the event
    /// stream and in what it costs.
    /// </para>
    /// <para>
    /// The check and the state it keeps are the man's own (<see cref="Nerve"/>, Phase C slice 1); what puts
    /// him in trouble and what his breaking does to the field are read and carried out here.
    /// </para>
    /// </remarks>
    private void CheckPanic(Fighter f)
    {
        Combatant c = f.Core;
        if (!f.Nerve.Due(ElapsedSeconds) || c.RetreatRequested || !c.CanDefend)
        {
            return;
        }

        // An adversary on the road is not put to the check at all: there is nothing the roll could do
        // to him, since he neither runs nor yields outside a match, and a die with no outcome would
        // still cost every fight the time to roll it.
        if (c.Team != PlayerTeam && !_setup.Match)
        {
            return;
        }

        WarriorStats stats = c.Stats;
        bool hurt = c.Health / Math.Max(1, stats.MaxHealth) <= _tuning.PanicHealthShare;

        // Being outnumbered is what breaks a line on the road, and it is <b>not</b> what happens in a
        // match: the numbers of a bout are agreed in front of witnesses before it starts, so a man who
        // walks into three of them has already accepted that. Left in, this trigger fired on every
        // bout of the last night — where the crowd is 2/3/3/4 against a party of four — and the night
        // became unwinnable the moment the adversaries stopped breaking with him.
        bool alone = !_setup.Match
            && _tuning.PanicOnComradeDown
            && CountActive(c.Team) < (_field.Bridge && _trial.Has(TrialRules.BridgePanic)
                ? CountWhoReach(c)
                : CountActive(Other(c.Team)));

        if (!hurt && !alone)
        {
            return;
        }

        if (!f.Nerve.Breaks(ElapsedSeconds, stats, c.Warrior.Morale, _rng))
        {
            return;
        }

        Emit(new WarriorPanicked(ElapsedSeconds, c.Id, c.Warrior.Morale));

        // In a match nobody runs — there is nowhere to run to in front of witnesses, and the form has
        // its own ending. <b>Both</b> sides yield, and that symmetry is the point: the rule that keeps
        // the rival's men on the road would otherwise fall on the player alone, and hardest exactly
        // where he is outnumbered (docs/GDD.md §5).
        if (_setup.Match)
        {
            c.BeginState(CombatState.Yielded, 0);
            Emit(new WarriorYielded(ElapsedSeconds, c.Id));
            return;
        }

        // Off a match the two sides are not alike: the player's key is his, so his man runs, while an
        // adversary never leaves the field at all — his school sent him and is watching, which is also
        // what closed the reward leak of a fled enemy paying as much as a fallen one.
        if (c.Team == PlayerTeam)
        {
            CommandRetreat(c);
        }
    }

    /// <summary>How many enemies can strike or shoot this man from where they stand.</summary>
    private int CountWhoReach(Combatant c)
    {
        int count = 0;
        foreach (Combatant other in _combatants)
        {
            count += other.Team != c.Team && other.IsActive && (InReach(other, c) || InThrowRange(other, c)) ? 1 : 0;
        }

        return count;
    }

    /// <summary>The other side.</summary>
    private static int Other(int team) => team == PlayerTeam ? EnemyTeam : PlayerTeam;

    private void ConsultRetreatPolicy(Combatant c)
    {
        if (_setup.RetreatPolicy is null || c.RetreatRequested || c.Team != PlayerTeam)
        {
            return;
        }

        if (!_contactMade)
        {
            // The policy imitates the player's key; if the key is off before contact, the policy is
            // silent too. Otherwise the refused-press counter would inflate in simulation.
            return;
        }

        WarriorStats stats = c.Stats;
        var context = new RetreatContext(
            c.Id,
            c.Health / stats.MaxHealth,
            c.Stamina / stats.MaxStamina,
            ElapsedSeconds,
            CountActive(PlayerTeam),
            CountActive(EnemyTeam));

        if (_setup.RetreatPolicy.ShouldRetreat(in context))
        {
            // The policy looks at a single warrior but the command covers the whole team — the same
            // rule as the player's key (see docs/GDD.md §5).
            CommandRetreat();
        }
    }

    private double SpacingSeconds(Combatant c)
    {
        double t = Math.Clamp(c.Stats.Aggression / 100.0, 0, 1);
        return _tuning.SpacingSecondsAtZeroAggression
               + ((_tuning.SpacingSecondsAtMaxAggression - _tuning.SpacingSecondsAtZeroAggression) * t);
    }

    /// <summary>
    /// The warrior's current target; if he has none, makes him choose again.
    /// </summary>
    /// <remarks>
    /// The choice is the man's (<see cref="Targeting"/>, Phase C slice 9); the fight decides when it is made.
    /// The target is chosen at <b>decision steps</b> (<see cref="ChooseTarget"/>), not on every tick.
    /// The movement loop reads here too and takes the choice as it is: were the scoring to run per
    /// tick, the choice would flicker every frame and the cost would grow with the square of the
    /// warrior count — measured, 10,000 fights went to twice the budget.
    /// </remarks>
    private Combatant? FindTarget(Combatant attacker)
    {
        Fighter man = FighterOf(attacker);
        return man.Targeting.Current ?? ChooseTarget(man);
    }

    /// <summary>
    /// The decision step: every enemy on the field is put to the man, and he settles on the one worth most to
    /// him — the first of them in the battle's order when two are worth the same.
    /// </summary>
    private Combatant? ChooseTarget(Fighter man)
    {
        Combatant attacker = man.Core;
        double weaponReach = man.Disarming.Weapon.Reach;
        Combatant? best = null;
        double bestScore = double.NegativeInfinity;

        foreach (Fighter other in _fighters)
        {
            Combatant enemy = other.Core;
            if (enemy.Team == attacker.Team || !enemy.IsActive)
            {
                continue;
            }

            double gap = Math.Max(0, attacker.Position.DistanceTo(enemy.Position) - weaponReach);
            double score = man.Targeting.Score(
                enemy, gap, other.Armour.Destroyed.Count(), MatesOn(attacker, enemy));

            if (score > bestScore)
            {
                bestScore = score;
                best = enemy;
            }
        }

        man.Targeting.Settle(best);
        return best;
    }

    /// <summary>How many of his teammates still on the field have settled on this enemy.</summary>
    /// <remarks>
    /// A man who has died, fled or yielded keeps the enemy he last chose (<see cref="Targeting.Chosen"/>), but
    /// he is on nobody any more (docs/GDD.md §4: the penalty is there so the team does not chase one enemy).
    /// </remarks>
    private int MatesOn(Combatant attacker, Combatant enemy)
    {
        int engaged = 0;
        bool standingOnly = Fixes(ResolverFixes.Crowd);

        foreach (Fighter mate in _fighters)
        {
            if (mate.Core.Team == attacker.Team
                && mate.Core.Id != attacker.Id
                && mate.Targeting.Chosen == enemy
                && (mate.Core.IsActive || !standingOnly))
            {
                engaged++;
            }
        }

        return engaged;
    }

    /// <summary>A random one of the standing warriors on the other side; <c>null</c> if there is none.</summary>
    /// <remarks>
    /// It makes two passes and allocates no array — because it is called in the hot loop
    /// (see <c>ThroughputTests.PerBattleAllocationStaysSmallWithoutEvents</c>).
    /// </remarks>
    private Combatant? RandomEnemy(int team)
    {
        int count = 0;
        foreach (Combatant c in _combatants)
        {
            if (c.Team != team && c.IsActive)
            {
                count++;
            }
        }

        if (count == 0)
        {
            return null;
        }

        int wanted = _rng.NextInt(count);
        foreach (Combatant c in _combatants)
        {
            if (c.Team != team && c.IsActive && wanted-- == 0)
            {
                return c;
            }
        }

        return null;
    }

    /// <summary>How many of a side are still on the field.</summary>
    /// <remarks>
    /// A plain loop instead of LINQ: this helper is called for every warrior on every tick, and
    /// the variables the lambdas captured allocated hundreds of thousands of bytes per fight. Batch
    /// simulation runs tens of thousands of fights; the hot loop must not allocate
    /// (see <c>ThroughputTests</c>).
    /// </remarks>
    private int CountActive(int team)
    {
        int count = 0;
        foreach (Combatant c in _combatants)
        {
            if (c.Team == team && c.IsActive)
            {
                count++;
            }
        }

        return count;
    }

    private void Emit(BattleEvent e)
    {
        if (_setup.CollectEvents)
        {
            _events.Add(e);
        }
    }

    private bool Finish()
    {
        if (CountActive(PlayerTeam) == 0)
        {
            // Withdrawing and being wiped out are not the same: one spends the expedition, the other the roster.
            // A man who yielded in a match is out of it alive (docs/GDD.md §5), as one who got away is.
            bool yieldIsAlive = Fixes(ResolverFixes.Yield);
            bool anyoneAlive = _combatants.Exists(
                c => c.Team == PlayerTeam
                    && (c.State == CombatState.Escaped || (yieldIsAlive && c.State == CombatState.Yielded)));

            Complete(anyoneAlive ? BattleOutcome.PlayerWithdrawal : BattleOutcome.PlayerWipe);
            return true;
        }

        if (CountActive(EnemyTeam) == 0)
        {
            Complete(BattleOutcome.PlayerVictory);
            return true;
        }

        return false;
    }

    private void Complete(BattleOutcome outcome)
    {
        IsFinished = true;

        // Projectiles still in the air when the fight ends count as misses. Had they vanished silently
        // they would hang on screen in the visualisation: the launch event exists, the outcome does not.
        foreach (Projectile p in _projectiles)
        {
            Emit(new ProjectileMissed(ElapsedSeconds, p.Attacker.Id, p.Target.Id));
        }

        _projectiles.Clear();

        Emit(new BattleEnded(ElapsedSeconds, outcome));

        var summaries = new List<WarriorBattleSummary>(_fighters.Length);
        foreach (Fighter f in _fighters)
        {
            Combatant c = f.Core;
            summaries.Add(new WarriorBattleSummary(
                c.Id,
                c.Warrior.Name,
                c.Team,
                c.State,
                Math.Max(0, c.Health),
                f.Striking.AttacksMade,
                f.Striking.HitsLanded,
                f.Striking.TimesHit,
                f.Dodge.Performed,
                f.Striking.DamageDealt,
                f.Striking.DamageTaken,
                f.Striking.LostLimb)
            {
                Panicked = f.Nerve.Panicked,
                LostParts = f.Striking.LostParts,
                DestroyedArmor = f.Armour.Destroyed,
                ArmorWear = f.Armour.Wear,
                BlocksPerformed = f.Guard.BlocksPerformed,
                TimesStunned = f.Striking.TimesStunned,
                StunsInflicted = f.Striking.StunsInflicted,
                DeathCause = c.DeathCause,
                TimesPoisoned = f.Poison.TimesPoisoned,
                PoisonsInflicted = f.Poison.Inflicted,
                PoisonDamageTaken = f.Poison.DamageTaken,
                PoisonDamageDealt = f.Poison.DamageDealt,
                CatchesMade = f.Catching.Made,
                TimesCaught = f.Catching.Suffered,
                Disarmed = f.Disarming.Disarmed,
                TimesDisarmed = f.Disarming.Lost,
                DisarmsInflicted = f.Disarming.Inflicted,
                WeaponsPickedUp = f.Disarming.PickedUp,
                ChargesStarted = f.Charging.Started,
                ChargesConnected = f.Charging.Connected,
                ChargeOpportunitiesTaken = f.Charging.OpportunitiesTaken,
                ChargesBroken = f.Charging.Broken,
                ChargeStartSecondsSum = f.Charging.StartSecondsSum,
                LastChargeStartSeconds = f.Charging.LastStartSeconds,
            });
        }

        // The stream is handed over as the list itself, not a copy: a batch that collects no events hands
        // over an empty list and allocates nothing for it.
        Result = _retreatPresses is null
            ? new BattleResult(outcome, ElapsedSeconds, summaries) { Events = _events, Resolver = FightResolver.Engine }
            : new BattleResult(outcome, ElapsedSeconds, summaries)
            {
                RetreatPresses = [.. _retreatPresses],
                Events = _events,
                Resolver = FightResolver.Engine,
            };
    }
}
