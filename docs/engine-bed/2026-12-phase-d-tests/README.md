# Phase D — the fight's tests on the engine's fight, 2026-12-23

Phase D of `../../PLAN-ENGINE-RESOLUTION.md`, section 4: every test file that builds a `Battle` has its rules pinned on
`EngineFight`, or a reason here why not. No combat code, tuning or baseline was touched.

## Verdict

**The engine's fight passes every rule test `Battle` has, from the same source, with no assertion changed.** So its
coverage of §4, §5 and §7 is what `Battle`'s is, plus the five fixes of `../2026-12-resolver-fixes/`.

**That coverage is thinner than its test names say.** Of 118 rules broken one at a time in the engine's fight, 74 fail
a test of their own, 24 fail only the event-by-event comparison with `Battle`, and 20 fail nothing. The 24 lose their
only guard on the day `Battle.cs` is deleted. Both lists are below.

## How it is built

- `tests/Domina.Game.Tests` compiles the test files of `Domina.Core.Tests` as links. In that project the name `Battle`
  is an alias for `EngineBattle`, a class that only delegates to `EngineFight` with every fix on and the ground its
  runner would choose. The same source therefore runs on both resolvers, and `Domina.Core.Tests` knows nothing of Godot.
- `RunnerUnderTest` (`Domina.Core.Tests`, linked too) is that `Battle` behind `IFightRunner`. `ExpeditionSettleTests`
  and `FinalNightTests` now hand it to `Expedition` and `FinalNight`. Without it they would have fought on the core
  inside the engine's project, and passed.
- `ResolverFixesTests` names the reference in full (`Domina.Core.Combat.Battle`); nothing else in it changed.
- **When `Battle.cs` goes:** the linked fight tests move into `Domina.Game.Tests`, `EngineBattle` and the alias go with
  a rename, and the parity test goes with its reference. **A new test file that builds a `Battle`** is added to the
  links in `Domina.Game.Tests.csproj`; nothing checks that it was.

| Project | Tests before | After |
|---|---|---|
| `Domina.Core.Tests` | 603 | 603 |
| `Domina.Game.Tests` | 14 | 273 (257 linked, 2 new, 14 as before) |
| `Domina.Presentation.Tests` | 236 | 236 |
| `Domina.Sim.Tests` | 80 | 80 |

`Domina.Chat.Tests` was being extended by other work at the same time and is not counted here.

## Rule by rule

The test on `Battle` and the test on `EngineFight` are **the same method in the same file** (`Domina.Core.Tests`, run
again by `Domina.Game.Tests`) unless the last column names another. "Bites" is the mutation reading: **yes**, a test of
the rule fails when the rule is broken in the engine's fight; **parity**, only the comparison with `Battle` fails;
**no**, nothing fails.

