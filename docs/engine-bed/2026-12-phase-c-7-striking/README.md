# Phase C, slice 7 — striking and throwing move onto the man, read 2026-12-22

The seventh decision out of the resolver's loop (the order is in `../2026-12-phase-c-start/`), and the densest
of its rules. A strike (docs/GDD.md §4, §5, §7) comes down at the end of its windup and costs the striker his
stamina; it lands on a die of Accuracy, scaled by his stamina, with bonuses against a man pulling out and from
behind; it carries the weapon's damage raised by Strength, scaled by stamina, the flank and the charge's
momentum; it lands on a region drawn by weight, where Defence and the struck piece take their shares; and a
heavy blow rolls the grievous die (a limb, or death) and a blow that leaves him standing the stun die. A thrown
weapon is the same blow out of the air: the ammunition, the range, the throw's windup and recovery, the flight,
and a hit die that falls off with the distance and leans on the class's hand. The rules and the counts now live
on the engine's man; the flank, the reach, the projectiles in the air and the charge stay the fight's.

## Verdict

**The slice passes both gates and changes nothing measurable: the engine's fight gives every report of the
parity bed back line for line the same as the core on the same bed.**

- **Identity, the engine's fight against the core (`--fighter core`):** **104 of 104** reports identical but
  for the wall clock — the 68 duel reports and the 36 campaign reports. Striking is read in every line of every
  report: the hit rate (62.6% in the `duel`, 58.7% in `katana-armored`, 60.7% in `thrown` and 62.2% in
  `thrown-kyudo`, where the projectiles carry the fight), the damage dealt and taken, the limbs (12.92% of
  warrior-fights in the `duel`, 2.91% in `patrol`), the stuns (0.24 taken and inflicted a warrior in the
  `duel`). The hit die, the region die, the grievous die, the severing die and the stun die are rolled where
  and in the order the core rolls them, so a single die out of place would have moved every later line. The
  space fighter was not run (`SPACE=no`), as in slices 3-6: section 2b of `compare.py` reads "not run" and the
  core takes its place.
- **Parity, against the slide baseline (`../../baselines/2026-10-slide/`):** every duel line at z 0.0 and
  **36 of 36 campaign figures inside their band**. The determinism check is identical 69 of 69. The full
  reading is `compare.txt`; its sections 1-4 are slice 6's word for word.
- **Speed, the demo 3v3, 10,000 fights, one run at a time (`raw/speed/`):**

  | The engine's fight (slide) | `--fighter core` | Engine's fight on the server | `--fighter space` | Frame lane, 256 slots |
  |---|---|---|---|---|
  | **1.66 / 1.49 / 1.45 s** | 1.49 s | 3.76 s | 3.75 s | 4.90 s |

  Far under the gate of 10 s. On the slide the fight still makes no engine call; on the server it is the
  starting line's 475.4 a fight, kind for kind, with **0.0 queries**.
- **Fingerprints:** two runs identical 10,000/10,000; against the core 10,000/10,000 (digest
  `f51f3eda0b8a05bc`, slices 3-6's); on the server against `--fighter space` 10,000/10,000 (`23fdb732949477e3`);
  the manual lane against the frame lane 10,000/10,000.

**The cost slice 6 left is gone.** Slice 6 read the engine's fight 15-20% over the core on the parity bed and
put it down to the weapon read being a dictionary lookup from the core's man to the engine's. This slice
replaces the dictionary with a scan of the battle's few men by reference (`EngineFight.FighterOf`, the same man
either way) and resolves the two men once at the head of the strike and the blow. Side by side, the parity
bed now reads **255 s (duel) and 1,086 s (campaign) against the core's 244 s and 1,056 s** — 3-5% over, where
slice 6 read 287 s and 1,206 s against 237 s and 1,050 s, and slice 5 251 s and 1,092 s against 237 s and
1,038 s. The demo 3v3 reads 1.45-1.66 s against the core's 1.49 s. The wall clocks are one session's on a
machine that was not otherwise quiet, so the figure is a direction, not a measure.

## The flank and the reach are not the engine's yet

The slice order says of this slice "reach as the blade's shape against the body (`Shape2D.Collide`), hit
location, stun, severing" and that thrown weapons move with it. This slice moves the rules and their state the
way slices 1-6 did and leaves the geometric reads where they were, as C# on the slide's positions:

- **The flank** (`EngineFight.IsFlanking`, the attacker on the side the defender does not face) — slice 5 left it
  with the fight; its bonuses to hit (`FlankHitBonus`) and to damage (`FlankDamageMultiplier`) now belong to
  the strike's rules on the man (`Striking.Lands`, `Striking.Damage`), which take the read as an argument.
