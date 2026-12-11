# The five resolver bugs, fixed in the engine's fight, read 2026-12-23

Phase C held back five rules that `Battle.cs` breaks (`../../PLAN-ENGINE-RESOLUTION.md`, section 4;
`../../AUDIT-2026-12-10.md`, C1-C5). They are fixed here once, in `src/Game/Combat/EngineFight.cs`, and each is
measured alone. `Battle.cs` is untouched. No number was retuned.

## Verdict

**All five were real, each against a written rule. Together they move the catching implements up by one to two
points of victory, the crowded 3v3 beds down by about a third of a point, and the campaign by less than its own noise
on every tier but for one net figure that sits on its band.**

- **Nothing but the five rules parted the two resolvers.** With the fixes switched off (`--fixes none`) the engine's
  fight is still the core line for line: 104 of 104 reports of the parity bed, and 10,000 of 10,000 demo fights
  (digest `f51f3eda0b8a05bc`, as in every Phase C record).
- **Campaign, all fixes on, six paired seeds a tier** (`compare.txt`, section 3):

  | Bed | Last night won % | Deaths / warrior-fight % |
  |---|---|---|
  | plain apprentice | 37.17 > 36.35 (−0.82 ± 0.30, band 0.98) | 2.60 > 2.60 (0.00, band 0.05) |
  | plain master | 27.53 > 27.13 (−0.40 ± 0.23, band 0.64) | 3.47 > 3.48 (+0.02 ± 0.02, band 0.07) |
  | plain legend | 16.20 > 15.70 (−0.50 ± 0.21, band 0.74) | 4.77 > 4.83 (+0.07 ± 0.02, band 0.10) |
  | rich apprentice | 37.12 > 37.50 (+0.38 ± 0.20, band 0.65) | 2.80 > 2.80 (0.00, band 0.00) |
  | rich master | 27.95 > 27.93 (−0.02 ± 0.35, band 1.17) | 3.65 > 3.65 (0.00, band 0.04) |
  | rich legend | 16.58 > 16.62 (+0.03 ± 0.25, band 0.93) | 4.83 > 4.87 (+0.03 ± 0.03, band 0.11) |

  ± is one standard error of the paired difference; the band is the bed's own noise, two standard errors of the
  six-seed mean. Pooled over the tiers the pairing sees a small real loss on the plain bed, **−0.57 ± 0.14** points of
  last night (t −4.0) and −0.33 ± 0.08 gold a fight, nearly all of it from the free hits (−0.55 alone). On the rich
  bed it sees none (+0.13 ± 0.15).
- **Speed, the demo 3v3, 10,000 fights, all fixes on:** 1.86 s in the bed's run and 2.30 / 2.42 / 2.47 s one after
  another, against the gate of 10 s. With the fixes off it read 1.64-2.05 s. A Unity editor was open.

## The fixes, one by one

20,000 fights a report, seed 1, the same seeds with and without the fix. ± is one paired standard error. All 34
scenarios under both policies are in `compare.txt`; the demo is the arena's own roster on seeds 1-20000.

| Fix (`--fixes`) | Rule broken | Demo 3v3 victory | Ambush, `never` | Jitte victory / deaths | Where it bites |
|---|---|---|---|---|---|
| 1 `bind` | GDD §7: a caught man does not walk, strike or evade for 0.6 s | 68.61, no fight changed | no fight changed | **82.92 > 85.14 (+2.22 ± 0.28)** / 6.18 > 5.49 | sai +1.42 ± 0.28, jitte-heavy +0.61 ± 0.17, torite-katana +0.29 ± 0.12; 3v3-jitte 0.00 ± 0.05; 50 of 68 reports untouched |
| 2 `freehits` | GDD §7: a stunned or caught man does not strike | 68.61 > 68.50 | 8.49 > 8.49 (−0.01 ± 0.03) | no fight changed | deaths: duel −0.19 ± 0.04, 3v3 `losing:0.7` −0.13 ± 0.02 |
| 3 `crowd` | GDD §4: the penalty is per teammate **on** the target | 68.61 > 68.47 | no fight changed | no fight changed | 3v3 `never` −0.38 ± 0.09, 3v3-armored `never` −0.32 ± 0.08, 3v3 deaths +0.25 ± 0.05; patrol +0.09 ± 0.03 |
| 4 `yield` | GDD §5: a man who yielded is out **alive** | unchanged (no match) | unchanged | unchanged | the demo as a match: rout 23.82 > **7.36%**, withdrawal 0 > **16.47%**, victory the same |
| 5 `chargecount` | GDD §4: the charge's price is the hits **on the run** | unchanged | unchanged but the column | unchanged but the column | free hits a charge: 3v3 0.64 > **0.20**, ambush 3.60 > **0.39**, jitte 0.89 > **0.61** |

All together: demo 68.61 > 68.38, 3v3 `never` 66.67 > 66.31 (−0.36 ± 0.09), ambush `never` 8.49 > 8.49, jitte
82.92 > 85.14. A single man on each side cannot crowd, so fix 3 only shows in teams; the crowd fix goes mostly against
the player because his side loses men too.