| Rule | GDD | Test on both | Bites | On `EngineFight` besides |
|---|---|---|---|---|
| A swing does not start out of reach; reach sets the distance | §4 | `Movement`: `NoOneSwingsFromOutOfReach`, `LongerWeaponsStopFartherAway` | parity | |
| A swing at a man who left reach hits air | §4 | `Movement.ASwingAtAFleeingTargetCanWhiff` | parity | |
| Men do not overlap; the tuning names the ground | §4 | `ArenaSpace` (4 on the fight, 5 on the ground), `Movement.WarriorsKeepTheirPersonalSpace` | yes | `ResolverFixes.TheGroundIsTheTunings` |
| From behind: more accurate, heavier, not evaded, not caught | §4, §7 | none | parity | |
| From behind: not blocked | §5 | none | **no** | |
| Charge: windup, broken by a hit, once an opening, cut by the key, not at a fleer | §4 | `Charge` (17 tests) | yes | |
| Charge: momentum comes from speed and dies on a counter | §4 | `Charge.AFasterWarriorChargesHarder`, `AParriedChargeArrivesWithoutMomentum` | yes | |
| Charge: a man it passes strikes once, for certain | §4 | `Charge.TheChargedTargetOnlySometimesCountersBack` (the target's half) | parity | `ResolverFixes.TheChargeCountLeavesTheRetreatOut` |
| Charge: aggression sets how often; faster than walking | §4 | `Charge.AggressionDecidesHowOftenAWarriorCharges`, `ChargingClosesTheGapFasterThanWalking` | parity | |
| Charge: no momentum against a fleer | §4 | none | **no** | |
| Target: wounded, bare region, crowd, distance | §4 | `TargetSelection` (6) | yes | `ResolverFixes.ADeadComradeCrowdsNobody` (**fix 3**) |
| Target: stickiness, the 200-unit window | §4 | `TargetSelection.AWarriorDoesNotThrashBetweenEqualEnemies`, `ADistantWoundedEnemyIsNotWorthTheWalk` | parity | |
| Kinds' and classes' appetites | §4 | `TargetProfile`, `ClassProfile` | not broken here | |
| Class by implement: poison and throwing shares | §4 | `ClassLayer` | yes | |
| Throwing: ammunition, flight time, before a charge | §4, §5 | `RangedAndFlight` | yes | |
| Throwing: accuracy falls with distance | §4 | none | **no** | |
| Accuracy and strength in a blow | §4 | none | parity | |
| Defence reduces damage | §4 | none | **no** | |
| Key shut until first blood, refusals counted | §5 | `Retreat.TheButtonIsShutUntilTheFirstBloodIsDrawn`, `RefusedPressesAreCountedNotSwallowed` | yes | |
| The whole party obeys, each man in his own time | §5 | `Retreat.TheWholePartyRetreatsTogether`, `OnePressResolvesPerWarriorTiming` | yes | |
| A command given mid-swing runs when the swing ends | §5 | `Retreat.ABufferedCommandRunsAsSoonAsTheAttackFinishes` | parity | |
| Every enemy in reach strikes a man who flees | §5 | `Retreat.RetreatingCostsAFreeSwingToTheOpponent`, `Movement.BeingSurroundedMakesRetreatCostMore` | yes | `ResolverFixes`: no free hit from a stunned or bound man (**fix 2**) |
| A fleer cannot evade, is slower, is chased, leaves by distance | §5 | `Retreat.ARetreatingWarriorCannotDodge`, `RangedAndFlight` | yes | |
| A fleer is easier to hit | §5 | none | parity | |
| The mishap wounds, never kills | §5 | `RangedAndFlight.TheEscapeMishapWoundsButNeverKills` | yes | |
| The presses come back on the result and replay | §5 | `MoveJournal` (core only) | not broken here | `EngineContract.APressIsWrittenDownAndPullsThePartyOutAgain` |
| Block: softens, by the weapon in hand, lets the shock through | §5 | `Block` | yes | |
| Block: takes no limb; no guard after a guard; only against a swing | §5 | `Block.AGuardedBlowCannotTakeALimb`, `AGuardCannotFollowAGuard` | **no** | |
| Panic by will and morale | §5 | `Morale` | yes | |
| A match ends in a yield, the road does not | §5 | `Yield` (5) | yes | `ResolverFixes.AMatchYieldedIsAWithdrawal` (**fix 4**) |
| A tired man strikes worse; a strike costs stamina | §5 | `Stamina.TheBiggerPoolWinsTheLongFight` | yes | |
| Evading and catching take stamina from the pool | §5, §7 | none | parity | |
| Heavy blow threshold; limb by weapon and by the piece struck | §7 | `Dismemberment` | yes | |
| A limb goes once; the key turns death into a limb, if one is left | §7 | `Dismemberment` | yes | |
| Stun: threshold, head, armour's share, freezes, drops the weapon, never a fleer | §7 | `Stun` | yes | |
| Stun: blunt over cutting; a stunned man is not stunned again | §7 | `Stun.BluntStunsFarMoreOftenThanCutting` (first half) | parity | |
| Catch: class, stamina gate, two hands, fists, before evasion | §7 | `WeaponCatch` | yes | |
| Catch: 0.6 s bind | §7 | `WeaponCatch.ABoundAttackerStopsSwinging`, `ABoundWarriorCannotDodge` | yes | `ResolverFixes.ACaughtManStaysBound`, `ACaughtManCannotSlipTheCounter` (**fix 1**) |
| Catch: by the implement, by accuracy, never by a fleer | §7 | `WeaponCatch`: `AWrongImplementCatchesWeaklyButNotNever`, `CatchingScalesWithAccuracyNotEvasion`, `ARetreatingWarriorNeverCatches` | parity | |
| Catch: the hook can lever the weapon out | §7 | `Disarm.ACaughtWeaponCanBeTornLooseInsteadOfBound` | yes | |
| Catch: levered out **instead of** bound | §7 | the same | **no** | |
| Poison: doses stack to the cap, a new one refreshes the time, own cause of death, goes on in a fleer | §7 | `Poison`, `Backstep` | yes | |
| Poison: runs out; tick not reset by a new dose; slows, spoils aim and evasion | §7 | `Poison.PoisonExpiresOnItsOwn`, `TheDoseSlowsTheWarriorCarryingIt` | **no** | |
| Disarm: armour only, by weapon class, falls behind the enemy, who picks up | §7 | `Disarm` | yes | |
| Disarm: not by a projectile; a one-armed man leaves a two-hander | §7 | `Disarm.ProjectilesDisarmNobody` (first half) | **no** | |
| Armour wears by what it stops, breaks, past wear counts | §7 | `ArmorDurability` | yes | |
| A broken piece stops weighing | §7 | `ArmorDurability.AShatteredPieceStopsWeighing` | **no** | |
| Weight slows the sword and not the walk | §7 | `ArmorWeight` | yes | |
| The stall guard, and what the dojo makes of it | §4 | `BattleFlow`, `StallGuardDojo` | yes | |
| Same seed, same fight; the stream and the books agree | §2 | `Determinism`, `BattleFlow`, `ArenaPlayback` (`Domina.Presentation.Tests`) | yes | `EngineContract.TheStreamComesBackOnTheResultOnlyWhenItWasAskedFor` |
| 10,000 fights inside 10 s, small allocation | §2 | `Throughput` | not broken here | |
| The fight's books land in the dojo | — | `DojoAftermath`, `ExpeditionSettle`, `FinalNight` | not broken here | |

## Not linked, and why

| File | Reason |
|---|---|
| `FightRunnerTests` | It pins `CoreFightRunner` against `Battle`. The engine's runner holds a server space and cannot be built without Godot; the bed covers it. The stream promise is pinned again in `EngineContractTests`. |
| `MoveJournalTests` | Its one fight is replayed by `MoveReplay`, which always fights on the core (below). The presses are pinned again in `EngineContractTests`. |

Nothing was retired. Dojo tests that reach a fight only through `Expedition`'s default runner (`Bounty`, `Encounter`,
`OfferBoard`, `Season`) build no `Battle` and stay on the core.

