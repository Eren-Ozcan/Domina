# Phase E, the kit, second round: enemy armour, the price of a two-hander, and the difficulty back, 2026-12-24

The first round (`../2026-12-phase-e-kit/`) ended in "J6", which the user accepted: ō-yoroi 12 / 7 / 5, `CatchStaminaCost` 8, `BaseDisarmChance` 0.08.
This round answers what the user asked next: bring the difficulty back to about 28% of last nights through the enemies' daily growth, try armour on
later enemies, and look at two-handers. **Measurement only: no number and no rule of the game was changed by this round;** the user accepted set D the same day, and it is in the game since 2026-12-24 (`docs/GDD.md` §5). Everything starts from J6. The copy of the repo is at `cead1d6`
and its changes are `kit.patch`.

## Verdict

- **Set D is the one to take: J6, `PowerPerDay` 0.0092 → 0.0088 and `FinalRoundPowers` x0.95.** On the ordinary bed, six seeds, it wins 26.65 ± 0.18% of nights and closes 22.75 ± 0.32% of dojos, against today's 27.55 ± 0.47 and 23.28 ± 0.19.
  Paired seed by seed the difference is −0.90 ± 0.47 nights and −0.53 ± 0.33 closed. The table at the end has every bed. It changes numbers the GDD locks; the user accepted it on 2026-12-24.
- **`PowerPerDay` alone (set A, 0.0084) does not bring the difficulty back.** It leaves the ordinary bed at 25.03 ± 0.43 nights and takes closures to 21.22 ± 0.44, below today's. A slower curve spares dojos faster than it wins nights,
  because the last night has its own powers and does not read the curve.
- **The last night's powers alone (set C) do not either.** x0.95 with the curve left alone: 25.63 ± 0.92 nights and 24.77 ± 0.39 closed on the ordinary bed, three seeds; it was stopped there. It moves nights and not closures, so it takes both dials.
- **Set B, enemy armour and new stamina prices for the weapons, is not recommended.** The prices do end the two-hander for everybody (the nodachi is worth +1.67 ± 0.50 nights over the ordinary fit, under J6 +21.53 ± 0.96), but alone they
  make the game too easy (31.00 ± 0.76 nights, 17.63 ± 0.39 closed) and make the jitte the right answer to a two-hander, which the GDD rules out.
- **Enemy armour cannot simply be added to J6.** Set B's armour with J6's flat stamina takes the ordinary bed to 15.67 ± 0.50 nights and 28.83 ± 0.69 closed, three seeds. Seniors above all cannot wear dō-maru: four of the last night's five bouts are Senior Students.

## Set A: the curve

Three seeds, 1,600 dojos x 180 days, everything else J6. ± is one standard error; a difference under two of them is not a finding.

| `PowerPerDay` | rich: nights % | closed % | ordinary: nights % | closed % |
| --- | --- | --- | --- | --- |
| 0.0092 | 24.43 ± 0.67 | 22.40 ± 0.53 | 21.93 ± 1.04 | 24.77 ± 0.39 |
| 0.0088 | 26.30 ± 0.42 | 21.87 ± 0.61 | 23.13 ± 0.44 | 23.33 ± 0.12 |
| **0.0084** | 28.20 ± 0.46 | 19.87 ± 0.20 | 24.30 ± 0.38 | 21.00 ± 0.91 |
| 0.0080 | 29.23 ± 0.35 | 17.87 ± 0.43 | 26.27 ± 0.38 | 20.20 ± 0.40 |
| 0.0076 | 30.07 ± 0.69 | 16.20 ± 0.38 | 27.00 ± 0.49 | 19.57 ± 0.24 |
| 0.0092, `FinalRoundPowers` x0.98 | 26.57 ± 0.83 | 22.40 ± 0.53 | 23.53 ± 0.92 | 24.77 ± 0.39 |
| 0.0092, `FinalRoundPowers` x0.95 | 27.97 ± 0.45 | 22.40 ± 0.53 | 25.63 ± 0.92 | 24.77 ± 0.39 |

x0.95 is 2.22 / 2.47 / 2.72 / 2.96 / 3.46 for today's 2.34 / 2.6 / 2.86 / 3.12 / 3.64. It moves neither closures, deaths nor gold: it only touches the last night.
To bring the ordinary bed back with the curve alone it has to go to about 0.0076, and the rich bed then closes only 16.20 ± 0.38% of dojos.