**The 0.6 s now matters.** §7 says "the lock duration does almost nothing in measurement". That was read with the
lock overwritten at once, so the sentence describes the bug. It is not changed here.

### What was built

- **1. The bind** — `ResolveWindupEnd` no longer starts the attack's recovery on a man the catch has just bound. When
  the lock lets go he returns to the decision loop, as the state machine already had it.
- **2. Free hits** — `CanTakeFreeHit`, read by both `BeginRetreat` and `RollChargeOpportunities`: not while stunned,
  bound or running for the exit. These are the three states in which a man cannot defend himself either
  (`Combatant.CanDefend`). A man in recovery, in a windup or in a stance still strikes: "every enemy in range" stands.
  A frozen man does not use up his one hit a charge.
- **3. The crowd** — `MatesOn` skips a man who is no longer on the field.
- **4. The yield** — `Finish` files a side with a man who escaped **or yielded** as `PlayerWithdrawal`;
  `PlayerWipe` is left for a side with nobody alive, which is how `BattleOutcome` words both.
- **5. The count** — `BeginRetreat` no longer calls `Charging.OweHit`.
- **6. The ground** — `GodotFightRunner` builds the ground the tuning names (`GroundFor`), so `--ground kinematic`
  is honoured. `--fixes none` gives the core's ambush, 3v3 and katana reports line for line on it (victory 6.76,
  66.73, 72.48; `raw/kinematic/`). On the physics server, which has no push-out, the bed now refuses the switch.

**Who reads the outcome of a yielded match** (checked before changing it). The last night, the only match in the game,
asks only whether it was a victory, and so do the reward, the spoils and the morale. The honour price of fleeing is
read from each man's `Escaped`, which a yielded man is not. What changes is the label: the journal's `outcome`, the
sim's withdrawal and rout counts, and the texts on the HUD and the day screen. The campaign beds came back
**36 of 36 identical** with this fix alone. "WITHDREW" and "The party left the field." are written for men who ran, so
the wording for a yielded bout is still to be settled.

## Two readings of a rule's edge

`raw/variants.txt`; neither variant is in the code.

- **A fleeing man takes no free hit.** The plan names the stunned and the bound; the fleeing man was added because he
  cannot act either. It hardly matters: 9 of 12 reports were identical either way, and no victory or death rate moved
  by a hundredth.
- **The bind replaces the recovery, it does not come before it.** A katana's recovery is shorter than 0.6 s, so
  nothing depends on it there. A heavy weapon or a heavy kit recovers more slowly than the lock lasts, so a caught
  man there is free **sooner** than one who was not caught. If the rest of the recovery were served after the lock,
  jitte-heavy would read 41.41 instead of 40.98 and jitte-armored 40.93 instead of 43.13. The GDD does not say which
  it means. **This is open.**

## How the parity bed stays usable

`ResolverFixes` is a set of flags on `EngineFight`, on by default. Only the bed can switch it (`--fixes all | none |
bind,freehits,crowd,yield,chargecount`), and it refuses the switch for the core. It is not on `CombatTuning`, where
the frozen resolver would ignore it in silence.

- `run-phase-c.sh` now runs the engine with `FIXES=none`, so its identity reading means what it meant, and times the
  fixed fight beside it. `FIXES=all` reads the fight as it is fought.
- **A command from an earlier record that says `--fighter engine` now runs the fixed fight.** Add `--fixes none` to
  get the recorded figure back.
- `tests/Domina.Game.Tests` holds the same proof as a test: 600 fights a run, on both grounds, on the road and as
  matches, compared event by event with `Battle`.

## Tests

`EngineFight` is plain C#, so it needed no engine harness: `tests/Domina.Game.Tests` (14 tests) references the Godot
project and never touches a Godot object. Every rule is read with its fix and without it, and the second reading
gives the bug back. The project is **not** in `Domina.slnx`, because CI builds that solution to prove the core needs no
Godot; it runs by its own path, and **CI does not run it yet**. The runner itself holds a server space and is
covered by the bed; its choice of ground is tested.

## Re-running it

```bash
dotnet test tests/Domina.Game.Tests
docs/engine-bed/2026-12-resolver-fixes/run-fixes.sh \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder>   # PARALLEL=12, about 20 min
python docs/engine-bed/2026-12-resolver-fixes/compare-fixes.py <out-folder>
SPACE=no docs/engine-bed/phase-c/run-phase-c.sh \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder>
```

`compare.txt` is the first script's reading in full. `raw/`: `all/` (every report of the fixed fight), `speed/`,
`kinematic/`, `variants.txt`, and `parity-fixes-none.txt` (`compare.py` with the fixes off). The unfixed reports are
the core's line for line and are not kept.

## Still open

- The recovery after a bind, and the wording of a yielded bout (above).
- The shipped screens fight with `Battle`, so none of this reaches a player until they move to the engine's fight.
- The locked numbers were read on the unfixed rules. Retuning is Phase E's.
