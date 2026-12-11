# Phase C — the GDD's §5 and §7 tables re-read on the engine's fight, 2026-12-23

The last item of Phase C's acceptance (`../../PLAN-ENGINE-RESOLUTION.md`, section 4): every measured number in
`docs/GDD.md` §5 and §7, read again with all nine decision slices on the engine's man. Each command ran on
`--fighter core` and on `--fighter engine`, at the sample size and seed the number was recorded on, and is held against
the document three ways: the GDD, the core now, the engine now.

## Verdict

**The engine changes no number in the two sections. The document, though, is old: most of its figures describe
earlier rules, on either resolver.**

- **Engine against core: 216 of 216 commands identical**, every report line but the wall clock. The 203 duel commands
  were also compared fight by fight: 3,964,000 fights, every CSV line the same. 0 stalls.
- **One mismatch, outside the shipped rules: the engine's runner ignores `--ground kinematic`.** The core goes back
  to the push-out ground, the engine's fight stays on the slide. Details below.
- **Enumerated: 215 measured numbers. Re-read: 193. Not re-readable: 22** (listed below). The tables hold 197 rows,
  because four digits the GDD only describes in words were taken from `docs/PROGRESS.md`. The ladder's empty cells
  count as recorded zeros.
- **Against the GDD: 39 of the 197 are inside noise, 158 have moved.** They moved on the core and the engine alike.
- **Of the 145 duel numbers that moved, 132 are explained**: today's build with the later rules switched off gives the
  recorded number back, 93 of them to the last digit and 39 inside noise. The other 13 are not explained, nor are the
  13 season figures that moved.

## Conclusions of the GDD that no longer hold

Today's rules, both resolvers, 20,000 fights, `losing:0.7`. The wording in the document is not changed here.

| The GDD says | Recorded | Now |
|---|---|---|
| §7: ō-yoroi and dō-maru are each best at something | victory 71.5 / 71.8, deaths 41.6 / 40.3 | **ō-yoroi is best on every axis**: 79.92 / 73.08, deaths 26.39 / 34.64, limb loss 0.53 / 2.70 |
| §7: in front of plate the trade turns to blunt | nodachi 87.53, tetsubo 89.20 | nodachi **80.81**, tetsubo 78.11 |
| §7: the katana is the answer to an armoured enemy | jitte 34.14, katana 60.81 | jitte **43.25**, katana 25.06 |
| §7: a jitte is the wrong choice against a nodachi | jitte 35.22, katana 37.84 | jitte **40.37**, katana 24.30 |
| §7: the poisoned blade is level with the katana in an open fight | 74.26 / 75.02 | **89.89** / 72.48 |
| §7: without the drop rule, armouring the enemy helps the player | 65.20 → 67.32 | 61.92 → **41.19** |
| §5: at the earliest press everybody gets away | nobody lost | **8.9%** of teams leave somebody behind |
| §5: pressing when outnumbered loses the whole team | 86.2% | **44.85%** |

The jitte rows compare a classed torite with a classless katana, as the GDD's own table does.

## Which rule moved them

`raw/steps.md` puts the rules back one after another, for 25 duel rows (core, 20,000 fights,
`losing:0.7`), oldest first except the hooks' steel, which goes in before the stamina pool. The size of a step depends
on that order. Victory, in points:

| Step | What it did |
|---|---|
| Panic and the range class (2026-09-10) | −1 to −9 on every row |
| The hooks' steel, 22 damage (2026-09-19) | jitte +20.7, sai +20.8, jitte-heavy +28.9, jitte-armored +59.2 |
| Stamina 14 / 1 (2026-09-12) | The largest: katana-armored −27.4, spear-armored −20.3, 3v3-armored −12.5; ō-yoroi on the player +13.0, dō-maru +6.2 |
| Enemy profiles (2026-09-13) | 0.00 on every row |
| The dose's sickness and the back-step (2026-09-21) | poison +4.6, poison-armored +10.0 |
| Charge ceiling 0.50 (2026-10-01) | −5.4 to +2.0; limb loss in most 1v1 rows nearly halves (katana 0.86 → 0.43) |
| Real collision (2026-10-02) | at most 0.5; nothing in 1v1 |

`PowerPerDay` 0.0092 is not read by the duel bed.

**Not explained:** 11 cells of the ladder, the 0.57 catchable blows of `3v3-jitte`, and the 8.8% limb loss of the
player who never pulls out. For the ladder, the day's switches give back the table of **2026-08-14** in
`docs/PROGRESS.md` (6.8 / 2.3 / 71.8 / 17.6 / 1.5 and 29.6 / 9.3 / 61.1), not the one of 2026-08-28 the GDD carries.
The season figures have no day's reading: the dojo layer changed many times since (offer queue, spoils, school
price, the audit's fixes) and those changes were not separated here.

## The mismatch: `--ground kinematic`

`GodotFightRunner.Fight` (`src/Game/Combat/GodotFightRunner.cs`) always builds a `SlideArenaSpace` and never reads
`CombatTuning.Ground`; `Battle` does. Without the switch every command is identical, so this is the ground, not one of
the nine decisions. Only the sim's switch sets the old ground, so no shipped fight is affected, but a pre-2026-10-02
figure read with `--fighter engine --ground kinematic` is silently a slide figure.

