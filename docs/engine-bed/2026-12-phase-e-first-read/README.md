# Phase E, a first read of the season on the engine's fight, 2026-12-23

Every fight in the game now runs on the engine's resolver (`src/Game/Combat/EngineFight.cs`) with the five fixes of
`../2026-12-resolver-fixes/` on, while the season numbers in `docs/GDD.md` were read on the core's
(`Combat/Battle.cs`). This is the first read of what that did to them. **Measurement only: no number and no rule was
changed**, and it does not close Phase E.

## Verdict

- **The new fight did not move the season.** Over 54 paired season readings (6 or 12 seeds a tier, 1600 dojos each)
  the engine costs the plain bed −0.29 ± 0.12 points of last night and the rich bed +0.13 ± 0.15. No decision in the
  four groups comes out differently on the two resolvers.
- **What moved had moved before Phase C.** The difficulty tiers and the difficulty curve carry 2026-10-02 figures and
  hold on both resolvers. The charm prices and the honour thresholds carry 2026-09-12/13 figures, and today's
  **core** disagrees with them by as much as the engine does: the ground, the charge rate, the smith and the economy
  changed after they were read.
- **Two conclusions, not just figures, are out of date:** the five charms are no longer one rung (quiet mind is worth
  a third to under half of the others), and full plate with reforged blades is no longer a cost to a dojo that builds everything
  (GDD: −1.5 nights; today +17).
- **The speed gate is met:** a campaign seed on the engine costs **1.04 times** the core's; the gate is 2.

## 1. Speed

The gate (`../../PLAN-ENGINE-RESOLUTION.md`, section 5): a campaign seed on the engine bed costs at most twice the core's.

| Bed | Pairs | Engine / core | Spread |
|---|---|---|---|
| Console host, one process at a time, CPU time | 6 (seeds 900001-1400001) | median 1.03, mean 0.99 ± 0.05 | 0.76-1.11 |
| Console host, four at once, CPU time, first 171 pairs of the queue | 171 | **median 1.05, mean 1.04** | 5-95%: 0.97-1.12; worst 1.29 |
| Godot itself, headless, wall clock, two passes of three seeds | 6 | mean 1.11 | 0.84-1.57 |

A seed costs about 26-30 s of CPU on either resolver (160,000 fights at about 100 µs each, so a little over half of it; the rest is the season
around the fights). The machine was in use, so single wall-clock pairs scatter widely (0.33-1.85 on the
host); the 171-pair CPU figure is the one to quote. The core and the engine play slightly different seasons on one seed, and the
fight counts differ by under 1%. No profile was taken, because the gate is not at risk.

`EngineFightRunner` needs no Godot object, so the host in `host/` runs it as a plain console program. The host and
the Godot bed print the same report, figure for figure, on the three seeds read on both; the host also reproduces all
36 campaign reports of `../2026-12-resolver-fixes/raw/all/campaign/`.

## 2. How the figures were read

- **Seeds:** 1, 100001, 200001, 300001, 400001, 500001 (six) or the first three (three). Each seed is 1600 dojos ×
  180 days. ± is one standard error of the mean over seeds; differences are paired seed by seed.
- **Noise:** one seed's last night swings by about ±1.3 points. With three seeds a difference under about 1 point of
  last night, or 1.5 of closure, is not evidence.
- **Plain bed**, the documented policy: `--accept-ratio 2.0 --offers on --market on --school on --paths on --staff on
  --bounty on --province on --smith-upgrades on --standing on`. **Rich bed:** plain plus `--charms on --thrown-fit
  everyone --retire maimed --class-fit torite --train-classes on`. The sim's default policy declines nothing and
  closes 94% of dojos; it is read once below, as itself.
- **Core today** is `Battle.cs` in the working tree of 2026-12-23. **Engine** is the runner the game uses, fixes on.
- Every arm and every column is in `raw/summary.txt`; the reports are in `raw/reports.tar.gz`.

306 differences between the two resolvers were scanned (51 arms, six columns) and 49 lie beyond 2.5 standard errors.
That is not 49 effects: arms on the same bed replay the same seeds, and the standard error of three seeds is itself a
rough estimate. The plain bed's loss shows it. On the first six seeds it was −0.57 ± 0.14 over the three tiers
(the resolver-fixes record); on six new seeds it is −0.01 ± 0.18.

