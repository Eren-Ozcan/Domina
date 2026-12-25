# Plan — moving resolution into the engine (Open Decision #13, option (c))

> **Status: active since 2026-10-01.** Open Decision #13 closed on option (c), the user's call.
> The document was written on 2026-09-14 as a shelved plan so that the choice, if it came, would
> come with the work already counted; sections 1-7 are that plan, and section 0 below records what
> the decision changed in it. Where the two disagree, section 0 binds.
>
> While the plan runs, the rule in force is the transition one in `CLAUDE.md` and
> `docs/ROADMAP.md` → "Core Principle": the dojo layer stays engine-free, the contract is the
> event stream, randomness is seeded, and `Combat/Battle.cs` is the reference resolver until a
> later release deletes it.

---

## 0. What the decision changed (2026-10-01)

**Why (c), in the user's terms.** Four things are wanted from the engine, all four at once:
Godot physics and collision; the blow landing on the frame the animation connects; the arena,
the weapons' motion and the rig authored in the editor as content; and the fight and its picture
held in one structure. Section 6 below lists two of these as reasons that are not reasons; it is
kept as the record of the argument, and the call was made with it on the table.

**Determinism is narrowed (amends 3.2).** The acceptance is now *the same seed gives the same
winner, the same elapsed seconds and the same event stream over 10,000 fights, run twice on the
same machine and the same build*. Two machines are no longer required. What follows from it: a
`MoveJournal` replayed on another build may drift, so the journal's opening line carries the build
and the Godot version, and a replay on a different one warns instead of drifting silently.

**Measurement is kept, not mourned (amends section 5).** `Domina.Sim` runs inside a headless
Godot — the engine bed — with `--fighter core|engine` so that the two resolvers read the same
scenarios with the same seeds. Phase A is still the gate: if the harness cannot reach the
throughput or the determinism above, the work stops and comes back with the numbers.

**Step 0 comes before Phase A.** Open Decision #24 (the charge's season price) can only be
measured on the old resolver today, so it is answered there first. Then a baseline of every locked
number is taken on the old resolver and written down with its commands and seeds under
`docs/baselines/` — the parity bed of 3.3 is read against that, not against figures scattered
through `docs/PROGRESS.md`.

**A seam before the harness.** `IFightRunner` in the core (`BattleResult Fight(BattleSetup,
ulong seed)`) replaces the direct `new Battle(...).Run()` calls in the campaign, the stall report
and the sim, and the game gets an asynchronous lane for the fights nobody watches. Its first
implementation is today's resolver, so the seam changes nothing measurable; the engine fight is
then a second implementation behind the same door.

**Phase F is added: animation timing and editor content.** It comes after parity, never with it,
because it is a balance change. Each fighter gets an `AnimationPlayer` advanced by the fight's own
tick (callback mode manual, so the headless bed runs it too); a method-track key on the clip is the
frame the blow lands. The first clips are generated from today's `AttackSeconds` and windup so
nothing moves; clips authored in the editor afterwards are measured on the bed weapon by weapon
like any other number. The arena becomes a scene and a weapon's motion a resource; weapon and
armour **statistics** stay in `Domina.Core/Model`, because the market and the dojo layer read them.

**The inventory has grown since section 2 was counted.** On 2026-10-01: `Combat/` is 12 files and
5,502 lines, `Battle.cs` 2,773 of them, `Combatant.cs` 620, `CombatTuning.cs` 1,060; 47 of the 112
test files touch the combat namespace and about 30 construct a `Battle` directly; `Domina.Sim` is
7,629 lines. The tick is `CombatTuning.TickSeconds` = 0.05 s, so the engine bed starts at 20
physics ticks a second and any change to that is a measured change.

**Phase A, read 2026-10-02: the gate passes on the stand-in fight, with little room.** The record is
`docs/engine-bed/2026-10-phase-a/`; the bed is `src/Game/Bed/`. A trivial 3v3 built from Godot
bodies, motion tests, a collision-tested blade and a strike clip's method key ran 10,000 fights in
7.7 / 8.3 / 9.3 s on the editor binary (a loaded machine), and two runs were identical 10,000 of
10,000. The engine's own physics loop stepping the same fights gave the same 10,000 fingerprints as
the bed's loop — a watched fight and its replay on the bed are one fight. The room is thin: 91% of the
time is the motion test (2.4 µs), the stand-in makes 297 of them a fight and the core's real 3v3 moves
on 285 fighter-ticks a fight, so the port is forecast at about 9 s. Phase B inherits six measured
rules from the record — static bodies with the transform pushed to the server by hand, the bed
stepping fights itself, the blow's frame read off the clip rather than by running it, no
collection-returning engine call in the hot path, pooled fights, and a budget of about 330 motion
tests a fight — and counts its engine calls per fight on the bed as it goes.

