# Phase E, the kit: heavy plate, blunt weapons, the hooks and the poisoned knife, 2026-12-24

Four readings of Phase E push on each other, so they were traced and swept together: full plate had become an easy choice,
cutting beat blunt against plate, No. 1 of the trial rules cost the jitte against armour, and the poisoned knife sat
beside them in the same bed. **Measurement only: no number and no rule of the game was changed by this round;** J6 went into the game on 2026-12-24 with the second round's set D. Everything ran in a copy of the repo at
`cead1d6`; its changes are `kit.patch`. What follows is a proposal for the user to decide on.

**Next round:** `../2026-12-phase-e-kit-2/` brings the difficulty back and tries enemy armour and two-handers.

## Verdict

- **One cause sits under all four.** Since 2026-09-12 a fight is decided by the stamina pool: every swing costs a flat 14,
  whatever the weapon and whatever a man wears. The plate, blunt and hook numbers were locked on 2026-09-02 and 09-03, before that.
  Free the pool and most of the old answers come back.
- **Recommended, "J6", three numbers:**

  | Number | Today | Proposed |
  | --- | --- | --- |
  | Damage reduction of ō-yoroi cuirass / kabuto / heavy kote and suneate (`ArmorPiece`) | 14 / 8 / 6 | **12 / 7 / 5** |
  | `CatchStaminaCost` | 16 | **8** |
  | `BaseDisarmChance` | 0.05 | **0.08** |

  The poisoned knife is left alone.
- **It makes the ordinary term harder: nights won 27.55% to 22.03% (−5.52 ± 0.25).** Closures rise 1.35 ± 0.29, net gold a fight
  falls 1.97 ± 0.22, deaths rise 0.13 ± 0.02. The user accepted about 28% on 2026-10-02 with plate at its present strength, so
  this is the price of the change. No other number was moved to hide it.
- **What it repairs:** plate at its real price is worth 3.95 ± 0.40 nights, down from 10.38 ± 0.44; blunt beats cutting against plate
  (82.5% to 79.4%, today 77.9% to 80.6%); a jitte against plate goes from 40% to 61%; and buying the hooks is worth 2.22 ± 0.40 nights,
  where today it is worth nothing readable (0.22 ± 0.41).
- **What it does not repair:** ō-yoroi still wins the 3v3 by 2.4 points over dō-maru; No. 1 still costs the jitte 1.6 points
  against plate; and the nodachi still leads the tetsubo by 11 nights in a season.
- **Runner-up, "J2":** the same plate and hooks, `BaseDisarmChance` left at 0.05, and a two-handed blunt blow meets only 0.8 of a piece's reduction.
  It levels ō-yoroi with dō-maru and puts blunt further ahead against plate, but it adds a rule and costs **9.10 ± 0.23** nights.
- **A product question found on the way: no enemy of a season wears any armour.** Whatever blunt weapons, hooks or poison do
  against plate, a player never sees it from his own side.

## What the design wanted, and what is read today

| | Design (`docs/GDD.md`) | Today |
| --- | --- | --- |
| Plate in a fight, §7 | "the dō-maru wins the fight", ō-yoroi "buys not coming home maimed", light kit "is cheap and weightless" | 3v3 won: light 58.7, dō-maru 72.5, **ō-yoroi 80.1**. Limb losses 5.8 / 2.7 / 0.5: ō-yoroi leads both |
| Plate in a season, §10 | "What it is **not** is a free upgrade"; plate and reforging cost 1.5 nights | plate and forge **+18.33 ± 0.61** nights over no smith; plate alone, over the forge, +10.38 ± 0.44 |
| Blunt, §7 | "The trade turns in front of plate": cutting 87.5, blunt 89.2 | cutting **80.4**, blunt 77.5. Without armour 93.0 and 91.7 |
| Hooks, §7 and #19 | the grip's cost is "gold and a class, not damage" | a win in the open (jitte 85.7, katana 72.2); bought in a season, +0.22 ± 0.41 nights and −3.62 ± 0.21 gold a fight |
| No. 1, the bind then the recovery | fairness, not a price on the jitte | against plate 42.98 to **40.27**. In the open it gains him half a point |
| Poisoned knife, §7 and #23 | level in the open, ahead against armour; 87.87 and 81.55 accepted | 89.9 and 82.2; bought in a season, +3.02 ± 0.33 nights. **It holds** |
| Plate against a poisoner, §7 | "Wearing ō-yoroi against a poisoner is a loss" | 3v3: dō-maru 69.0, ō-yoroi **77.4**. Not a loss |

