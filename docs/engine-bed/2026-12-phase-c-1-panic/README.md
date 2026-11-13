# Phase C, slice 1 — panic moves onto the man, read 2026-12-09

The first decision out of the resolver's loop (the order is in `../2026-12-phase-c-start/`). Panic is the
narrowest decision the fight takes: one check a tick for each man, no geometry, its own clock. It carries no
engine call. What it sets is the shape the wider slices follow: the decision and the state it keeps live on the
engine's man, and the fight reads what concerns everyone and carries out the consequences.

## Verdict

**The slice passes both gates, and it changes nothing measurable: the engine's fight reads every report of the
parity bed line for line the same as the resolver on the same server.**

- **Parity, against the slide baseline (`../../baselines/2026-10-slide/`):** the core inside the bed gives the
  baseline back **104 of 104** reports. The engine's fight gives **104 of 104** reports identical to
  `--fighter space` (Phase B's fighter, `Battle` on the same server). Against the baseline's noise:
  **816 share lines, none beyond |z| 2** (the largest is the ambush's victory, 8.49% → 8.09%, z 1.5, the same
  line Phase B left), and **36 of 36 campaign figures inside their band**. The determinism check, the duel bed
  and one campaign run twice, is identical 69 of 69. The full reading is `compare.txt`.
- **Speed, the demo 3v3, 10,000 fights, one run at a time:** two readings of three runs each, the machine loaded
  both times by a game client and other sessions (CPU at 80-100%):

  | Reading | The engine's fight | `--fighter space` | `--fighter core` |
  |---|---|---|---|
  | first (`raw/speed-1/`) | 10.53 / 6.40 / 5.41 s | 5.96 s | 1.91 s |
  | second (`raw/speed-2/`) | **7.16 / 6.59 / 6.73 s** | 6.71 s | 2.28 s |

  The first reading's first run crossed the line, and the space fighter, which runs the same engine calls,
  read 5.96 s beside it. The second reading, three runs out of three under 10 s, is the one the gate takes.
  On a quiet machine Phase B read this fight at 3.8-3.9 s. **This machine's load is now the gate's largest
  noise**: the next slices should be read quiet, or read against `--fighter space` in the same session.
- **Engine calls a fight: 475.4**, the starting line's, kind for kind (set-up 38.0, motion 363.2,
  hand-over 74.2, query 0). Across the campaign beds, **779.1 a fight** (134.7 motion tests), the same for the
  engine's fight and the space fighter. A rich master seed: 807-829 calls a fight.
- **Fingerprints:** two runs identical 10,000/10,000; the engine's fight against `--fighter space`
  10,000/10,000; the manual lane against the frame lane (256 fights side by side) 10,000/10,000. The digest is
  still `23fdb732949477e3`.

## What was built

- **`Fighter`** (`src/Game/Combat/`) — a man in the engine's fight: his body's number on the server and the
  decisions Phase C has moved onto him. What has not moved yet he reads off `Core`, the core's `Combatant`;
  every slice takes a piece of that state with the decision it serves.
- **`Nerve`** — the panic check of `Battle.CheckPanic`, on the man. It keeps when his next check may be rolled
  and whether he broke (which `Combatant` kept before), and it rolls the die bent by his Will and his morale,
  on the fight's one seeded source, at the same moment in the tick as before. The rule's numbers are unchanged
  (`CombatTuning.BasePanicChance` and its neighbours).
- **`EngineFight.CheckPanic(Fighter)`** — what stays with the fight: whether he is in trouble (his health under
  `PanicHealthShare`, or his side outnumbered off a match, which counts the whole field), the road's rule that
  an adversary is never checked, and what breaking does — yielding in a match, the player's man running, the
  events. The fight's summary reads `Panicked` off the nerve.

## The cost in the sim's measurement

Taken side by side with eleven other runs on the loaded machine, the bed's wall clocks are not throughput
figures, but their ratios are the campaign's price on the engine: the campaign beds took 12,000 s on the
engine's fight, 12,496 s on the space fighter and 1,855 s on the core — **6.5 times the core's**, against the
five times Phase B read on a quieter machine. The plan's speed gate before the deletion of `Battle.cs` (a
campaign seed on the engine at most twice the core's, section 5) stands where it stood; this slice adds nothing
to it.

## Re-running it

```bash
docs/engine-bed/phase-c/run-phase-c.sh \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder>   # PARALLEL=12
python docs/engine-bed/phase-c/compare.py docs/baselines/2026-10-slide <out-folder>
```

`raw/` keeps the engine's fight's reports (`engine/`), each run's closing lines (`bed-*.txt`: wall clock and
engine calls a fight) and the two speed readings. The core's reports are the baseline's line for line and the
space fighter's are the engine's line for line, so neither is kept.

## Next

Slice 2, armour wear: one place inside the blow, no geometry, read fight for fight against `--fighter space`
like this one.
