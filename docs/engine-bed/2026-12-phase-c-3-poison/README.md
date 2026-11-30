# Phase C, slice 3 — poison moves onto the man, read 2026-12-22

The third decision out of the resolver's loop (the order is in `../2026-12-phase-c-start/`). Poison is pure
rule: a dose taken from a scratching blade, two clocks (the dose's life and the tick), and a source the damage is
credited to. No die, no geometry, no engine call. Like the armour, its state is read by others — the speed, the
attack cycle, Accuracy and Evasion (through the dose's grip), the poisoner's step back, the HUD's snapshot and
the fight's summary — and all of them now read it off the engine's man.

This is the first slice read after the step moved onto the C# slide (`../2026-12-phase-c-campaign-cost/`), so
the engine's fight is now read against the core directly: on the slide the two must be the same fight.

## Verdict

**The slice passes both gates and changes nothing measurable: the engine's fight gives every report of the
parity bed back line for line the same as the core on the same bed.**

- **Identity, the engine's fight against the core (`--fighter core`):** **104 of 104** reports identical but
  for the wall clock — the 68 duel reports, among them the six poison scenarios (`poison`, `poison-armored`,
  `poison-unclassed`, `3v3-poison`, each under both policies), and the 36 campaign reports. The space fighter
  was not run (`SPACE=no`): since 2026-12-10 the engine's fight no longer steps on the server, so section 2b of
  `compare.py` reads "not run" and the core takes its place.
- **Parity, against the slide baseline (`../../baselines/2026-10-slide/`):** every duel line at z 0.0 and
  **36 of 36 campaign figures inside their band**. The determinism check is identical 69 of 69. The full
  reading is `compare.txt`.
- **Speed, the demo 3v3, 10,000 fights, one run at a time (`raw/speed/`):**

  | The engine's fight (slide) | `--fighter core` | Engine's fight on the server | `--fighter space` | Frame lane, 256 slots |
  |---|---|---|---|---|
  | **2.44 / 2.39 / 2.49 s** | 2.06 s | 4.48 s | 6.83 s | 5.96 s |

  Far under the gate of 10 s. On the slide the fight makes no engine call; on the server it is still the
  starting line's 475.4 a fight, kind for kind.
- **Fingerprints:** two runs identical 10,000/10,000; against the core 10,000/10,000 (digest
  `f51f3eda0b8a05bc`); on the server against `--fighter space` 10,000/10,000 (`23fdb732949477e3`, slice 2's);
  the manual lane against the frame lane 10,000/10,000. The demo 3v3 carries no poisoned blade, so the
  fingerprints guard the rest of the fight; the poison itself is read by the parity bed's poison scenarios.

## The calibration line, and why it is not this slice

Section 1 of `compare.txt` reads the core inside the bed against the baseline **68 of 104**: every duel report is
the baseline's, every campaign report is not. The campaigns moved after slice 2 was read, with two fixes to the
dojo layer on 2026-12-10 — `efb3949` (four save holes and a night that cannot be fought) and `5f63495` (a
same-day hire pays its wage, a raid leaves the board alone); see `../../AUDIT-2026-12-10.md`. They are small
(`rich-master-s1`: ending purse 1282 → 1281 gold, gate open 77.9% → 77.8%) and all 36 figures stay inside the
baseline's noise, but the slide baseline's campaign reports are no longer the core's line for line. This slice
does not touch the core; the engine's campaigns are the core's of today, line for line.

**Open:** the slide baseline's campaign reports want re-reading on today's core, so the calibration line reads
104 of 104 again. That is a baseline refresh, not a slice, and it is left for the user's call.

## What was built

- **`Poison`** (`src/Game/Combat/`) — the poison in a man's blood in the engine's fight. It keeps what
  `Combatant` kept for `Battle`: the dose, its life and tick clocks, the source, and the four counters (times
  poisoned, strikes that poisoned, damage taken and dealt by poison). `Take` is the dose of a strike
  (accumulating to the cap, the life restarting, the tick clock started only in clean blood), `Advance` is one
  step of the clocks and returns the tick's damage and the man it is credited to, and `Grip` is the share of the
  cap the afflictions read.
- **`Fighter.Poison`** — the poison lives on the man, beside his nerve and his armour.
- **`EngineFight`** — every reading goes through the man: the snapshot's poisoned flag, the tick at the start of
  each man's turn, the step back's "would another strike be wasted", the grip behind the speed, the attack cycle,
  Accuracy and Evasion, the strike's dose and the summary's four counters. The tick's damage to health and the
  death by poison stay the fight's to carry out: health is not a slice of its own.

`Combatant`'s poison state is left in the core for `Battle`, the reference resolver; the engine's fight no
longer reads it.

## Re-running it

```bash
SPACE=no docs/engine-bed/phase-c/run-phase-c.sh \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder>   # PARALLEL=12
python docs/engine-bed/phase-c/compare.py docs/baselines/2026-10-slide <out-folder>
```

`raw/` keeps the engine's fight's reports (`engine/`), each run's closing lines (`bed-*.txt`) and the speed
reading. The core's reports are the engine's line for line, so they are not kept. The parity run's beds took
286 s (duel) and 1,231 s (campaign) on the core against 307 s and 1,255 s on the engine's fight, summed over
runs made side by side.

## Next

Slice 4, blocking: one threat-range read, the first decision that asks the engine — and so the first slice whose
engine calls on the slide are not zero.