## Findings

1. **No rule test disagreed.** The two failures on the way were `FightRunnerTests`, which compare with the core runner;
   the two resolvers part there by the five fixes.
2. **A replayed pull-out lands one tick late, on both resolvers.** The key falls between two steps, `ScriptedRetreat`
   is asked inside the next. In a 2v2 over 200 seeds, 56 fights ended with other books (health, hits) on `Battle` and
   56 on `EngineFight`; on `Battle`, where it was counted, no outcome changed. The remark on `ScriptedRetreat` promises
   an exact replay. Not fixed: it is behaviour. *(Fixed later the same day: the press now lands between two steps.)*
3. **`MoveReplay` cannot be handed a runner.** It builds `Expedition` and `FinalNight` with the default, so once the
   screens fight on `EngineFight` a journal is replayed on another resolver. 200 first-day fights did not drift, so
   this is read from the code and not shown in a run. *(Closed later the same day: a journal line names its resolver.)*

## Mutation checks

118 changes to `EngineFight` and the men's classes, one at a time, each followed by all of `Domina.Game.Tests` but
`Throughput`. They were made on a scratch copy, so `src/Game/Combat` was never edited; its hashes are the same before
and after. Eight that a rule test caught:

| Broken | Failed |
|---|---|
| The key is open before first blood (`EngineFight`) | `RetreatTests.TheButtonIsShutUntilTheFirstBloodIsDrawn` |
| Only one enemy strikes a fleer (`EngineFight`) | `MovementTests.BeingSurroundedMakesRetreatCostMore` |
| A hit does not break the windup (`EngineFight`) | `ChargeTests.AHitWhileGatheringBreaksTheCharge` |
| The key saves a man with no limb left (`EngineFight`) | `DismembermentTests.InterventionCannotSaveAWarriorWithNoLimbsLeftToLose` |
| The head is no worse for a stun (`Striking`) | `StunTests.AHeadBlowStunsMoreOftenThanATorsoBlow` |
| Two hands do not matter to the hook (`Catching`) | `WeaponCatchTests.TwoHandedWeaponsAreHarderToCatch` |
| The dose has no cap (`Poison`) | `PoisonTests.DosesStackUpToTheCap` |
| Past wear is forgotten (`Armour`) | `ArmorDurabilityTests.WearCarriesOverFromEarlierBattles` |