## 3. The four groups

### Difficulty tiers: they hold

Rich bed, six seeds. GDD figures: 2026-10-02 (`docs/GDD.md` §10, "Read a fourth time").

| Tier | Column | GDD | Core today | Engine | Engine − core |
|---|---|---|---|---|---|
| Apprentice | last night % | 37.1 | 37.12 ± 0.33 | 37.50 ± 0.18 | +0.38 ± 0.20 |
| | dojos closed % | 14.8 | 14.87 ± 0.34 | 14.67 ± 0.15 | −0.20 ± 0.31 |
| | net per fight | 46.1 | 46.12 ± 0.07 | 46.23 ± 0.11 | +0.12 ± 0.08 |
| | deaths / warrior-fight % | 2.8 | 2.80 ± 0.00 | 2.80 ± 0.00 | 0.00 |
| | mastery, best man % | 46.6 | 46.60 ± 0.18 | 46.78 ± 0.18 | +0.18 ± 0.23 |
| Master | last night % | 28.0 | 27.95 ± 0.58 | 27.93 ± 0.37 | −0.02 ± 0.35 |
| | dojos closed % | 22.1 | 22.10 ± 0.29 | 21.98 ± 0.35 | −0.12 ± 0.28 |
| | net per fight | 38.6 | 38.65 ± 0.33 | 38.65 ± 0.34 | 0.00 ± 0.10 |
| | deaths / warrior-fight % | 3.7 | 3.65 ± 0.02 | 3.65 ± 0.02 | 0.00 |
| | mastery, best man % | 35.7 | 35.67 ± 0.43 | 35.57 ± 0.43 | −0.10 ± 0.14 |
| Legend | last night % | 16.6 | 16.58 ± 0.46 | 16.62 ± 0.45 | +0.03 ± 0.25 |
| | dojos closed % | 29.3 | 29.28 ± 0.48 | 29.25 ± 0.34 | −0.03 ± 0.33 |
| | net per fight | 27.7 | 27.70 ± 0.43 | 27.67 ± 0.40 | −0.03 ± 0.13 |
| | deaths / warrior-fight % | 4.8 | 4.83 ± 0.06 | 4.87 ± 0.05 | +0.03 ± 0.03 |
| | mastery, best man % | 23.1 | 23.12 ± 0.43 | 23.22 ± 0.42 | +0.10 ± 0.22 |

Plain bed, last night won, twelve seeds a tier: engine − core −0.41 ± 0.22 / −0.30 ± 0.23 / −0.16 ± 0.20.

### Charm prices: four hold their rung, one fell off it

Plain bed, one charm at a time at its locked price, six seeds, each against its own charmless control. The rung is
**points of last night gained**. GDD figures: 2026-09-13, control 13.7%. Today's control is 27.5% (core) and 27.1%
(engine).

| Charm | Gold | GDD | Core today | Engine | Share of the control: GDD / engine |
|---|---|---|---|---|---|
| Iron gate | 120 | +3.4 | +8.60 ± 0.37 | +8.73 ± 0.28 | 25% / 32% |
| Swift foot | 80 | +3.8 | +7.92 ± 0.32 | +7.90 ± 0.19 | 28% / 29% |
| Long breath | 40 | +3.7 | +6.58 ± 0.33 | +6.20 ± 0.25 | 27% / 23% |
| Steady hand | 40 | +3.7 | +6.50 ± 0.57 | +6.05 ± 0.55 | 27% / 22% |
| **Quiet mind** | 30 | +2.8 | **+2.83 ± 0.36** | **+2.82 ± 0.33** | 20% / **10%** |

The sweep's ends, three seeds:

| Charm at | GDD | Core today | Engine |
|---|---|---|---|
| Iron gate, 40 gold | +10.5 | +15.50 ± 0.21 | +16.50 ± 0.25 |
| Steady hand, 120 | −2.1 | −1.30 ± 0.17 | −0.80 ± 0.25 |
| Quiet mind, 120 | +0.6 | −2.37 ± 0.38 | −1.80 ± 0.35 |

