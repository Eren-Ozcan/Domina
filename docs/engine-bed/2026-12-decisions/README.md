# The user's decisions of 2026-12-23, built and read on the engine's fight

Items 1, 2, 4, 12, 18, 19, 21, 24 and 29 of the user's report. Every new rule of a fight or a term is a flag of
`src/Domina.Core/Model/TrialRules.cs` and can be taken back alone; a journal or a save says which rules it was played
under, and one that says nothing means the old rule. `src/Game/BalanceTrial.cs` holds the game's set.

**The game now plays with 1, 2, 3, 4, 5, 12a, 12b, 18, 19, 24, 27, 28 and 29.** No. 17 (fields on the board) was still off at
this reading and has been on since 2026-12-24 (`../2026-12-board-fields/`).
No. 5, 19 and 29 came after the user's answers to this page and are in the section
["The user's answers"](#the-users-answers-2026-12-23); everything before it was read without them.

## Verdict

- All of it together makes the ordinary term **1.5 ± 0.4 points easier** (last night won 25.8% to 27.3%). That is No. 2 and
  No. 4; the new rules hardly move it.
- **No. 24 costs little to a dojo that fights on and a lot to one that keeps pulling out**: deaths a warrior-fight 6.6% to
  7.7% there, net gold a fight 4 lower. Its number (0.90) is a candidate.
- **No. 18 is worth a great deal in a fight where the player is outnumbered on a bridge** (3v3 69% to 87%, one against three
  15% to 37%) and nothing in the season as the board deals it now.
- **No. 12a changed no reading at all**: the case it forbids almost never arises.
- Order on the bridge: **the most health first** was the recommendation, and the user took it (No. 19).
- Quiet mind needs **+9** to do what Steady hand and Long breath do; the user took that too (No. 29).

## The rules

| No. | Flag (`--trial`) | Where | Before | Now |
| --- | --- | --- | --- | --- |
| 1 | `BindThenRecovery` (`1`) | `EngineFight.cs`, `ResolveWindupEnd`, `AdvanceState`, `TryCatch`; `Catching.OwedRecovery` | after the 0.6 s bind he may strike again | he serves the recovery of the blow that was caught, then decides. A stun in between shakes it off, as it does any recovery. A free hit caught in mid-recovery owes what was left of it |
| 12a | `NoWindupDodge` (`12a`) | `EngineFight.ResolveStrike` | a man winding up a charge could slip a blow | he cannot. Running he still can. Catching while winding up is not named by GDD §4 and is left alone |
| 12b | `DropDistance` (`12b`) | `EngineFight.DropPoint`, `CombatTuning.WeaponDropDistanceByTheBook` = 250 | 220 | 250. `WeaponDropDistance` stays 220 because `Battle` reads it |
| 18 | `BridgePanic` (`18`) | `EngineFight.CheckPanic`, `CountWhoReach` | every enemy standing counts | on a bridge, only those in weapon's reach of him, or with a throw left and in range |
| 24 | `SurrenderJudged` (`24`) | `HonorTuning.SurrenderMercyAt`, `DojoState.Hear`, `BattleAftermath.Condemned` | a man who got off the field lives | see below |
| 21 | none | `HonorTuning` | default band 0.5-1.5, `Watched` 0.75-1.25 | default 0.75-1.25; `Watched` is gone. A journal carries the multiplier itself, so old terms replay the same |

**`--trial all` means more than it did** in `../2026-12-balance-trial/`. That reading's set is `--trial 2,3,4,17,27,28`.

**No. 24.** GDD §6: "the same ratio is also applied to the chance of surviving after a surrender (an honourable withdrawal or a
cowardly flight)". The chance is `min(1, 0.90 + 0.10 x 2 x ratio)`. It is asked about every man of ours who ended the fight
`Escaped`, by the player's key or by his own nerve. It is not asked about a man who `Yielded` in a match (§4: he is out of the bout
alive), nor when no crowd was heard or the fight stalled. The die is rolled in the dojo from the season's seed, the day and
the man; the chance is on the crowd's line of the journal (`mercy`). A condemned man takes the road every death takes, so
a physician can still pull him back. `WarriorAftermath.MercyChance` and `.Condemned` are for the screens.

**Against VISION.** No firm item and nothing on the Never list forbids it. It does lean on two pillars, and the user should
know: under "every loss is yours" a man can now die after the player's right call, on other people's word; and under
"authority without a hand on the sword" the pull-out's price has to be said before it is paid.

## The season