| 20,000 fights, `never`, `--ground kinematic` | Core | Engine |
|---|---|---|
| ambush, victory | 6.76 | 8.49 |
| 3v3, victory | 66.73 | 66.67 |
| katana, victory | 72.48 | 72.48 (1v1 does not read the difference) |

Smallest reproduction, one fight: `--scenario ambush --battles 1 --seed 2 --policy never --ground kinematic` is a rout
on the core and a withdrawal on the engine. For this reason the day's rules were compared between the resolvers on the
slide, and read a second time on the core alone over the old ground; that second reading is the tables' "day" column.

## A constant that differs from the code

The GDD's rule tables were also held against `CombatTuning`, `Equipment.cs` and `Injury.cs` by eye. One differs: §7
gives the throw distance of a dropped weapon as **250 units**, the code has had `WeaponDropDistance` **220** since it
was written. The nodachi row settles which was measured: 220 gives the recorded 87.53, 250 gives 87.45. The distance
does not move the result, as the GDD itself says.

## Not re-readable

No switch reaches these, or the record does not say what was run. No code was added for them.

| Numbers | §  | Why |
|---|---|---|
| 70.50 (blind block) | 5 | The rule's first version is gone from the code |
| 35.38 (jitte with a two-handed block quality) | 5 | `BlockFactorOverride` has no switch |
| 35%, 0 limb losses, 0 deaths (pressing before contact) | 5 | The key is closed before the first hit now |
| 76% of teams broken (a pursuer who never slows) | 5 | That pursuit rule was dropped |
| 94.30, 94.55, 94.4 (weapon falls behind its owner, or sideways) | 7 | The direction is fixed in code; only the distance has a switch |
| 1.81, 1.41 (the player's weapon dropped, fresh and worn enemy kit) | 7 | What the share is counted over is not recorded; per warrior it is 9.30 and 7.61 on the day's rules |
| 92.34, 92.33 (weight on stamina recovery) | 7 | The knob was deleted |
| 46.35, 46.44, 44.32, 46.33 (weight on walking) | 7 | The knob was deleted, and the kit of the unpenalised pair is not recorded |
| 36, 53 (a blow to the body does not sever) | 7 | The rule was never kept |
| 0 (victory with a limb lost) | 7 | The old outcome tree is gone |
| 8.0, 29 (the player who pulls out early) | 7 | The policy is not recorded |

Left out of the count: repeats of the same reading, figures derived from others (differences, kit lifetimes, the
0.12 severity) and claims with no digit. The season's own tables live in §10 and §11 and belong to Phase E.

## How it was read

- **Provenance.** 20,000 fights and `losing:0.7` or `never` are the GDD's; seed 1 is the sim's default and is
  confirmed by the readings that come back to the digit. Assumed, and marked in the tables: the policy of the stamina
  sweep (`never`), and the dojo counts of the unlocked 14/1 arm and the night's sweep (1600).
- **Noise.** "Inside" is three standard errors of the difference of two readings of that size, plus the rounding of
  the recorded digit. Shares count fights rather than warriors, which errs wide for a team. Net gold uses 0.7 at 1600
  dojos, taken from the slide baseline's six seeds.
- **The ladder** is counted from the CSV, over the fights that did not end in victory.
- The day's switches cannot undo everything: the charge's shape and the enemy's yielding have none.

## Re-running it

```bash
dotnet build src/Game/Domina.Game.csproj -c Debug -p:Optimize=true --no-incremental
python docs/engine-bed/2026-12-phase-c-gdd-reread/reread.py \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder>   # parallel=12
```

One number by hand, from the repository root (`--fighter core` for the other side; the arguments of every row are in
`raw/readings.csv`):

```bash
tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe --headless --path src/Game \
  res://Bed/engine_bed.tscn -- --fighter engine --sim --scenario katana-armored --battles 20000 --seed 1 --policy losing:0.7
```

`raw/`: `identity.txt` (every command, engine against core), `readings.csv`, `tables.md`, `steps.md`, and `engine/`, the
engine's reports under the ids in the last column (today's / the day's on the slide). The core's are the same line for
line and are not kept, except the two that differ.

## Every number

"Now" columns are today's rules. "The day's rules" is today's core with the later rules switched off; `exact` means the
recorded digits came back.

### §5 — Block

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| rule off | victory % | 71.21 | 65.86 | 65.86 | **moved** | 71.05 (inside) | 1ce3bcd9 / e89be474 |
| rule off | deaths % | 50.44 | 50.93 | 50.93 | inside | 50.36 (inside) | 1ce3bcd9 / e89be474 |
| rule off | limb loss % | 5.19 | 4.58 | 4.58 | inside | 5.22 (inside) | 1ce3bcd9 / e89be474 |
| rule on | victory % | 72.39 | 66.67 | 66.67 | **moved** | 72.28 (inside) | c4e2a1fa / 5756f16a |
| rule on | deaths % | 49.19 | 50.19 | 50.19 | inside | 49.11 (inside) | c4e2a1fa / 5756f16a |
| rule on | limb loss % | 4.96 | 4.44 | 4.44 | inside | 4.99 (inside) | c4e2a1fa / 5756f16a |
| rule on | blocks met / warrior | 0.20 | 0.21 | 0.21 | inside | 0.20 (exact) | c4e2a1fa / 5756f16a |
| MaxBlockChance 0.25 | victory % | 71.61 | 66.43 | 66.43 | **moved** | 71.50 (inside) | 857a7e7f / 78669eea |
| MaxBlockChance 1.0 | victory % | 74.08 | 67.95 | 67.95 | **moved** | 74.02 (inside) | ffe8dc5a / 81f13340 |
| katana-heavy (the brake's control) | victory % | 34.96 | 24.30 | 24.30 | **moved** | 34.96 (exact) | 14b3df6f / c691c381 |

### §5 — The ladder

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| the moment the key opens (at:0) | rung 1 % | 0.0 | 0.00 | 0.00 | inside | 0.00 (exact) | 32eae5ea / 4984d409 |
| the moment the key opens (at:0) | rung 2 % | 92.8 | 82.71 | 82.71 | **moved** | 90.19 (moved) | 32eae5ea / 4984d409 |
| the moment the key opens (at:0) | rung 3 % | 7.2 | 8.40 | 8.40 | **moved** | 9.80 (moved) | 32eae5ea / 4984d409 |
| the moment the key opens (at:0) | rung 4 % | 0 | 7.47 | 7.47 | **moved** | 0.01 (exact) | 32eae5ea / 4984d409 |
| the moment the key opens (at:0) | rung 5 % | 0 | 1.42 | 1.42 | **moved** | 0.00 (exact) | 32eae5ea / 4984d409 |
| the moment the key opens (at:0) | rung 6 % | 0 | 0.00 | 0.00 | inside | 0.00 (exact) | 32eae5ea / 4984d409 |
| 2nd s (at:2) | rung 1 % | 0.0 | 0.00 | 0.00 | inside | 0.00 (exact) | 9a6c547b / 4b173fd5 |
| 2nd s (at:2) | rung 2 % | 91.8 | 72.26 | 72.26 | **moved** | 84.45 (moved) | 9a6c547b / 4b173fd5 |
| 2nd s (at:2) | rung 3 % | 8.2 | 9.26 | 9.26 | **moved** | 13.16 (moved) | 9a6c547b / 4b173fd5 |
| 2nd s (at:2) | rung 4 % | 0 | 16.30 | 16.30 | **moved** | 2.12 (moved) | 9a6c547b / 4b173fd5 |
| 2nd s (at:2) | rung 5 % | 0 | 2.17 | 2.17 | **moved** | 0.26 (exact) | 9a6c547b / 4b173fd5 |
| 2nd s (at:2) | rung 6 % | 0 | 0.00 | 0.00 | inside | 0.00 (exact) | 9a6c547b / 4b173fd5 |
| health 50% (below:0.5) | rung 1 % | 0.0 | 0.00 | 0.00 | inside | 0.00 (exact) | 376502b7 / 4022eab9 |
| health 50% (below:0.5) | rung 2 % | 10.6 | 18.52 | 18.52 | **moved** | 6.76 (moved) | 376502b7 / 4022eab9 |
| health 50% (below:0.5) | rung 3 % | 2.3 | 4.03 | 4.03 | **moved** | 2.33 (exact) | 376502b7 / 4022eab9 |
| health 50% (below:0.5) | rung 4 % | 71.1 | 60.99 | 60.99 | **moved** | 71.81 (inside) | 376502b7 / 4022eab9 |
| health 50% (below:0.5) | rung 5 % | 12.9 | 14.06 | 14.06 | **moved** | 17.65 (moved) | 376502b7 / 4022eab9 |
| health 50% (below:0.5) | rung 6 % | 3.1 | 2.40 | 2.40 | **moved** | 1.45 (moved) | 376502b7 / 4022eab9 |
| when outnumbered (losing:0.7) | rung 1 % | 0.0 | 0.00 | 0.00 | inside | 0.00 (exact) | 29cdbeee / 71a74246 |
| when outnumbered (losing:0.7) | rung 2 % | 0 | 0.01 | 0.01 | inside | 0.00 (exact) | 29cdbeee / 71a74246 |
| when outnumbered (losing:0.7) | rung 3 % | 0 | 0.02 | 0.02 | inside | 0.00 (exact) | 29cdbeee / 71a74246 |
| when outnumbered (losing:0.7) | rung 4 % | 11.1 | 43.52 | 43.52 | **moved** | 29.64 (moved) | 29cdbeee / 71a74246 |
| when outnumbered (losing:0.7) | rung 5 % | 2.7 | 11.59 | 11.59 | **moved** | 9.29 (moved) | 29cdbeee / 71a74246 |
| when outnumbered (losing:0.7) | rung 6 % | 86.2 | 44.85 | 44.85 | **moved** | 61.07 (moved) | 29cdbeee / 71a74246 |

### §5 — Stamina: the pool's sweep

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| attack cost 6, regeneration 1 | fight length s | 16.9 | 17.30 | 17.30 | **moved** | 17.00 (inside) | 4fcb5c57 / 613389b0; policy not recorded, read under never |
| attack cost 10, regeneration 1 | fight length s | 17.8 | 18.20 | 18.20 | inside | 17.80 (exact) | 787b5819 / 463bd717; policy not recorded, read under never |
| attack cost 14, regeneration 1 | fight length s | 20.1 | 20.80 | 20.80 | **moved** | 20.10 (exact) | 911355fb / af53daf5; policy not recorded, read under never |

### §7 — A stun drops the weapon

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| club, chance 0 | victory % | 92.90 | 91.20 | 91.20 | **moved** | 92.90 (exact) | 75c6b698 / 05cca475 |
| club, chance 0.15 | victory % | 93.38 | 92.01 | 92.01 | **moved** | 93.38 (exact) | 6ee4f6ef / 57ff2ca1 |
| club, chance 0.3 | victory % | 94.08 | 92.64 | 92.64 | **moved** | 94.08 (exact) | 6e9419a8 / 76fd954b |
| blade, chance 0 | victory % | 92.25 | 93.06 | 93.06 | **moved** | 92.25 (exact) | d0c0d168 / 62f9fc62 |
| blade, chance 0.15 | victory % | 92.33 | 93.00 | 93.00 | inside | 92.33 (exact) | 18ffddcf / 6a478a4c |
| 3v3, chance 0 | victory % | 66.80 | 63.10 | 63.10 | **moved** | 66.80 (exact) | 8d6b015a / d16721a9 |
| 3v3, chance 0.15 | victory % | 66.28 | 61.92 | 61.92 | **moved** | 66.28 (exact) | ff2c5313 / d49cf64f |
| 3v3, chance 0.15 | weapon dropped % | 5.06 | 4.98 | 4.98 | inside | 5.06 (exact) | ff2c5313 / d49cf64f |
| 3v3, chance 0.15 | picked up % | 13 | 12.80 | 12.80 | inside | 13.00 (exact) | ff2c5313 / d49cf64f |
| 3v3, chance 0.3 | victory % | 65.50 | 61.00 | 61.00 | **moved** | 65.50 (exact) | c25d72e6 / c6a2bc5c |
| patrol, chance 0 | victory % | 96.69 | 96.12 | 96.12 | inside | 96.69 (exact) | f4741ff7 / 03ae32eb |
| patrol, chance 0.15 | victory % | 96.69 | 96.12 | 96.12 | inside | 96.69 (exact) | 77c5af73 / 24d594b5 |
| veteran, chance 0 | victory % | 78.42 | 83.58 | 83.58 | **moved** | 78.42 (exact) | 4b924d4e / f2caa5ae |
| veteran, chance 0.15 | victory % | 75.80 | 80.55 | 80.55 | **moved** | 75.80 (exact) | 7cae12c8 / 265b62f3 |
| veteran, chance 0.3 | victory % | 73.47 | 77.89 | 77.89 | **moved** | 73.47 (exact) | 93996ef1 / 63364e0f |

### §7 — Stunning: the base chance

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| cutting (blade), 0 | victory % | 91.57 | 92.77 | 92.77 | **moved** | 91.57 (exact) | 568a86c6 / 687154fa |
| blunt (club), 0 | victory % | 88.68 | 89.86 | 89.86 | **moved** | 88.68 (exact) | f38ce136 / 0e10ca61 |
| cutting (blade), 0.35 | victory % | 92.06 | 93.00 | 93.00 | **moved** | 92.06 (exact) | 9adcacbc / 2ecc3c7f |
| blunt (club), 0.35 | victory % | 92.08 | 92.01 | 92.01 | inside | 92.08 (exact) | ecc7879c / 0afd9d52 |
| cutting (blade), 0.6 | victory % | 92.30 | 93.19 | 93.19 | **moved** | 92.30 (exact) | 1c1f8e1d / 07317ae1; digits from PROGRESS.md |
| blunt (club), 0.6 | victory % | 93.83 | 93.25 | 93.25 | inside | 93.83 (exact) | db753e5d / 8233f112; digits from PROGRESS.md |
| cutting (blade), 1 | victory % | 92.70 | 93.45 | 93.45 | **moved** | 92.70 (exact) | 218db650 / 1f76646c; digits from PROGRESS.md |
| blunt (club), 1 | victory % | 95.67 | 94.80 | 94.80 | **moved** | 95.67 (exact) | 848bd1a0 / 7917faf7; digits from PROGRESS.md |
| 3v3, rule off | victory % | 69.31 | 63.98 | 63.98 | **moved** | 69.30 (inside) | 0b2156f4 / 0b2ec99a |
| 3v3, rule on | victory % | 65.20 | 61.92 | 61.92 | **moved** | 65.20 (exact) | 7d5bd17d / 0f1f8878 |

### §7 — Blade catching

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| katana | victory % | 73.09 | 72.48 | 72.48 | inside | 73.09 (exact) | a89f76d5 / a4469042 |
| katana | limb loss % | 0.90 | 0.43 | 0.43 | **moved** | 0.90 (exact) | a89f76d5 / a4469042 |
| katana | catches / fight | 0.00 | 0.00 | 0.00 | inside | 0.00 (exact) | a89f76d5 / a4469042 |
| jitte | victory % | 72.63 | 82.92 | 82.92 | **moved** | 72.63 (exact) | a068761f / 7bfda344 |
| jitte | limb loss % | 0.52 | 0.29 | 0.29 | **moved** | 0.52 (exact) | a068761f / 7bfda344 |
| jitte | catches / fight | 2.75 | 1.28 | 1.28 | **moved** | 2.75 (exact) | a068761f / 7bfda344 |
| sai | victory % | 72.73 | 84.13 | 84.13 | **moved** | 72.73 (exact) | fb678040 / 65fa8fc5 |
| sai | limb loss % | 0.45 | 0.26 | 0.26 | **moved** | 0.45 (exact) | fb678040 / 65fa8fc5 |
| sai | catches / fight | 3.71 | 1.58 | 1.58 | **moved** | 3.71 (exact) | fb678040 / 65fa8fc5 |
| jitte, base chance 0.15 | victory % | 61.16 | 79.71 | 79.71 | **moved** | 61.16 (exact) | 5afe4601 / 6640ac87 |
| jitte, base chance 0.2 | victory % | 68.53 | 81.58 | 81.58 | **moved** | 68.53 (exact) | 6dfa3b57 / d0f46c73 |
| jitte, base chance 0.3 | victory % | 77.22 | 85.17 | 85.17 | **moved** | 77.22 (exact) | 1afd0bc1 / a7f35ce5 |
| jitte-heavy | victory % | 29.37 | 40.37 | 40.37 | **moved** | 29.37 (exact) | b1629d1b / d03e7ed7 |
| jitte-heavy | limb loss % | 11.77 | 8.29 | 8.29 | **moved** | 11.77 (exact) | b1629d1b / d03e7ed7 |
| katana-heavy | victory % | 34.78 | 24.30 | 24.30 | **moved** | 34.78 (exact) | 14b3df6f / ac40e40a |
| katana-heavy | limb loss % | 11.42 | 10.13 | 10.13 | **moved** | 11.42 (exact) | 14b3df6f / ac40e40a |
| jitte-heavy, leverage 0.5 | victory % | 21.04 | 35.81 | 35.81 | **moved** | 21.04 (exact) | 380f0d82 / c09d0067 |
| jitte, lock 0 s | victory % | 72.44 | 82.80 | 82.80 | **moved** | 72.44 (exact) | f041c705 / a49b6ee7 |
| jitte, lock 1.2 s | victory % | 73.72 | 83.31 | 83.31 | **moved** | 73.72 (exact) | fbbc7373 / 38fead8b |
| 3v3-jitte, catch chance 1.0 | catches / fight | 0.57 | 0.75 | 0.75 | **moved** | 0.93 (moved) | 98b54d12 / a02945de |
| jitte, stamina cost 0 | victory % | 76.85 | 92.66 | 92.66 | **moved** | 76.85 (exact) | 75d18fdf / c674b72f |
| jitte, stamina cost 0 | catches / fight | 2.72 | 2.09 | 2.09 | **moved** | 2.72 (exact) | 75d18fdf / c674b72f |
| jitte, stamina cost 8 | victory % | 76.85 | 87.17 | 87.17 | **moved** | 76.85 (exact) | 7b0a07ed / c8af3f1d |
| jitte, stamina cost 30 | victory % | 41.07 | 75.88 | 75.88 | **moved** | 41.07 (exact) | c9ef9228 / 74e1c50c |

### §7 — Blade catching, with weapons dropped

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| katana | victory % | 75.02 | 72.48 | 72.48 | **moved** | 75.02 (exact) | a89f76d5 / 123fafb4 |
| jitte | victory % | 78.00 | 82.92 | 82.92 | **moved** | 78.00 (exact) | a068761f / 7c09a8a9 |
| sai | victory % | 78.88 | 84.13 | 84.13 | **moved** | 78.88 (exact) | fb678040 / 3aa877a2 |
| sai | limb loss % | 0.48 | 0.26 | 0.26 | **moved** | 0.48 (exact) | fb678040 / 3aa877a2 |
| jitte-armored | victory % | 34.14 | 43.25 | 43.25 | **moved** | 34.47 (inside) | 12d7b2d6 / baaeba32 |
| katana-armored | victory % | 60.81 | 25.06 | 25.06 | **moved** | 60.81 (exact) | c1568b49 / 6c968dda |
| jitte-heavy | victory % | 35.22 | 40.37 | 40.37 | **moved** | 35.22 (exact) | b1629d1b / 25665dcc |
| katana-heavy | victory % | 37.84 | 24.30 | 24.30 | **moved** | 37.84 (exact) | 14b3df6f / bf07d1ce |
| jitte, drop on a catch 0 | victory % | 74.87 | 82.06 | 82.06 | **moved** | 74.87 (exact) | 59a24ca0 / bc8663a5 |
| sai, drop on a catch 0 | victory % | 75.22 | 82.98 | 82.98 | **moved** | 75.22 (exact) | 39868718 / d5809c9f |
| jitte-heavy, drop on a catch 0.10 | victory % | 38.27 | 42.33 | 42.33 | **moved** | 38.27 (exact) | 078fbfba / 5a60c412 |

### §7 — Poison

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| katana-armored | victory % | 68.62 | 25.06 | 25.06 | **moved** | 68.62 (exact) | c1568b49 / be46f782 |
| tanto | victory % | 31.14 | 26.31 | 26.31 | **moved** | 31.14 (exact) | ec15b491 / 63fd5971 |
| tanto-armored | victory % | 1.23 | 2.46 | 2.46 | **moved** | 1.24 (inside) | 255b00cb / c100c74b |
| poison | victory % | 72.19 | 89.89 | 89.89 | **moved** | 72.19 (exact) | fe474b6f / 2cedf0b1 |
| poison | poison share of damage % | 60 | 69.90 | 69.90 | **moved** | 59.70 (exact) | fe474b6f / 2cedf0b1 |
| poison-armored | victory % | 77.19 | 82.24 | 82.24 | **moved** | 77.19 (exact) | 06ea219d / b0e0dbc2 |
| the first setup (blade 13, tick 1.2) | victory % | 74.00 | 84.43 | 84.43 | **moved** | 74.00 (exact) | 0ff3b775 / 0589ea1f |
| the first setup, armoured | victory % | 55.99 | 68.95 | 68.95 | **moved** | 55.99 (exact) | 024cf80f / 76c4b6c6 |
| poison, dose cap 1 | victory % | 16.71 | 51.53 | 51.53 | **moved** | 16.71 (exact) | d7b6799f / 6ad8b7bc |
| poison, dose cap 2 | victory % | 50.92 | 83.08 | 83.08 | **moved** | 50.92 (exact) | 4ebf2825 / f3d1e606 |
| poison, dose cap 5 | victory % | 82.25 | 91.70 | 91.70 | **moved** | 82.25 (exact) | d0dbbd86 / 6db573a5 |
| poison, lifetime 3 | victory % | 52.90 | 69.14 | 69.14 | **moved** | 52.90 (exact) | 2d26f4d3 / e85eba48 |
| poison, lifetime 9 | victory % | 73.11 | 92.93 | 92.93 | **moved** | 73.11 (exact) | cdf31dcd / 088b5356 |
| poison, tick 0.5 | victory % | 94.93 | 98.40 | 98.40 | **moved** | 94.93 (exact) | 612285d7 / a357a06f |
| poison, tick 2 | victory % | 30.40 | 64.40 | 64.40 | **moved** | 30.40 (exact) | 98aea58b / 25c06ba8 |
| poison, weapons dropped | victory % | 74.26 | 89.89 | 89.89 | **moved** | 74.26 (exact) | fe474b6f / c7c1bec7 |
| poison-armored, weapons dropped | victory % | 69.39 | 82.24 | 82.24 | **moved** | 69.50 (inside) | 06ea219d / ee2e5c1b |
| poison-armored, weapons dropped | weapon dropped % | 20.18 | 18.32 | 18.32 | **moved** | 20.18 (exact) | 06ea219d / ee2e5c1b |
| 3v3 (control) | escapes % | 8.10 | 12.80 | 12.80 | **moved** | 8.11 (inside) | 7d5bd17d / 0f1f8878 |
| 3v3 (control) | deaths % | 45.45 | 44.20 | 44.20 | inside | 45.32 (inside) | 7d5bd17d / 0f1f8878 |
| 3v3-poison | victory % | 60.35 | 58.10 | 58.10 | **moved** | 60.31 (inside) | 85ac4548 / 80aa804b |
| 3v3-poison | escapes % | 6.86 | 12.52 | 12.52 | **moved** | 6.86 (exact) | 85ac4548 / 80aa804b |
| 3v3-poison | deaths % | 50.44 | 47.98 | 47.98 | **moved** | 50.29 (inside) | 85ac4548 / 80aa804b |
| 3v3-poison | poison share of deaths % | 1.3 | 1.70 | 1.70 | **moved** | 1.30 (exact) | 85ac4548 / 80aa804b |

### §7 — Dropping a weapon

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| nodachi, rule off | victory % | 94.25 | 88.44 | 88.44 | **moved** | 94.25 (exact) | 3099cc1b / 8f54e4ba |
| nodachi, rule on | victory % | 87.53 | 80.81 | 80.81 | **moved** | 87.53 (exact) | 77340300 / d6a2be34 |
| nodachi, rule on | weapon dropped % | 11.76 | 13.35 | 13.35 | **moved** | 11.76 (exact) | 77340300 / d6a2be34 |
| nodachi, rule on | picked up % | 7.3 | 10.80 | 10.80 | **moved** | 7.30 (exact) | 77340300 / d6a2be34 |
| tetsubo, rule off | victory % | 90.55 | 78.24 | 78.24 | **moved** | 90.55 (exact) | 4dcafae0 / dd53c960 |
| tetsubo, rule on | victory % | 89.20 | 78.11 | 78.11 | **moved** | 89.20 (exact) | 8947beb5 / 712e0b16 |
| tetsubo, rule on | weapon dropped % | 2.73 | 3.47 | 3.47 | **moved** | 2.73 (exact) | 8947beb5 / 712e0b16 |
| tetsubo, rule on | picked up % | 4.8 | 15.70 | 15.70 | **moved** | 4.80 (exact) | 8947beb5 / 712e0b16 |
| yari, rule off | victory % | 79.69 | 48.23 | 48.23 | **moved** | 79.69 (exact) | 1b42419f / f6e12f53 |
| yari, rule on | victory % | 75.48 | 45.05 | 45.05 | **moved** | 75.48 (exact) | 7effedfa / 02440bae |
| yari, rule on | weapon dropped % | 9.86 | 13.22 | 13.22 | **moved** | 9.86 (exact) | 7effedfa / 02440bae |
| yari, rule on | picked up % | 8.4 | 13.00 | 13.00 | **moved** | 8.40 (exact) | 7effedfa / 02440bae |
| nodachi, base chance 0.02 | victory % | 91.50 | 85.47 | 85.47 | **moved** | 91.51 (inside) | 74240101 / 959b8f38 |
| tetsubo, base chance 0.02 | victory % | 89.77 | 78.28 | 78.28 | **moved** | 89.76 (inside) | 95b4d6c3 / 340d5c62 |
| nodachi, base chance 0.08 | victory % | 84.09 | 76.77 | 76.77 | **moved** | 84.25 (inside) | 94f1e81f / 754e6626 |
| tetsubo, base chance 0.08 | victory % | 88.78 | 77.89 | 77.89 | **moved** | 88.84 (inside) | 75613fdd / d4d8b57c |
| nodachi, base chance 0.2 | victory % | 72.93 | 62.40 | 62.40 | **moved** | 73.31 (inside) | 74b78abb / c5a1abf0 |
| tetsubo, base chance 0.2 | victory % | 86.83 | 76.40 | 76.40 | **moved** | 86.92 (inside) | eaf850f0 / 82e18f51 |
| nodachi, thrown 150 units | victory % | 87.43 | 80.77 | 80.77 | **moved** | 87.43 (exact) | cc03369d / 7d1517d6 |
| nodachi, thrown 250 units | victory % | 87.45 | 80.77 | 80.77 | **moved** | 87.45 (exact) | ce4588c4 / 7f53a98f |
| nodachi, thrown 400 units | victory % | 87.48 | 80.79 | 80.79 | **moved** | 87.48 (exact) | b7bf0033 / 06a92178 |
| 3v3-armored, rule off | victory % | 67.32 | 41.19 | 41.19 | **moved** | 67.18 (inside) | 542aebff / d4b5f454 |
| 3v3-armored, rule on | victory % | 65.35 | 39.34 | 39.34 | **moved** | 65.16 (inside) | f19e361b / a7ab7e29 |
| 3v3-armored, rule on | weapon dropped % | 9.32 | 14.59 | 14.59 | **moved** | 9.30 (inside) | f19e361b / a7ab7e29 |
| 3v3-armored, rule on | picked up % | 40.4 | 34.10 | 34.10 | **moved** | 40.50 (inside) | f19e361b / a7ab7e29 |

### §7 — The weight of armour

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| ō-yoroi, no weight | victory % | 92 | 91.86 | 91.86 | inside | 92.33 (exact) | 18507a2e / deccd937 |
| ō-yoroi, no weight | deaths % | 21 | 18.31 | 18.31 | **moved** | 19.56 (inside) | 18507a2e / deccd937 |
| ō-yoroi, no weight | limb loss % | 0.61 | 0.46 | 0.46 | inside | 0.67 (inside) | 18507a2e / deccd937 |
| ō-yoroi, slowdown 0.60 | victory % | 76.3 | 82.45 | 82.45 | **moved** | 76.22 (inside) | ee3fb85b / 815b1027 |
| ō-yoroi, slowdown 0.60 | deaths % | 37.0 | 24.73 | 24.73 | **moved** | 36.78 (inside) | ee3fb85b / 815b1027 |
| ō-yoroi, slowdown 0.90 | victory % | 64.3 | 76.61 | 76.61 | **moved** | 64.23 (inside) | 69a7a494 / 06c30ce8 |

### §7 — How often it should happen (the balance target)

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| unarmoured | deaths % | 45.5 | 52.65 | 52.65 | **moved** | 45.44 (inside) | 1aea75e6 / b7361c9b |
| unarmoured | limb loss % | 7.45 | 7.18 | 7.18 | inside | 7.49 (inside) | 1aea75e6 / b7361c9b |
| unarmoured | victory % | 69.1 | 55.10 | 55.10 | **moved** | 68.92 (inside) | 1aea75e6 / b7361c9b |
| light keikogi | deaths % | 42.5 | 47.21 | 47.21 | **moved** | 42.47 (exact) | 29cdbeee / 07d46f06 |
| light keikogi | limb loss % | 6.04 | 5.85 | 5.85 | inside | 6.08 (inside) | 29cdbeee / 07d46f06 |
| light keikogi | victory % | 71.3 | 59.92 | 59.92 | **moved** | 71.14 (inside) | 29cdbeee / 07d46f06 |
| dō-maru | deaths % | 40.3 | 34.64 | 34.64 | **moved** | 40.26 (exact) | a25a3a95 / 0ca5490e |
| dō-maru | limb loss % | 3.38 | 2.70 | 2.70 | **moved** | 3.40 (inside) | a25a3a95 / 0ca5490e |
| dō-maru | victory % | 71.8 | 73.08 | 73.08 | inside | 71.69 (inside) | a25a3a95 / 0ca5490e |
| ō-yoroi | deaths % | 41.6 | 26.39 | 26.39 | **moved** | 41.43 (inside) | 38e69846 / 16ff49ae |
| ō-yoroi | limb loss % | 0.82 | 0.53 | 0.53 | **moved** | 0.82 (exact) | 38e69846 / 16ff49ae |
| ō-yoroi | victory % | 71.5 | 79.92 | 79.92 | **moved** | 71.43 (inside) | 38e69846 / 16ff49ae |
| mixed roster (the scenario's own kit) | limb loss % | 5 | 4.59 | 4.59 | inside | 5.21 (exact) | 7d5bd17d / 0b2ec99a; "roughly 5%" |
| light keikogi, won fights | won with a maimed man % | 16.5 | 13.48 | 13.48 | **moved** | 15.39 (inside) | 29cdbeee / 71a74246 |
| light, never pulls out | limb loss % | 8.8 | 5.66 | 5.66 | **moved** | 6.51 (moved) | b806a43b / c4e4352d |
| light, never pulls out | deaths % | 48 | 52.77 | 52.77 | **moved** | 46.66 (inside) | b806a43b / c4e4352d |

### §7 — Armour wear

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| 3v3-armored, worn kit (pools ×0.1) | victory % | 63.83 | 42.81 | 42.81 | **moved** | 63.78 (inside) | dca9802f / 41b7fa22 |
| light keikogi, wear | wear / warrior-fight | 5.4 | 6.10 | 6.10 | **moved** | 5.40 (exact) | 29cdbeee / 966fa6b6 |
| dō-maru, wear | wear / warrior-fight | 20.2 | 21.30 | 21.30 | **moved** | 20.30 (inside) | a25a3a95 / c755414b |
| ō-yoroi, wear | wear / warrior-fight | 38.7 | 39.10 | 39.10 | inside | 38.80 (inside) | 38e69846 / 8744801e |
| ō-yoroi, wear | pieces destroyed / warrior | 0.0 | 0.00 | 0.00 | inside | 0.00 (exact) | 38e69846 / 8744801e |
| ō-yoroi, pools ×0.25 | pieces destroyed / warrior | 0.12 | 0.12 | 0.12 | inside | 0.12 (exact) | ad1526a1 / 6ccc65c8 |
| ō-yoroi, pools ×0.25 | victory % | 69.92 | 79.30 | 79.30 | **moved** | 69.92 (exact) | ad1526a1 / 6ccc65c8 |
| ō-yoroi, pools ×0.25 | limb loss % | 0.94 | 0.57 | 0.57 | **moved** | 0.95 (inside) | ad1526a1 / 6ccc65c8 |
| ō-yoroi, pools ×0.1 | pieces destroyed / warrior | 0.89 | 0.92 | 0.92 | inside | 0.89 (exact) | e4cdc6c3 / 5c9304fd |
| ō-yoroi, pools ×0.1 | victory % | 67.55 | 75.95 | 75.95 | **moved** | 67.45 (inside) | e4cdc6c3 / 5c9304fd |
| ō-yoroi, pools ×0.1 | limb loss % | 1.93 | 1.15 | 1.15 | **moved** | 1.93 (exact) | e4cdc6c3 / 5c9304fd |

### §5 — Stamina: the season

| Row | Number | GDD | Core now | Engine now | Now against the GDD | The day's rules, core | Reports |
|---|---|---|---|---|---|---|---|
| before: stamina 6/4, 0.0072, night 1.8-2.8 | dojos closed % | 27.7 | 33.70 | 33.70 | **moved** | — | 23677932 |
| before: stamina 6/4, 0.0072, night 1.8-2.8 | last night won % | 9.4 | 11.10 | 11.10 | inside | — | 23677932 |
| before: stamina 6/4, 0.0072, night 1.8-2.8 | net gold / fight | 24.4 | 28.50 | 28.50 | **moved** | — | 23677932 |
| 14/1, nothing re-locked | dojos closed % | 13.2 | 14.30 | 14.30 | inside | — | 4b6eaec4; dojo count not recorded for this arm |
| 14/1, nothing re-locked | last night won % | 43.7 | 52.90 | 52.90 | **moved** | — | 4b6eaec4; dojo count not recorded for this arm |
| PowerPerDay 0.0072 | deaths / warrior-fight % | 2.6 | 2.60 | 2.60 | inside | — | 18f51648 |
| PowerPerDay 0.01 | deaths / warrior-fight % | 4.2 | 3.60 | 3.60 | **moved** | — | a3a9edec |
| PowerPerDay 0.011 | deaths / warrior-fight % | 4.9 | 4.30 | 4.30 | **moved** | — | 6b236991 |
| PowerPerDay 0.012 | deaths / warrior-fight % | 5.3 | 4.70 | 4.70 | **moved** | — | 0fc3126f |
| PowerPerDay 0.013 | deaths / warrior-fight % | 6.0 | 5.30 | 5.30 | **moved** | — | 9ab3c6fa |
| PowerPerDay 0.016 | deaths / warrior-fight % | 7.0 | 6.70 | 6.70 | inside | — | 37934af8 |
| the night ×1.15, on 0.011 | last night won % | 14.2 | 24.70 | 24.70 | **moved** | — | ddceeea5; dojo count not recorded |
| the night ×1.3, on 0.011 | last night won % | 9.7 | 19.30 | 19.30 | **moved** | — | feed5268; dojo count not recorded |
| the night ×1.45, on 0.011 | last night won % | 6.0 | 14.10 | 14.10 | **moved** | — | 93d0bf9b; dojo count not recorded |
| the re-locked Master profile (0.011) | dojos closed % | 30.4 | 29.20 | 29.20 | inside | — | 590d2895 |
| the re-locked Master profile (0.011) | last night won % | 10.1 | 20.00 | 20.00 | **moved** | — | 590d2895 |
| the re-locked Master profile (0.011) | net gold / fight | 30.1 | 44.00 | 44.00 | **moved** | — | 590d2895 |
| today's lock (0.0092) against the 4.7% anchor | deaths / warrior-fight % | 4.7 | 3.40 | 3.40 | **moved** | — | 305ef861 |
