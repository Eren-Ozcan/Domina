# The balance trial: six rules behind switches, read 2026-12-23

Rules No. 2, 3, 4, 17, 27 and 28 of the user's report. Each has its own flag (`src/Domina.Core/Model/TrialRules.cs`).
**The game plays with No. 3, 27 and 28**: the GDD gives No. 3 its number, and the user approved 27 and 28 on 2026-12-23, after the
reading. No. 2, 4 and 17 are off until the user says yes. The sim and the bed play with none unless asked.
No. 5 (free hits and throws cost no stamina) stays as it is and has no code.

## Verdict

**All six together make the term harder: 27.1% to 23.6% of plain dojos win the last night, 21.5% to 25.3% close. Nearly all
of that is No. 17, the fields. The other five are small, and two of them make the game slightly easier.**

| Rule | What it does to a term (plain / rich bed, last night won, points) | Reading |
| --- | --- | --- |
| 17, fields on a third of the board | **−3.1 ± 0.5 / −3.2 ± 0.5**; deaths +0.27 / +0.23, seppuku crossings +2.0 / +3.3 | The one rule with weight. Winning a job hardly moves (98.1% off the open field, 98.4% on it); the wounds and the deaths do it |
| 3, the eye | −1.4 ± 0.2 / +0.1 | A real cost where one-eyed men go on fighting; nothing where the dojo retires its maimed |
| 4, a limb at once | +1.2 ± 0.2 / +0.9 | It helps the player: his men take more limbs than they lose |
| 2, the shoulder plates at 0.10 | +0.8 ± 0.2 / +0.5 | Small. Sweep below |
| 27, a stranded dojo closes | 0.0 / 0.0; closed **+1.5 / +1.0** | No night is lost by it. The dojos it closes were already over |
| 28, only the unpaid leave | 0.0 / 0.0 | **Not measured, in truth**: the sim's manager lets people go before the purse is empty, so an unpaid payday came once in 9,600 dojos. It is a rule for a human player |

Phase E's conclusions keep their order and their sign under the trial. What moves by more than two standard errors is listed
under B. Nothing was tuned to hide a shift.

## The rules, and how to take one back

To put a rule into the game or take it out, add or remove its name in `Played` in `src/Game/BalanceTrial.cs`. A saved term goes over to
the build's set when it is opened and its journal says so. To remove the code, undo the places in its row.

| No. | Flag | Where | Before | Now |
| --- | --- | --- | --- | --- |
| 2 | `ShoulderBlock` | `Game/Combat/Guard.cs:81`, `Armour.cs:54-64`, `EngineFight.cs:1807`; the number `Core/Combat/CombatTuning.cs:1133` | a block holds 0.70 x the weapon's share | x (1 + 0.10 x the pair of whole heavy kote), so 0.70 becomes 0.77 behind two, 0.735 behind one |
| 3 | `EyeHitRate` | `Game/Combat/Losses.cs`, `Striking.cs:110`, `Throwing.cs:100`, `EngineFight.cs:1325, 1714, 1761` | Accuracy x 0.75, about 7% of the hits | the hit chance itself x 0.75, blows and throws |
| 4 | `LimbAtOnce` | `Game/Combat/Losses.cs`, `Disarming.cs:47, 70-81`, `EngineFight.cs:2290-2295` | felt from the next fight | the same multipliers at once; a lost arm ends a two-handed weapon there and then |
| 17 | `BoardFields` | `Core/Campaign/FieldDraw.cs`, `Core/Dojo/DojoState.cs:1019-1026, 1162`, `Expedition.cs:147` | every job on the open field | 1/3 of the jobs on fog, mud, bridge, night or tate, equal shares |
| 27 | `StrandedCloses` | `Core/Dojo/DojoState.cs:532-533, 986` (`Stranded`) | goes on to day 180 | closes at the end of the day it is stranded |
| 28 | `UnpaidLeave` | `Core/Dojo/DojoState.cs:875-886, 903-915, 946` | one coin short and every post empties, the purse with it; a dose for every wounded man | whoever is paid stays; a dose only for a wounded man who eats |

(`Core` is `src/Domina.Core`, `Game` is `src/Game`.) `Battle.cs` is untouched; its door, `CoreFightRunner`, refuses a fight under
a trial rule, and the sim refuses `--trial 2, 3, 4, 17` on it.