**Phase B's first slice, read 2026-10-02: the real fight's steps run on the physics server at 3.8-3.9 s
for 10,000 fights.** The record is `docs/engine-bed/2026-10-phase-b-space/`. The door is `IArenaSpace` in
the core — the resolver decides where a man means to go, the space says where he ends up — with the
resolver's own `Separate`/`Clamp` moved behind it as `KinematicArenaSpace`, shown to change nothing on the
whole baseline. `GodotArenaSpace` is the engine's side: static server bodies with no nodes, a motion test
only for a step that can touch someone, a place handed to the server only before a test reads it, and a
fresh inactive physics space for every fight. The last was found, not planned: the server's broadphase
remembers the order it was told things in, so a carried space made a seed's fight depend now and then on
the fights before it; with a fresh space two runs, the two lanes and a seed run alone all agree fight for
fight. The first parity reading, one scenario at 20,000 fights, sits inside the noise (victory 68.69% →
68.62%). Phase B's acceptance — every scenario, every locked number — needs the sim's scenarios on the
bed next.

**Phase B's parity reading, 2026-10-02: the move costs nothing, the rule it brings costs the season.** The
record is `docs/engine-bed/2026-10-phase-b-parity/`. The sim now runs inside the bed (`--sim`) and asks the
engine's fighter for its fights; the whole pre-engine baseline was re-read on it. The resolver's own
kinematics inside Godot give the baseline back line for line (104 of 104 reports) and the engine's ground is
the same twice (69 of 69). Every one-on-one scenario is identical fight for fight and every 3v3 sits inside
noise, but the ambush (1v3) and **all 36 campaign figures** fall outside it, the same way — last nights won
−3 to −9 points, deaths per warrior-fight +0.4 to +0.9. The cause is the collision rule, not the engine: a
body stops where it meets another and slides, where the old kinematics pushed a man back out after his whole
step, and the rule written engine-free reproduces the engine's numbers within 0.13 points. The side with more
men loses part of its numbers, and in the campaign that is the dojo. A campaign seed costs five times the
core's on the engine. **Phase B does not pass as it stands; whether the season keeps real collision and is
re-tuned on it, or the bodies keep the old rule, is Open Decision #25.**

**#25 closed the same day on (a): real collision stays.** The rule is written engine-free as the core's
default ground (`SlideArenaSpace`; the push-out stays behind `CombatTuning.Ground` as a measuring switch), so
the core bed measures what the engine plays at the core's speed. The whole baseline was re-read on it —
`docs/baselines/2026-10-slide/`, the reference for the rest of the move — and the engine's reports, read
again against that folder, sit inside its noise: no duel line beyond |z| 1.5, 31 of 36 campaign figures
inside their band and the other five at 1.1-1.7 times it, none a last night. **Phase B's movement passes.**
The campaign's numbers, which the rule moved, were re-tuned the same day: `PowerPerDay` 0.011 → 0.0092
gives the rich master bed its death rate and its night back.

**Phase C started 2026-12-09.** The record is `docs/engine-bed/2026-12-phase-c-start/`. The slices go narrowest
decision first, the user's call: 0 the fork, 1 panic, 2 armour wear, 3 poison, 4 blocking, 5 evading and
catching, 6 disarming, 7 striking (with thrown weapons), 8 charging, 9 target selection. The engine's fight is
`src/Game/Combat/EngineFight.cs`, begun as a line-for-line copy of `Battle.cs` on `GodotArenaSpace` that fights
every seed as `Battle` on the same server does (10,000/10,000); `Battle.cs` stays the reference. The bed counts
every call into the engine (`EngineCalls`): the starting line is **475.4 a fight** — 363 of them the motion
tests', none yet a decision's — and 6.3-7.7 s for 10,000 fights on a loaded machine. Phase C's bed is
`docs/engine-bed/phase-c/`.