The GDD does not say how many nights plate should be worth, what a season's enemies wear, or which two-hander should lead a season.

## Causes

Duels, 20,000 fights a seed, three seeds, ± at most 0.33; one mechanism taken out at a time. Figures are fights won, in %.

| | today | pool freed | no slowdown | plate stops nothing | no drops | no stun |
| --- | --- | --- | --- | --- | --- | --- |
| 3v3 in dō-maru | 72.47 | 65.15 | 81.55 | 72.47 | 71.73 | 74.95 |
| 3v3 in ō-yoroi | 80.05 | **66.20** | 92.15 | **30.11** | 79.45 | 80.69 |
| nodachi against plate | 80.40 | 84.19 | 74.79 | 94.53 | **88.37** | 80.50 |
| tetsubo against plate | 77.52 | **85.43** | 70.05 | 95.62 | 77.87 | 75.87 |
| jitte against plate | 40.27 | **88.35** | 33.33 | 90.83 | 37.63 | 39.99 |
| katana against plate | 24.68 | 53.66 | 16.13 | 80.34 | 26.88 | 24.62 |
| poisoned knife against plate | 82.22 | 84.32 | 75.25 | 91.62 | **94.85** | 82.37 |

"Pool freed" is `--stamina-regen 100`. "Plate stops nothing" sets only the smith's pieces to 0.

**Plate dominates because its price stopped being paid.** Its one brake in a fight is the slower attack cycle, up to 75%. When a man runs out of breath
after a handful of swings, swinging more slowly costs him little: a tired man's hit chance and damage are both x0.65, and the pool
refills by the second. What is left is the reduction. In the 3v3 the enemy's blows carry 309 points of damage a fight to men in
ō-yoroi and 193 get through; blows over a fifth of a man's health, the ones that maim and stun, fall from 7.1 in light kit to 3.5.
The enemy also spends more swings tired, 6.6 against 3.1. Money does not brake it either: plate costs 23 gold a fight, and closures do not rise with it.

**Cutting beats blunt against plate because damage per swing is what is rationed.** The nodachi deals 34 and the tetsubo 30, both at 14 stamina, and plate takes a
flat 14 off each. The drop die costs the nodachi 8 points and the tetsubo nothing, as designed; it no longer covers the
gap. The stun is worth 1.7 points to the tetsubo here.

**No. 1 hurts the jitte against plate because the bind rests the other man too.** The caught man now serves his recovery instead of swinging again. Against
plate the fight is long and both sides are out of breath: he swings 16.6 times instead of 17.3 but tired 11.4 times instead of 12.5. He lands fewer blows,
and they do more in total (104.6 points of damage a fight against 102.9). Our man swings tired 16 times out of 20. With the pool freed, the same rule helps the jitte (87.03 to 88.35).

**In a season there is no plate to hit.** `EnemyKind.Spawn` (`Campaign/Adversaries.cs`) gives an adversary no armour, and
the daily contracts, the bounties and the last night all go through it. A traced season of 200 dojos (21,255 fights) says the same: our blows carry 206.201 points a fight before
armour and 206.201 after. So the blunt-against-plate order and No. 1's cost to the jitte are matters of the duel bed only, until enemies wear something.

## How to read the season tables

One seed is 1,600 dojos x 180 days; ± is one standard error over seeds, differences are paired seed by seed, and a difference under two standard errors
is not a finding. Six seeds are 1, 100001 ... 500001; three are the first three. PLAIN and RICH are the beds of `../2026-12-decisions/`; "dokushi" is RICH with that class taught.

**Free and paid arms are different things.** *Given* arms hand the whole dojo a piece of kit from the first day and only size the kit; no player can do that.
*Bought* arms pay the counter's price out of the purse, for a policy that arms everybody.