- **No. 2.** GDD §5 names "the shoulder piece's share" and gives **no number**; 0.10 is a candidate. The kit has no shoulder slot,
  so the heavy kote, the arm piece of the ō-yoroi the ō-sode belongs to, stands for it; a broken one holds nothing. Damage only:
  dismemberment and stun keep their shares. A real shoulder slot is a design decision that was not taken here.
- **No. 3.** The catch die goes on reading the lowered Accuracy: §7 speaks of the hit rate and nothing else.
- **No. 4.** Mastery and class are left alone until the next fight, as a disarmed man's are.
- **No. 17.** A pure function of the term's seed and the day of the posting on a stream of its own; a test holds every other
  draw of the offers still. No rule in the GDD forbids a field to a job. Raids, bounties and the last night are open.
- **No. 27, the exact condition**, read when the day closes. All of: the season is running and somebody is alive; nobody is fit to
  be sent out; what the store lacks of **one man's** food and water for one day is more than the gold left, at one gold a measure,
  the lowest price there is; no charm in the store or on a living man; and not the case that the gate is open and somebody's
  wound is short enough for the last night. Nothing else brings anything in: a wounded man heals only on a day he eats and only
  charms can be sold. A warrior a viewer might send is not waited for. Checked with the trial off: of the 191 dojos that came
  to this in six runs, **none** ever had a fit man or a fight again.
- **No. 28, the order:** `StaffRole`'s own (drill master, kata master, weapon master, physician, smith, steward, broker, bard, monk,
  cook, diviner), each paid in full or not at all; one the purse cannot cover is passed over and a cheaper one behind it may
  still be paid; what is left stays in the purse; masters of the house draw no wage and stay.

**Saves and journals.** A save, a journal's first line and each fight's line carry the set, and the fight's line its field; one that
says nothing means none and the open field. A set this build does not know loads a save as none with a warning and stops a
replay with a message. The user's three old journals replay to the same text as before.

**On the screens:** the job's card (`2 Collectors / 84 gold · posted today · in mud`), the board's terms, the terms sheet's "the ground",
and the arena's status line. **The arena draws no field**: the shield, the bridge and the fog are words only.

## A. Each rule alone, and all together

1600 dojos x 180 days on the engine's fight; three seeds for a single rule, six for off and all. Paired differences ± one standard
error. Off is, line for line, Phase E's own reports (90 of 90 arms and seeds the two have in common).

| | last night won % | dojos closed % | net per fight | deaths / warrior-fight % | seppuku crossings % |
| --- | --- | --- | --- | --- | --- |
| **plain, off** | 27.13 ± 0.28 | 21.50 ± 0.45 | 47.92 ± 0.29 | 3.48 ± 0.03 | 17.63 ± 0.48 |
| **plain, all** | 23.63 ± 0.22 | 25.33 ± 0.61 | 44.83 ± 0.23 | 3.75 ± 0.02 | 18.22 ± 0.36 |
| all − off | −3.50 ± 0.38 | +3.83 ± 0.68 | −3.08 ± 0.38 | +0.27 ± 0.03 | +0.58 ± 0.37 |
| 2 − off | +0.77 ± 0.20 | −0.20 ± 0.20 | +0.23 ± 0.07 | 0.00 | +0.03 ± 0.09 |
| 3 − off | −1.37 ± 0.18 | +0.40 ± 0.31 | −0.87 ± 0.03 | +0.10 ± 0.00 | −0.13 ± 0.18 |
| 4 − off | +1.17 ± 0.19 | −0.37 ± 0.58 | +0.50 ± 0.26 | −0.03 ± 0.03 | −0.03 ± 0.27 |
| 17 − off | −3.13 ± 0.52 | +0.47 ± 0.94 | −2.83 ± 0.32 | +0.27 ± 0.03 | +2.00 ± 0.21 |
| 27 − off | 0.00 | +1.47 ± 0.03 | 0.00 | 0.00 | −1.63 ± 0.24 |
| 28 − off | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 |
| **rich, off** | 27.93 ± 0.37 | 21.98 ± 0.35 | 38.65 ± 0.34 | 3.65 ± 0.02 | 15.30 ± 0.39 |
| **rich, all** | 25.72 ± 0.59 | 23.90 ± 0.25 | 36.42 ± 0.39 | 3.83 ± 0.04 | 16.75 ± 0.50 |
| all − off | −2.22 ± 0.45 | +1.92 ± 0.27 | −2.23 ± 0.20 | +0.18 ± 0.03 | +1.45 ± 0.37 |
| 2 − off | +0.47 ± 0.07 | −0.30 ± 0.06 | +0.10 ± 0.06 | 0.00 | +0.03 ± 0.03 |
| 3 − off | +0.07 ± 0.03 | 0.00 | 0.00 | 0.00 | −0.03 ± 0.03 |
| 4 − off | +0.87 ± 0.03 | −0.10 ± 0.35 | +0.50 ± 0.10 | −0.03 ± 0.03 | +0.23 ± 0.27 |
| 17 − off | −3.17 ± 0.48 | +1.30 ± 0.70 | −2.87 ± 0.23 | +0.23 ± 0.03 | +3.27 ± 0.20 |
| 27 − off | 0.00 | +0.97 ± 0.09 | 0.00 | 0.00 | −0.90 ± 0.10 |
| 28 − off | 0.00 | 0.00 | 0.00 | 0.00 | 0.00 |