**Slice 1, panic, read 2026-12-09: passes both gates and changes nothing measurable.** The record is
`docs/engine-bed/2026-12-phase-c-1-panic/`. The check and its state live on the engine's man (`Fighter`,
`Nerve`); the engine's fight reads all 104 parity reports line for line as `Battle` on the same server, every
duel line within |z| 1.5 of the slide baseline and all 36 campaign figures inside their band; 10,000 fights in
7.16 / 6.59 / 6.73 s with 475.4 engine calls a fight. The machine's load is now the gate's largest noise.

**Slice 2, armour wear, read 2026-12-09: passes both gates and changes nothing measurable.** The record is
`docs/engine-bed/2026-12-phase-c-2-armour/`. The pools, the wear and the broken pieces live on the engine's man
(`Fighter.Armour`), and the blow, the attack cycle, the target choice, the snapshot and the summary read them
there; all 104 parity reports line for line as `Battle` on the same server, all 36 campaign figures inside
their band; 10,000 fights in 3.80 / 3.54 / 3.54 s on a quiet machine, 475.4 engine calls a fight. The bed now
builds with `--no-incremental`: an incremental build had kept unoptimised assemblies and read the core 4 times slower.

**The step moves off the server, 2026-12-10 (the user's call): the campaign gate passes.** Read after slice 2,
a campaign seed on the server's steps cost **5.4-6.0 times** the core's, three quarters of it the steps
themselves, and cutting the motion tests could buy about two times, not six
(`docs/engine-bed/2026-12-phase-c-campaign-cost/`). Of the three ways out — the step on the C# slide, a looser
gate, a cheaper server step — the user took the first. `EngineFight` now takes its steps on the core's
`SlideArenaSpace` (`EngineGround.Slide`, the default); the server's ground stays behind `--ground server` for
measuring, and the space fighter (`--fighter space`) is still Phase B's resolver on the server. On the slide
the engine's fight is the core's fight: the demo 3v3 gives the same 10,000 of 10,000 fingerprints, and the rich
master campaign the same report line for line, in **19.7 / 21.7 s against the core's 19.7 / 22.7 s** — a ratio
of about 1, under the gate of 2. **What it gives up:** the server no longer decides where a man stands, so
"the fight stops being simulated twice" (section 1) no longer holds for movement; the slide is the rule the
server carried out (Open Decision #25), and the picture draws what the fight decided. Godot is kept for what
only it answers — the later slices' queries (the blade against the body, threat range, the weapon on the
ground) — and each one is counted against the same gate.

**Slice 3, poison, read 2026-12-22: passes both gates and changes nothing measurable.** The record is
`docs/engine-bed/2026-12-phase-c-3-poison/`. The dose, its two clocks, the source and the four counters live on the
engine's man (`Fighter.Poison`); the speed, the attack cycle, Accuracy, Evasion, the step back, the snapshot and the
summary read them there. The first slice read on the slide: all 104 parity reports line for line the core's, every
duel line at z 0.0, all 36 campaign figures inside their band; 10,000 fights in 2.44 / 2.39 / 2.49 s with no engine
call. The core's campaigns no longer reproduce the slide baseline line for line (two dojo-layer fixes of 2026-12-10,
inside noise); refreshing the baseline is left open in the record.

**Slice 4, blocking, read 2026-12-22: passes both gates and changes nothing measurable.** The record is
`docs/engine-bed/2026-12-phase-c-4-blocking/`. The rhythm, the die and the blow met by the stance live on the engine's
man (`Fighter.Guard`), with the count of blows met; the attack cycle's decision, the strike and the summary read them
there. All 104 parity reports line for line the core's, every duel line at z 0.0, all 36 campaign figures inside their
band; 10,000 fights in 1.97 / 1.52 / 1.54 s with no engine call. The threat-range read — is a sword gathered inside the
longer reach — stays the fight's C# read on the slide, so the slice could be read fight for fight; handing it to the
engine as a query is left open in the record.

**Slice 5, evading and catching, read 2026-12-22: passes both gates and changes nothing measurable.** The record is
`docs/engine-bed/2026-12-phase-c-5-evading/`. The rules, the dice and the counts of the defender's two answers inside
the strike live on the engine's man (`Fighter.Dodge`, `Fighter.Catching`): who may slip or catch a blow, the Evasion
die, the catch die and the hook's lever, the dodges made and the catches made and suffered; the strike and the summary
read them there. All 104 parity reports line for line the core's, every duel line at z 0.0, all 36 campaign figures
inside their band; 10,000 fights in 1.94 / 1.67 / 1.52 s with no engine call. The flank read — does the strike come
from behind — stays the fight's C# read on the slide, as slice 4's threat range did; handing both to the engine as
queries is left open in the records.