Bought, today's rules:

| Policy | seeds | nights won % | closed % | net gold a fight | deaths % |
| --- | --- | --- | --- | --- | --- |
| the ordinary term: plate and forge | 6 | 27.55 ± 0.47 | 23.28 ± 0.19 | 47.92 ± 0.39 | 3.52 ± 0.04 |
| forge only | 6 | 17.17 ± 0.62 | 24.32 ± 0.42 | 70.95 ± 0.51 | 3.62 ± 0.04 |
| plate only | 3 | 21.47 ± 0.67 | 23.53 ± 0.33 | 51.87 ± 0.67 | 3.57 ± 0.09 |
| no smith's work | 3 | 9.07 ± 0.39 | 25.60 ± 0.40 | 76.60 ± 1.19 | 3.83 ± 0.09 |
| dō-maru for all, no smith's work | 3 | 13.83 ± 0.63 | 26.53 ± 0.43 | 55.13 ± 0.75 | 3.73 ± 0.03 |
| ordinary, a nodachi for all | 3 | 49.17 ± 0.43 | 16.80 ± 0.59 | 51.33 ± 0.37 | 2.50 ± 0.00 |
| ordinary, a tetsubo for all | 3 | 38.50 ± 1.15 | 19.20 ± 0.00 | 47.27 ± 0.49 | 2.90 ± 0.06 |
| ordinary, a katana for all | 3 | 9.73 ± 0.33 | 30.53 ± 0.87 | 32.37 ± 0.15 | 5.03 ± 0.07 |

Given, **not playable**, today's rules, three seeds, nights won %: light kit 4.77 ± 0.26, dō-maru 23.47 ± 0.20, ō-yoroi 60.90 ± 0.93 (all without a smith's work: 9.07);
katana 3.50 ± 0.36, tetsubo 59.13 ± 0.84, nodachi 77.60 ± 0.96 (ordinary term: 27.40 on these seeds).

A two-hander for everybody, at its real price, is the strongest purchase in the game, stronger than plate. It is outside this item and is not touched here.

## The two finalists

### Season

| Bought, % of nights won | seeds | today | **J6** | J2 |
| --- | --- | --- | --- | --- |
| the ordinary term | 6 | 27.55 ± 0.47 | **22.03 ± 0.47** | 18.45 ± 0.34 |
| closed % | 6 | 23.28 ± 0.19 | 24.63 ± 0.29 | 26.75 ± 0.31 |
| net gold a fight | 6 | 47.92 ± 0.39 | 45.95 ± 0.29 | 43.13 ± 0.41 |
| deaths a warrior-fight % | 6 | 3.52 ± 0.04 | 3.65 ± 0.03 | 3.95 ± 0.06 |
| forge only | 6 | 17.17 ± 0.62 | 18.08 ± 0.60 | 15.83 ± 0.35 |
| **plate at its price, over forge only** | 6 | +10.38 ± 0.44 | **+3.95 ± 0.40** | +2.62 ± 0.26 |
| rich | 6 | 29.47 ± 0.43 | 24.68 ± 0.42 | 20.18 ± 0.58 |
| **the hooks bought, over rich** | 6 | +0.22 ± 0.41 | **+2.22 ± 0.40** | +2.08 ± 0.25 |
| rich, dokushi | 6 | 29.27 ± 0.53 | 24.72 ± 0.41 | 20.02 ± 0.53 |
| **the poisoned knife bought, over that** | 6 | +3.02 ± 0.33 | +3.93 ± 0.32 | +3.72 ± 0.27 |
| a nodachi for all | 3 | 49.17 ± 0.43 | 43.47 ± 0.20 | not read |
| a tetsubo for all | 3 | 38.50 ± 1.15 | 32.27 ± 0.90 | not read |

Given, not playable, three seeds: ō-yoroi for all 60.90 ± 0.93 / 41.40 ± 0.93 / 32.87 ± 0.72 (today / J6 / J2); dō-maru for all 23.47 ± 0.20 / 24.30 ± 0.31 / not read.

Under J6 the bought implements still cost gold: the hooks 3.28 ± 0.09 a fight, the knife 2.45 ± 0.14, plate 25.68 ± 0.28.

