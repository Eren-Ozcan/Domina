# Phase C, slice 6 — disarming moves onto the man, read 2026-12-22

The sixth decision out of the resolver's loop (the order is in `../2026-12-phase-c-start/`). A weapon leaves the
hand three ways (docs/GDD.md §7): a melee blow bouncing off armour (the striker's weapon, on the struck piece's
hardness — a bare region never disarms), a stun (the stunned man's own weapon), and the hook's lever on a catch
(slice 5 rolls it, this slice drops the weapon). The weapon is not destroyed: it falls behind the other man, the
owner fights with his fists, and any man left empty-handed may walk to a weapon he can wield and pick it up. The
grip — the weapon in the hand, the two dice, what a man may pick up, the counts — now lives on the engine's man;
the ground and the radius stay the fight's.

## Verdict

**The slice passes both gates and changes nothing measurable: the engine's fight gives every report of the
parity bed back line for line the same as the core on the same bed.**

- **Identity, the engine's fight against the core (`--fighter core`):** **104 of 104** reports identical but
  for the wall clock — the 68 duel reports and the 36 campaign reports. Disarming is read directly in the
  reports' "Weapon drops" line: own drops 24.43% of warrior-fights in `katana-armored`, 31.29% in
  `tanto-armored` and 15.88% in `3v3-armored` (picked up 12.7%, 17.8% and 36.3%), 3.37% in the `duel` with none
  picked up, and the hook's lever as "inflicted" 0.07 in `jitte` and 0.09 in `sai`. Every read of the weapon in
  a hand — reach, the attack cycle, damage, the stance's meeting, the catch's two weapons, the poisoned step
  back, the target score — now goes through the man, so a single wrong read would have moved every later line.
  The space fighter was not run (`SPACE=no`), as in slices 3-5: section 2b of `compare.py` reads "not run" and
  the core takes its place.
- **Parity, against the slide baseline (`../../baselines/2026-10-slide/`):** every duel line at z 0.0 and
  **36 of 36 campaign figures inside their band**. The determinism check is identical 69 of 69. The full
  reading is `compare.txt`; its sections 1-4 are slice 5's word for word.
- **Speed, the demo 3v3, 10,000 fights, one run at a time (`raw/speed/`):**

  | The engine's fight (slide) | `--fighter core` | Engine's fight on the server | `--fighter space` | Frame lane, 256 slots |
  |---|---|---|---|---|
  | **2.04 / 1.70 / 1.69 s** | 1.59 s | 3.93 s | 3.68 s | 5.35 s |

  Far under the gate of 10 s. On the slide the fight still makes no engine call; on the server it is the
  starting line's 475.4 a fight, kind for kind, with **0.0 queries**.
- **Fingerprints:** two runs identical 10,000/10,000; against the core 10,000/10,000 (digest
  `f51f3eda0b8a05bc`, slices 3-5's); on the server against `--fighter space` 10,000/10,000 (`23fdb732949477e3`);
  the manual lane against the frame lane 10,000/10,000.

**One cost to watch.** The parity bed's wall clock, summed over runs made side by side, is 287 s (duel) and
1,206 s (campaign) on the engine's fight against the core's 237 s and 1,050 s — about 15-20% over, where slice 5
read 251 s and 1,092 s against 237 s and 1,038 s (about 5%). The demo 3v3 reads the same way, 1.69-2.04 s
against the core's 1.59 s. The likely cause is that the weapon in a hand, read many times a tick, is now a
dictionary lookup from the core's man to the engine's (`EngineFight.WeaponOf`) where it was a property; it is
far inside the gate, and goes away when the fight's loop walks `Fighter` rather than `Combatant` — not this
slice's work. The side-by-side wall clocks are a loaded machine's, so the figure is a direction, not a measure.

## The ground is not the engine's yet

The slice order says of this slice "the weapon on the ground becomes a server object, the pick-up radius a
query". This slice moves the decisions and their state the way slices 1-5 did and leaves the geometric reads
where they were, as C# on the slide's positions: the list of weapons lying in the arena (`EngineFight._dropped`,
still the core's `GroundWeapon`), where a weapon falls (`DropPoint`, behind the other man, clamped inside the
arena), which weapon is nearest (`NearestDropped`) and whether a man stands within
`CombatTuning.WeaponPickupRadius` (`TryPickUp`) — so the engine's fight could still be read against the core
fight for fight. Making the weapon on the ground a server object and the radius a query (counted under "query")
is still open, beside slice 4's threat range and slice 5's flank; it will be read against the baseline's noise
rather than line for line, and its engine calls against the speed gate.

## The calibration line, and why it is not this slice

Unchanged from slices 3-5: section 1 of `compare.txt` reads the core inside the bed against the baseline **68 of
104** — every duel report the baseline's, every campaign report not, because of the two dojo-layer fixes of
2026-12-10 (`efb3949`, `5f63495`; see `../../AUDIT-2026-12-10.md`). All 36 campaign figures stay inside the
baseline's noise. This slice does not touch the core; the engine's campaigns are the core's of today, line for
line.

**Open:** the slide baseline's campaign reports want re-reading on today's core, so the calibration line reads
104 of 104 again. That is a baseline refresh, not a slice, and it is left for the user's call.

## What was built

- **`Disarming`** (`src/Game/Combat/`) — the grip in the engine's fight. `Weapon` is the weapon in the hand
  (fists when knocked out, the one picked up, or his own — fists too if a lost arm keeps him from his two-handed
  weapon) and `Unarmed` whether he will walk to a weapon on the ground; these were `Combatant.Weapon`,
  `HeldWeapon`, `Disarmed` and `Unarmed`. `LosesOnArmour` is the armour die (`BaseDisarmChance` × the weapon's
  `DisarmFactor` × the struck piece's hardness), `LosesOnStun` the stun die (`StunDisarmChance` × his weapon's
  `DisarmFactor`), both refusing a man already disarmed or out of the fight. `Drop` takes the weapon out of the
  hand and counts it on both men (`Lost` and `Inflicted`, which were `Combatant.TimesDisarmed` and
  `DisarmsInflicted`), `CanWield` is the rule of what he may pick up (no two-handed weapon for a man who lost an
  arm), and `PickUp` puts a weapon in his hand and counts it (`PickedUp`, which was `WeaponsPickedUp`).
- **`Fighter.Disarming`** — on the man, beside his nerve, his armour, his poison, his guard, his dodge and his
  catching.
- **`EngineFight`** — every reading goes through the man: every read of the weapon in a hand goes through
  `WeaponOf`, the armour and stun drops ask the man's dice, `DropWeapon` asks the man to let go and the hook's
  lever (slice 5) lands there, the empty-handed man's walk and `TryPickUp` ask the man's `Unarmed` and
  `CanWield`, and the snapshot's disarmed flag and the summary's `Disarmed`, `TimesDisarmed`,
  `DisarmsInflicted` and `WeaponsPickedUp` read his grip. What stays the fight's: the ground (above), the events
  (`WeaponDropped`, `WeaponPickedUp`), and the caught man's bind and lost charge from slice 5
  (`CombatState.WeaponBound` stays in the fighter's one state machine; charging is slice 8). The dice are rolled
  where and in the order the core rolls them, so the seeded stream is the core's.

`Combatant`'s `Disarmed`, `HeldWeapon`, `Weapon`, `Unarmed`, `TimesDisarmed`, `DisarmsInflicted` and
`WeaponsPickedUp` are left in the core for `Battle`, the reference resolver; the engine's fight no longer reads
them.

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

Slice 7, striking (with thrown weapons) — it takes the flank's bonuses to hit and to damage with it. The three
geometric reads left on the fight — slice 4's threat range, slice 5's flank and this slice's ground — are still
to be handed to the engine as queries.