- **The reach** (`InReach`, the distance against the weapon's reach) and the throwing range and the
  projectile's arrival (`Throwing.InRange` and the range check in `ResolveProjectile`, distances off the slide).
- **The hit location** is still a weighted die (`Striking.Location`), not where the blade meets the body.

So the engine's fight could still be read against the core fight for fight. Making reach the blade's shape
against the body, the location where it meets, and the flank a query (counted under "query") is still open,
beside slice 4's threat range and slice 6's ground; it will be read against the baseline's noise rather than
line for line, and its engine calls against the speed gate.

## The calibration line, and why it is not this slice

Unchanged from slices 3-6: section 1 of `compare.txt` reads the core inside the bed against the baseline **68 of
104** — every duel report the baseline's, every campaign report not, because of the two dojo-layer fixes of
2026-12-10 (`efb3949`, `5f63495`; see `../../AUDIT-2026-12-10.md`). All 36 campaign figures stay inside the
baseline's noise. This slice does not touch the core; the engine's campaigns are the core's of today, line for
line.

**Open:** the slide baseline's campaign reports want re-reading on today's core, so the calibration line reads
104 of 104 again. That is a baseline refresh, not a slice, and it is left for the user's call.

## What was built

- **`Striking`** (`src/Game/Combat/`) — the strike on both ends of the blade. As the striker: `StaminaCost`
  (`AttackStaminaCost`) and `Attack` (the count of strikes and throws that came down), `StaminaFactor` (the low
  stamina penalty), `Lands` (the hit die: base chance plus Accuracy as the dose leaves it, the stamina factor,
  the bonuses against a man pulling out and from behind, clamped to 0.05-0.98) and `Damage` (the weapon's,
  Strength, stamina, the flank's multiplier and the charge's). As the man struck: `Location` (the region die),
  `AfterDefense` and `Through` (Defence's share, then the piece's flat reduction, never under the minimum),
  `Grievous` (the dismemberment die on the struck piece's resistance), `SeverablePart` and `Sever` (the limb it
  takes and the limbs he has lost — the resolver's one table for all men, `_lostParts`, is now each man's set),
  `Stuns` and `Stun` (the stun die, refused to a man pulling out or already stunned). The counts were
  `Combatant.AttacksMade`, `HitsLanded`, `TimesHit`, `DamageDealt`, `DamageTaken`, `TimesStunned`,
  `StunsInflicted` and `LostLimb`; the poison's tick and the stumble on the way out add to the damage counts
  through `Take` and `Deal`.
- **`Throwing`** (`src/Game/Combat/`) — the thrown weapon: `Left` (was `Combatant.ThrowsLeft`), `CanThrow`,
  `Weapon`, `InRange`, `WindupSeconds` and `RecoverySeconds`, `Release`, `FlightSeconds`, and `Lands` (the
  projectile's hit die: base chance plus Accuracy, the fall-off with the share of range crossed, the class's
  hand and the implement's untrained share, the bonus against a man pulling out, clamped to 0.05-0.95).
- **`Fighter.Striking`, `Fighter.Throwing`** — on the man, beside his nerve, his armour, his poison, his guard,
  his dodge, his catching and his grip.
- **`EngineFight`** — every reading goes through the man: the windup's end and the opportunity strikes count
  and pay on the striker, the strike's hit die and damage, the blow's region, Defence, piece, grievous, severing
  and stun dice, the throw's range, timings, ammunition, flight and hit die, the poison's and the stumble's
  damage counts, and the summary's counts and lost parts. `FighterOf` replaces the dictionary (above). What
  stays the fight's: the flank and the reach (above), the projectiles in the air (still the core's
  `Projectile`), health and stamina (the cost is priced on the man and taken by the fight, as slices 4-5 did),
  the charge's momentum and its counts (slice 8), the outcome tree's turn of death into a lost limb when the key
  was pressed, the events, and the order the dice are rolled in.

`Combatant`'s `ThrowsLeft`, `CanThrow`, `AttacksMade`, `HitsLanded`, `TimesHit`, `DamageDealt`, `DamageTaken`,
`TimesStunned`, `StunsInflicted` and `LostLimb` are left in the core for `Battle`, the reference resolver; the
engine's fight no longer reads them.

## Re-running it

```bash
SPACE=no docs/engine-bed/phase-c/run-phase-c.sh \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder>   # PARALLEL=12
python docs/engine-bed/phase-c/compare.py docs/baselines/2026-10-slide <out-folder>
```

The identity line is read by diffing `core/` against `engine/` report for report with the `Wall clock` line
left out. `raw/` keeps the engine's fight's reports (`engine/`), each run's closing lines (`bed-*.txt`) and the
speed reading. The core's reports are the engine's line for line, so they are not kept.

## Next

Slice 8, charging — the room to gather read against every enemy, the strikes taken on the run, and the charge's
momentum and counts, which this slice left on the fight. The geometric reads left on the fight — slice 4's
threat range, the flank, the reach and the hit location, and slice 6's ground — are still to be handed to the
engine as queries.
