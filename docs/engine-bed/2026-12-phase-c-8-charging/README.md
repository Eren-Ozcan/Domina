# Phase C, slice 8 — charging moves onto the man, read 2026-12-22

The eighth decision out of the resolver's loop (the order is in `../2026-12-phase-c-start/`). A charge
(docs/GDD.md §4, §5) is the answer to distance of the man who cannot hit from afar: when room to gather has just
opened in front of him — no enemy on foot can reach him inside the windup — he rolls once, on a chance drawn
from Aggression and the class's and the side's appetites, and if the die holds he commits to his target. He
gathers (a blow that lands scatters the windup), runs at 1.6 times his walk, and every enemy whose reach he runs
into gets one free hit a charge, the target only on a rare counter die, which kills the momentum. A run that
does not arrive in time is wasted; one that arrives catches its momentum at the run's speed, and his first
strike spends it, landed or not, never against a man pulling out. The rules, the state and the counts now live
on the engine's man; the room to gather, the reach and the run on the slide stay the fight's.

## Verdict

**The slice passes both gates and changes nothing measurable: the engine's fight gives every report of the
parity bed back line for line the same as the core on the same bed.**

- **Identity, the engine's fight against the core (`--fighter core`):** **104 of 104** reports identical but
  for the wall clock — the 68 duel reports and the 36 campaign reports. Charging is read in every line of every
  report: the charges a fight (0.41 in the `duel` with 96.1% arriving and 0.97 free hits a charge, 1.25 in the
  demo 3v3 with 84.3% arriving, 0.64 free hits a charge and 10.9% scattered in the windup), and through the
  charge's momentum every damage, death and limb line after it. The charge die and the counter die are rolled
  where and in the order the core rolls them, so a single die out of place would have moved every later line.
  The space fighter was not run (`SPACE=no`), as in slices 3-7: section 2b of `compare.py` reads "not run" and
  the core takes its place.
- **Parity, against the slide baseline (`../../baselines/2026-10-slide/`):** every duel line at z 0.0 and
  **36 of 36 campaign figures inside their band**. The determinism check is identical 69 of 69. The full
  reading is `compare.txt`; its sections 1-4 are slice 7's word for word.
- **Speed, the demo 3v3, 10,000 fights, one run at a time (`raw/speed/`):**

  | The engine's fight (slide) | `--fighter core` | Engine's fight on the server | `--fighter space` | Frame lane, 256 slots |
  |---|---|---|---|---|
  | **2.21 / 1.83 / 1.64 s** | 1.79 s | 4.35 s | 4.42 s | 5.58 s |

  Far under the gate of 10 s. On the slide the fight still makes no engine call; on the server it is the
  starting line's 475.4 a fight, kind for kind, with **0.0 queries**. The machine was more loaded than for slice
  7 (the core read 1.79 s against 1.49 s then); the first engine run is the session's warm-up, as before.