"One price for all five fails in both directions" still stands. "One rung, five charms, no landslide" does not.

### Honour thresholds: the levels moved, the choices stand

Plain bed. GDD figures: 2026-09-12, one seed of 400 dojos (its own standard error is about 2.2 points of closure).

| Setting | Column | GDD | Core today | Engine |
|---|---|---|---|---|
| Seppuku threshold 20 / **30** / 40 | closed % | 22.0 / 26.2 / 36.5 | 19.2 / 21.9 / 32.4 (± 0.6) | 19.3 / 21.9 / 32.3 (± 0.6) |
| Decay 0 / **0.5** / 1.5 a day | closed % | 36.5 / 26.2 / 19.5 | 31.5 / 21.9 / 18.3 (± 0.8) | 31.8 / 21.9 / 18.3 (± 0.6) |
| | crossed the threshold % | 46.0 / 21.2 / 3.0 | 35.4 / 17.3 / 3.1 (± 1.2) | 36.4 / 17.5 / 3.1 (± 1.0) |
| Retreat penalty 0 / **8** / 20, fleeing at 60% health | closed % | 43.2 / 55.2 / 67.5 | 40.2 / 52.9 / 68.4 (± 0.8) | 40.3 / 53.5 / 69.0 (± 0.6) |
| | first seppuku, day | 34 / 9 / 5 | 37 / 10 / 5 | 36 / 10 / 5 |

Three seeds an arm, the locked setting included.

The missed week (GDD §10, 2026-09-10, 200 dojos that never fight, before the province existed), three seeds:

| Penalty | Hider's ending honour / crossed: GDD | Today, map off | Today, map on |
|---|---|---|---|
| 0 | 50.0 / 0% | 50.0 / 0% | 41.0 / 98.9%, day 152 |
| 4 | 41.0 / 0% | 44.1 / 0% | 39.5 / 99.6%, day 143 |
| **5** | 22.0 / 99%, day 91 | 48.8 / **90.1%, day 91** | 38.0 / 100%, day 97 |

Core and engine are the same here (a hider hardly fights). The reason for 5, "at 4 or below the rule is inert",
still holds with the map off. With the map on the raids drag a hider under the threshold at any penalty; 5 gets him there
fifty days sooner. For the ordinary dojo 6 costs +3.4 ± 0.4 points of closure and lifts crossings from about 17% to 26%.

### Season closure and the last night: the locked numbers hold

| Number | Bed, seeds | GDD (date) | Core today | Engine |
|---|---|---|---|---|
| `PowerPerDay` 0.0092 / 0.0096, last night % | rich, 6 / 3 | 28.0 / 26.0 (10-02) | 27.95 / 26.20 ± 0.50 | 27.93 / 26.40 ± 0.26 |
| the same, deaths % | | 3.65 / 3.85 | 3.65 / 3.87 | 3.65 / 3.87 |
| Night power ×0.85 / 1 / 1.15, last night % | rich, 3 | 28.2 / 20.2 / 10.4 (09-15) | **36.9 / 28.2 / 16.9** | **37.0 / 28.2 / 17.3** |
| Take every offer, closed % | no accept ratio, 3 | 88 (09-12) | **94.1 ± 0.5** | **94.0 ± 0.8** |
| No school, paths or staff, closed % / deaths % | rich, 3 | 87.2 / 10.1 (09-15) | **80.6 / 9.0** | **80.8 / 9.0** |
| Retire nobody / all / the maimed, closed % | plain, 3 | 25.0 / 36.5 / 28.7 (09-12) | 21.9 / 42.2 / 26.2 | 21.9 / 42.3 / 26.9 |
| the same, last night % | | 11.2 / 0.0 / 4.0 | 27.9 / 0.0 / 18.4 | 27.2 / 0.0 / 17.6 |
| The hiding dojo, map off / on, closed % | plain, 3 | 7.5 / 72.8 (09-12) | 8.5 / 69.8 ± 0.9 | 8.5 / 69.7 ± 0.9 |
| **Plate and reforged blades on top of the school**, last night % | plain, 3 | 9.5 → 8.0 (09-12) | **10.7 → 27.9** | **10.4 → 27.2** |
| the same, closed % | | 25.8 → 27.0 | 23.2 → 21.9 | 23.0 → 21.9 |
| the same, kit gold a fight | | 11.8 → 32.5 | 11.0 → 44.7 | 11.1 → 44.6 |