**Slice 6, disarming, read 2026-12-22: passes both gates and changes nothing measurable.** The record is
`docs/engine-bed/2026-12-phase-c-6-disarming/`. The grip lives on the engine's man (`Fighter.Disarming`): the weapon
in his hand, the armour and stun dice that knock it out, the drop the hook's lever lands on, what he may pick up, and
the weapons lost, knocked out and picked up; every read of a weapon in a hand, the walk to the ground, the snapshot
and the summary read them there. All 104 parity reports line for line the core's, every duel line at z 0.0, all 36
campaign figures inside their band; 10,000 fights in 2.04 / 1.70 / 1.69 s with no engine call (core 1.59 s; the
weapon read is now a lookup from the core's man to the engine's, about 15-20% on the side-by-side parity clocks). The
ground — where a weapon falls, which is nearest, the pick-up radius — stays the fight's C# read on the slide; making
the weapon on the ground a server object and the radius a query is left open in the record, beside the threat range
and the flank.

**Slice 7, striking, read 2026-12-22: passes both gates and changes nothing measurable.** The record is
`docs/engine-bed/2026-12-phase-c-7-striking/`. The strike's rules and counts live on the engine's man
(`Fighter.Striking`, `Fighter.Throwing`): the stamina a strike costs, the hit die with the flank's bonus, the damage
with the flank's multiplier, where the blow lands, what Defence and the struck piece leave of it, the grievous, severing
and stun dice, the limbs he has lost, the ammunition, the throw's timings, flight and hit die, and the counts of strikes,
hits, damage and stuns; the windup's end, the opportunity strikes, the blow, the projectile and the summary read them
there. All 104 parity reports line for line the core's, every duel line at z 0.0, all 36 campaign figures inside their
band; 10,000 fights in 1.66 / 1.49 / 1.45 s with no engine call (core 1.49 s). Slice 6's cost is gone: the dictionary
from the core's man to the engine's became a scan of the battle's few men by reference, and the parity bed reads 255 s
and 1,086 s against the core's 244 s and 1,056 s (3-5%, slice 6 15-20%). The flank, the reach and the throwing range
stay the fight's C# reads on the slide and the hit location a weighted die; reach as the blade's shape against the body
and the location where it meets are left open in the record, beside the threat range and the ground.

**Slice 8, charging, read 2026-12-22: passes both gates and changes nothing measurable.** The record is
`docs/engine-bed/2026-12-phase-c-8-charging/`. The charge lives on the engine's man (`Fighter.Charging`): whether an
opening is new, the Aggression die with the class's and the side's appetites, the target committed to, the windup and
its scattering, the run's clock, the once-a-charge free hits and the target's counter die, the momentum caught on
arrival and spent on the first strike, and the six counts; the decision step, the run, the strike, the catch, the blow,
the stun, the retreat and the summary read them there. All 104 parity reports line for line the core's, every duel line
at z 0.0, all 36 campaign figures inside their band; 10,000 fights in 2.21 / 1.83 / 1.64 s with no engine call (core
1.79 s, a more loaded machine than slice 7's). Side by side the parity bed read 385 s and 1,714 s against the core's
407 s and 1,116 s; the campaign figure is the machine's (the engine's campaigns ran after the core's, overlapping the
duel jobs): read one at a time the rich master campaign takes 16.6 / 16.6 s against 15.7 / 16.3 s, 2-6% over. The room
to gather — every enemy's distance less his reach over his walk, against the windup — stays the fight's C# read on the
slide; making it a query is left open in the record, beside the threat range, the flank, the ground and the reach.

**Slice 9, target selection, read 2026-12-23: passes both gates and changes nothing measurable.** The record is
`docs/engine-bed/2026-12-phase-c-9-targeting/`. The choice lives on the engine's man (`Fighter.Targeting`): the enemy he
has settled on and the five-term score through his own profile; who is on the field, the distances, the teammates on
the same enemy and the moment of the choice stay the fight's. All 104 parity reports line for line the core's, every
duel line at z 0.0, all 36 campaign figures inside their band; 10,000 fights in 2.07 / 1.51 / 1.63 s with no engine call
(core 1.53 s). **Every decision Phase C names has moved.** What Phase C's acceptance still asks for is the GDD §5/§7
table re-read; the geometric reads as engine queries and the five resolver bugs are open beside it.