- **Fingerprints:** two runs identical 10,000/10,000; against the core 10,000/10,000 (digest
  `f51f3eda0b8a05bc`, slices 3-7's); on the server against `--fighter space` 10,000/10,000 (`23fdb732949477e3`);
  the manual lane against the frame lane 10,000/10,000.

**The wall clocks of the parity bed, and why they are not this slice's cost.** Side by side the bed reads the
duel beds at **385 s against the core's 407 s** and the campaign beds at **1,714 s against 1,116 s**. The
campaign figure is the machine's, not the slice's: the core's 36 campaigns ran first and alone, 26-35 s each in a
tight band; the engine's ran after them, overlapping the duel jobs, and spread over 36-68 s. Read one at a time,
alternating, the rich master campaign (seed 1) takes **16.6 / 16.6 s on the engine's fight against 15.7 / 16.3 s
on the core** (`raw/speed/campaign-one-at-a-time.txt`, the reports identical but for the clock) — 2-6% over, the
figure slice 7 read (3-5%). The slice adds one lookup of the man per decision step and per tick of a run; the
demo 3v3 shows no cost from it.

## The room to gather is not the engine's yet

The slice order says of this slice "the room to gather read against every enemy, and the strikes taken on the
run". This slice moves the charge's rules and its state the way slices 1-7 did and leaves the geometric reads
where they were, as C# on the slide's positions:

- **The room to gather** (`EngineFight.HasRoomToGather`: every active enemy not pulling out, his distance less
  his reach, over his walk, against the windup) — the man is handed the answer (`Charging.SeeOpening`) and keeps
  only whether the opening is new.
- **The reach** a charge arrives in and the reach of the men he runs past (`InReach`), and the run itself (the
  step on the slide at the run's speed, which the man prices: `Charging.SpeedMultiplier`).

So the engine's fight could still be read against the core fight for fight. Making the room to gather a query
(counted under "query") is still open, beside slice 4's threat range, slice 5's flank, slice 6's ground and
slice 7's reach and hit location; it will be read against the baseline's noise rather than line for line, and
its engine calls against the speed gate.

## The calibration line, and why it is not this slice

Unchanged from slices 3-7: section 1 of `compare.txt` reads the core inside the bed against the baseline **68 of
104** — every duel report the baseline's, every campaign report not, because of the two dojo-layer fixes of
2026-12-10 (`efb3949`, `5f63495`; see `../../AUDIT-2026-12-10.md`). All 36 campaign figures stay inside the
baseline's noise. This slice does not touch the core; the engine's campaigns are the core's of today, line for
line.

**Open:** the slide baseline's campaign reports want re-reading on today's core, so the calibration line reads
104 of 104 again. That is a baseline refresh, not a slice, and it is left for the user's call.

## What was built

- **`Charging`** (`src/Game/Combat/`) — the charge on the man who runs it. `SeeOpening` (was
  `Combatant.SawChargeOpening`: the decision step hands in the room to gather and gets back whether the opening
  has just appeared), `Chance` and `Launches` (the die: Aggression between `ChargeChanceAtZeroAggression` and
  `ChargeChanceAtMaxAggression`, times the class's appetite and the side's, clamped to 0-1; rolled only at a new
  opening, never under a flee order nor at a man pulling out — the order the core short-circuits it in),
  `Begin` (the last charge cleared, the opening spent, the target committed to, the start counted with its
  moment), `WindupSeconds`, `Break` (a blow scattered the windup), `PassesBy` and `IsTarget` and `Countered`
  (the once-a-charge free hit of each man run past, and the target's counter die), `OweHit`, `LoseMomentum`,
  `Arrive` (the run's clock and the free hits reset, the momentum caught at the run's speed unless the counter
  broke it, the arrival counted), `RunsOut` (the run's clock against `ChargeMaxSeconds`), `SpendMomentum` (the
  arrival blow's multiplier, spent even on a miss, never against a man pulling out), `SpeedMultiplier` and
  `Clear`. The state was `Combatant.ChargeTarget`, `ChargeSeconds`, `ChargeOpportunists`,
  `ChargeMomentumBroken`, `ChargeBonusPending`, `ChargeImpactSpeed`; the counts `ChargesStarted`,
  `ChargesConnected`, `ChargeOpportunitiesTaken`, `ChargesBroken`, `ChargeStartSecondsSum`,
  `LastChargeStartSeconds`.
- **`Fighter.Charging`** — on the man, beside his nerve, his armour, his poison, his guard, his dodge, his
  catching, his grip, his strikes and his throws.
- **`EngineFight`** — every reading goes through the man: the decision step's opening and die, the start, the
  windup's launch and its scattering, the run's free hits, counter die, arrival and clock, the miss, the
  retreat that cuts a charge short, the strike's momentum, the caught man's lost charge (slice 6's hand-over),
  the target's counter-hit that breaks the momentum, the stunned man's lost charge, the run's speed and the
  summary's counts. What stays the fight's: the room to gather and the reach (above), the states of the
  fighter's one machine (`ChargeWindup`, `Charging`; the shared machine stays where it is, as in slice 4), the
  turning toward the target, the target looked up by id among the battle's men, the events, and the order the
  dice are rolled in.

**A count kept as the resolver keeps it:** `ChargeOpportunitiesTaken` rises for every free hit a man owes, on
his runs and on his way out (`BeginRetreat`) alike, because `Battle` counts it so; `Charging.OweHit` is called
from both places and the report's "free hits/charge" reads the same. Whether the retreat's free hits belong in
the charge's count is a question for the core and is not changed here.

`Combatant`'s charge state, `ClearCharge`, `ConsumeChargeBonus` and the six counts are left in the core for
`Battle`, the reference resolver; the engine's fight no longer reads them.

## Re-running it

```bash
SPACE=no docs/engine-bed/phase-c/run-phase-c.sh \
  tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe <out-folder>   # PARALLEL=12
python docs/engine-bed/phase-c/compare.py docs/baselines/2026-10-slide <out-folder>
```

The identity line is read by diffing `core/` against `engine/` report for report with the `Wall clock` line
left out. `raw/` keeps the engine's fight's reports (`engine/`), each run's closing lines (`bed-*.txt`), the
speed reading and the one-at-a-time campaign reading. The core's reports are the engine's line for line, so they
are not kept.

## Next

Slice 9, target selection — every other decision reads it, so it moves last. The geometric reads left on the
fight — slice 4's threat range, slice 5's flank, slice 6's ground, slice 7's reach and hit location, and this
slice's room to gather — are still to be handed to the engine as queries.