## 4. The four fight conclusions that had flipped, at season level

`../2026-12-phase-c-gdd-reread/` found four duel conclusions of the GDD reversed. One season check each, three seeds,
last night won. Core and engine agree on every one, so none of the four came with the new fight.

| Conclusion | Season check | Core today | Engine | Does it matter? |
|---|---|---|---|---|
| Ō-yoroi is best everywhere | the whole dojo in light / medium / heavy, smith off | 4.5 / 24.3 / **61.0** | 4.7 / 24.1 / **59.8** | **Yes, most of the four.** Closed 27.0 / 15.2 / 4.7% |
| Cutting beats blunt against plate | the whole dojo behind a nōdachi / a tetsubō | **76.5** / 60.2 | **76.5** / 60.1 | Yes: 16 points between two two-handed weapons |
| The jitte beats the katana | torite armed, against torite left with the katana: at the rack's price | −0.70 ± 0.38 | −0.13 ± 0.70 | No at the price, |
| | the same, implement given away | +3.30 ± 0.36 | +4.13 ± 0.72 | yes as an implement; GDD had +0.6 |
| The poisoned tantō | dokushi armed, against unarmed: at the rack's price | +2.13 ± 0.48 | +2.70 ± 0.42 | Yes: GDD had +0.4 |
| | the same, given away | +5.37 ± 0.27 | +6.40 ± 0.42 | |

**The first two are not policies a player can run.** The kit is handed to every man, hires included, for nothing
(`host/season-kit.patch`, in the measuring copy only), so they size the piece and not its price. The nōdachi also
gains from being two-handed; the pair says cut against crush, not that a nōdachi dojo is a balanced one.
The GDD's +0.6 and +0.4 (2026-09-21) were read before the charge chance was halved and the ground changed.

## 5. What moved by more than noise, and one recommendation each

"Stale" means the core moved it before Phase C. **No row was moved by the engine.**

| Number | GDD / core / engine | The decision on it | Recommendation |
|---|---|---|---|
| Quiet mind, 30 gold | +2.8 / +2.8 / +2.8 while the others doubled | "One rung, five charms" (§10) | Re-price or re-size it. Its price has little room (at 20 it read the same as at 30 in September), so sweep the blessing (6) first |
| The other four charms | +3.4..3.8 / +6.5..8.6 / +6.1..8.7 | The locked prices | Keep the prices, re-date the gains. Iron gate now leads; re-read it after the open rules are settled |
| Plate and reforged blades | −1.5 / +17.2 / +16.7 nights | "Not a free upgrade... the trade it was missing" (§10) | Reopen: the trade is gone. Take it with the ō-yoroi row, since plate is what the branch opens. A sweep of the plate's price or slowdown would answer both |
| Ō-yoroi for everyone | none / 61.0 / 59.8 | §7's armour table | As above |
| Armed dokushi | +0.4 / +2.1 / +2.7 at the rack's price | Open Decision #23 | Keep; re-date. Re-read once C9 is decided |
| Armed torite | +0.6 / −0.7 / −0.1 at the rack's price; +3.3 / +4.1 free | Open Decision #19 | Keep the implement. The price eats the gain, so if anything is swept it should be `--weapon-gold` |
| Seppuku threshold, decay, retreat penalty | closures 1-5 points lower for the first two, same order | Open Decision #8 | Keep all three; re-date the figures |
| Night power ×0.85-1.15 | +7-9 points at each step | `FinalRoundPowers` | Keep: 28% is the level the user accepted on 2026-10-02. Re-date the sweep |
| Take every offer | 88 / 94.1 / 94.0 | The warning that greed closes a dojo | Keep; re-date |
| No school | 87.2 / 80.6 / 80.8 | "The school is the season" | Keep; re-date |
| Retiring every veteran / only the maimed | the cost in closure grew from +11.5 to +20; the maimed still cost +4 to +5 | Retirement as an exit, not an optimisation (§10) | Keep; re-date |