**Only the parity test failed (24)** — these need a test of their own before `Battle.cs` goes: a swing out of reach; a
swing at a man who left lands; the flank's accuracy, damage, evasion and catch (4); the bonus against a fleer; a
buffered command; a passer-by striking every tick, or not at all; the charge's speed, and aggression in it; stickiness;
the opportunity window; stamina of an evasion and of a catch; the implement and accuracy in a catch; a fleer catching;
strength; accuracy; the weapon class in a stun; a second stun; and free hits costing stamina (C9, a question and not a
break).

**Nothing failed (20).** On `Battle` they are as open: the tests are the same, and three of these were broken there too
(marked *), with 603 of 603 still green.

- A guard raised with no swing coming; a guard after a guard*; a blocked blow taking a limb*; a guard against the flank.
- Defence not reducing damage*; momentum landing on a fleer; the lever stacking on the bind.
- Poison that never runs out, halved damage, the tick reset by a new dose, no slowing of the attack, no loss of aim, no
  loss of evasion.
- Projectiles disarming; a one-armed man taking a two-hander; a broken piece still weighing.
- A throw's distance; a throw at a man who has left (the range check catches most of it); a flee command given while
  stunned, which the idle state then picks up; and throws costing stamina (C9, a question and not a break).

Three carry a test named after them that does not hold them: `AGuardCannotFollowAGuard` asks only that he strikes once
in the fight, `AShatteredPieceStopsWeighing` never reads the weight, and `AGuardedBlowCannotTakeALimb` stays green with
the rule gone. They were left as they are: rewriting them is a change to `Battle`'s tests too.

## The audit's open questions

Which tests would change if C6-C9 (`../../AUDIT-2026-12-10.md`) were decided against today's behaviour. No new test
pins any of them.

| Question | Tests |
|---|---|
| C6, the ō-sode's share of a block | None reads it. `Block.TheWeaponInHandDecidesHowMuchTheGuardHolds` holds the weapon's share, which would stay |
| C7, what a lost limb costs | None holds the size, only the direction: `Dismemberment.EachLostPartWeakensItsOwnStat`, `RangedAndFlight.LosingALegCostsSpeedToo`, `PerLimb`. They would pass either way |
| C8, a limb lost mid-fight | None says it changes nothing. `Dismemberment.AWarriorCanWinTheBattleAfterLosingALimb` lets a man win on after the loss and is the one to look at |
| C9, stamina of free hits and throws | No rule test: with either charged on the engine's fight, only the parity test failed, and only for free hits |

## 2026-12-23, later the same day: every open rule has its own test

The tables above are the first reading and stay as they were. Of the 44 rules it found without a test of their own
(20 that nothing failed for, 24 that only the comparison with `Battle` held), **42 have one now, on both resolvers from
the same source**. The two left out are the two halves of C9, free hits and throws costing no stamina: that is the
user's to decide. Nothing under `src/` was edited.

**Verdict: as far as those 44 go, only C9 is lost with the parity test.** The kinds' and classes' appetites and the
other rows marked "not broken here" were not broken in this round either.

### Coverage and mutations

Each rule was broken again, one at a time, in a scratch copy, in `EngineFight` and in `Battle`, with every test but
`Throughput` run on both. "New" is a new test; "stronger" is a test that already carried the rule's name and now holds
it. All 42 fail a rule test on `EngineFight`; on `Battle` all but one of the 44 mutations do.

