# Phase C, slice 9 — target selection moves onto the man, read 2026-12-23

The ninth and last decision out of the resolver's loop (the order is in `../2026-12-phase-c-start/`). At every
decision step a man weighs each enemy on the field (docs/GDD.md §4, "Target selection"): the road to be walked, the
wound and the bare regions within reach of an opportunity, the teammates already on that enemy, and the price of
turning away from his own. The weights are the tuning's, bent by his own `TargetProfile`; no die is rolled. The
score and the enemy he has settled on now live on the engine's man; who is on the field, the distances, the count of
teammates and the moment of the choice stay the fight's.

## Verdict

**The slice passes both gates and changes nothing measurable: the engine's fight gives every report of the parity
bed back line for line the same as the core on the same bed.**

- **Identity, the engine's fight against the core (`--fighter core`):** **104 of 104** reports identical but for the
  wall clock — 68 duel reports and 36 campaign reports. Every other decision reads the target, so a single different
  choice would have moved every later line of a fight with more than two men. The space fighter was not run on the
  parity bed (`SPACE=no`), as in slices 3-8.
- **Parity, against the slide baseline (`../../baselines/2026-10-slide/`):** every duel line at z 0.0 and **36 of 36
  campaign figures inside their band**. The determinism check is identical 69 of 69. Sections 1-4 of `compare.txt`
  are slice 8's word for word.
- **Speed, the demo 3v3, 10,000 fights, one run at a time (`raw/speed/`):**

  | The engine's fight (slide) | `--fighter core` | Engine's fight on the server | `--fighter space` | Frame lane, 256 slots |
  |---|---|---|---|---|
  | **2.07 / 1.51 / 1.63 s** | 1.53 s | 6.06 s | 4.00 s | 6.21 s |

  Far under the gate of 10 s. On the slide the fight makes no engine call; on the server it is the starting line's
  475.4 a fight with **0.0 queries**. The server run read 6.06 s against slice 8's 4.35 s with the same calls and
  the same fingerprint; it was read once, on a machine with a Unity editor open, and is not explained further.
- **Fingerprints:** two runs identical 10,000/10,000; against the core 10,000/10,000 (digest `f51f3eda0b8a05bc`,
  slices 3-8's); on the server against `--fighter space` 10,000/10,000 (`23fdb732949477e3`); the manual lane against
  the frame lane 10,000/10,000.
- **The parity bed's wall clocks:** side by side, 349 s on the duel beds against the core's 373 s and 1,594 s on the
  campaign beds against 1,523 s. One at a time, alternating, the rich master campaign (seed 1) takes **19.0 / 18.1 s
  against the core's 19.8 / 17.7 s**: no cost that stands out of the machine's noise.

## What was built

- **`Targeting`** (`src/Game/Combat/`) — `Score` (was `Battle.TargetScore`: the five terms, in the order the core
  adds them), `Chosen` (was `Combatant.Target`, kept even when that enemy has died or fled), `Current` (the same man
  while he is still on the field) and `Settle`. The profile was `Combatant.Targeting`, read once; the
  `TargetProfiles` measuring switch is read when the man is made.
- **`EngineFight`** — `FindTarget` reads the man's current enemy; `ChooseTarget` puts every enemy on the field to him
  and settles him on the best, the first in the battle's order on a tie; `MatesOn` counts the teammates on an enemy.
  The snapshot reads the target there too.

**A count kept as the resolver keeps it:** `MatesOn` counts teammates who are dead, fled or yielded. That is bug 3 of
the five held back in `../../PLAN-ENGINE-RESOLUTION.md`, section 4, and is fixed after parity, not here.

`Combatant.Target` and `Combatant.Targeting` stay in the core for `Battle`; the engine's fight reads only the profile,
once, when the man is made.

The calibration line is unchanged from slices 3-8: 68 of 104 against the slide baseline, every campaign report
differing because of the dojo-layer fixes of 2026-12-10. Refreshing that baseline is still the user's call.

## Re-running it

```bash
SPACE=no docs/engine-bed/phase-c/run-phase-c.sh \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder>   # PARALLEL=12
python docs/engine-bed/phase-c/compare.py docs/baselines/2026-10-slide <out-folder>
```

The core's reports are the engine's line for line, so they are not kept in `raw/`.

## Next

All ten named decisions are on the man. Phase C's acceptance also asks for the GDD §5/§7 table re-read, which this
record does not do. Still open beside it: the geometric reads left on the fight (threat range, flank, the weapon on
the ground, reach and hit location, room to gather) as engine queries, and the five resolver bugs.