1,600 dojos x 180 days, seeds 1, 100001, 200001, paired; mean ± one standard error over **three** seeds, so a difference under
two of them is not one. Full tables in `summary.md`.

| | last night won % | closed % | net gold a fight | deaths a warrior-fight % |
| --- | --- | --- | --- | --- |
| **before** (3, 27, 28) | 25.80 | 23.73 | 46.87 | 3.57 |
| + 2, shoulder plates | +0.97 ± 0.17 | -0.20 ± 0.29 | +0.33 ± 0.07 | -0.03 ± 0.03 |
| + 4, a limb at once | +1.53 ± 0.24 | -0.07 ± 0.34 | +0.77 ± 0.35 | -0.03 ± 0.03 |
| + 1, bind then recovery | 0 | 0 | 0 | 0 |
| + 12a, no dodge winding up | 0 | 0 | 0 | 0 |
| + 12b, 250 units | +0.20 ± 0.40 | 0.00 ± 0.17 | +0.07 ± 0.22 | 0.00 |
| + 18, panic on the bridge | 0 | 0 | 0 | 0 |
| **all approved** | **27.33** (+1.53 ± 0.44) | **23.47** (-0.27 ± 0.23) | **47.57** (+0.70 ± 0.35) | **3.53** (-0.03 ± 0.03) |

A plain 0 is the same report to the last digit, not a small number: on this bed nobody catches (No. 1), no job is on a bridge
(No. 18), and it seats no crowd, so No. 24 is silent in the last row. Each is read where it can speak:

| Bed | Rule | night | closed | net | deaths |
| --- | --- | --- | --- | --- | --- |
| rich (charms, throws, the catching class), 28.23 / 22.70 / 38.63 / 3.67 | 1 | -0.23 ± 0.35 | -0.03 ± 0.23 | -0.10 ± 0.12 | 0.00 |
| the same | all | +1.27 ± 0.15 | -0.37 ± 0.37 | +0.83 ± 0.09 | -0.10 |
| fields on (17), 22.73 / 24.63 / 44.07 / 3.83 | 18 | 0 | 0 | 0 | 0 |
| artificial crowd, never pulls out, 26.53 / 24.37 / 48.47 / 3.53 | 24 | -0.10 ± 0.06 | +0.10 ± 0.06 | -0.10 ± 0.06 | 0.00 |
| the same | all | +1.47 ± 0.34 | -0.87 ± 0.19 | +0.83 ± 0.09 | 0.00 |
| artificial crowd, pulls the party out when a man is at half health, 0.13 / 80.83 / -35.13 / 6.63 | 24 | -0.07 ± 0.03 | **+1.57 ± 0.19** | **-3.97 ± 0.03** | **+1.10 ± 0.06** |

The last bed is a bad player, not a typical one: it leaves on the first deep wound and four dojos in five close with or without
the rule. It shows what No. 24 does to whoever uses the key a lot. The crowd's mean ratio in fights that were not won is about 0.31
there, so such a man lives about 96 times in 100.

No. 18 with the fields on: in 778 bridge fights of a 200-dojo run, each fought again with the rule the other way on the same seed,
not one came out differently. The board never sends more men than the party, so nobody is outnumbered at the start.

## The duel beds, victory %

20,000 fights x the same three seeds, `--policy never`; `losing:0.7` reads the same within 0.1. On top of No. 3.

| | before | 1 | 12a | 12b | all of the fight's (1, 2, 3, 4, 12a, 12b) |
| --- | --- | --- | --- | --- | --- |
| jitte | 85.19 | +0.48 ± 0.20 | 0 | 0 | +0.45 |
| sai | 85.62 | +0.84 ± 0.10 | 0 | 0 | +0.83 |
| jitte against a two-hander | 41.20 | **+1.58 ± 0.06** | 0 | 0 | +1.25 |
| jitte against full armour | 43.21 | **-2.71 ± 0.18** | 0 | -0.03 | -2.95 |
| 3v3 with a jitte | 70.15 | +0.09 ± 0.12 | 0 | +0.02 | -0.56 |
| 3v3 | 66.64 | 0 | 0 | -0.03 | -0.69 |
| 3v3, enemy in armour | 40.82 | 0 | 0 | -0.06 | -0.78 |
| blade against armour | 80.61 | 0 | 0 | -0.04 | -0.21 |
| duel, patrol, one against three, katana, torite with a katana | | 0.00 | 0 | 0.00 to +0.01 | -0.03 to +0.11 |

**No. 1 makes the catching man weaker against full armour, by 2.7 points**, the opposite of what it is for. The numbers are
solid; the reason was not traced.