- The singles add up to about the whole (nights −2.6 of −3.9 on the same three plain seeds, −1.8 of −2.5 rich): no large interplay.
- No. 27 closes 2.4% / 2.0% of the dojos, on day 80 on average. The closures rise by less because some of those dojos used
  to die on the honour court while they starved; that is also why its seppuku crossings fall.
- **No. 2 swept**, nights over off: 0.05 +0.23 ± 0.17 / +0.23 ± 0.15; 0.10 +0.77 / +0.47; 0.20 +0.77 ± 0.18 / +0.70 ± 0.51;
  0.40 +1.20 ± 0.17 / +0.90 ± 0.25 (plain / rich). The number may be chosen by feel; the season does not mind.

## B. Phase E's groups, off and with all six on

Last night won, six seeds. "Gain" is the arm over its control on the same seeds. The other four figures are in `summary.md`.

| Arm (control) | off | all | gain, off | gain, all | the gain moved by |
| --- | --- | --- | --- | --- | --- |
| Apprentice (rich master) | 37.50 | 34.40 | +9.57 ± 0.41 | +8.68 ± 0.75 | −0.88 ± 0.62 |
| Legend (rich master) | 16.62 | 14.87 | −11.32 ± 0.63 | −10.85 ± 0.57 | +0.47 ± 0.60 |
| Iron gate (plain) | 35.87 | 31.87 | +8.73 ± 0.28 | +8.23 ± 0.67 | −0.50 ± 0.63 |
| Swift foot | 35.03 | 29.87 | +7.90 ± 0.19 | +6.23 ± 0.44 | **−1.67 ± 0.39** |
| Steady hand | 33.18 | 28.65 | +6.05 ± 0.55 | +5.02 ± 0.62 | −1.03 ± 0.95 |
| Long breath | 33.33 | 29.20 | +6.20 ± 0.25 | +5.57 ± 0.30 | −0.63 ± 0.29 |
| Quiet mind | 29.95 | 26.40 | +2.82 ± 0.33 | +2.77 ± 0.42 | −0.05 ± 0.66 |
| Seppuku below 20 (30) | 27.53 | 24.08 | +0.40 ± 0.09 | +0.45 ± 0.07 | +0.05 ± 0.12 |
| Seppuku below 40 (30) | 24.73 | 21.30 | −2.40 ± 0.27 | −2.33 ± 0.29 | +0.07 ± 0.21 |
| Honour decay 0 (0.8) | 27.05 | 23.23 | −0.08 ± 0.09 | −0.40 ± 0.12 | −0.32 ± 0.17 |
| Honour decay 1.5 (0.8) | 27.42 | 24.03 | +0.28 ± 0.07 | +0.40 ± 0.10 | +0.12 ± 0.05 |
| Retire every veteran (nobody) | 0.00 | 0.00 | −27.13 ± 0.28 | −23.63 ± 0.22 | +3.50 ± 0.38 (the control fell) |
| Retire the maimed (nobody) | 18.20 | 16.65 | −8.93 ± 0.43 | −6.98 ± 0.20 | **+1.95 ± 0.39** |
| Plate and reforged blades (no smith) | 27.13 | 23.63 | +16.62 ± 0.43 | +15.13 ± 0.24 | **−1.48 ± 0.41** |
| The dojo in medium kit (light), no smith | 24.17 | 20.30 | +19.63 ± 0.38 | +16.75 ± 0.12 | **−2.88 ± 0.38** |
| The dojo in ō-yoroi (light), no smith | 59.73 | 58.05 | +55.20 ± 0.86 | +54.50 ± 0.57 | −0.70 ± 1.10 |
| The night at 0.85 (rich) | 36.23 | 33.30 | +8.30 ± 0.33 | +7.58 ± 0.18 | −0.72 ± 0.36 |
| The night at 1.15 (rich) | 17.30 | 15.82 | −10.63 ± 0.17 | −9.90 ± 0.39 | +0.73 ± 0.50 |

