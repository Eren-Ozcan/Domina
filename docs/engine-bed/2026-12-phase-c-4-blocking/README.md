# Phase C, slice 4 — blocking moves onto the man, read 2026-12-22

The fourth decision out of the resolver's loop (the order is in `../2026-12-phase-c-start/`). Blocking is the
third option of a man in reach: instead of striking he takes a stance that meets the next blow. Three things
make it up — the read that a swing is coming (an enemy's sword gathered inside the longer of the two reaches),
the decision (a rhythm that forbids two stances in a row, and a die out of his Defence), and what the stance
does to a blow it meets (the damage loses what his weapon holds, dismemberment and stun keep only their shares,
and it costs stamina). The decision and the meeting, with their state and their counter, now live on the
engine's man; the read stays the fight's.

## Verdict

**The slice passes both gates and changes nothing measurable: the engine's fight gives every report of the
parity bed back line for line the same as the core on the same bed.**

- **Identity, the engine's fight against the core (`--fighter core`):** **104 of 104** reports identical but
  for the wall clock — the 68 duel reports and the 36 campaign reports. The bed has no scenario of its own for
  blocking: every melee duel blocks (the reports' "Blocks (per warrior)" line, 0.21-0.28 blows met in `duel` and
  `3v3`), and all 68 of those lines are the core's. The space fighter was not run (`SPACE=no`), as in slice 3:
  section 2b of `compare.py` reads "not run" and the core takes its place.
- **Parity, against the slide baseline (`../../baselines/2026-10-slide/`):** every duel line at z 0.0 and
  **36 of 36 campaign figures inside their band**. The determinism check is identical 69 of 69. The full
  reading is `compare.txt`.
- **Speed, the demo 3v3, 10,000 fights, one run at a time (`raw/speed/`):**

  | The engine's fight (slide) | `--fighter core` | Engine's fight on the server | `--fighter space` | Frame lane, 256 slots |
  |---|---|---|---|---|
  | **1.97 / 1.52 / 1.54 s** | 1.50 s | 3.84 s | 3.88 s | 5.10 s |

  Far under the gate of 10 s, on a quieter machine than slice 3's (the core read 1.50 s against 2.06 s). On
  the slide the fight still makes no engine call; on the server it is the starting line's 475.4 a fight, kind
  for kind, with **0.0 queries**.
- **Fingerprints:** two runs identical 10,000/10,000; against the core 10,000/10,000 (digest
  `f51f3eda0b8a05bc`, slice 3's); on the server against `--fighter space` 10,000/10,000 (`23fdb732949477e3`);
  the manual lane against the frame lane 10,000/10,000.

## The threat-range read is not the engine's yet

The slice order names blocking "the first decision that asks the engine": the read of the incoming swing is a
distance against a reach, the kind of question Godot can answer. This slice moves the decision and its state
the way slices 1-3 did and leaves that read where it was, in `EngineFight.ShouldBlock`, as C# on the slide's
positions — so the engine's fight could still be read against the core fight for fight. Handing the read to
the engine (a threat-range query, counted under "query") is still open; it will be read against the baseline's
noise rather than line for line, and its engine calls against the speed gate.

## The calibration line, and why it is not this slice

Unchanged from slice 3: section 1 of `compare.txt` reads the core inside the bed against the baseline **68 of
104** — every duel report the baseline's, every campaign report not, because of the two dojo-layer fixes of
2026-12-10 (`efb3949`, `5f63495`; see `../../AUDIT-2026-12-10.md`). All 36 campaign figures stay inside the
baseline's noise. This slice does not touch the core; the engine's campaigns are the core's of today, line for
line.

**Open:** the slide baseline's campaign reports want re-reading on today's core, so the calibration line reads
104 of 104 again. That is a baseline refresh, not a slice, and it is left for the user's call.

## What was built

- **`Guard`** (`src/Game/Combat/`) — the block in the engine's fight. It keeps what `Combatant` kept for
  `Battle`: the rhythm flag (the last decision was a stance, so this one cannot be) and the count of blows met.
  `MayRaise` is the rhythm and the pull-out order, `Rises` the die (Defence out of 100 times
  `MaxBlockChance`), `Raise` and `Strike` set and clear the rhythm as the core does (cleared only when a strike
  starts), and `Meet` prices a blow the stance meets and counts it. The stamina it costs is priced there
  (`StaminaCost`) and taken by the fight: stamina is not a slice of its own.
- **`Fighter.Guard`** — the guard lives on the man, beside his nerve, his armour and his poison.
- **`EngineFight`** — every reading goes through the man: the decision in the attack cycle (`ShouldBlock` now
  asks the man's guard for the rhythm and the die; the swing it reads is still the fight's), the blow met in
  the strike, and the summary's `BlocksPerformed`. The stance itself (`CombatState.Blocking`) stays in the
  fighter's one state machine, read where it was: the end of the stance, the strike's "is he blocking", the
  flee command's interruption table.

`Combatant`'s `JustBlocked` and `BlocksPerformed` are left in the core for `Battle`, the reference resolver;
the engine's fight no longer reads them.

## Re-running it

```bash
SPACE=no docs/engine-bed/phase-c/run-phase-c.sh \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder>   # PARALLEL=12
python docs/engine-bed/phase-c/compare.py docs/baselines/2026-10-slide <out-folder>
```

The identity line is read by diffing `core/` against `engine/` report for report with the `Wall clock` line
left out. `raw/` keeps the engine's fight's reports (`engine/`), each run's closing lines (`bed-*.txt`) and the
speed reading. The core's reports are the engine's line for line, so they are not kept. The parity run's beds
took 290 s (duel) and 1,084 s (campaign) on the core against 306 s and 1,307 s on the engine's fight, summed
over runs made side by side.

## Next

The threat-range read above, then slice 5, evading and catching: the defender's answers inside the strike, the
flank read off the engine.