**The GDD §5/§7 re-read, 2026-12-23: the engine changes no number, and Phase C's acceptance is met.** The record is
`docs/engine-bed/2026-12-phase-c-gdd-reread/`. 193 of the 215 measured numbers in the two sections were read on both
resolvers: 216 of 216 commands identical, 3,964,000 duel fights compared line by line. The other 22 have no switch or no
recorded policy left and are listed there. The document itself is old: 158 of its 197 table rows have moved, on the core
and the engine alike, mostly through the 14/1 stamina pool, the hooks' 22 damage and panic, and some conclusions of §7
have turned over with them (ō-yoroi best on every axis, cutting over blunt against plate, the jitte over the katana
against armour). Whether those are re-tuned is a design question, not this phase's. One mismatch outside the shipped
rules: the engine's runner ignores `--ground kinematic`. **Phase C is closed; the five resolver bugs are next.**

**The five resolver bugs, fixed in the engine's fight 2026-12-23.** The record is
`docs/engine-bed/2026-12-resolver-fixes/`. `Battle` keeps them; `ResolverFixes` holds the five apart, all on by default,
and `--fixes none` on the bed still gives the core line for line, so parity stays provable. All fixes on, every
campaign tier's last night and deaths stay inside the bed's band; the jitte duel gains about two points from the bind
that now holds. The engine's runner honours `--ground kinematic`. No number was re-tuned. The game's screens still fight
on `Battle` (`BattleArena`, `DayScreen`, `FinalNightScreen`), so no player sees the fixes until those are moved over.