**Hold as written:** the tier table and its multipliers, `PowerPerDay` 0.0092 and its 0.0096 rung, the retreat-penalty
sweep, the missed-week penalty of 5, the map's effect on a hiding dojo.

## 6. Inventory of the GDD's season numbers

All beds are `--mode campaign --days 180`. **Read**: re-read here. **Runs**: today's sim still has every switch, not re-read.
**Old build**: the number needs the rules of its day; the commit still builds and runs. **Lost**: the command or the
policy was not recorded, or the switch no longer does what it did.

| Number | Date | Bed | Status |
|---|---|---|---|
| Tier table, current | 2026-10-02 | rich, six seeds × 1600 | Read; reproduces within 0.1 |
| Tier tables, first three | 09-12, 09-13, 09-15 | 4000 dojos; plain, six seeds; rich, three seeds | Old build (kept in the GDD as history) |
| `PowerPerDay` 0.0092 / 0.0094 / 0.0096, night ×0.97 | 2026-10-02 | rich, six seeds | Read, but for 0.0094 and ×0.97 (Runs) |
| `PowerPerDay` 0.010-0.013 | 2026-09-15 | rich, three seeds | Old build |
| Night power ×0.85 / 1 / 1.15 | 2026-09-15 | rich, three seeds | Read |
| Night power ×1.15 / 1.30 / 1.45 | 2026-09-12 | not recorded in full | Old build |
| Last night by roster of 6 and 8, by beds | 2026-09-10 | 200-400 dojos | **Lost**: see section 7 |
| Charm prices, 16 rungs | 2026-09-13 | plain + `--charms on --charm-fit`, six seeds | Read: 5 locked rungs and 3 ends. The rest Runs |
| Charm blessing sizes | 2026-09-12 | 4000 dojos, one seed | Runs |
| Seppuku threshold, decay, retreat penalty | 2026-09-12 | "documented policy", 400 dojos, one seed | Read |
| Pardon at 45, sack −10, bounty +6 / −10 | 09-04 to 09-12 | never measured | No bed ever existed |
| Missed week 0-8, fit days, grace weeks | 2026-09-10 | 200 dojos hiding, 200 ordinary | Penalty Read; the ordinary dojo at 6 only. Others Runs |
| Hiding dojo, map off / on | 2026-09-12 | 400 dojos | Read |
| Deniability, contracts, push-back, sack rewards | 2026-09-12 | 400 dojos | Runs |
| Retire nobody / all / maimed | 2026-09-12 | 400 dojos | Read |
| Master's worth in a post 1.15 / 1.4 / 1.8 | 2026-09-12 | 400 dojos | Not checked |
| Smith on top of the school | 2026-09-12 | 400 dojos | Read |
| Equipment-only school 61.8 → 29.5 | 2026-09-12 | a school-only policy | **Lost**: `--school-only` has no equipment value today |
| The physician's save 0-0.40 (`--mortal-save`), branch wage | 2026-09-11/12 | branch by branch | Runs |
| Class hall, build time, school price | 2026-09-15 | rich, three seeds | Runs |
| Mastery's worth, will focus, classed candidate | 09-12, 09-13 | plain, 400 dojos to six seeds | Runs |
| Throwing stall, offer life, stale fee | 09-14, 09-15 | three to four seeds | Runs |
| Spoils sweep | 2026-09-15 | 10,000 dojos | Runs |
| Standing's worth, income 123.3 → 128.3 | 2026-09-12 | 400 dojos | Runs |
| Armed torite and dokushi | 09-19 to 09-21 | rich, three seeds, `--weapon-gold 0.01` | Read |
| Everything in §11 dated before 2026-09-07 | | 60-day beds | Invalid by the GDD's own note |

"Runs" was judged from the sim's switches and the GDD's text, not by running the arm.

**Two old beds were rebuilt to test the method** (`history.py`, `raw/history-reports.tar.gz`):

- `02af6b5` (2026-09-13), charms, six seeds: control 13.08%, iron gate +4.0 ± 0.2. The GDD has 13.7% and +3.4.
- `089e494` (2026-09-13), honour, 400 dojos: threshold 20 / 30 / 40 closes 23.0 / 28.0 / 38.5% (GDD 22.0 / 26.2 /
  36.5); decay 0 / 0.5 / 1.5 crosses 47.0 / 21.8 / 3.0% (GDD 46.0 / 21.2 / 3.0).

