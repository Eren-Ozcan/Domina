# Phase C, slice 5 — evading and catching move onto the man, read 2026-12-22

The fifth decision out of the resolver's loop (the order is in `../2026-12-phase-c-start/`). Evading and catching
are the defender's two answers inside the strike, after the blow has passed its hit die. Catching is tried first:
a torite goes into the incoming weapon, and if the die holds the blow is erased and the attacker's weapon is bound
(or levered out of his palm). The block comes next (slice 4), and a man not in the stance may then try to slip
the blow, on a die out of his Evasion. Both are forbidden against a strike from behind — the flank — and to a man
pulling out, and both cost stamina. The rules, the dice and the counts now live on the engine's man; the flank
read stays the fight's.

## Verdict

**The slice passes both gates and changes nothing measurable: the engine's fight gives every report of the
parity bed back line for line the same as the core on the same bed.**

- **Identity, the engine's fight against the core (`--fighter core`):** **104 of 104** reports identical but
  for the wall clock — the 68 duel reports and the 36 campaign reports. Catching is read directly in the
  reports' "Catches (per warrior)" line (made 1.28 in `jitte`, 1.58 in `sai`, 0.86-1.08 in `jitte-heavy` and
  `jitte-armored`, 0.06-0.15 for the torite with a katana); the dodge count is not printed in the duel reports,
  but the campaign's schooling reads it (the footwork drill, `Dojo/CombatSchooling.cs`), so the 36 campaign
  reports carry it, and every dodge die sits in the fight's one seeded stream, where a single roll out of place
  would move every later line. The space fighter was not run (`SPACE=no`), as in slices 3-4: section 2b of
  `compare.py` reads "not run" and the core takes its place.
- **Parity, against the slide baseline (`../../baselines/2026-10-slide/`):** every duel line at z 0.0 and
  **36 of 36 campaign figures inside their band**. The determinism check is identical 69 of 69. The full
  reading is `compare.txt`.
- **Speed, the demo 3v3, 10,000 fights, one run at a time (`raw/speed/`):**

  | The engine's fight (slide) | `--fighter core` | Engine's fight on the server | `--fighter space` | Frame lane, 256 slots |
  |---|---|---|---|---|
  | **1.94 / 1.67 / 1.52 s** | 1.49 s | 3.73 s | 3.72 s | 4.90 s |

  Far under the gate of 10 s, on a machine as quiet as slice 4's (the core read 1.49 s against 1.50 s). On the
  slide the fight still makes no engine call; on the server it is the starting line's 475.4 a fight, kind for
  kind, with **0.0 queries**.
- **Fingerprints:** two runs identical 10,000/10,000; against the core 10,000/10,000 (digest
  `f51f3eda0b8a05bc`, slices 3-4's); on the server against `--fighter space` 10,000/10,000 (`23fdb732949477e3`);
  the manual lane against the frame lane 10,000/10,000.

## The flank is not the engine's yet

The slice order says of this slice "the flank is read off the engine": whether a strike comes from behind is a
question of where the two men stand and which way the defender faces. This slice moves the decisions and their
state the way slices 1-4 did and leaves that read where it was, in `EngineFight.IsFlanking`, as C# on the slide's
positions and the fighter's facing — so the engine's fight could still be read against the core fight for fight.
The same read also gives the attacker his flank bonuses to hit and to damage, which belong to striking (slice 7).
Handing it to the engine as a query (counted under "query") is still open, beside slice 4's threat-range read;
it will be read against the baseline's noise rather than line for line, and its engine calls against the speed
gate.

## The calibration line, and why it is not this slice

Unchanged from slices 3-4: section 1 of `compare.txt` reads the core inside the bed against the baseline **68 of
104** — every duel report the baseline's, every campaign report not, because of the two dojo-layer fixes of
2026-12-10 (`efb3949`, `5f63495`; see `../../AUDIT-2026-12-10.md`). All 36 campaign figures stay inside the
baseline's noise. This slice does not touch the core; the engine's campaigns are the core's of today, line for
line.

**Open:** the slide baseline's campaign reports want re-reading on today's core, so the calibration line reads
104 of 104 again. That is a baseline refresh, not a slice, and it is left for the user's call.

## What was built

- **`Dodge`** (`src/Game/Combat/`) — evasion in the engine's fight. `MayTry` is the rule of who may slip a blow
  (not from the block stance, not from behind, not while pulling out, not without the stamina), `Slips` the die
  (Evasion as the dose leaves it, out of 100 times `MaxEvasionChance`), and `Slip` counts the blow slipped
  (`Performed`, which was `Combatant.DodgesPerformed`). The stamina it costs is priced there (`StaminaCost`) and
  taken by the fight.
- **`Catching`** (`src/Game/Combat/`) — blade catching in the engine's fight. `MayTry` is the rule (not from
  behind, not while pulling out, only the torite class, only with the stamina), `Holds` the die (base chance ×
  the implement's grip or the unskilled factor × the caught weapon's catchability × the two-handed leverage ×
  the Accuracy share), `LeverChance` the chance the hook takes the weapon instead of binding it, and `Hold`
  counts the catch on both men (`Made` and `Suffered`, which were `Combatant.CatchesMade` and `TimesCaught`).
  `StaminaCost` and `BindSeconds` are priced there.
- **`Fighter.Dodge`, `Fighter.Catching`** — both live on the man, beside his nerve, his armour, his poison and
  his guard.
- **`EngineFight`** — every reading goes through the man: the strike's evasion step and `TryCatch` ask the man's
  dodge and catching for the rule and the die, and the summary's `DodgesPerformed`, `CatchesMade` and
  `TimesCaught` read their counts. What stays the fight's: the flank read (above), the stamina the two cost (no
  slice of its own yet), the bind itself (`CombatState.WeaponBound`, in the fighter's one state machine, read
  where it was), the caught man's lost charge, and the weapon the lever drops (`DropWeapon`, slice 6). The dice
  are rolled in the core's order — catch, lever, then the dodge — so the seeded stream is the core's.

`Combatant`'s `DodgesPerformed`, `CatchesMade` and `TimesCaught` are left in the core for `Battle`, the reference
resolver; the engine's fight no longer reads them.

## Re-running it

```bash
SPACE=no docs/engine-bed/phase-c/run-phase-c.sh \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder>   # PARALLEL=12
python docs/engine-bed/phase-c/compare.py docs/baselines/2026-10-slide <out-folder>
```

The identity line is read by diffing `core/` against `engine/` report for report with the `Wall clock` line
left out. `raw/` keeps the engine's fight's reports (`engine/`), each run's closing lines (`bed-*.txt`) and the
speed reading. The core's reports are the engine's line for line, so they are not kept. The parity run's beds
took 237 s (duel) and 1,038 s (campaign) on the core against 251 s and 1,092 s on the engine's fight, summed
over runs made side by side.

## Next

The two geometric reads left on the fight — slice 4's threat range and this slice's flank — then slice 6,
disarming: the weapon on the ground becomes a server object, the pick-up radius a query.
