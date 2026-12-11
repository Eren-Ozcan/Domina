# The five field features as rules of the engine's fight, read 2026-12-23

`../../GDD.md`, section 4, "Field features": fog, mud, narrow bridge, night, tate. They "enter the resolver as
multipliers, they do not open a separate rule set". They are built in the engine's fight only
(`src/Game/Combat/`), each is tested and measured, and **no contract, encounter or night deals one out yet**. The
frozen `Battle.cs` refuses every field but the open one.

## Verdict

**Four of the five do what the GDD promises at the numbers below. The bridge does too for the man alone against
three, but it also makes a fight of equal numbers a nervous one, and that is a decision for the user.**

- **The open field is the fight it was.** 10,000 demo fights: `--fixes all` digest `b94cacd48b3cc1fd`,
  `--fixes none` and `--fighter core` `f51f3eda0b8a05bc`, all three as before the change.
- **Speed**, 10,000 demo fights, gate 10 s: open 1.6-3.5 s, bridge 5.7-6.3 s (its fights last longer; 3.4 s when the machine was quieter), the rest
  1.8-3.6 s. Other work was running on the machine.

| Field | Promise | Read | Kept? | Recommended |
|---|---|---|---|---|
| Fog | targets and sight degrade, throws lose value | yumi −6.79 ± 0.40, shuriken −2.43 ± 0.43, katana, nodachi and yari 0.00 | yes; the targeting half is small | `FogSight` **0.5** |
| Mud | speed and charge drop, heavy kit pays twice | heavy −5.39 ± 0.36, light −0.69 ± 0.47; charges halved | yes | `MudSpeed` **0.75**, `MudArmorPenaltyAtFullWeight` **0.6**, `MudCharge` **0.5** |
| Bridge | no encirclement, a numerical advantage melts | ambush (1v3) 8.49 > **14.47** (+5.99 ± 0.31); without panic 35.73 > **64.91** | yes, held down by panic | `BridgeWidth` **30** |
| Night | accuracy drops, the surprise first blow is heavier | hits a swing 64 > 55%, victory −6.29 ± 0.43 (katana); both halves show alone | yes | `NightAccuracy` **0.6**, `NightFirstBlow` **1.5** |
| Tate | the man behind it is safe from throws | yumi −7.62 ± 0.38, shuriken −1.36 ± 0.31, every melee bed 0.00 | yes | `TateWidth` **300**, `TateCover` **240**, `TateProtection` **1** |

Victory in points, 20,000 fights a report, seed 1, policy `never`, the same seeds on both fields; ± is one standard
error of the paired difference. The recommended numbers are the ones in `CombatTuning`; they are candidates.

## The scenarios side by side

Victory %, open field first, then the change on each field. All of it, with deaths, escapes, charges and length, is
in `compare.txt`.