### Duels

One seed, 20,000 fights, the same seed in every column; a difference under about one point is not a finding. "-" was not read.

| Won % | today | **J6** | J2 |
| --- | --- | --- | --- |
| 3v3, ours in light kit | 58.77 | 58.83 | 58.34 |
| 3v3, ours in dō-maru | 72.70 | 73.21 | 70.78 |
| 3v3, ours in ō-yoroi | 80.11 | 75.57 | 70.43 |
| veteran, ours in ō-yoroi | 81.09 | 75.98 | 71.28 |
| nodachi, unarmoured enemy | 93.01 | 93.38 | 93.01 |
| tetsubo, unarmoured enemy | 91.92 | 92.30 | 91.92 |
| nodachi against plate | 80.59 | 79.36 | 83.30 |
| tetsubo against plate | 77.90 | 82.48 | 86.43 |
| yari against plate | 44.69 | 53.09 | - |
| katana against the katana | 72.47 | 73.53 | - |
| jitte (torite) against the katana | 85.33 | 89.40 | 88.82 |
| sai (torite) against the katana | 86.19 | 90.90 | 90.42 |
| katana against plate | 24.88 | 33.27 | 35.77 |
| jitte (torite) against plate | 40.01 | 61.00 | 61.06 |
| katana against a two-hander | 24.30 | 25.97 | - |
| jitte (torite) against a two-hander | 42.12 | 49.04 | 47.75 |
| poisoned knife (dokushi) | 89.89 | 90.25 | - |
| poisoned knife (dokushi) against plate | 82.19 | 76.28 | 82.73 |
| 3v3 against poison, ours in dō-maru | 69.30 | 69.72 | - |
| 3v3 against poison, ours in ō-yoroi | 77.72 | 72.54 | - |
| patrol | 96.19 | 96.24 | - |

Limb losses in the 3v3, light / dō-maru / ō-yoroi: 5.80 / 2.67 / 0.53 today, 5.79 / 2.65 / 0.52 with J6.
No. 1 against plate, three seeds: today 42.98 without it and 40.27 with it (−2.70 ± 0.21); with J6 62.99 and 61.38 (−1.61 ± 0.20). Smaller, not gone.

### Why J6

- **Fewest changes that turn the orders, and no new rule.** All three are numbers the game already has.
- **Each number does one job.** The plate cut shrinks ō-yoroi's lead. The drop chance puts blunt ahead of cutting against plate. The bind's price carries the hooks.
- **Smallest price in nights** of the joint sets read: 5.5 against 9.1 for J2.
- **8 for the bind** was already proposed under #19 on 2026-09-19.

**What it costs.** The term gets harder for everyone who buys plate. The poisoned knife is a cutting weapon and gets dropped too: against plate it falls from
82.2 to 76.3, under the 81.55 accepted on 2026-09-21, though still far ahead of the katana's 33.3. No season enemy wears plate, so that loss is not met there.
GDD §7 warns that *past* 0.08 a cutting weapon becomes uncarriable before plate; 0.08 is the last step before it.

**Take J2 instead** if ō-yoroi must not win the fight at all. **Take only the bind** (`CatchStaminaCost` 8) if no drift is wanted: nobody pays it who carries no hook
(the unbought rich bed reads 29.73 ± 0.60 against 29.50 ± 0.47), it makes the hooks worth +2.80 ± 0.80 nights, and it leaves plate and blunt as they are.

### How it would read on screen

- **Plate:** the counter prints a piece's name, wear and price, not what it stops. A player sees nothing change except that it lasts longer (it wears by what it stops) and that heavy blows hurt more.
  One clause on the chalk line would carry the intent: "stops the most, and slows him".
- **Drops:** the fight's log already says "Hana loses his katana" and "takes up a katana from the ground". It happens more often.
- **The bind:** nothing prints its stamina; the jitte man simply keeps catching longer.
- **J2's extra rule** would need a sentence at the rack: "a two-handed club bites through a fifth of the plate".

## Every candidate