**Phase D, the tests, read 2026-12-23: its acceptance is met, and the bar it set was low.** The record is
`docs/engine-bed/2026-12-phase-d-tests/`. The files that build a `Battle` now run on the engine's fight from the same
source (`tests/Domina.Game.Tests`, 273 green, in CI's Godot job), with no assertion changed. Breaking the rules one at a
time showed what the names hid: of 118 changes 20 failed nothing and 24 failed only the comparison with `Battle`, which
goes when `Battle` goes. **`Battle.cs` is not deleted before those rules have tests of their own.** Two findings beside
it: a replayed pull-out lands a tick late on both resolvers, and `MoveReplay` always replays on `Battle`.

**The same day, the gaps closed and the game moved over.** 42 of those 44 rules have a test of their own on both
resolvers; the two left are the free hit's and the throw's stamina, an open question. **Every fight a player meets now
runs on the engine's fight** (`EngineFightRunner`, behind the engine-free `ILiveFight`): the arena, the day screen and the
final night. A fight's journal line names its resolver, and an older line, naming none, replays on `Battle`. A recorded
press now lands between two steps, where the player's own does; `Battle`'s fights are otherwise unchanged (the demo bed's
digest is still `f51f3eda0b8a05bc`). `Battle.cs` stays: the sim still measures on it until Phase E.

**The field features are written, as candidates.** Fog, mud, the narrow bridge, night and the tate are multipliers of the
engine's fight, each tested and measured (`docs/engine-bed/2026-12-field-features/`). The open field is unchanged, and
`Battle.cs` refuses any other. No contract deals a field out yet: which jobs carry which, how often, and the numbers wait
for the user. A press of the pull-out key after the end is now ignored by both resolvers.

**Phase E, a first read of the season, 2026-12-23: the new fight did not move it, and the speed gate is met.** The record
is `docs/engine-bed/2026-12-phase-e-first-read/`. A campaign seed costs 1.04 times the core's (the gate is 2). Engine
against core, the last night differs by +0.13 ± 0.15 points on the rich bed and −0.29 ± 0.12 on the plain one. The
difficulty tiers and `PowerPerDay` hold. The charm and honour figures of September do not, but today's core disagrees
with them as much as the engine does; two conclusions fell with them, the charms' one rung and the price of full plate.
**Phase E is not closed:** the user's answers on stamina for free hits and throws, lost limbs, the ō-sode, the fields and
a broke dojo's closure would each force a repeat, so the four groups are re-read once after them, and only then re-dated
in the GDD. The sim's own command line still offers only the core.
*Since then, 2026-12-24:* the answers are in, the kit was re-read and re-locked, and the fields are dealt out by the board
(GDD §5). *2026-12-25:* the four groups were read again under all of it, six seeds an arm
(`docs/engine-bed/2026-12-phase-e-reread/`). Every locked choice stands and the GDD's tier, charm, honour and closure
figures carry the new date, which is Phase E's acceptance. Not read again: the smaller season numbers that record lists
under "Not read". The sim's own command line still offers only the core.

---

## 1. What option (c) actually means

Not "use Godot for combat" — the game already does that, in `Game/Scripts/BattleHud.cs` and the
arena scene. Option (c) means the **resolver** moves: the thing that decides who swings, who is
hit, who dies. Today that is `Domina.Core/Combat/Battle.cs` — a fixed-tick loop
(`CombatTuning.TickSeconds`) with no engine reference and no wall clock.

Under (c) the decision would be taken by Godot's own frame loop and physics: positions, distances
and reach become node transforms and collision queries, and timing becomes `delta`.

**The thing (c) buys:** the fight stops being simulated twice. Today the core computes a position
and the HUD draws something that agrees with it; under (c) the drawn thing *is* the position, so
the picture can never disagree with the fight, and animation events (a blade landing on the frame
the sprite connects) come for free instead of being reconciled.

**The thing (c) costs:** the sim. `Domina.Sim` runs tens of thousands of campaigns headless. That
is not a convenience — **every balance number this project has** was read off that rig, and the
GDD records them with the sweeps that produced them. A resolver inside Godot cannot be swept that
way without shipping a headless Godot harness, which is item 3 below and is the whole risk.

---

## 2. Inventory — what would move, what would not

| Area | Files | Lines | Under (c) |
|---|---|---|---|
| The resolver | `Combat/Battle.cs` | 2,634 | **Rewritten** against Godot nodes and `delta` |
| Fight state | `Combat/Combatant.cs`, `CombatantSnapshot.cs` | 670 | Mostly survives; position/velocity move to the node |
| Space | `Combat/ArenaPoint.cs`, `Projectile.cs`, `GroundWeapon.cs` | 138 | **Deleted** — Godot owns space |
| Numbers | `Combat/CombatTuning.cs` | 902 | Survives unchanged; it is data |
| Events | `Combat/BattleEvent.cs`, `BattleLog.cs` | 442 | Survives; the consumer changes |
| Setup / policy | `BattleSetup.cs`, `IRetreatPolicy.cs`, `TargetProfile.cs` | 399 | Survives |
| The dojo layer | `Domina.Core/Dojo/**`, `Campaign/**` | — | **Untouched.** Day, season, economy, journal stay engine-free |
| Tests | 26 test files construct `new Battle(...)` | — | Rewritten or retired with the resolver |

> **Counts as of 2026-12-09** (the table above is the 2026-09-14 count, kept as written): `Battle.cs` is
> 2,772 lines, and **30 test files** plus 4 source files construct `new Battle(...)` directly.

So (c) is a rewrite of roughly **2,600 lines of the densest code in the repo** plus the 26 test
files that pin its behaviour — not a port. The dojo layer, which is the larger half of the core, is
not affected either way; #13 is a decision about the *fight*, not about the game.

---

## 3. The rig, which comes first and is non-negotiable

Without this, (c) is a coin toss. Nothing else in this plan may start until it exists.

**3.1 A headless Godot harness.** Godot runs with `--headless`; the question is whether the
resolver can be stepped deterministically inside it at a rate that makes sweeps possible. The
number to beat is the one `ThroughputTests` already pins: **10,000 fights in 10 s optimised**
(~1.7 s today, so there is room, but not 60× of it). Build the harness against a trivial fight
first and measure fights/second before touching `Battle.cs`.

**3.2 Determinism under a frame loop.** *(The two-machine acceptance below was narrowed on 2026-10-01
to the same machine and the same build — section 0 binds.)* The core is deterministic because the tick is fixed and
the RNG is seeded. Godot gives fixed-step physics (`_PhysicsProcess`), which is the only usable
basis — but float order, collision order and node order are all part of the result. Acceptance:
**the same seed produces the same winner, the same elapsed seconds and the same event stream over
10,000 fights, on two different machines.** If that cannot be shown, (c) stops here permanently.

**3.3 A parity bed.** Before the old resolver is deleted, both must run the same scenarios: the
24 sweep scenarios already on record in `docs/PROGRESS.md`, 20,000 fights each. The new resolver
does not have to agree fight-for-fight — it will not, and cannot — but **every locked number in
the GDD must be re-read on it and must land inside the noise of its recorded value** (which is
about ±1.3 points on a one-seed campaign reading, so paired means over six seeds, the protocol
locked 2026-09-13).

Any number that does not survive is a number the design has to re-decide, and that has to be
counted as part of the cost rather than discovered halfway.

---

## 4. Phases, if the rig passes

Each phase ends on a green suite and a committed measurement; none of them is worth starting
without the one above it.

**Phase A — the harness.** Headless Godot, a seeded stepper, fights/second measured, determinism
across two machines shown. *Acceptance: 3.1 and 3.2, with 3.2 as narrowed in section 0 (the same machine and the same build).
This is the whole decision; expect it to be
the longest phase and be willing to stop at its end.* **Read 2026-10-02: passed on the stand-in, with
little room** (section 0; `docs/engine-bed/2026-10-phase-a/`).

**Phase B — space moves.** Positions, distance, reach, projectile flight and the weapon on the
ground become nodes and queries. The decision logic still runs on the core's own tick, driven by
the engine's fixed step. `ArenaPoint`, `Projectile`, `GroundWeapon` are deleted last, not first.
*Acceptance: the parity bed's scenarios re-read — every one in the pre-engine baseline, 34 duel scenarios
and the campaign beds — every locked number inside noise.* **First slice
read 2026-10-02 — movement through `IArenaSpace`, 3.8-3.9 s for 10,000 fights, one scenario inside
noise** (section 0; `docs/engine-bed/2026-10-phase-b-space/`). **The parity bed read 2026-10-02 — the duel bed holds
but for the ambush, the campaign does not: the collision rule moves every campaign figure** (section 0;
`docs/engine-bed/2026-10-phase-b-parity/`, Open Decision #25). **#25 closed on real collision the same day;
read against the slide baseline (`docs/baselines/2026-10-slide/`) the movement passes.**

**Phase C — the decision moves.** Target selection, charging, striking, catching, blocking,
evading, panic, disarming, poison, armour wear. This is where `Battle.cs` is actually rewritten and
where a subtle change is most likely to hide. *Acceptance: the parity bed again, plus the whole
GDD §5/§7 table re-read.* **And a speed gate (added 2026-12-09, the user's call):** every slice counts
its engine calls per fight on the bed and writes the count into its record, and no slice is merged if
the bed's 10,000 fights take 10 s or more — the line `ThroughputTests` already pins for the core.
Phase A left little room (about 330 motion tests a fight), and moving the decisions is where new
queries arrive.
**Started 2026-12-09** (section 0; the slice order and the starting line are in
`docs/engine-bed/2026-12-phase-c-start/`, each slice's reading in its own folder beside it).

**Phase D — the tests.** The test files that construct a `Battle` (26 when this was written, 30 on
2026-12-09) are rewritten against the new resolver, or retired with
a written reason. A rule with no test is a rule that will be broken silently. *Acceptance: coverage
of the §7 rules is at least what it is today, enumerated rule by rule.*

**Phase E — the sim.** `Domina.Sim` is repointed at the harness, or replaced. Every campaign
number in the GDD is re-measured, and the ones that moved are re-decided. *Acceptance: the
difficulty-tier table, the charm prices, the honour thresholds and the season closure figures all
carry a date after this phase.*

**After Phase C: the field features** (added 2026-12-09, see `docs/ROADMAP.md` → "Placement after the
core decision"). Fog, mud, the narrow bridge, night and the tate enter the resolver as multipliers and
are not in the code today, so they are written once, inside the engine fight, after Phase C has moved
the decisions — never into `Battle.cs` first. Each is measured on the bed on its own, like any other rule.

**After Phase C: five reference-resolver bugs** (found by the audit on 2026-12-10,
`docs/AUDIT-2026-12-10.md` C1-C5, the first four checked against the source). They are rules the code breaks,
not numbers to tune, but every fix moves fight outcomes, so fixing them in `Battle.cs` now would shift
the locked figures and the baseline Phase C is being read against. They are fixed once, in the engine
fight, after parity, and each is measured on the bed like a new rule:

1. A caught strike's bind (0.6 s, GDD §7) is overwritten at once by attack recovery
   (`ResolveWindupEnd` after `TryCatch`), so the bound man can still dodge the counter.
2. Free hits on a fleeing or charging man ignore the hunter's own state: a stunned or bound man
   still strikes (`BeginRetreat`, `RollChargeOpportunities`).
3. The crowd count in target choice counts teammates who are dead, fled or yielded.
4. A match in which every player man yields is filed as `PlayerWipe`, not a withdrawal.

5. `ChargeOpportunitiesTaken` is also raised by the free hits a retreat draws, which inflates the
   sim's cost of a charge (a reporting fix, but the column is in the baselines).

The same audit's open questions on the resolver (the ō-sode's share of the block, lost-limb penalties
applied to the stat rather than the result, a limb lost mid-fight changing nothing until the next one,
free hits and throws costing no stamina) are listed there and decided before Phase D rewrites the
tests.

Phases B and C cannot be shipped separately to players: between them the fight is half in each
world. They are one release.

**Phase F — animation timing and editor content** (added 2026-10-01, see section 0). After
parity, as a balance change. *Acceptance: generated clips read the same as the baseline; every
authored clip's timing carries its own bed measurement.*

*First slice, 2026-12-24: the strokes are clips, and no number of the fight moved.* A cut, a heavy blow and a thrust are
animations in `src/Game/Art/Strokes`, edited on a real figure in `src/Game/Bed/stroke_bench.tscn`, with a method key on the
blow. The windup plays the clip up to the key and the recovery plays the rest, so the blade is on the foe at the step that
resolves the blow; the drawn blade used to come down about 0.2 s after it. The clip is read into a table of poses and nothing
in the fight reads it: the key has to sit at `CombatTuning.WindupFraction`, and a test holds it there. *Second slice, the same day:* a throw and a
bowshot are clips too, the man has what he throws in his hand and the bow in the other, and what is in the air is drawn: until
then an arrow or a star was never seen. A charge is gathered low, with the weapon behind, and no longer looks like a raised
blade. **Still to come:** the reactions and the running, which are drawn by formula; and a windup share of its own for a
weapon, which is a balance change and is measured.

---

## 5. What would be lost, and what mitigates it

| Loss | Mitigation |
|---|---|
| Headless sweeps | Phase A's harness, or (c) does not happen |
| Every recorded balance number | Phase E re-measures; budget for the ones that move |
| **Sweep speed** — a campaign seed costs about five times the core's on the engine (read 2026-10-02) | **A speed gate before the deletion** (added 2026-12-09, the user's call): `Combat/Battle.cs` is not deleted until a campaign seed on the engine bed costs **at most twice** the core's. If that cannot be reached, the work stops and comes back with the numbers, as at Phase A |
| `sim replay <path>` — walking a run from its journal without the engine | The dojo journal still replays the *dojo*; the fight inside it would need the harness |
| Test speed (the suite runs in seconds today) | Accept a slower suite, or keep the fight tests on a headless runner in CI only |
| The stall report, which is blow-by-blow from the event stream | Survives, if the event stream survives — keep `BattleEvent` as the contract in every phase |

The event stream is the one thing to defend at every step. It is what makes a fight inspectable,
replayable and reportable, and it is the contract the HUD, the journal and the stall report all
sit on.

---

## 6. When to take this, and when not

**Take it if** a fight's picture and a fight's truth have visibly diverged in playtest and the
reconciliation is getting worse, **and** Phase A passes on this machine. That is the failure (c)
genuinely fixes.

**Do not take it** for any of these, which look like reasons and are not:

- *"The engine would make the combat code simpler."* The dense part of `Battle.cs` is the rules —
  catching, disarming, poison, wear — and an engine does not carry rules.
- *"Position and distance are annoying to do by hand."* They are written, tested and paid for.
- *"We can measure everything first and move later."* GDD #13 already answered this: everything has
  to be written into the engine-free core to be measurable at all, so (c) is a **second**
  implementation of the same rules, not a saving.
- *"Balance is done."* Balance is never done. Every new enemy kind or weapon reopens it, and
  without a sim, retuning is playtest only — which a 180-day permadeath run makes slow and noisy.

**The point of no return** is the deletion of `Combat/Battle.cs`. Until that commit, the old
resolver is a working fallback and the sim still runs. Do not delete it in the same release that
ships the new one, and not before the speed gate in section 5 is met (a campaign seed on the engine
at most twice the core's cost).

---

## 7. Honest summary

> **Superseded 2026-10-01.** This section is the 2026-09-14 reading, kept as the record of the
> argument. The user chose (c) with it on the table; section 0 records why, and section 0 binds.

On today's evidence the leaning recorded in the GDD — **(a), with real time in Godot and the core
on a fixed tick** — is still the cheaper and better-supported answer, and build-order step 8 shipped
exactly that shape without touching the core or invalidating a single measured number. This plan
exists so that the alternative is a decision with a price on it rather than an open question, and
its first phase is deliberately the one that would kill it.