**No. 12a** is zero everywhere because a man only winds up when nobody on foot can reach him before he is done, and nobody
ever evades a projectile. The test that holds the rule has to stand an enemy beside him by hand.

## Who stands first on the bridge (No. 19)

`--bridge-order roster|strongest|weakest|healthiest|armoured|shortestreach`, a measuring switch
(`CombatTuning.BridgeOrder`). At this reading the game fought the roster's order, the order the party was handed over in.

The fair reading is parties at random (`host/`, 1,500 parties of three with random stats, weapons, armour and wounds, 40 fights
each, the same seeds under every order; the roster's order is then no order at all). Difference from it, in points:

| Order | 3v3 won / deaths | patrol won / deaths | armoured enemy won / deaths |
| --- | --- | --- | --- |
| roster, level | 40.2 / 71.5 | 90.6 / 34.5 | 16.6 / 76.9 |
| strongest first | -0.6 ± 0.4 / -0.4 | +1.7 ± 0.3 / -4.1 | -0.6 ± 0.3 / 0.0 |
| weakest first | -2.1 ± 0.4 / +2.6 | +1.6 ± 0.3 / +3.7 | -1.4 ± 0.3 / +1.3 |
| **most health first** | **+0.8 ± 0.4 / -2.2** | **+1.7 ± 0.3 / -6.2** | **+0.5 ± 0.3 / -1.2** |
| best armoured first | -1.1 ± 0.4 / +0.3 | -0.3 ± 0.3 / -5.0 | -0.9 ± 0.3 / +1.4 |
| shortest weapon first, throwers last | +1.4 ± 0.4 / -0.2 | +2.2 ± 0.2 / -0.9 | +0.7 ± 0.3 / +0.2 |

**Recommended: most health first.** It loses the fewest men on every bed, never wins less, and is the easiest to say on a
screen. Shortest weapon first wins slightly more and saves almost nobody.

In a season with the fields on, no order moves the last night beyond its error. Weakest first and shortest first cost +0.17 ± 0.03
deaths a warrior-fight, and shortest first 1.6 ± 0.3 gold a fight; most health first costs nothing there.

The sim's fixed bridge beds (`summary.md`, last table) show swings of up to 37 points. They are one party of three each, in
which the roster's order happens to be both the healthiest and the shortest-weapon order, so they say that the order can matter
a great deal for one party and not which order is good.

## Quiet mind (No. 29)

Every man wears the one charm; all approved rules on; against the same dojos without charms (27.33 / 23.47 / 47.57 / 3.53).
At this reading the shipped charm was +6 for 30 gold.

| Charm | night | closed | net | deaths |
| --- | --- | --- | --- | --- |
| **Quiet mind +6** | +2.87 ± 0.93 | -1.20 ± 0.49 | -0.07 ± 0.48 | -0.07 |
| +9 | +5.37 ± 0.55 | -1.27 ± 0.33 | +1.93 ± 0.07 | -0.20 |
| +12 | +7.07 ± 0.55 | -1.40 ± 0.46 | +2.97 ± 0.28 | -0.30 |
| +18 | +12.43 ± 0.89 | -2.73 ± 0.17 | +6.77 ± 0.54 | -0.50 |
| +24 | +15.90 ± 0.25 | -4.27 ± 0.24 | +9.53 ± 0.39 | -0.70 |
| Steady hand | +5.23 ± 0.82 | -3.87 ± 0.58 | +1.27 ± 0.43 | -0.30 |
| Iron gate | +7.90 ± 0.15 | -2.43 ± 0.53 | -1.00 ± 0.26 | -0.40 |
| Long breath | +5.53 ± 0.15 | -4.10 ± 0.21 | +0.10 ± 0.26 | -0.20 |
| Swift foot | +6.87 ± 0.35 | -3.00 ± 0.62 | +0.90 ± 0.26 | -0.47 |

+9 puts it level with Steady hand and Long breath, +12 with Swift foot. +18 and more would be the best charm on the shelf at the
lowest price. The curve does not flatten, unlike the older sweep the comment in `Omamori.cs` quotes; that one was read before will
had its work in the drills. The bed buys the charm for everybody, so it does not say how a player would choose.

## The disarmed man, as he was (looked at here, the fault mended below)

Lines in `src/Game/Combat/EngineFight.cs`. Counts: 2,000 fights a cell, heavy armour on everybody, a probe that is not kept.

- **He goes for a weapon on the ground** (`Move` :580, `NearestDropped` :686): the **nearest** one he can wield, whoever dropped it, not
  his own. He picks up one he passes within 60 units (`TryPickUp` :792). In a 3v3 45% of the dropped weapons' owners were armed again,
  in 7 s on average; in a duel 14%, after 13 s, and nearly always with the **enemy's** weapon, because his own lies behind the enemy, whose body stops him.
- **He fights with his fists meanwhile** (`StartAttack` :1104): 8 damage at a reach of 100, against a katana's 22. If an enemy is within his fist's reach
  he strikes or blocks; he walks only between two decisions, so in a duel he mostly stands and boxes.
- **He throws what he carries**, if his target is out of his fists' reach and in range. That goes before walking, so he stands still to throw.
- **No man carries a second weapon to draw**: there is no such slot.
- **A fault:** if he decides to charge with empty hands he stands still. `Move` sends him down the unarmed branch, which only walks
  in `Idle`, so the run never moves and lasts until its limit unless an enemy walks into his reach. Every unarmed charging tick in the open was
  a standing one (1,215 of 1,215 in the 3v3). It is rare, about one drop in a hundred.

Against what the user expects: fetching, fists and throwing are all there. The differences are that he takes the nearest weapon rather than his own,
that he does not break off a fist fight to go, and the standing charge.

## Digests

10,000 demo fights: core and engine `--fixes none` **f51f3eda0b8a05bc**; engine with its five fixes and no trial **b94cacd48b3cc1fd**; both as
before. Engine with `--trial 1,2,3,4,12a,12b,18`: 819c2e2776cb74a0. All four read the same after No. 5, 19 and 29 were built; with 5 and 19 added to
that set, 78421cea4a27736d.

## The user's answers (2026-12-23)

Three rules, each a flag with its own mark; a journal or a save without the mark goes on under the old rule. Left as they were by
the user's word: the 0.90 floor of No. 24, and the jitte's loss to heavy armour, which is Phase E's.

| No. | Flag (`--trial`) | Where | Now |
| --- | --- | --- | --- |
| 19 | `BridgeHealthFirst` (`19`) | `EngineFight.BridgeFile` | our man with the most health **left** stands first, ties keep the roster's order. The enemy's file is as it was. An order named with `--bridge-order` goes before the rule |
| 29 | `QuietMindNine` (`29`) | `Omamori.Under`, `Warrior.CharmRules` | +9 will for 30 gold; without the mark +6 |
| 5 | `UnarmedNoCharge` (`5`) | `EngineFight.FetchesInstead`, `EngineFight.Move` | a man with empty hands and a weapon he can fetch does what he would have done had the charge's die said no. The die is still rolled |

**How the charm is marked.** Its size is read off the man and not off the fight, so the fight's line does not carry it. It is a rule of
the term, like 27 and 28: on the journal's first line, in the save, and on the `SetTrial` line of a term that goes over to it. The
roster hands the term's set to every man on it, so fight, drill and tribunal read one size. A charm already worn changes size on the
day the term goes over.

**No. 5, the two edges.** With nothing on the ground he can reach and wield he still charges with his fists: he moves then, and the fault was
never there. And a man already gathering or running when a weapon falls finishes his run instead of being nailed down in it.

### The season

As above: 1,600 dojos x 180 days, three seeds, paired. "Before" is 1, 2, 3, 4, 12a, 12b, 18, 24, 27, 28, and its seed 1 gave the report of the
first reading to the last digit.

| | last night won % | closed % | net gold a fight | deaths a warrior-fight % |
| --- | --- | --- | --- | --- |
| **before** | 27.33 | 23.47 | 47.57 | 3.53 |
| + 5 | +0.07 ± 0.07 | 0.00 ± 0.06 | +0.03 ± 0.03 | 0.00 |
| + 19 | 0 | 0 | 0 | 0 |
| + 29 | 0 | 0 | 0 | 0 |
| **all three** | **27.40** (+0.07 ± 0.07) | **23.47** (0.00 ± 0.06) | **47.60** (+0.03 ± 0.03) | **3.53** (0.00) |

No. 19 and No. 29 are a plain 0 because this bed has no bridge and buys no charms. Where they can speak:

| Bed | Rule | night | closed | net | deaths |
| --- | --- | --- | --- | --- | --- |
| everybody wears Quiet mind, against no charm | before, +6 | +2.87 ± 0.93 | -1.20 ± 0.49 | -0.07 ± 0.48 | -0.07 |
| the same | + 29, +9 | **+5.37 ± 0.55** | -1.27 ± 0.33 | +1.93 ± 0.07 | -0.20 |
| the same | all three | +5.23 ± 0.64 | -1.30 ± 0.38 | +1.93 ± 0.12 | -0.20 |
| everybody wears Quiet mind, against itself at +6 | + 29 | +2.50 ± 0.47 | -0.07 ± 0.32 | +2.00 ± 0.45 | -0.13 |
| rich, 29.50 / 22.33 / 39.47 / 3.57 | + 5 | 0.00 ± 0.06 | 0.00 ± 0.06 | -0.03 ± 0.03 | 0.00 |
| fields on (17), 23.23 / 24.57 / 44.53 / 3.80 | + 19 | -0.33 ± 0.55 | +0.80 ± 0.53 | +0.03 ± 0.38 | 0.00 |
| the same | all three | -0.20 ± 0.56 | +0.70 ± 0.62 | +0.07 ± 0.41 | 0.00 |

With the fields on, No. 19 does not show in a season beyond its error, in either direction.

### The bridge

1,500 parties at random, 40 fights each, as in the first reading but asked for by the rule and not by the switch:

| Bed | won, roster's order | won, No. 19 | deaths, roster's order | deaths, No. 19 |
| --- | --- | --- | --- | --- |
| 3v3 | 40.18 | +0.76 ± 0.40 | 71.45 | **-2.23 ± 0.24** |
| patrol | 90.57 | +1.67 ± 0.28 | 34.46 | **-6.15 ± 0.32** |
| armoured enemy | 16.59 | +0.48 ± 0.30 | 76.86 | **-1.19 ± 0.19** |

The five fixed bridge beds (20,000 fights, three seeds) do not move at all: their roster already stands the healthiest first. No. 5 moves
none of the ten fixed beds, open or bridge, by more than 0.01.

### The standing charge

2,000 fights a cell, heavy armour on everybody. Ticks a disarmed man spent in a run, and how many of them he stood still:

| Bed | weapons dropped | before | with No. 5 |
| --- | --- | --- | --- |
| duel, open | 520 | 191 of 191 | none |
| duel, bridge | 519 | 188 of 188 | none |
| 3v3, open | 1,629 | 1,215 of 1,215 | 0 of 4 |
| 3v3, bridge | 1,723 | 412 of 417 | 0 of 5 |
| 3v3, open, throwers | 1,675 | 19 of 19 | none |
| 3v3, bridge, throwers | 1,843 | 263 of 263 | none |

The duels with throwers had no such run before or after. The rest of his behaviour is as it was: weapons fetched in the open 3v3 742 to 744, throws
402 to 402. He still boxes, or waits between two decisions, rather than walk off with an enemy in his fist's reach.

### How it was run

`run-followup.sh <Godot console exe> <output folder>` and `summarise-followup.py <folder>`; the reports are in `raw-followup.tar.xz`, with the
random parties (`random-parties.txt`, `host/` with a fourth argument `rules`) and the probe's counts (`probe.txt`; the probe itself is not kept).
The journal recorded on the bridge before all this (`../2026-12-balance-trial/raw/played-bridge-moves.jsonl`) is still walked again with 16
matched, 0 skipped.

## How it was run

```
docs/engine-bed/2026-12-decisions/run-decisions.sh <Godot console exe> <output folder>     # PARALLEL=6, ROOT=<copy of the repo>
python docs/engine-bed/2026-12-decisions/summarise.py <output folder or raw.tar.xz>
dotnet run --project <copy>/src/Host -c Release -- 1500 40 1                                # host/ copied to src/Host; add rules for No. 5 and 19
```

One season run is `<godot> --headless --path src/Game res://Bed/engine_bed.tscn -- --fighter engine --sim --mode campaign --days 180
--campaigns 1600 --accept-ratio 2.0 --offers on --market on --school on --paths on --staff on --bounty on --province on --smith-upgrades on
--standing on --trial <set> --seed <seed>`. The bed was a copy of the tree in which Quiet mind read its bonus from the environment (`QUIET`);
that line is not in the repo, and without it the four larger bonuses read as +6. `raw.tar.xz` holds every report.

## Not measured

- **A live chat.** Every crowd here is the artificial one, whose ratio is rarely extreme. A hostile chat at a ratio of 0 kills one fleeing man in ten.
- **Other floors than 0.90** for No. 24, and a player who pulls out sensibly: the two beds are never and far too often.
- **No. 24 in the last night** apart from the season's own total.
- **Three seeds** cannot tell the bridge orders apart in a season, nor No. 19 from the roster's order.
- **Why No. 1 hurts the jitte against armour.**
- No fight was looked at on screen: the bind's recovery, the 250 units the file's order and the disarmed man are read from numbers and tests only.