Season: PLAIN, nights won %, three seeds (today on the same seeds: 27.40 ± 0.93); "plate" is plate at its price over forge only, under the same numbers. Duels: seed 1. Today's row first.

| Candidate | nights | plate | 3v3 dō-maru / ō-yoroi | cut / blunt against plate | jitte against plate |
| --- | --- | --- | --- | --- | --- |
| **today** | 27.40 ± 0.93 | +10.43 ± 0.52 | 72.7 / 80.1 | 80.6 / 77.9 | 40.0 |
| slowdown 1.00 (0.75) | 19.87 ± 0.23 | +6.43 ± 0.37 | 69.9 / 74.1 | | |
| slowdown 1.25 | 15.03 ± 0.12 | +2.83 ± 0.63 | 65.4 / 67.7 | | |
| slowdown 1.50 | 11.80 ± 0.35 | +1.27 ± 0.37 | 62.6 / 63.9 | | |
| a full load adds 25% stamina a swing | 19.63 ± 0.87 | +4.43 ± 0.55 | 70.5 / 73.8 | | |
| 50% | 13.10 ± 0.42 | −0.07 ± 0.52 | 65.4 / 68.5 | | |
| 100% | 5.23 ± 0.26 | −5.93 ± 0.32 | 58.9 / 55.2 | | |
| plate's price x1.5 | 22.10 ± 0.68 | +5.13 ± 0.67 | as today | as today | as today |
| plate's price x2 | 16.33 ± 0.91 | −0.63 ± 0.58 | as today | as today | as today |
| plate's reduction x0.85 | 21.17 ± 1.10 | +4.20 ± 0.82 | 72.7 / 75.0 | 83.3 / 82.9 | 53.2 |
| plate's reduction x0.70 | 14.37 ± 0.58 | −2.60 ± 1.02 | 72.7 / 68.0 | 85.6 / 86.3 | 64.8 |
| two-handed blunt meets 0.8 of a piece | 24.60 ± 0.90 | not read | 70.8 / 75.8 | 80.6 / 83.5 | 40.0 |
| 0.6 | 20.97 ± 1.31 | not read | 66.6 / 70.7 | 80.6 / 88.1 | 40.0 |
| tetsubo 32 damage (30) | 22.63 ± 0.73 | not read | 66.5 / 74.9 | not read / 84.2 | |
| drop chance 0.08 | 28.70 ± 0.82 | not read | | 76.5 / 77.6 | 41.2 |
| J1: plate 12/7/5, bind 8 | 20.57 ± 1.20 | +3.60 ± 0.61 | 72.7 / 75.1 | 83.3 / 82.8 | 61.1 |
| **J2**: J1 + blunt meets 0.8 | 18.10 ± 0.49 | +2.37 ± 0.35 | 70.8 / 70.4 | 83.3 / 86.4 | 61.1 |
| J3: blunt meets 0.6, bind 8 | 20.97 ± 1.31 | not read | 66.6 / 70.7 | 80.6 / 88.1 | 47.6 |
| J4: plate 11/6/5, bind 8 | 18.40 ± 0.66 | +1.43 ± 0.61 | 72.7 / 72.2 | 84.1 / 83.8 | 65.3 |
| J5: load 25%, blunt meets 0.8, bind 8 | 17.13 ± 1.02 | not read | 68.2 / 68.3 | 81.7 / 85.8 | 50.7 |
| **J6**: J1 + drop chance 0.08 | 21.93 ± 1.04 | +4.00 ± 0.55 | 73.2 / 75.6 | 79.4 / 82.5 | 61.0 |

"Not read" means the forge-only arm was not run under those numbers. For the plate cuts and prices, J1 and J4, today's forge-only arm serves: it buys no plate and carries no hook, so those numbers do not reach it.

- **A heavier slowdown** never takes ō-yoroi's lead away and drags dō-maru down with it.
- **A stamina price on weight** is the truest answer to the cause, but it hits dō-maru and the enemy's pool of our time as hard; by the time it stops plate it halves the term's nights.
- **A higher price** stops plate in the purse only. The fight stays decided, and net falls 10 gold a fight at x1.5.
- **More tetsubo steel** also arms the enemy's Kabukimono, who carries one: −4.8 nights, and the bought tetsubo gains nothing (38.97 ± 1.25 against 38.50 ± 1.15).