So the September figures were right on their day and the policies used here are the ones they were read with. The
commits are the nearest found, not proven to be the exact ones, which is enough to explain the small gaps.

## 7. What could not be re-read

- **The last night by roster size and beds.** `--roster-cap 8` and `10` give a report identical to the default's in every
  figure. The bed stops hiring at its roster target of 4 and the quarters branch builds the rest, so the switch does
  not bind. The GDD does not record how its 6- and 8-man dojos were filled.
- **The equipment-only school**, for want of a policy value.
- **Whole-dojo kit** has no switch either; it was added to the measuring copy as two environment variables
  (`SEASON_ARMOR`, `SEASON_WEAPON`). If section 5's plate row is taken up, the sim wants a real switch with prices.
- **Time:** the 0.0094 rung, the ×0.97 night, eight middle charm rungs and the "Runs" rows were left out. The
  queue was cut twice when the machine slowed down; many arms were read on three seeds instead of six.
- **Chat.** No campaign plays with viewers, so the honour figures are those of a dojo without a stream.

## 8. Open questions that would force a repeat

From `../2026-12-phase-d-tests/README.md` and `../../AUDIT-2026-12-10.md`. **Judged from the rule and from the beds
above, not measured.**

| Question | Repeat? | Why |
|---|---|---|
| C9, free hits and throws cost no stamina | **Yes, all four groups** | It touches every fight. The pool's cost moved the season once already (2026-09-13), and long breath and the dokushi rest on it |
| C7, what a lost limb costs | **Yes, closure, retirement and honour** | A maimed man's worth is what "retire the maimed" and the infirmary are measured by |
| Fields dealt to season fights | **Yes, all four groups** | No campaign deals one today; the sim refuses `--field` with a campaign |
| D8, a broke wounded dojo neither closes nor recovers | **Yes, closure only** | It decides directly whether a dojo counts as closed. About 13-15% of days are hungry on Master |
| D10, partial wages and wasted medicine | Probably, closure and net | Small sums, but they fall on the same failing dojos |
| C8, a limb lost mid-fight | Probably, tiers and closure | Rare per fight, and always against the side already losing |
| C6, the ō-sode's share of a block | The plate rows, perhaps the tiers | It makes plate better still, and the smith buys plate on every bed |
| D7, standing with the clerk | No, unless net is quoted | The whole system was worth about 4% of income |
| Recovery after a bind | Only the armed torite | The catching implements alone |
| Charge windup, a command mid-swing, the replayed pull-out | No | No bed gives commands; too small to see at season level |

**Order that wastes least:** decide C6-C9, D8, D10 and whether fields enter the season; then read the four groups once
on six seeds. This read took about 85 minutes of a shared machine; the four groups alone would take about 45.

## Re-running it

The repo's sim takes a resolver as an argument but its command line offers only the core, so `host/` holds a console
program that hands in either. **In a copy of the repo:**

```
mkdir src/PhaseEHost && cp docs/engine-bed/2026-12-phase-e-first-read/host/P* src/PhaseEHost/
git apply docs/engine-bed/2026-12-phase-e-first-read/host/season-kit.patch    # only for the kit-* and weapon-* arms
dotnet build src/PhaseEHost -c Release -o <bin>
docs/engine-bed/2026-12-phase-e-first-read/run-first-read.sh <bin>/Domina.Game.exe <out>     # PARALLEL=4, resumable
python docs/engine-bed/2026-12-phase-e-first-read/summarise.py <out>
```

One campaign by hand: `<bin>/Domina.Game.exe core|engine|engine-none [--time] <the sim's arguments>`.
The host runs at below-normal priority. It takes C# 12, as Godot's SDK does: under C# 14 `Striking.cs` does not compile, because `field` became a keyword.
The Godot row of section 1 is the bed's own command: `--headless --path src/Game res://Bed/engine_bed.tscn -- --fighter core|engine --report <file> --sim <the rich bed>`.
`history.py` expects the old commits' sims built into `histbin/<commit>/`, and a `histout/` folder, under the folder it runs in.