| Rule | GDD | Test | | `EngineFight` | `Battle` |
|---|---|---|---|---|---|
| No swing starts out of reach | §4 | `Movement.NoOneSwingsFromOutOfReach` | stronger | fails | fails |
| A swing at a man who left hits air | §4 | `Movement.ASwingAtAFleeingTargetCanWhiff` | stronger | fails | fails |
| From behind: more accurate | §4 | `StrikeRule.ABlowFromBehindLandsWhereOneFromTheFrontMisses` | new | fails | fails |
| From behind: heavier | §4 | `StrikeRule.ABlowFromBehindIsHeavier` | new | fails | fails |
| From behind: not evaded | §4 | `StrikeRule.ABlowFromBehindCannotBeEvaded` | new | fails | fails |
| From behind: not caught | §7 | `StrikeRule.ABlowFromBehindCannotBeCaught` | new | fails | fails |
| From behind: not blocked | §5 | `Block.AGuardFacesOnlyForward` | stronger | fails | fails |
| A fleer is easier to hit | §5 | `StrikeRule.AFleeingManIsEasierToHit` | new | fails | fails |
| Strength | §4 | `StrikeRule.StrengthMakesTheBlowHeavier` | new | fails | fails |
| Accuracy | §4 | `StrikeRule.AccuracyLandsTheBlowAClumsyManMisses` | new | fails | fails |
| Defence reduces damage | §4 | `StrikeRule.DefenceTakesItsShareOfTheBlow` | new | fails | fails |
| A buffered command runs when the swing ends | §5 | `Retreat.ABufferedCommandRunsAsSoonAsTheAttackFinishes` | stronger | fails | fails |
| A command given while stunned runs when the stun ends | §7 | `Stun.AStunDelaysTheRetreatCommandButDoesNotEatIt` | stronger | fails | fails |
| A passer-by strikes, for certain | §4 | `ChargeRule.AManTheChargePassesStrikesExactlyOnce` | new | fails | fails |
| A passer-by strikes only once | §4 | the same | new | fails | fails |
| The charge's speed | §4 | `Charge.ChargingClosesTheGapFasterThanWalking` | stronger | fails | fails |
| Aggression in the charge | §4 | `Charge.AggressionDecidesHowOftenAWarriorCharges` | stronger | fails | fails |
| No momentum against a fleer | §4 | `ChargeRule.AFleeingTargetTakesNoMomentum` | new | fails | fails |
| Stickiness, 80 points | §4 | `TargetSelection.AWarriorDoesNotThrashBetweenEqualEnemies` | stronger | fails | fails |
| The 200-unit window | §4 | `TargetSelection.ADistantWoundedEnemyIsNotWorthTheWalk` | stronger | fails | fails |
| An evasion costs 12 stamina | §5 | `DefenceRule.AnEvasionIsPaidForInStamina` | new | fails | fails |
| A catch costs 16 stamina | §7 | `DefenceRule.ACatchIsPaidForInStamina` | new | fails | fails |
| The implement in a catch | §4, §7 | `WeaponCatch.AWrongImplementCatchesWeaklyButNotNever` | stronger | fails | fails |
| Accuracy in a catch | §7 | `WeaponCatch.CatchingScalesWithAccuracyNotEvasion` | stronger | fails | fails |
| A fleer does not catch | §7 | `WeaponCatch.ARetreatingWarriorNeverCatches` | stronger | fails | fails |
| Levered out instead of bound | §7 | `Disarm.ACaughtWeaponCanBeTornLooseInsteadOfBound` | stronger | fails | see below |
| The weapon class in a stun | §7 | `Stun.BluntStunsFarMoreOftenThanCutting` | stronger | fails | fails |
| A stunned man is not stunned again | §7 | `DefenceRule.ASecondBlowDoesNotRenewTheStun` | new | fails | fails |
| A guard only against a swing | §5 | `DefenceRule.AGuardWaitsForASwingToRead` | new | fails | fails |
| No guard after a guard | §5 | `Block.AGuardCannotFollowAGuard` | stronger | fails | fails |
| A blocked blow takes no limb | §5 | `Block.AGuardedBlowCannotTakeALimb` | stronger | fails | fails |
| Poison runs out | §7 | `Poison.PoisonExpiresOnItsOwn` | stronger | fails | fails |
| Six bites of 2.5 for a dose of 1 | §7 | the same | stronger | fails | fails |
| A new dose does not reset the tick | §7 | `PoisonRule.ANewDoseDoesNotDelayTheNextBite` | new | fails | fails |
| The dose slows the swing | tuning | `Poison.TheDoseSlowsTheWarriorCarryingIt` | stronger | fails | fails |
| The dose spoils the aim | tuning | `PoisonRule.ADoseSpoilsTheAim` | new | fails | fails |
| The dose spoils the evasion | tuning | `PoisonRule.ADoseSpoilsTheEvasion` | new | fails | fails |
| A projectile disarms nobody | §7 | `Disarm.ProjectilesDisarmNobody` | stronger | fails | fails |
| A one-armed man leaves a two-hander | §7 | `ThrowAndPickupRule.AOneArmedManLeavesATwoHander` | new | fails | fails |
| A broken piece stops weighing | §7 | `ArmorDurability.AShatteredPieceStopsWeighing` | stronger | fails | fails |
| A throw loses aim with distance | tuning | `ThrowAndPickupRule.AThrowThatLandsUpCloseMissesFromAfar` | new | fails | fails |
| A throw at a man who has left | §5 | `ThrowAndPickupRule.AThrowMissesAManWhoGotOutOfItsRange`, `AThrowMissesAManWhoHasLeftTheField` | new | fails | fails |

