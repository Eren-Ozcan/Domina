# Domina *(working title)*

A samurai-themed **dojo management + fully automatic combat** game.
Godot 4 · Steam · Twitch/Kick chat integration.

You are the sensei of a dojo. You train warriors and send them on expeditions that
advance phase by phase. You cannot intervene in a fight — the single exception is
the decision to **pull** a warrior out of the arena. Death is permanent; those who
come back from the brink can lose limbs and keep fighting maimed.

![The yard of the dojo at night with warriors in training](docs/readme/yard.jpg)

| | | |
|---|---|---|
| ![A fight by torchlight; the only order is to pull the party out](docs/readme/fight.jpg) | ![The board with work, a contract and rival parties](docs/readme/board.jpg) | ![The map of the province](docs/readme/province.jpg) |

If you are streaming, chat decides your warriors' names, judges fights as
**Bushi/Ronin** (which affects the bounty economy), and gets a say in the
**seppuku** vote for a warrior who falls dishonourably. If you are not streaming,
an AI crowd runs the same systems — single-player mode is mechanically equivalent.

## Documents

| File | Content |
|---|---|
| [`docs/GDD.md`](docs/GDD.md) | Design decisions + open decisions table |
| [`docs/ROADMAP.md`](docs/ROADMAP.md) | Phase 0-9 development plan |
| [`docs/PROGRESS.md`](docs/PROGRESS.md) | Snapshot of where things stand |
| [`CLAUDE.md`](CLAUDE.md) | Repo rules, architecture constraint, store-asset policy |

## Status

**In development, no release yet.** The simulation core, the dojo, the expeditions, the rival
schools and the AI crowd are done, and every fight a player meets runs on the engine with
drawn characters and sounds. Twitch chat is wired in and off by default; it has not been tried
on a live channel yet, and Kick has not been started. Balance numbers are candidates until a
playtest. The phase table is in [`docs/PROGRESS.md`](docs/PROGRESS.md).

## Development

The Godot executable is not kept in the repo; it is downloaded into `tools/`
(`tools/` is gitignored).

```
src/     simulation core, presentation logic, chat adapters, batch simulation, Godot project
tests/   tests (run without opening the engine)
docs/    design and plan
tools/   Godot binary (gitignored)
```

The only project that depends on Godot is `src/Game`. Decisions about how a fight
looks on screen (who stands where, which event produces which reaction, what a key
says) live engine-free in `src/Domina.Presentation` and their tests run without
opening the engine; `src/Game` only applies the result to nodes.

### Batch simulation

The balance-work tool: it runs tens of thousands of fights without opening Godot and
reports death, maiming and win rates.

```bash
dotnet run --project src/Domina.Sim -c Release -- --help
dotnet run --project src/Domina.Sim -c Release -- --scenario 3v3 --battles 10000 --policy below:0.3 --out result.csv
```

`--policy` stands in for the player's "pull" key; the difference between `never` and
`below:0.3` is the only way to measure the balance of the limb-loss mechanic (limb
loss only happens in fights where you intervene in time).

### The engine bed

The fight runs in Godot (`docs/PLAN-ENGINE-RESOLUTION.md`); the bed is where it is measured,
headless:

```bash
dotnet build src/Game/Domina.Game.csproj -c Debug -p:Optimize=true
tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe --headless \
  --path src/Game res://Bed/engine_bed.tscn -- --fights 10000 --digest run.txt
```

`--fighter core` runs the engine-free resolver inside Godot, `--fighter engine` runs the same resolver
with its movement on Godot's physics server, `--lane frame` lets the engine's physics loop step the
fights (it needs Godot's `--fixed-fps 20` before the `--`), `--profile` splits the time. Two runs are the
same only if their `--digest` files are. `--sim` hands the rest of the line to `Domina.Sim` and fights
its measurement with the chosen resolver — the parity bed, which reads the engine against the baseline:

```bash
tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe --headless \
  --path src/Game res://Bed/engine_bed.tscn -- --fighter engine --report "$PWD/out.txt" \
  --sim --scenario ambush --battles 20000
```

`--report` wants an absolute path: Godot's `--path` moves the working directory into the project.

The readings and their scripts are in `docs/engine-bed/`.

### Running the game

```bash
dotnet build src/Game/Domina.Game.csproj
tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64.exe --path src/Game -- --seed 81
```

`--speed 4` speeds the fight up (useful while looking at balance), and
`--headless --quit-after 900` gives the result on a single line. Without `--seed` the
default fight opens. When batch simulation reports an interesting fight ("the warrior
loses an arm on seed 52"), that exact fight can be watched here — this is what
determinism buys in practice.
