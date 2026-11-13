# Phase C, slice 2 — armour wear moves onto the man, read 2026-12-09

The second decision out of the resolver's loop (the order is in `../2026-12-phase-c-start/`). Armour wear is one
place inside the blow: the struck piece takes what it stopped off its pool and breaks when the pool runs out. No
die, no geometry, no engine call. What is new against slice 1 is that its state is read by others: the blow
(what covers the region), the attack cycle (the weight still worn), the target choice (an exposed enemy), the
HUD's snapshot and the fight's summary. All of them now read it off the engine's man.

## Verdict

**The slice passes both gates, and it changes nothing measurable: the engine's fight reads every report of the
parity bed line for line the same as the resolver on the same server.**

- **Parity, against the slide baseline (`../../baselines/2026-10-slide/`):** the core inside the bed gives the
  baseline back **104 of 104** reports. The engine's fight gives **104 of 104** reports identical to
  `--fighter space`. Against the baseline's noise: **816 share lines, none beyond |z| 2** (the largest is still
  the ambush's victory, z 1.5), and **36 of 36 campaign figures inside their band**. The determinism check is
  identical 69 of 69. The engine's reports differ from slice 1's only in their wall-clock line. The full
  reading is `compare.txt`.
- **Speed, the demo 3v3, 10,000 fights, one run at a time, on a quiet machine (`raw/speed/`):**

  | The engine's fight | `--fighter space` | `--fighter core` | Frame lane, 256 slots |
  |---|---|---|---|
  | **3.80 / 3.54 / 3.54 s** | 3.57 s | 1.62 s | 7.49 s |

  That is back at Phase B's 3.8-3.9 s.
- **Engine calls a fight: 475.4**, the starting line's, kind for kind (set-up 38.0, motion 363.2,
  hand-over 74.2, query 0). The campaign beds' engine-call lines are byte for byte slice 1's.
- **Fingerprints:** two runs identical 10,000/10,000; against `--fighter space` 10,000/10,000; the manual
  lane against the frame lane 10,000/10,000. The digest is still `23fdb732949477e3`.

## A trap in the bed, found and closed

The first speed reading (`raw/speed-unoptimised/`) read 12.0-12.5 s for the engine's fight. It also read
**9.7 s for `--fighter core`**, which this slice does not touch and which reads about 2 s. The machine was idle
and on its high-performance plan. The cause was the build: a plain `dotnet build` had left unoptimised Debug
assemblies, and the bed's own `dotnet build -p:Optimize=true` is incremental, so it did not compile them again;
`Optimize` is not one of the inputs that make MSBuild rebuild. After a `--no-incremental` build the same command
read 3.5-3.8 s. `run-phase-c.sh` now builds with `--no-incremental`, so a slice is always read on optimised
assemblies, whatever was built before.

The parity run of this slice ran on those unoptimised assemblies. Its reports do not depend on it (they are
104 of 104 the baseline's and the space fighter's), but its wall clocks do: the campaign beds took 11,777 s on
the engine's fight, 11,704 s on the space fighter and 6,217 s on the core. **That ratio is not this slice's
cost in the sim's measurement**, and it is not compared with slice 1's 6.5 times. Slice 1's readings were taken
before the trap was found; whether they were also built unoptimised cannot be told now. Its core read 1.9-2.3 s
under load, close to today's quiet 1.6 s, so most of its slowness was the load it was recorded under.

## What was built

- **`Armour`** (`src/Game/Combat/`) — the armour a man wears in the engine's fight. It keeps what `Combatant`
  kept for `Battle`: the slots' pools (built on the first wear from the piece's durability scaled by
  `ArmorDurabilityScale`, less the wear he came in with), the wear absorbed in this fight, and the pieces
  broken. `At(location)` is the piece covering a region right now (bare once broken), `Absorb` is the rule of
  `Combatant.WearArmor` unchanged, and `Weight` is the weight still worn. The weight is summed again only when a
  piece breaks, in the same order as before, rather than on every read.
- **`Fighter.Armour`** — the armour lives on the man, beside his nerve.
- **`EngineFight`** — every reading goes through the man: the blow (`ApplyBlow`, `WearArmor`), the attack
  cycle's armour load, the target score's exposed regions, the snapshot and the summary. The fight's own
  per-warrior dictionary of broken pieces is gone: it was the same set the man now keeps. A map from the
  resolver's `Combatant` to its `Fighter` serves the readings that still start from a `Combatant`.

`Combatant`'s armour state is left in the core for `Battle`, the reference resolver; the engine's fight no
longer reads it.

## Re-running it

```bash
docs/engine-bed/phase-c/run-phase-c.sh \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder>   # PARALLEL=12
python docs/engine-bed/phase-c/compare.py docs/baselines/2026-10-slide <out-folder>
```

`raw/` keeps the engine's fight's reports (`engine/`), each run's closing lines (`bed-*.txt`) and the two speed
readings. The core's reports are the baseline's line for line and the space fighter's are the engine's line for
line, so neither is kept.

## Next

Slice 3, poison: the dose and its ticks are pure rule; the step back reads one distance.