**How x0.95 is applied.** `--final-powers`, an existing option of the simulator (`src/Domina.Sim/SimOptions.cs:1878`), not a change of `kit.patch`. It replaces `SeasonTuning.FinalRoundPowers` (`Campaign/Season.cs:145`), which only `Campaign/FinalNight.cs:105` reads: the five bouts of the
last night and nothing else. Ordinary fights and raids take their power from `EncounterGenerator.PowerFor`, wanted men from the same curve x1.8. `docs/GDD.md:930` holds the number: "`SeasonTuning.FinalRoundPowers` | 1.8-2.8 | **×1.30 → 2.34-3.64**". `docs/VISION.md` does not
mention it. (`docs/GDD.md:1882` still gives 2.2 / 2.4 / 2.6 / 2.8 / 3.2, which is not today's row.)

## Set D, and what was predicted for it

Set D is J6 with **both** dials: `FinalRoundPowers` x0.95 and `PowerPerDay` 0.0088. **Prediction, written 2026-12-24 11:41, before any season of D was run:** x0.95 alone gave the ordinary bed about
+3.6 nights and +0.1 closures, and 0.0084 alone +3.0 nights and -3.4 closures, so half of the second and all of the first should land near **27.1% of nights and 23.1% closed**, against today's 27.55 and 23.28.
Since the night's powers do not touch closures, those were in effect already known from J6 at 0.0088 (23.33 ± 0.12, three seeds); only the nights were a real prediction.

**Result, ordinary bed:** first three seeds 26.63 ± 0.35 nights and 23.33 ± 0.12 closed; all six 26.65 ± 0.18 and 22.75 ± 0.32. The nights came in half a point under the prediction. Against today, seed by seed: nights −0.90 ± 0.47, closed −0.53 ± 0.33,
net gold −1.48 ± 0.41 a fight, deaths −0.03 ± 0.03. (J6 at 0.0092 and x1: −5.52 ± 0.25 nights.)

## Two-handers

The trouble is the one the first round found: a flat 14 stamina a swing pays whoever puts the most damage into one. Bought for everybody at the rack's price, nights won %:

| | ordinary fit | nodachi | tetsubo | yari | katana |
| --- | --- | --- | --- | --- | --- |
| J6, 14 for every weapon (three seeds; yari one) | 21.93 ± 1.04 | 43.47 ± 0.20 | 32.27 ± 0.90 | 20.8 | 7.10 ± 0.58 |
| nodachi 20, tetsubo 18 | 22.1 | 31.4 | 24.3 | 24.9 | 8.5 |
| nodachi 22, tetsubo 20 | 21.3 | 28.2 | 18.0 | 26.6 | 10.5 |
| nodachi 25, tetsubo 22 | 21.1 | 20.2 | 15.2 | 26.9 | 10.7 |
| 22 / 20, one-handed 12 | 27.9 | 28.7 | 19.7 | 25.8 | 16.2 |
| **22 / 20, yari 16, one-handed 12** | 34.0 | 33.2 | 24.7 | 23.1 | 20.8 |
| 20 / 18, yari 16, one-handed 11 | 34.8 | 39.7 | 28.4 | 19.8 | 23.1 |
| 25 / 21, yari 17 | 33.6 | 34.6 | 29.4 | 27.1 | 20.9 |
| two-handers cost double at the rack | 23.8 | 31.8 | 25.9 | not read | not read |
| nodachi 30 damage (34), tetsubo 27 (30) | 23.8 | 34.4 | 24.9 | not read | not read |
| nodachi 1.9 s (1.6), tetsubo 1.8 (1.55) | 21.8 | 37.2 | 24.2 | not read | not read |

Every row but the first is **one seed**, seed 1 (about ±1.3 points): enough to see the shape, not to rank neighbours. The chosen row on three seeds: ordinary 31.00 ± 0.76, nodachi 32.67 ± 0.65, tetsubo 24.10 ± 0.50, katana 21.25 ± 0.45 (two seeds).

- **Price, damage and interval each take the edge off the nodachi and leave the katana at the bottom.** Stamina is the only lever that lifts the one-handers too, because it is what is rationed.
- **The yari's number is a hidden difficulty dial.** Every adversary has a pool of exactly 100, and the Senior Students of the last night carry yari. At 16 instead of 14 they tire about a swing sooner, which was worth about six nights
  to the player in one seed. Small steps can therefore make large jumps; retune with care.

Duels, seed 1, 20,000 fights, won %:

| | today | J6 | J6 and 22 / 20 only | J6 and 22 / 20 / 16 / 12 |
| --- | --- | --- | --- | --- |
| nodachi, bare enemy | 93.0 | 93.4 | 83.1 | 78.1 |
| tetsubo, bare enemy | 91.9 | 92.3 | 82.2 | 76.7 |
| katana, bare enemy | 72.5 | 73.5 | 73.5 | 73.4 |
| jitte (torite), against a katana | 85.3 | 89.4 | 89.4 | 90.2 |
| nodachi, enemy in ō-yoroi | 80.6 | 79.4 | 64.7 | 56.0 |
| tetsubo, enemy in ō-yoroi | 77.9 | 82.5 | 66.3 | 56.1 |
| katana, enemy in ō-yoroi | 24.9 | 33.3 | 33.3 | 32.3 |
| jitte (torite), enemy in ō-yoroi | 40.0 | 61.0 | 61.0 | 62.0 |
| jitte (torite), against a two-hander | 42.1 | 49.0 | not read | 70.3 |
| poisoned knife (dokushi), bare / ō-yoroi | 89.9 / 82.2 | 90.2 / 76.3 | not read | 89.4 / 75.7 |
| 3v3, ours in light / dō-maru / ō-yoroi | 58.8 / 72.7 / 80.1 | 58.8 / 73.2 / 75.6 | not read | 56.5 / 70.0 / 73.7 |

A one-hander and a two-hander are now within about five points against a bare man, where they were twenty apart. The nodachi leads the tetsubo there by a point, and against plate the two are level: the tetsubo's
lead over plate, which J6 had bought, is lost.

**Why these prices are not recommended.** The GDD (§7) wants the jitte to be "the wrong choice in front of an enemy carrying a heavy weapon", and dropped a block bonus for breaking that. Duel, won %, in brackets the seeds:

| against a two-hander | today | J6 | with the new prices |
| --- | --- | --- | --- |
| jitte (torite) | 42.46 ± 0.17 (3) | 49.30 ± 0.22 (3) | 70.76 ± 0.24 (3) |
| katana | 24.45 ± 0.16 (3) | 26.06 ± 0.22 (3) | 49.84 ± 0.15 (3) |

The engine already bends the rule: today a torite with a jitte does better there than a plain katana. The prices turn a losing fight into a won one.

## Armour on enemies

Nothing in `docs/STORY.md` says who owns armour, so this follows who the kinds are. Collectors and cutthroats wear none ("no armour worth the name", `Adversaries.cs`), and neither does the kabukimono, a street bravo. That leaves
the duelist, a swordsman on the road with his own kit, the school's Senior Students, and Kurogane himself. All on J6 with 22 / 20 / 16 / 12, ordinary bed, three seeds:

| Who wears what | nights % | closed % |
| --- | --- | --- |
| nobody | 31.00 ± 0.76 | 17.63 ± 0.39 |
| duelist in a padded jacket (keikogi) from power 1.2, seniors in the same, Kurogane in dō-maru | 23.00 ± 0.44 | 22.40 ± 0.55 |
| **the same, and the duelist in dō-maru from power 1.8, Kurogane in ō-yoroi** | 22.40 ± 0.25 | 22.40 ± 0.21 |
| the jackets' row, and seniors in dō-maru from power 3.0: the night's fourth bout, and a wanted senior | 16.03 ± 0.70 | 26.77 ± 0.97 |
| duelist in a jacket, seniors and Kurogane in dō-maru | 12.37 ± 0.77 | 29.07 ± 0.32 |

**Without the swing prices**, J6's ordinary bed with a flat 14 (22.03 ± 0.47 nights, 24.63 ± 0.29 closed) reads, in brackets the seeds:

| Who wears what | nights % | closed % |
| --- | --- | --- |
| the jackets' row | 16.05 ± 1.15 (2) | 28.50 ± 1.10 (2) |
| **set B's row** | 15.67 ± 0.50 (3) | 28.83 ± 0.69 (3) |
| the last row | 10.10 ± 0.50 (2) | 33.05 ± 0.35 (2) |

On J6 alone there is no room for it: whoever adds armour has to give the difficulty back somewhere else, and that was not measured.

Power 1.2 is about day 34 of the curve and 1.8 about day 99, so on the board the entry is gradual. A wanted man is spawned at 1.8 times the day's power (`Bounty.cs`), so a wanted duelist can be in dō-maru much earlier, and that is also why the 3.0 row closes more dojos: seniors never reach 3.0 on the board. **The case for ō-yoroi on Kurogane:** he is one man in the last bout, he heads the school that lives on everybody's fees, and it costs nothing
readable against the row above. The seniors decide the number, because they are four bouts out of five.

**The weak spot of the fiction:** a school's senior in a padded jacket is worse dressed than a wandering duelist. The scouting line could say why at the last night, which is fought "under an agreed form"; on the road it stays odd. Seniors in dō-maru
on the road and jackets at the night was not read.

**What it does for blunt weapons, hooks and poison at the counter's price was not run.** The duels above, enemy in ō-yoroi, are the nearest reading, and they overstate it: in set B only Kurogane wears that much.

**In the scouting text.** The board already prints the kind and the count. `kit.patch` adds what he wears to the same line, in the core and in `Words.Sighting`: "2 Duelists in dō-maru and Collector", "Senior Student in a padded jacket". It compiles and was not looked at on a screen.

## How it was run

- **Host:** `src/KitHost` in `kit.patch`, as in the first round. New switches in `Kit.cs`: `KIT_SWING`, `KIT_STEEL`, `KIT_PACE` (a weapon's stamina, damage and seconds, by name), `KIT_TWOHAND_PRICE`, `KIT_WEAR` (who wears what from which power).
- **Control:** with no switch set the new host prints the first round's control, ordinary bed, seed 1, figure for figure; checked again on the last build. The "today" and "J6" readings are the first round's reports, except today's apprentice and legend and the J6 duels against a two-hander on two more seeds.
- **Seeds and beds** are the first round's. A bed's name with `.apprentice` or `.legend` is that tier.
- The machine was shared and short of memory, so the later runs went one at a time.

```
git clone <repo> copy && cd copy && git checkout cead1d6 && git apply <this folder>/kit.patch
dotnet build src/KitHost -c Release -o ../host
bash run-kit-2.sh ../host/Domina.Game.exe out      # every arm; finished reports are kept
python -X utf8 summarise.py raw.tar.xz season      # or: duel won
```

One season of D and one of B by hand, with PLAIN as in the first round's `run-kit.sh`:

```
KIT_PLATE=12,7,5 Domina.Game.exe $PLAIN --seed 1 --catch-stamina 8 --disarm-chance 0.08 --power-per-day 0.0088 --final-powers 2.22,2.47,2.72,2.96,3.46
KIT_PLATE=12,7,5 KIT_SWING=Nodachi:22,Tetsubo:20,Yari:16,Katana:12,Jitte:12,Sai:12,Tanto:12,Poisoned_tanto:12 \
KIT_WEAR=Duelist:light:1.2,Duelist:medium:1.8,Senior_Student:light:0,Kurogane:heavy:0 \
  Domina.Game.exe $PLAIN --seed 1 --catch-stamina 8 --disarm-chance 0.08
```

## Files

`run-kit-2.sh` every arm · `summarise.py` the tables · `kit.patch` the copy's changes and the host · `raw.tar.xz` the reports. In them `A<v>` is J6 with that `PowerPerDay`, `N<v>` J6 with the night's powers scaled (`N0.95` is set C), `D` set D,
`T`, `H`, `L`, `P2`, `D30` and `I19` the two-hander sweep, `S` the chosen swing prices, `SW<n>` and `B<v>` those with armour, `W<n>` and `X6` armour with J6's flat 14.

## Not measured

The machine was short of disk and memory, so the list was cut to what the decision needs. Not run:

- Set B at the counter's price: `buy-nodachi`, `buy-tetsubo`, `buy-katana`, `rich-armed`, `dok`, `dok-armed`, `smith-forge`, three seeds each. So what enemy armour does to blunt weapons, the hooks and the poisoned knife in a season is **not known**.
- The new swing prices without armour: `S.smith-forge`, `S.rich`, `S.rich-armed`, three seeds each, and `S.buy-katana` seed 200001.
- J6's three numbers put back one at a time under those prices (five season arms, 24 duels). There is no evidence here to change them.
- Set C beyond its three ordinary and three rich seeds, and J6's own apprentice and legend.
- A two-hander for everybody under set D. The nodachi's lead was read under J6, and D does nothing about it: **the two-hander problem stays open.**

Outside this round's reach:

- Charms one at a time, fields on the board, and any player's hands: every figure is the simulator's policy.
- Nothing of this round was run inside Godot. The first round checked the console host against it, figure for figure, on one season.

## Every set on the same beds, and the recommendation

1,600 dojos x 180 days a seed, mean ± one standard error, **in brackets how many seeds**. All four sets start from J6. A: `PowerPerDay` 0.0084. B: enemy armour and new swing prices, 0.0092. C: `FinalRoundPowers` x0.95, 0.0092. D: x0.95 and 0.0088.

| | today | A | B | C | **D** |
| --- | --- | --- | --- | --- | --- |
| **ordinary: nights %** | 27.55 ± 0.47 (6) | 25.03 ± 0.43 (6) | 22.43 ± 0.17 (6) | 25.63 ± 0.92 (3) | 26.65 ± 0.18 (6) |
| **closed %** | 23.28 ± 0.19 (6) | 21.22 ± 0.44 (6) | 22.50 ± 0.42 (6) | 24.77 ± 0.39 (3) | 22.75 ± 0.32 (6) |
| net gold a fight | 47.92 ± 0.39 (6) | 47.18 ± 0.19 (6) | 45.95 ± 0.26 (6) | 46.03 ± 0.56 (3) | 46.43 ± 0.15 (6) |
| deaths a warrior-fight % | 3.52 ± 0.04 (6) | 3.30 ± 0.03 (6) | 3.68 ± 0.03 (6) | 3.63 ± 0.07 (3) | 3.48 ± 0.02 (6) |
| rich: nights % (locked 28.0) | 29.47 ± 0.43 (6) | 27.92 ± 0.26 (6) | 27.17 ± 0.26 (6) | 27.97 ± 0.45 (3) | 29.13 ± 0.63 (3) |
| closed % (locked 22.1) | 22.75 ± 0.37 (6) | 19.73 ± 0.21 (6) | 20.02 ± 0.42 (6) | 22.40 ± 0.53 (3) | 21.87 ± 0.61 (3) |
| rich, apprentice: nights % (37.1) | 37.93 ± 0.34 (3) | 33.20 ± 0.55 (6) | 35.40 ± 0.49 (6) | not run | 38.87 ± 1.08 (3) |
| closed % (14.8) | 15.63 ± 0.23 (3) | 14.10 ± 0.33 (6) | 13.40 ± 0.37 (6) | not run | 15.07 ± 0.57 (3) |
| rich, legend: nights % (16.6) | 16.77 ± 0.49 (3) | 17.58 ± 0.35 (6) | 15.37 ± 0.40 (6) | not run | 16.73 ± 0.33 (3) |
| closed % (29.3) | 30.63 ± 0.52 (3) | 27.13 ± 0.29 (6) | 29.53 ± 0.82 (6) | not run | 30.00 ± 0.78 (3) |

**Recommendation: set D.** It is the only set that has the ordinary bed near today's on both numbers, and on the rich bed all three tiers sit within a point of today's. Seed by seed against today:

| set D less today | nights | closed |
| --- | --- | --- |
| ordinary, six seeds | −0.90 ± 0.47 | −0.53 ± 0.33 |
| rich, three | −0.37 ± 0.17 | −0.47 ± 0.66 |
| rich, apprentice, three | +0.93 ± 0.81 | −0.57 ± 0.34 |
| rich, legend, three | −0.03 ± 0.52 | −0.63 ± 1.06 |

Only the rich master's nights pass two standard errors, by a third of a point on three seeds, and the ordinary bed's come close: D is probably up to a point harder at the last night than today. The price shows in gold: −1.48 ± 0.41 a fight on the ordinary bed.

- **To take it:** `PowerPerDay` 0.0088 and `FinalRoundPowers` 2.22 / 2.47 / 2.72 / 2.96 / 3.46, with J6. The second is locked in the GDD, so the GDD changes first.
- **Leave enemy armour and the swing prices out for now.** Armour needs its own way of giving the difficulty back; the swing prices need one that does not carry the jitte past the two-hander.
- **Still open:** the nodachi for everybody.