The hooks and the knife, bought, against the unbought bed under the same numbers, three seeds:

| Candidate | nights | duel, in the open | against a two-hander |
| --- | --- | --- | --- |
| hooks today | +0.70 ± 0.61 | jitte 85.3, sai 86.2 | 42.1 |
| bind costs 12 | +0.80 ± 0.42 | 86.5, 87.5 | 43.6 |
| **bind costs 8** | +2.80 ± 0.80 | 88.8, 90.4 | 47.8 |
| the rack's hook premium 0.25 (0.5) | +1.47 ± 0.26 | as today | as today |
| no premium | +1.77 ± 0.03 | as today | as today |
| knife today | +3.23 ± 0.50 | 89.9; against plate 82.2 | |
| dose damage 2.0 | +1.10 ± 0.55 | 84.2; 76.9 | |
| dose premium 2.5 (1.5) | +2.57 ± 0.30 | as today | |
| no sickness | +2.47 ± 0.53 | 89.0; 81.9 | |

## If enemies wore armour

Read once, as a question for the user and not as a candidate: the season's Kabukimono, Senior Students and Kurogane in dō-maru.

| Three seeds | nights won % | closed % | nodachi for all | tetsubo for all |
| --- | --- | --- | --- | --- |
| today | 27.40 ± 0.93 | 23.47 ± 0.37 | 49.17 ± 0.43 | 38.50 ± 1.15 |
| in dō-maru all term | 9.87 ± 0.29 | 36.67 ± 0.12 | 29.50 ± 0.30 | 21.37 ± 0.78 |
| only from power 2.2 up | 16.07 ± 0.84 | 30.97 ± 0.94 | not read | not read |

It would give blunt, hooks and poison a stage, and it breaks the term as it is balanced now. It needs its own retune.

## Not measured

- J2's bought two-handers, and the finalists' duels beyond seed 1: the machine was shared and the reading ran out of its time.
- The Apprentice and Legend tiers, fields on the board (No. 17), charms bought one at a time, and any player's hands: every figure is the simulator's policy.
- Soak 0.4, plate x0.55, drop chance 0.10 and dose 1.5 have duels only (in `raw.tar.xz`); a 150% load was read and is worse still.

## How it was run

- **Host:** `src/KitHost` in `kit.patch` runs the game's `EngineFightRunner` as a console program, as `../2026-12-decisions/host/` does. The switches are environment variables, listed in `Kit.cs`; with none set the copy plays the repo's game.
- **Control:** the unmodified host on PLAIN, seed 1, prints the "now" report of `../2026-12-decisions/raw-followup.tar.xz` figure for figure, and so does the switched copy with no switch set.
- **In Godot:** J6 on PLAIN, seed 1, run by the copy's own engine bed (Godot 4.7, headless, `APPDATA` moved aside) prints the console host's report figure for figure. Every other arm ran on the console host only.
- **Rules:** seasons `--trial 1,2,3,4,5,12a,12b,18,19,24,27,28,29`, the game's set; duels its subset for a single fight, with `--policy losing:0.7`.

```
git clone <repo> copy && cd copy && git checkout cead1d6 && git apply <this folder>/kit.patch
dotnet build src/KitHost -c Release -o ../host
bash run-kit.sh ../host/Domina.Game.exe out        # every arm; finished reports are kept
python -X utf8 summarise.py raw.tar.xz season      # or: duel won, trace now-jitte-armored no1-jitte-armored
```

One control arm and one candidate arm by hand, with PLAIN as in `run-kit.sh`:

```
Domina.Game.exe $PLAIN --seed 1
KIT_PLATE=12,7,5 Domina.Game.exe $PLAIN --seed 1 --catch-stamina 8 --disarm-chance 0.08
```

## Files

`run-kit.sh` every arm · `summarise.py` the tables · `kit.patch` the copy's changes and the host · `raw.tar.xz` the reports, `<set>.<arm>-s<seed>.txt` and `duel-<set>-<bed>-s<seed>.txt`; `now` is today's game.
