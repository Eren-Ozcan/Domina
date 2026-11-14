# Phase C — where a campaign's time goes on the engine, read 2026-12-10

Taken after slice 2, before slice 3. `Battle.cs` may be deleted only once a campaign seed on the engine bed
costs **at most twice** the core's (docs/PLAN-ENGINE-RESOLUTION.md, section 5, the user's call of
2026-12-09). No slice has been read against that gate yet, and the decisions still to move will add engine
queries. This record asks whether the gate can be reached at all, and where the time goes.

## Verdict

**The gate cannot be reached while a man's every step is a motion test on Godot's physics server.** One
campaign seed costs **5.4-6.0 times** the core's today. Three quarters of the engine fight's time is the
space carrying out steps. Getting under twice the core would need that cost cut about six times, before
any later slice adds its queries. Fewer motion tests cannot do that. The cut would have to come from taking
the step off the server.

## The reading

One seed of the rich master campaign (`--seed 1`, the parity bed's command line). Each run was alone on the
machine, on assemblies built with `--no-incremental` (`raw/timing.txt`):

| | Run 1 | Run 2 |
|---|---|---|
| Core (`--fighter core`) | 16.6 s | 17.2 s |
| Engine fight (`--fighter engine`) | 99.3 s | 92.5 s |
| Ratio | 6.0 | 5.4 |

The engine fight makes 807.3 engine calls a fight: set-up 25.9, motion 677.1, hand-over 104.3, queries 0.
It runs 140.4 motion tests a fight over 162,831 fights. The machine was quieter than in slice 1's reading,
but a game client was running.

## The profile

The bed's `--profile` now works under `--sim` as well. It times each fight at the sim's door, and inside the
engine's space it times the set-up (`reset`), the steps (`move`), the motion test alone (`test`) and the
hand-over (`handover`). Two profiled runs were taken. The machine got busier during the second
(`raw/profile-*`), so the wall clocks are high, but the shares hold:

| Where the time goes | Core | Engine fight, run 1 | Engine fight, run 2 |
|---|---|---|---|
| Wall clock | 21.5 s | 161.9 s | 264.5 s |
| Outside the fights (days, market, roster) | 8.6 s | 18.8 s | 49.8 s |
| The fights | 12.9 s (79 µs a fight) | 143.1 s (879 µs) | 214.8 s (1,319 µs) |
| … of which the space's set-up (`reset`) | — | 6.2 s | 19.9 s |
| … of which the steps (`move`) | — | 120.2 s (74% of the wall clock) | 169.5 s (64%) |
| … … motion tests | — | not split | 113.4 s, 4.96 µs a test |
| … … hand-overs | — | not split | 45.5 s, 2.68 µs each |

Outside its space, the engine fight's own logic costs about what `Battle`'s does (run 1: 143.1 − 6.2 −
120.2 ≈ 17 s against the core's 12.9 s). The resolver is not the cost; the server's steps are.

**What twice the core leaves.** On the quiet timing, twice the core is about 34 s. The core spends about 9 s
outside the fights and about 13 s on the fights' logic. That leaves about 12 s for all the engine's work over
162,831 fights: **about 75 µs a fight**. Today the space costs about 430 µs a fight (92 s, less about 9 s
outside the fights and about 13 s of logic). The gap is about six times, and it comes before blocking,
striking and charging add their queries.

**Why fewer motion tests do not close it.** The call counts give about 58 tests a fight that actually hit a
body and slide; under Contact, a step clear of everyone is already settled without the server. Even a test
that always knew in advance which steps meet a body would keep those 58 tests and their hand-overs, so it
would cut the step's cost about two times, not six.

## Two dead ends checked on the way

- **The editor's Debug `GodotSharp`.** The bed loads the editor's Debug interop assembly. A copy of the
  editor with the Release `GodotSharp` in its place ran the demo 3v3 in 4.6 / 5.5 s against 4.1 / 7.0 s on a
  noisy machine, with the same digest. That is no measurable difference.
- **A release export of the bed.** Exported with the release template (outside the repo, in a scratch copy),
  it ran the demo 3v3 in 9.2-9.9 s against the editor's 4.0-4.3 s. But it ran on .NET 8 with `Domina.Core`
  and `Domina.Sim` unoptimised, so it is not a fair reading, and making it one would mean another build
  configuration. It was left there.

## What could reach the gate

1. **The step on the C# slide, the server for what only it answers.** `SlideArenaSpace` is the core's
   default ground. It is the same rule the server carries out (Open Decision #25), and the parity record
   (docs/engine-bed/2026-10-phase-b-parity/) shows it gives the same numbers on every bed. The engine fight
   would take its steps through it and keep Godot for the queries the later slices need: the blade's shape
   against the body (Phase A: 0.21 µs a `Shape2D.Collide`), threat range, and the weapon on the ground.
   Measured cost: about the core's, plus those queries. What it gives up is the plan's "the fight stops being
   simulated twice" for movement. The picture would still draw the positions the fight decided, but the
   server would not be what decides where a man stands.
2. **Keep the server's steps and change the gate.** A campaign seed at about 6 times the core's means
   every campaign sweep on the engine takes about 6 times as long as on the core. The gate is the user's call to move.
3. **Keep the server's steps and cut their cost.** Fewer motion tests, a cheaper hand-over (no `Variant` a
   body), pooled spaces. This is worth about two times at most, as read above, so on its own it does not
   reach the gate.

## Re-running it

```bash
G=tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe
dotnet build src/Game/Domina.Game.csproj -c Debug -p:Optimize=true --no-incremental
RICH="--mode campaign --days 180 --campaigns 1600 --accept-ratio 2.0 --offers on --market on --school on \
  --paths on --staff on --bounty on --province on --smith-upgrades on --standing on --charms on \
  --thrown-fit everyone --retire maimed --class-fit torite --train-classes on --difficulty master --seed 1"
for f in core engine; do
  "$G" --headless --path src/Game res://Bed/engine_bed.tscn -- --fighter $f [--profile] --sim $RICH
done
```

The profile's timers sit inside the steps, so a profiled run is slower than an unprofiled one, and only its
shares are read. The engine's report is the same with the profile on or off (checked on run 1, apart from the
wall-clock line).

## The decision, and the reading after it (2026-12-10)

The user took option 1. `EngineFight` takes its steps on `SlideArenaSpace` (`EngineGround.Slide`, the
default); `--ground server` puts it back on the server for measuring. Read the same day, alone on the machine,
assemblies built with `--no-incremental -p:Optimize=true`:

| | Run 1 | Run 2 |
|---|---|---|
| Core (`--fighter core`) | 19.7 s | 22.7 s |
| Engine fight on the slide (`--fighter engine`) | 19.8 s | 21.7 s |
| Ratio | 1.0 | 1.0 |

The two reports are identical line for line apart from the wall clock, and the engine's run twice gives the
same report. On the demo 3v3 the engine's fight on the slide gives the core's fingerprints for 10,000 of
10,000 seeds. **The gate passes.** The machine was slower than on the first reading (the core's 16.6 / 17.2 s
then), which is why both columns moved.