"tuning" means that §4, §5 and §7 do not state the rule: the expected behaviour was read from `CombatTuning`'s remarks,
and for the dose also from Open Decision #23, which keeps the slow and the evasion share at 0. Those two are tested at a
share of the test's own.

**The one that still fails nothing:** on `Battle`, a man whose weapon is levered out and who is silently bound as well.
There the bind is overwritten by the recovery at once (C1), so the mutation changes nothing. The same mutation fails on
`EngineFight`, which keeps the bind, and stacking the bind with its event fails on both.

No test pins C9: with free hits or throws charged the price of an attack, on both resolvers, no rule test failed. None
asserts the ō-sode's share (C6), the size of a limb's penalty (C7) or a limb's effect inside the fight (C8).

### How they are built

- `RuleFixtures.cs`: `PlacedGround`, a ground that stands each man where the test puts him, and a tuning with every
  other die off. New tests: `StrikeRuleTests`, `DefenceRuleTests`, `ChargeRuleTests`, `PoisonRuleTests`,
  `ThrowAndPickupRuleTests`. All are in `Domina.Core.Tests` and linked into `Domina.Game.Tests`.
- They are single fights on a fixed die. Where the rule is a chance, the die lies between the two chances, or just
  below and just above the locked number.
- 20 existing tests were strengthened by adding assertions. None was removed or loosened.

### Where the code and the GDD disagree

Read on both resolvers. No test pins any of these.

1. **A man gathering a charge can evade.** §4, "Wind-up", says he cannot evade and cannot block, and "One die per
   opportunity" leans on it ("since the warrior cannot evade anyway"). In the code he evades at his normal rate; the
   remark on `CombatState.ChargeWindup` says that is meant. §4 "Why the charge does not close the defence" argues for
   the code, but speaks of the run. Shown in a fight on both.
2. **A dropped weapon flies 220, not 250.** §7's table says 250; `CombatTuning.WeaponDropDistance` is 220.
3. **A command given mid-swing waits for the recovery too.** §5 says the escape starts "when the current motion ends"
   and that recovery is cancelled at once. In the code the same press runs at once if it comes in the recovery, and
   waits the recovery out if it came during the swing. The test accepts either reading.

### The sim test that failed once

`ImplementBenchTests.TheSaiKeepsItsExtraWeightWhenTheCycleIsSwept` raced. `ImplementBench` is static, xunit runs test
classes in parallel, and every measurement `SimCliTests` starts puts its own empty sweep on the bench. Holding the test
for 15 s between its setting and its reading made it fail (1.10 for 0.90); with the fix it passes with the same pause.
The fix is on the test side: `ImplementBenchTests`, `SimCliTests`, `BatchRunnerTests` and `CampaignRunnerTests`, the
classes that set the bench or build weapons off it, share the collection `SharedImplementBench`.

### Counts

| Project | Before | Added here | Run |
|---|---|---|---|
| `Domina.Core.Tests` | 603 | 23 | 634 of 634 |
| `Domina.Game.Tests` | 273 | 23 | 306 of 306 |
| `Domina.Sim.Tests` | 80 | 0 | 80 of 80 |

The rest of the difference (8 and 10) is other work on the journal and the replay in the same tree. The new tests take
0.1 s on `Battle` and 0.8 s on `EngineFight`; the 20 strengthened ones, their old assertions included, 3.4 s and 6.3 s
of test time.

## CI

The `game` job of `.github/workflows/ci.yml` now restores, builds and tests `Domina.Game.Tests` by its path. It needs no
Godot install: the scratch copy the mutations ran in had no `tools/` folder, and the Godot packages came from
nuget.org. That was on Windows; the job itself has not run yet. `Domina.slnx` is unchanged, so the `core` job still
proves the core builds without Godot.

## Re-running it

```bash
dotnet test Domina.slnx
dotnet test tests/Domina.Game.Tests
```