- The ladder of tiers, the order of the charms (but for swift foot, now behind iron gate by 2 and level with long breath and steady
  hand) and the honour thresholds stand.
- Retiring the maimed costs less than it did, probably No. 3: a one-eyed man is worth less.
- Plate stays the strongest thing in the game. No. 2 makes it a little stronger still; the fields hit it a little less than the rest.
- Reading `summary.md`: "seppuku crossings" is always read at 30, so the 20 and 40 arms
  do not show their own threshold there; and `night-*` changes nothing before day 180.

## C. All six on, with the artificial crowd judging: what the player would get with all of them

Three seeds.

| | last night won % | dojos closed % | net per fight | deaths / warrior-fight % | seppuku crossings % |
| --- | --- | --- | --- | --- | --- |
| plain, crowd, off | 27.83 ± 1.05 | 22.33 ± 0.62 | 49.33 ± 0.49 | 3.47 ± 0.03 | 19.03 ± 0.54 |
| **plain, crowd, all** | **23.40 ± 0.20** | **24.97 ± 0.58** | **45.73 ± 0.44** | **3.73 ± 0.03** | **22.43 ± 0.77** |
| all − off | −4.43 ± 0.91 | +2.63 ± 0.95 | −3.60 ± 0.29 | +0.27 ± 0.03 | +3.40 ± 0.67 |
| rich, crowd, off | 28.70 ± 0.49 | 21.43 ± 0.50 | 39.57 ± 0.19 | 3.60 ± 0.06 | 22.33 ± 0.61 |
| **rich, crowd, all** | **25.30 ± 0.61** | **24.97 ± 0.59** | **36.80 ± 0.60** | **3.80 ± 0.06** | **27.13 ± 0.96** |
| all − off | −3.40 ± 0.64 | +3.53 ± 1.09 | −2.77 ± 0.43 | +0.20 ± 0.00 | +4.80 ± 0.70 |

The crowd itself adds little to nights and closures; it raises the seppuku crossings (+4.0 plain, +9.9 rich with all six on),
and the trial raises them again.

## Checks

`raw/checks.txt`: the five test projects (695, 238, 404, 110, 401, all passing), the Release build without a warning, the digests with
the trial off unchanged, 10,000 demo fights in 1.7 s with it on, 35 breaks of the new logic all caught, five terms played in the
real game and walked again from their journals. `raw/played-bridge-moves.jsonl` is one of them.

## Not verified

- Which of the five fields carries No. 17's cost: the batches do not split them. The bridge's panic and its file order are
  separate open questions and were left as they are.
- No. 28 by measurement (see the verdict); its tests are all there is. The sim's manager neither reads a job's field nor picks a
  party for it, so a player who does should lose less to No. 17 than these figures.
- `Domina.Sim --play` (the played seasons) runs on the frozen resolver and has no trial.
- Night's x 0.6 is applied to the Accuracy stat, the same weak reading No. 3 corrects for the eye. Left alone and only noted.

## Re-running it

```bash
# the host, in a copy of the repo (never in place)
mkdir src/PhaseEHost && cp docs/engine-bed/2026-12-phase-e-first-read/host/P* src/PhaseEHost/
patch -p1 < docs/engine-bed/2026-12-phase-e-first-read/host/season-kit.patch      # only the kit-* arms need it
dotnet build src/PhaseEHost -c Release -o <bin>
PARALLEL=10 docs/engine-bed/2026-12-balance-trial/run-trial.sh <bin>/Domina.Game.exe <out>     # 318 runs, about 20 minutes
python docs/engine-bed/2026-12-balance-trial/summarise.py <out>     # or raw/reports.tar.xz, the reports behind this page
```

`patch` wants the patch and `CampaignRunner.cs` with the same line ends. Seeds: 1, 100001, 200001, and 300001, 400001, 500001 where six are
named. The beds are Phase E's (`run-trial.sh`, `PLAIN` and `RICH`). One rule by hand: `--trial 17`, or `--trial all`; the shoulder's
number is `--shoulder-block`.