| Bed | Open | Fog | Mud | Bridge | Night | Tate |
|---|---|---|---|---|---|---|
| Demo 3v3 (the arena's roster) | 68.38 | +0.02 | −9.09 | **−10.69** | −2.30 | 0.00 |
| 3v3 | 66.31 | +3.82 | −10.13 | +2.15 | −3.78 | +1.41 |
| Ambush, 1v3 | 8.49 | +1.66 | −5.93 | **+5.99** | +5.78 | +0.04 |
| Patrol | 98.46 | −0.03 | −2.79 | −1.70 | −0.69 | 0.00 |
| Duel | 61.15 | 0.00 | −0.70 | 0.00 | +6.55 | 0.00 |
| Katana | 72.48 | 0.00 | −7.58 | 0.00 | −6.29 | 0.00 |
| Katana, light / heavy armour | 55.70 / 85.44 | 0.00 / 0.00 | −0.69 / −5.39 | - | −1.75 / −5.76 | 0.00 / 0.00 |
| Nodachi (`blade`) | 93.00 | 0.00 | −2.82 | 0.00 | −3.10 | 0.00 |
| Yari (`spear-armored`) | 45.05 | 0.00 | +2.21 | +0.01 | −1.77 | 0.00 |
| Yumi | 82.03 | −6.79 | −1.89 | 0.00 | −10.79 | −7.62 |
| Shuriken (`thrown`) | 74.72 | −2.43 | −5.27 | 0.00 | −12.66 | −1.36 |
| Shuriken, kyudo (`thrown-kyudo`) | 75.78 | −3.06 | −5.42 | 0.00 | −13.36 | −1.59 |

- **There is no reverse ambush (three against one) among the scenarios**, so that half was not measured.
- In 3v3 and the ambush it is the enemy who throws, so fog and the shield help the player there. In 3v3 fog is worth
  about the same at every value tried (+2.98 to +3.89).
- The demo has no thrower: the shield changes none of its fights, and what fog changes there is target choice alone.

## The rules as built

`FieldFeature` (`src/Domina.Core/Combat/FieldFeature.cs`) travels in `BattleSetup.Field`; the numbers are in
`CombatTuning`, "Field features"; `FieldRules` (`src/Game/Combat/FieldRules.cs`) turns the two into the factors the
men's classes and the fight read. On the open field every factor is the one that changes nothing.

- **Fog.** One factor on sight: the window in which a wound or a bare region is noticed (`Targeting`), and the range
  of a throw (`Throwing.RangeOf`), so a throw starts later and falls off sooner.
- **Mud.** A factor on every man's walk; on top, armour weight costs the walk *and* the attack cycle; a factor on the
  chance of a charge. The charge that does start is weaker by itself, because its force is read off the walk.
- **Bridge.** The slide ground's edges are drawn in (`IArenaSpace.Narrow`), so the men's bodies do the rest. The
  sides start in file. A man behind a comrade does not charge, and a weapon nobody can walk to is not looked for.
- **Night.** A factor on Accuracy wherever it is read (blows, throws, catching), and a factor on the first melee blow
  to land on each man.
- **Tate.** One shield in the middle of the arena. A throw that crosses it at a man close behind it is stopped.

## The sweeps

Victory change in points. The recommended value is in bold.

| Number | Bed | Values |
|---|---|---|
| `FogSight` | yumi | 0.25 −7.93, 0.35 −7.51, **0.5 −6.79**, 0.75 −0.68 |
| | shuriken | 0.25 −2.24, 0.35 −4.27, **0.5 −2.43**, 0.75 −1.17 |
| `MudArmorPenalty...` | heavy | 0 +0.53, 0.2 −1.42, 0.4 −2.08, **0.6 −5.39**, 0.8 −7.47 |
| | light | 0 −0.84, 0.2 −0.84, 0.4 −0.86, **0.6 −0.69**, 0.8 −0.69 |
| `MudSpeed` | heavy / light | 0.6 −5.41 / −0.97, **0.75 −5.39 / −0.69**, 0.9 −5.09 / −0.50 |
| `MudCharge` | heavy / light | 0 −4.55 / −1.47, 0.25 −5.22 / −0.77, **0.5 −5.39 / −0.69**, 1 −5.46 / −0.10 |
| `BridgeWidth` | ambush | 0 +5.96, 20 +6.04, **30 +5.99**, 40 +6.03, 50 +3.09, 60 +1.23, 73 +0.39 |
| | 3v3 | 0 −31.23, 20 −0.23, **30 +2.15**, 40 +0.90, 50 −4.05, 60 −23.95, 73 −19.67 |
| `NightAccuracy` | katana / ambush | 0.4 −7.94 / +4.51, **0.6 −6.29 / +5.78**, 0.8 −4.29 / +7.29, 1 −1.96 / +8.72 |
| `NightFirstBlow` | katana / ambush | 1 −3.88 / −1.15, 1.25 −5.32 / +5.98, **1.5 −6.29 / +5.78**, 2 −9.98 / +36.59 |
| `TateWidth` | yumi / 3v3 | 160 −7.62 / +0.04, 240 −7.62 / +1.41, **300 −7.62 / +1.41**, 420 −7.62 / +1.41 |
| `TateCover` | yumi / shuriken | 80 −4.04 / 0.00, 160 −7.62 / −0.01, **240 −7.62 / −1.36**, 400 −7.62 / −2.83 |
| `TateProtection` | yumi / shuriken | 0.5 −3.94 / −0.39, 0.75 −6.01 / −0.80, **1 −7.62 / −1.36** |

- **Mud was first tried at 0.4** and raised: there heavy lost only 1.2 ± 0.6 more than light, which is no clear
  "punished twice". At 0.6 the gap is 4.7 ± 0.6. Almost all of it is the slower blow; the slower walk of heavy kit
  shows in who gets away (escapes 0.12 > 0.03 a fight, deaths 0.03 > 0.17), not in victories.
- **Medium armour loses more than heavy in the mud** (−7.58 against −5.39). It starts
  from 72% and heavy from 85%, nearer the ceiling; that is the likely reason and was not tested. The yari bed *gains* (+2.21): both men there are armoured,
  and the player gets the better of the slower exchange.
- **`BridgeWidth` is a plateau with an edge.** From 20 to 40 the bridge behaves the same; from 50 two men come near
  enough to strike abreast and the outnumbered man's gain goes. 30 is the middle. At 0 the 3v3 collapses; why was not
  followed up.
- **`NightFirstBlow` has a cliff**: at 2 the lone man fells enemies with one blow and the ambush jumps to 45%.

## Two things the bridge brought up

**Panic still counts heads.** On the player's side a man may break when his side is outnumbered, and on the bridge he
still does, although only one enemy can reach him. That is why the ambush only gains six points, and why escapes rise.
A copy with the panic for numbers switched off on the bridge reads: ambush 8.49 > **46.23**, 3v3 66.31 > **86.72**,
patrol 98.46 > 99.95. The fight as built leaves panic alone, because the GDD does not say otherwise.

**The roster's order decides who stands in front.** The demo sends its recruit first, and it loses ten points on the
bridge with withdrawals up from 9.7 to 39.7%. Over the six orders of the same three men (5,000 fights each,
`raw/bridge-order.txt`) victory runs 58.0-70.1% in the open and **33.9-58.6%** on the bridge. Whether a
screen tells the player so was not looked at.

**A deadlock was found and closed.** With a wider file (40),
two men at the heads of their files, both disarmed, each walked back for the
nearest weapon into his own comrades, and the fight stood still until the 15-minute guard (demo seed 8227). A man now
does not look for a weapon he cannot reach. No fight of the whole matrix stalls.

## Readings chosen where the GDD is silent

1. One field a fight; they are not combined.
2. Fog leaves the judgement of room to charge, blocking and the crowd count alone.
3. Mud's second punishment is walk *and* attack cycle. The evasion loss `COMPARISON-DOMINA.md` mentions is not built.
4. The bridge is fought in file, in roster order. The men behind can still throw, and strike if they reach.
5. The surprise first blow is the first to land on **each** man, melee only; a throw that lands first uses it up.
6. Night's accuracy applies to throws too, so archers lose more than swordsmen at night. The GDD does not say so.
7. There is one shield, 300 wide (a row of pavises more than a single one), in the middle. It covers either side,
   blocks nobody's way, and nobody seeks cover or holds his throw because of it.
8. A throw the shield stops is reported as a miss. The event stream has no word for it, so a screen cannot show it.

## Journal and saves

Nothing was changed. What was found, for the day contracts carry a field:

- A fight's line keeps seed, party, day, the pull-out presses and the resolver. The offer is not kept; it is dealt
  again from the dojo's seed and the day. A field dealt the same way would come back by itself.
- **Two traps.** If the field is drawn from the offers' own random stream, every later enemy roster shifts, so it needs
  its own stream. And a journal from before fields would be dealt a field its fights were not fought on, and would
  read as diverged.
- The safe form is the one the resolver already uses (`FightDetail.Resolver`, `MoveReplay.ResolverArg`): a `field`
  argument on the fight's line, written only when the field is not open, so that old journals stay valid.
- `StallReport` fights again from the setup, so it carries the field already. A journal line fought on the core can
  never carry a field, because the core refuses it. Bounties and the final night were not traced.

## Tests

- `tests/Domina.Game.Tests/FieldFeatureTests.cs`, 26: one deterministic fight or more a rule, each read with the rule
  and without; a field with neutral numbers is the open field event for event; nobody is passed on the bridge.
- `tests/Domina.Core.Tests/FieldFeatureRefusalTests.cs`, 8, and `tests/Domina.Sim.Tests/FieldSwitchTests.cs`, 12:
  the refusals and the switches.
- **Mutations:** each rule was switched off alone in a copy, 17 in all, and every one failed at least one test
  (`raw/mutations.txt`).

## Re-running it

```bash
dotnet test tests/Domina.Game.Tests --filter FullyQualifiedName~FieldFeature
G=tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe
$G --headless --path src/Game res://Bed/engine_bed.tscn -- --fighter engine --field bridge
$G --headless --path src/Game res://Bed/engine_bed.tscn -- --fighter engine --sim --scenario ambush --battles 20000 --field bridge
docs/engine-bed/2026-12-field-features/run-fields.sh $G <out-folder>
python docs/engine-bed/2026-12-field-features/compare-fields.py <out-folder>
```

`compare.txt` is the last script's reading in full; `runs.txt` lists the 192 runs (over 20 minutes on a busy machine). `noarmwalk`, `noarmattack` and
`nonumbers` in it were patched copies and cannot be run from here: the armour's cost taken off the walk, off the
attack cycle, and the panic for numbers taken off the bridge. `raw/`: `speed-and-digests.txt`, `bridge-order.txt`,
`mutations.txt`, and the main reports in `reports/`.

## Still open

- Which jobs carry which field, how often, and the final numbers.
- Whether panic should count heads on a bridge, and who chooses the order of the file.
- The numbers were read on duels. No season was fought with a field, because no contract has one.
