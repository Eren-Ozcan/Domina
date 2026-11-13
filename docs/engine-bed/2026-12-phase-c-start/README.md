# Phase C, the start — the slice order, the engine-call counter, the starting line and the fork, read 2026-12-09

Phase C of `docs/PLAN-ENGINE-RESOLUTION.md` moves the fight's decisions — target selection, charging, striking,
catching, blocking, evading, panic, disarming, poison, armour wear — out of `Combat/Battle.cs` and into the
engine's fight. The plan review of 2026-12-09 gave it a speed gate: every slice counts its engine calls per
fight on the bed and writes the count into its record, and no slice is merged if the bed's 10,000 fights take
10 s or more. This record is what comes before the first decision moves: the order the slices go in, the
counter the gate reads, today's count and time, and the engine's fight itself as a copy that changes nothing.

## The slice order (the user's call, 2026-12-09)

Narrowest decision first. Each slice is read against the slide baseline (`../../baselines/2026-10-slide/`) and
the speed gate, and its record goes under `docs/engine-bed/`.

| # | Slice | Why here |
|---|---|---|
| 0 | The fork: `Battle` copied into the game as `EngineFight`, on `GodotArenaSpace` | The ground the move stands on; it has to fight every seed exactly as `Battle` on the same server does |
| 1 | Panic | One call a tick, no geometry, its own clock: sets the shape — the decision and its state on the man — at no risk |
| 2 | Armour wear | One place inside the blow, no geometry |
| 3 | Poison | The dose and its ticks are pure rule; the step back reads one distance |
| 4 | Blocking | One threat-range read: the first decision that asks the engine |
| 5 | Evading and catching | The defender's answers inside the strike; the flank is read off the engine |
| 6 | Disarming | The weapon on the ground becomes a server object, the pick-up radius a query (Phase B's leftover) |
| 7 | Striking | Reach as the blade's shape against the body (Phase A: `Shape2D.Collide`, 0.21 µs), hit location, stun, severing — the densest rules; thrown weapons move with it (Phase B's leftover) |
| 8 | Charging | The room to gather read against every enemy, and the strikes taken on the run |
| 9 | Target selection | Every other decision reads it, so it moves last |

Slices 1-3 bring no engine call: they are read **fight for fight** against the resolver on the same server, a
stricter test than noise. From slice 4 on the decisions ask the engine, and the reading is the noise of the
baseline.

## The counter (`src/Game/Combat/EngineCalls.cs`)

Every crossing from C# into Godot the engine's fight makes, by kind: **set-up** (the fight's space, the bodies
joining it and leaving), **motion** (a motion test, its parameters set and its result read — they are engine
objects, so each is a call), **hand-over** (a place handed to the server before a test reads it) and **query**
(the decisions that ask the engine, from slice 4). The bed prints it after every sweep and after every sim run,
per fight:

```
engine calls 475.4 a fight (set-up 38.0, motion 363.2, hand-over 74.2, query 0.0); motion tests 76.4 a fight
```

`GodotArenaSpace` keeps the count, so `--fighter space` (Phase B's fighter) and `--fighter engine` read alike.

## The starting line (`raw/starting-line.txt`)

`Battle` over `GodotArenaSpace`, the arena's demo 3v3, 10,000 fights (seeds 1-10000), Godot 4.7-stable editor
binary headless with optimised project assemblies, i7-11800H. **The machine was loaded**: a game client and
other sessions held the CPU through the reading.

| What | Reading |
|---|---|
| Engine calls a fight | **475.4** — set-up 38.0, motion 363.2, hand-over 74.2, query 0 |
| Motion tests a fight | 76.4 (the same as Phase B's record) |
| 10,000 fights, the engine's ground | **7.75 / 7.14 / 6.35 s** |
| 10,000 fights, the core over its own ground, same session | 2.18 / 2.65 s |
| Fingerprints | the two runs identical 10,000/10,000; digest `23fdb732949477e3`, Phase B's own |

Phase B read the same fight at 3.8-3.9 s on a quieter machine (core 1.6-1.7 s). The ratio to the core is the
steadier figure — 2.3 then, 2.7-3.3 now — and the gate's 10 s has to be read with the machine's load beside it.
Of the 475 calls, 363 are the motion tests' own and 74 the hand-overs Phase B already cut: the motion test is
the fight's cost, and the decisions so far ask nothing.

## Slice 0, the fork

`src/Game/Combat/EngineFight.cs` is `Battle.cs` copied line for line into the game, with three changes: its
namespace and name, the space it stands on required to be `GodotArenaSpace` rather than any `IArenaSpace`, and
the remarks that say what it is. It still keeps its men in the core's `Combatant`, `Projectile` and
`GroundWeapon`, which are internal, so `Domina.Core` shows its internals to `Domina.Game`; the arrow still
points one way, the core references nothing of the game. Each later slice takes a piece of that state with the
decision it serves.

The bed has a fourth fighter for it: `--fighter engine` is now `EngineFight`, and `--fighter space` is Phase B's
fighter, `Battle` on the same server, kept as the reference each slice is read against fight for fight.
`GodotFightRunner` serves both at the sim's door.

**Reading:** `--fighter engine` and `--fighter space`, 10,000 fights each: identical **10,000/10,000**, digest
`23fdb732949477e3`, 475.4 engine calls a fight each, 6.13 s and 6.35 s on the loaded machine. The sim's whole
parity bed was run once on slice 1, which reads the same as the fork (`../2026-12-phase-c-1-panic/`).

## Re-running it

```bash
docs/engine-bed/phase-c/run-phase-c.sh \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder> speed
```

`run-phase-c.sh` and `compare.py` beside it in `phase-c/` are Phase C's bed, shared by every slice:
`speed` is the gate's reading and the fight-for-fight checks, `parity` the sim's whole measurement on the
core, the space and the engine's fight, read with `compare.py` against the slide baseline.
