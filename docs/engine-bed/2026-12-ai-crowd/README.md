# The artificial crowd, measured (2026-12-23)

What the season does when the game's own onlookers judge every fight (`docs/GDD.md` §9), and where the numbers of
`src/Domina.Core/Honor/AudienceTuning.cs` come from. **Every number in that file is a candidate.** Nothing outside it
was tuned.

## What it is

`Honor/Audience.cs` reads the fight's event stream and nothing else. Four signals, each from 0 to 1:

| Signal | What it is | Season's average, plain / rich | Shrugs at | Reach |
|---|---|---|---|---|
| Hit rate | our blows that landed; a blocked blow counts as landed, as in the books | 0.78 / 0.67 | 0.68 | 0.45 |
| Aggression | our share of the blows struck, a man against a man, less the men who turned their backs | 0.48 / 0.59 | 0.54 | 0.50 |
| Damage | our share of the damage: dealt against taken, poison and a fall on the way out included | 0.82 / 0.83 | 0.81 | 0.30 |
| Showiness | a charge that arrived, a man stunned, a blade caught, a weapon knocked away, a limb taken; for each enemy | 0.44 / 0.30 | 0.34 | 0.60 |

Each becomes a lean between -1 and 1. Their mean, damped until a few blows have been struck, is the bushi ratio. The
ratio goes through the chat's own formula and the chat's own band (honour ±12, fee ×0.75 to ×1.25). There are no dice in
it, so it takes no draw from the fight and a reading can be made again from the same events.

## How it was run

The sim's switch is `--ai-crowd on` (campaign mode with `--offers on`; off by default). The host and the two beds are
`../2026-12-phase-e-first-read/` section 2: 1600 dojos of 180 days a seed. The sim seats the crowd at **every** fight,
raids, bounties and the last night included, as if the player had watched them all.

**Off, nothing moved:** 12 reports (plain and rich, engine and core, seeds 1, 100001, 200001) are the same, line for
line but the wall clock, as those of the tree before this work.

## The season

Engine's fight, means of the seeds. A difference under a point of the last night or 1.5 of closure is not evidence on
three seeds.

| Bed, seeds | Last night won % off / on | Closed % off / on | Net a fight off / on | Dojos with a crossing % off / on |
|---|---|---|---|---|
| Plain, 1 100001 200001 | 27.2 / 27.8 | 21.9 / 22.3 | 47.7 / 49.3 | 17.5 / 19.0 |
| Rich, 1 100001 200001 | 28.2 / 28.7 | 21.7 / 21.4 | 38.6 / 39.6 | 15.2 / **22.3** |
| Plain, six seeds | 27.1 / 28.5 | 21.5 / 22.1 | 47.9 / 49.7 | 17.6 / 19.5 |
| Rich, six seeds | 27.9 / 28.3 | 22.0 / 22.0 | 38.7 / 39.6 | 15.3 / **22.9** |

- **The season is neither easier nor harder** as far as three seeds can say. With six, the plain bed's last night is up
  1.3 points, which is at the edge of the noise, not clear of it.
- **Net is up about 1.6 gold a fight on plain and 0.9 on rich**, on every seed: the mean fee multiplier is 1.010
  and 1.002.
- **Seppuku crossings are up on the rich bed by seven points, beyond noise**; closures do not follow. Honour that never
  moved for a crowd now wanders, and some of the wanderers reach 30.
- The core resolver says the same (three seeds): plain 17.3 / 19.1, rich 15.3 / 22.6 for the crossings.

`raw/seeds.txt` has every seed.

## The ratio

Engine, seed 1; the other seeds differ in the third decimal.

| Fights | Plain: mean, 5-95% | Rich: mean, 5-95% |
|---|---|---|
| All | 0.520, 0.367-0.640 | 0.505, 0.354-0.638 |
| Won | 0.523, 0.380-0.640 | 0.508, 0.365-0.638 |
| Not won (2% of them) | 0.334, 0.203-0.467 | 0.322, 0.187-0.468 |
| Party in cloth (under 4 weight) | 0.519 | 0.497 |
| Mixed (4 to 10) | 0.511 | 0.495 |
| Party in plate (10 and up) | 0.524 | 0.531 |

Half the fee band is rarely used: nine fights in ten pay between about ×0.93 and ×1.07. Moods, plain / rich: scornful
5 / 7%, displeased 14 / 19%, indifferent 41 / 42%, pleased 34 / 26%, delighted 7 / 6%.

## What was tried

Engine, seeds 1, 100001, 200001.

| Numbers | Mean ratio plain / rich | Crossings % plain / rich |
|---|---|---|
| Crowd off | | 17.5 / 15.2 |
| Narrow reaches (0.30, 0.35, 0.20, 0.40) | 0.51 / 0.49 | 25.0 / 34.5 |
| Reaches half as wide again | 0.51 / 0.49 | 21.2 / 26.1 |
| The same, centres a little lower (kept) | 0.52 / 0.50 | 19.0 / 22.3 |

A harsher crowd shows the player larger multipliers and sends more men to the tribunal. The last night and the closures
did not move beyond noise in any row, so this is a choice of feel.

## What this does not say

- A player who watches only some fights gets less of all this; the sim gives him every one.
- The numbers were chosen on seeds 1 to 200001 and read again on 300001 to 500001.
- `--play` and the scenario mode have no artificial crowd.
