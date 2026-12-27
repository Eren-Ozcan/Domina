# Design Decisions (Decision Log)

> This file holds the **locked** design decisions. For the roadmap, see `ROADMAP.md`.
> For the externally verifiable grounds behind the decisions, see `DESIGN-REFERENCES.md`.
> Decisions still open are in the "Open Decisions" section at the bottom.

> ⚠️ **2026-09-07 — decision round processed.** The line-by-line decision round (`# 12`)
> and the profession round (`# 13`) carried out on `docs/COMPARISON-DOMINA.md` have been
> folded into this file. The round **overrode** several locked rules (the discrete-day
> model, "no classes", `BattleOutcome.TimeLimit`, the reward multiplier band, chat staying
> silent) and brought in new systems (classes, staff, morale + Will, NPC relations, omamori,
> the final tournament, the night raid). Wherever something changed, the old decision was
> **not deleted**: it stands struck through, together with its rationale.
>
> ⚠️ **All balance measurements are invalid.** The move to real time and stat gain from
> fighting removed the ground the current numbers rested on. The measurement texts are kept
> as a **historical record**; each system will be re-measured as it enters the code
> (decision round 9.2).

## 1. Concept

A samurai-themed **trainer/school management + fully automatic combat** game. The player runs
a dojo (school), trains samurai warriors and sends them on phase-by-phase expeditions.
There is almost no intervention in the fight — the real game is in the **development and
decision** layer.

When the streamer connects to Twitch/Kick, chat influences the warrior pool, the economy
and the life-or-death decisions about warriors. **The single-player mode without a stream
is fully equivalent** — everything chat does is simulated by an AI audience.

### Reference games and what we take from them
| Game | What we take |
|---|---|
| Domina | School/trainer management, automatic combat, the chat-integration philosophy, surrender, gore |
| Darkest Dungeon | Base + roster + 1-3 person expedition + permadeath |
| Battle Brothers | Permanent disability (living on after limb loss) |
| Hades | Phase/room-based expedition progression |

### Deliberate differences from Domina
- The opponent is **human**, as in Domina, but the fights are not arena bouts: each one belongs to
  a rival school's protection racket, so a fight has a **place in the province** (§10 settlements).
  **Closed 2026-09-10 (Open Decision #16) — there are no monsters in the enemy pool.** What used to
  carry this differentiator was "yokai instead of humans"; what carries it now is the rest of this
  list, above all the contract economy and the depth-testing final
- In Domina limb loss is only **death gore**; with us there is **surviving and staying
  permanently maimed**
- Surrender in Domina is a **mash QTE**; with us it is a **single-key decision**
- The Domina model for the chat name pool is **kept** (everyone is included, with `!no` to
  opt out), but the pool gained a **one-hour freshness window** (§8)
- Engine: Domina is C++/Allegro; we use Godot 4 + C#
- The crowd has no money: Domina's *Crowd Favour* (separate payment for how watchable the
  fight is) was **not taken** — the crowd speaks only through the honour multiplier (§6)
- Staff **was taken** but the slot economy was not: the ceiling is set not by slots but by
  the **daily wage** (§10)
- A student is not property: a warrior is **not sold, not killed**; leaving the roster is
  only honourable (seppuku, retirement, sending them on their way — §10)

---

## 2. Technical Decisions

| Topic | Decision |
|---|---|
| Engine | **Godot 4.x** |
| Language | **C#** (.NET) — the typed language closest to the user's TS background |
| Platform | **Steam** (Windows first) |
| Architecture | Core simulation is **pure C# without Godot** — engine-independent, unit testable |
| RNG | **Seeded and deterministic** — a fight can be replayed/debugged |
| Chat | A platform-independent **adapter layer**; Twitch and Kick land on the same internal events |
| Save | **Versioned save + merge-on-load + try/catch** (the pattern from the Domina project) |
| Visual technique | **Pure 2D, cutout/skeletal animation** (a flat `Node2D` hierarchy — **not** Skeleton2D/Bone2D) |

> **Why not Skeleton2D:** Bone2D is for mesh deformation; what we need is not to deform a
> limb but to **tear it off**. In a flat `Node2D` chain, severing = detaching a node from
> its chain, which is exactly what the rationale below describes. The weapon of a warrior
> who loses an arm goes with the chain.

### Why runtime-skeletal and not baked frames
Domina uses frame-based sprite sheets (every animation frame pre-baked). Because limb loss
is **permanent** for us, going frame-based would mean drawing the entire animation set
separately for every combination (no right arm, no left arm, one leg, no arm + no leg…) →
combinatorial explosion.

In skeleton-based cutout, losing a limb is **detaching a node at runtime**; no new art
asset is needed. Only a few special animations (one-handed attack, limping) are added.
This is not an aesthetic decision but a technical one **forced by the permanent-disability
mechanic**.

Reference games: Darkest Dungeon (exactly our structure), Rayman Origins/Legends (quality
ceiling), Ori, Hades, Guacamelee.

---

## 3. Theme

**Samurai, early Edo.** The player is the sensei of a dojo; the warriors fight the men of a
rival school — its collectors, its hired blades, street bravos, its own seniors. Honour sits at
the centre of both the economy and the life-or-death decision, but not as a written code: what a
masterless man owns is his **name**, and the honour system already models that.

**There are no monsters (2026-09-10, Open Decision #16).** The earlier yokai theme is dropped.
The reason is the story (`STORY.md`): every fight in a season belongs to the same protection
racket and the same 180-day clock, and a creature encounter belongs to neither — it would be
filler. Dropping it cost the design nothing, because an enemy is only a stat block: the numbers
carried over unchanged into `Campaign/Adversaries.cs`, only the identities were rewritten.

What a human enemy buys and a creature did not: permanent death, honour and the three-year
contract all weigh something when the other side is a person too.

**The school's licence is inherited, its standing is not (2026-09-10).** The dead master's licence
passes to the player with the school, so the dojo can take contract work from day 1 — the licence is
what makes the contract economy legal, and without it there would be no offer queue to open the game
with. What does **not** pass on is standing: a licence with no proven work behind it does not get a
school entered in the appointment contest (the 3-bounty gate, §10) and does not draw good men to the
gate (the market's `BestFollowCeiling`, §11). That split is the whole premise — you start legal and
unknown.

---

## 4. Warrior and Combat

### Stats (per warrior)

Nine stats. Recruit base values in parentheses (`WarriorStats.Recruit()`).

| Stat | Code name | What it determines |
|---|---|---|
| **Health** | `MaxHealth` (100) | Maximum health. The limb-loss and stun thresholds are also read from here (hit / max health > 0.20) |
| **Aggression** | `Aggression` (40) | How many of the charge opportunities it sees are used |
| **Defence** | `Defense` (35) | Reduces damage taken **and** gives the block frequency (§5) |
| **Evasion** | `Evasion` (35) | An attempt to make a blow miss; spends stamina |
| **Strength** | `Strength` (40) | The damage of a hit |
| **Accuracy** | `Accuracy` (55) | Chance to hit **and** blade catching (§7) |
| **Stamina** | `MaxStamina` (100) | Running, evading, attacking and catching consume it; as it drops, damage and accuracy fall |
| **Speed** | `Speed` (50) | Walking/running speed. While it was fixed, escape always succeeded |
| **Will** | `Willpower` (50) | Seppuku resistance, the panic check, and the brake on morale's falls. **In the core since 2026-09-10**; trained by the fifth drill, **Meditation**, which has no secondary stat |

Besides these there are two more counters attached to a warrior, neither of which is a
combat stat:

- **Honour** (`Honor`) — 0-100, starting at 50. The warrior's **reputation** (§6)
- **Morale** — the warrior's **condition**. Low morale breaks stats; it is linked to Will
  in both directions (high Will → morale falls slowly; low morale → checks that rest on
  Will shift against the warrior). Raised by: victory, rest, the bard, a feast. Lowered by:
  defeat, a fallen comrade, going hungry. **Numbers locked 2026-09-10** (build-order step 6):

| Number | Value | How it was settled |
|---|---|---|
| The stat multiplier | **×0.94 at morale 0, ×1.03 at 100**, ×1.00 at 50 | `3v3`, 20.000 fights: victory 63.57% / 69.64% / 75.24%. The first band tried (0.90/1.05) swung 17.6 points and a 0.70 floor collapsed the side (31.09%) — the multiplier lands on six stats at once |
| A quiet day | **settles toward 50, never above** (+2), plus a **drift** of 1/day from either side | Measured: a flat daily gain pinned every roster at 100 within a month and made the lower half of the band unreachable |
| Victory / defeat | **+8 / −10** | Above the middle is bought, never drifted into |
| Panic on top of a defeat | **−6** to the man who ran | Panic has to cost, or breaking is free |
| A comrade's death | **−6 per man lost** | It weighs on everyone who came back |
| A hungry day | **−5** | The only daily loss Will brakes |
| The bard's hall | **+2 a day** (halved with the post empty) | The one building whose whole output is morale |
| A feast | **+15**, one measure of sake per warrior, then **7 days** | Open Decision #14; without the cooldown it is a button, not a decision |
| A feast and honour | **a feast never touches honour** (decided 2026-09-12) | Honour is what the school's name is worth outside the dojo — it is earned in front of other people, by a contract kept or a man walked out under his own name (§6). Sake bought with the dojo's own gold and drunk in its own yard is seen by nobody, so letting it buy honour would make honour purchasable and would give the feast two payoffs for one price. Morale is the inside counter, honour the outside one, and the feast is deliberately confined to the first |
| Will's brake on a fall | **×(1 − Will/100 × 0.60)** | It slows a collapse and never stops one |

Health and stamina are **not** touched by morale: they are pools that carry between fights, and
scaling them would take back wounds the warrior already had.

**The panic check (in the core since 2026-09-10).** A warrior under 30% health, or on a side that is
outnumbered, is put to a check every second: `0.10 × (1 − Will/100 × 0.80) × the morale swing`. If it
holds he leaves the field **alone** — the player's key stays a team order, and the two are separate
events.

**On the narrow bridge he counts only the enemies who can reach him** (decided 2026-12-23): those whose
weapon is long enough from where they stand, or who have something to throw and are in its range. The men
waiting behind the first one in the file frighten nobody; in the open every enemy still counts.

**What a broken adversary does (decided 2026-09-12).** **He never leaves the field.** The rival's men
are paid, pressed and watched by the school that sent them; a collector who runs from the road answers
for it afterwards, and on the road there is nowhere for his nerve to go. So the check is not even
rolled for an adversary outside a match — a die with no outcome would still cost every fight the time
to roll it.

**In a match he may yield.** A bout fought before witnesses under an agreed form — the last night's
five, in front of the lord — has an ending the road does not: `CombatState.Yielded`. He is out of the
bout, **alive**, and is not struck again. The player's own side is untouched by the rule: his key is
still his, and a warrior of his who breaks still runs rather than kneels.

> **This closes the reward leak** that morale's round exposed: a fight the enemy fled used to pay the
> **same** reward as one where he was cut down, because the reward is computed from the encounter's
> enemy health. With no fleeing enemy there is nothing to leak.

> ⚠️ **And it costs the player nine points.** Measured on `3v3`, 20.000 fights: victory **69.64% →
> 60.63%**, warrior deaths 37.64% → 48.58%. The earlier gain — panic raising the player's victory rate
> from 67.16% to 69.64% — came from the rule firing on **both** sides; now it fires on his side alone,
> which is worse than switching it off entirely. Over a season (400 dojos × 180 days) deaths per
> warrior-fight go 6.3% → 10.2% and dojos closed 90.2% → 92.8%.
>
> **Absorbed the same day.** Those season figures were read on a difficulty curve written for a 60-day
> campaign (§10); re-derived for the 180-day season, the same policy loses **4.1%** of its warriors
> per fight and closes **25.0%** of the time. The fight bed stays harder — `3v3` sits at 60.76% — and
> the season does not. Nothing was given back to the player to compensate, because nothing needed to
> be.

> **Why honour and morale are separate:** honour is what the outside thinks about the
> warrior, morale is the warrior's own condition. Collapsing them into a single counter
> would load the reputation game chat plays and the upkeep game the dojo plays onto the
> same bar. They were merged at one point during the decision round, then unmerged.

### The arena is a plane — warriors really walk

The fight is not abstract but **spatial**: every warrior has a position on the arena plane
(X along the line, Y for depth). A fixed tick and full determinism; the bodies collide by the rule
below, written engine-free in the core and carried out on Godot's physics server when the fight runs
there (#13, #25).

| Rule | Consequence |
|---|---|
| **Weapon range** | A long weapon strikes from afar, a short weapon has to close in. Out of range, an attack **does not start** |
| **Target = nearest enemy** | The rule falls out of space, it does not need to be written separately. The target is sticky: it is kept until it dies or flees, otherwise the warrior oscillates between two enemies and never lands a hit |
| **Committing to a blow binds you in place** | If you have started a move you cannot walk; if the target leaves range the blade **comes down on empty air** |
| **Encirclement** | A blow from behind is more accurate, heavier, and **cannot be evaded** |
| **Personal space** | Warriors do not overlap. **Since 2026-10-02 (#25) a body stops where it meets another and keeps only the sideways part of its step** — men queue rather than flow round each other, and the side with more men loses part of its numbers. Until then a man walked his whole step and was pushed back out of whoever he had walked into |
| **Escape is real distance** | Not a counter: the one fleeing really has to leave the arena |

> **The real price of encirclement is paid in the escape:** when the pull-out command is
> given, **every enemy in range** gets a free hit. If you are surrounded, fleeing means not
> one blow but three. "Get out before you are surrounded" thereby becomes a genuine spatial
> decision.

> **Why not Godot physics:** collision resolution changes from version to version and from
> platform to platform; the "same seed = same fight" guarantee would die. Space lives in
> the core, in pure C# and deterministic.

> **Measured cost:** we went from 16,000 fights/s down to **8,700 fights/s**. The
> acceptance criterion is "10,000 fights < 10 s" — we are still eight times above it.

The camera still looks from the side; depth is shown on screen as vertical offset + a slight
scale + draw order (2D brawler staging). The plane is real, the image is flat — that is, the
rig built from cut paper pieces is not broken (§12).

### Charge — what distance buys

In an arena where everyone walks at a single fixed speed, distance means nothing. The charge
gives a warrior who has ended up far away a way to turn distance into an opportunity — the
price is leaving oneself defenceless.

| Rule | Decision |
|---|---|
| **Trigger: opportunity, not a threshold** | The warrior does not look at a fixed distance but at **space**: *"right now nobody can hit me, and do I have enough time to finish my wind-up?"* What is asked for each enemy is how long it would take them to become able to strike — `(distance − their range) ÷ their speed`. If anyone can do it in less than the wind-up time, there is no opportunity. **Throwing takes priority:** anyone with a projectile to throw throws instead of charging |
| **The decision is the warrior's own** | Whether an opportunity is used comes down to a die scaled by **Aggression**: the bold leap, the measured close the distance on foot. The die is rolled **once per opportunity** — not again at every decision step while the opportunity lasts |
| **Wind-up** | The run does not start immediately: the warrior first **stands still and gathers force**. During this time they do not move, cannot evade, cannot block, and **the first hit taken breaks the charge** — the run never starts, the damage multiplier is never earned. The real price of the charge is paid here. *(The "cannot evade" is in the game since 2026-12-23. It almost never comes up: a warrior only winds up when nobody on foot can reach him in time, and a projectile was never evaded by anyone.)* |
| **Speed** | During the charge, movement speed increases by a **multiplier** (on top of the `Speed` stat, from the same place as `RetreatSpeedMultiplier`) |
| **Reward** | The first blow struck on arrival earns a **damage multiplier**, and that multiplier comes out of the **actual speed at the moment of arrival**: `1 + (arrival speed ÷ maximum walking speed) × ratio`. Momentum is speed — a heavy Oni's charge cannot be as hard as a Tengu's. Because limb-loss risk already comes from the damage/maxHP ratio (§7), the chance of being maimed rises **by itself** — no separate rule is written |
| **Price** | Commitment: while winding up the warrior does not budge, and **a single hit taken** wastes the move. Along the way, **every enemy whose range they pass through** gets one **opportunity attack** against them — the same mechanic as the escape window (§5) |
| **The target's answer is separate** | An enemy passed on the way gets their hit **for certain**; the **target** of the charge answers on a die. Meeting a body coming head-on at exactly the right moment is harder than hitting someone running past you. When the answer **lands, the charge's momentum dies**: the arrival blow is made but earns no damage multiplier. Not rarity but **weight** — and it spawns no new tuning number, it cancels an existing multiplier |
| **The defence stays open** | A charging warrior **keeps evading at their normal rate**. Defencelessness is specific to escaping (§5) — the price of the charge is not that the defence closes but that the move is exposed |
| **Whiffing** | If the target dies, leaves the field or **starts to flee**, the charge is wasted: the warrior drops to `Idle` and the reward is not taken. The charge keeps its own time limit — a charge that does not arrive within it is wasted the same way. (This is not the **fight's** time limit: `BattleOutcome.TimeLimit` was removed in the decision round and taken out of the code on 2026-09-10, so a fight lasts until someone falls. What is left is `CombatTuning.StallGuardSeconds` — a safety ceiling far above any real fight, and reaching it is an anomaly, not a draw) |
| **No charging a fleeing target** | A target that is fleeing does not start a charge and ends one already started. Measured: otherwise the speed-up disables the single tuning knob of escape (`RetreatSpeedMultiplier`, §5) |
| **The "pull out" command cuts the charge** | The charge is committed against the warrior's **own decisions** — they cannot abandon it and pick another move — but the player's command is a separate axis and cuts the charge instantly. The price has been paid: the free hits taken are not given back, the damage multiplier is not spent |

**Where commitment stands:** once a warrior has begun a charge they cannot change their mind
and pick another move; the charge either arrives or is wasted. The only thing that cuts it is
the player's "pull out" command. Measured — had the command not been able to cut it either,
a warrior already running at the moment the key was pressed had to finish the charge, reach
the enemy line and start fleeing from there; this made **pressing at first contact more
lethal than pressing late** and inverted §5's ladder (3v3, 2,000 fights: 18.9% dead at first
contact, 13.2% at the 2nd second). Once the command cut the charge, the ladder fell into
place: **1.0% → 13.2% → 36.6%**.

**Wind-up and the distance threshold are two ends of the same knob.** While a warrior winds
up, the enemy keeps walking; it takes them `(distance − enemy's range) ÷ enemy's speed` to
reach you. From 320 units a Tengu arrives in 0.73 s, a Kappa in 0.88 s, an Oni in 0.87 s. If
the wind-up is longer than these times the charge can break before it even gets going —
**the speed stat thereby does its first real work as "the thing that breaks a charge"**, and
because a throwing weapon can hit a winding-up warrior regardless of distance, a ranged enemy
become the natural counter to the charge.

*Measured 2026-12-26 on the engine's fight, 1,000 seeds a row: of the ranged weapons only the **shuriken** does this (14% of
charges broken with two throwers, 31% with three). The bow and the throwing spear broke none, since their first shot leaves at
1.55 and 1.65 s, after the gathering is over. Left so for now: a decision taken on the user's behalf (night duty,
2026-12-27), no rule or number changed; docs/PROGRESS.md, entry of 2026-12-27.*

### Why there is no fixed distance threshold

There used to be one — hand-locked at 320 — and it broke two things at once.

**The charge was trapped as an opening move.** The two lines start 960 units apart, walk
towards each other, and nothing ever puts distance between them again; warriors only close.
Measured: in none of 30,000 fights was a charge begun **after 1.75 s**.

**And the threshold was asking the wrong question.** What the warrior needs to know is not
"is my target more than 320 units away" but *"do I have time to finish my wind-up"*. That is
something computable:

> required distance = **enemy's range + enemy's speed × wind-up time**

With the current roster and a 0.75 s wind-up: **287** for Kappa, **296** for Oni, **327** for
Tengu. The hand-locked 320 was right in the middle of that band — that is, we had found the
right number by measurement but were holding it in the wrong place.

Once the rule was turned into an opportunity assessment, **three tuning numbers fell at
once**: the fixed threshold (derived), the crowd penalty (if three enemies can reach you
there is no opportunity anyway) and the re-ignition window (space opens by itself in front
of a warrior whose target has been felled). The latest charge start went from **1.75 s →
16.05 s**.

**A deliberate blind spot:** the calculation only sees threats arriving on foot. An enemy
with a projectile can hit regardless of distance and break the wind-up, and we do not want
the warrior to know that in advance — **this is what makes the ranged enemy the natural counter
to the charge.** A charging enemy also arrives faster than the calculation predicts: the
second thing that breaks a charge is another charge.

### Charge numbers — locked (2026-09-02)

10,000 fights in the 3v3 scenario, `--policy never`:

**Six** numbers in total — the distance threshold, the crowd multiplier and the re-ignition
threshold were deleted because they derive from the rule itself.

| Number | Value | Measurement |
|---|---|---|
| Probability, Aggression 0 | **0.35** | How many of the opportunities seen are used. A recruit (Aggr. 40) 0.61, a tengu (70) 0.81 |
| Probability, Aggression 100 | **0.50** (was 1.00) | **Lowered 2026-10-01, Open Decision #24.** The 1.00 was read here, on the duel bed, as a frequency knob: 0.35-1.00 → 1.88 starts / 1.63 completed charges, 0.12-0.45 → 0.78 starts, 0.50-1.00 → 2.15. The season reads it differently — the dojo carries every wound a charge costs into the next day — and at 0.50 the rich campaign bed gains **+9.6 points** of last nights won (19.5% → 29.1%, six seeds paired). In the duel the change costs a little (3v3 68.7 → 66.7%, charges per fight 1.90 → 1.25) and costs the armoured fights most; the season is the reading the design answers to. Aggression's charge spread narrows to 0.35-0.50 |
| Wind-up | **0.75 s** | The break rate is 5.7% at 0.25 s, 13.0% at 0.5, **23.6% at 0.75**, and flattens out at 23-24% beyond that. 0.75 is the knee of the curve: past it the commitment lengthens but the risk does not grow |
| Speed multiplier | **1.6** | **Not a balance knob but a presentation knob**, and it stays that way: victory is 84.8% at 1.0, 84.5% at 1.6, 84.4% at 2.5. Being flat is expected since it works for both sides — the thing that needed to come alive was the `Speed` stat, not this multiplier **Re-read on the season 2026-10-01 (#24): it is a balance knob there** — 1.0 / 2.5 read +8.45 / −8.42 points of last night against 1.6 on the rich bed, six seeds paired, because a faster arrival is a harder blow on the side that keeps its wounds. The value stands; the label "presentation knob" holds for the duel only. |
| Damage ratio (at maximum speed) | **0.43** | Gives a Speed 50 warrior a ~1.50 multiplier at 1.6× speed. The 0.25-0.6 band is flat; 0.9 and above turn **against** the player (43.2% death), because the ratio works for both sides and variance favours the weaker one |
| The target's counter-blow | **0.6** | **The floor was set not by the charge but by §5.** The counters the target collects are the main income of the outnumbered side and the thing that keeps a numerical advantage from turning into an avalanche. Below 0.6, §5's promise that "pulling out reduces deaths" **inverts** (at 0.25: 41.5% for those who pull out, 40.0% for those who do not). At 0.6: 39.6% pulling out, 40.3% not |
| Time limit | **4.0 s** | Never runs out (distance closes in ~0.6 s). It stands as a safety valve against endless chasing |

With the locked tuning, charge off → on:

| Scenario | Victory | Charges/fight | Arrival | Broken | Latest start |
|---|---|---|---|---|---|
| duel | 66.4% → **63.4%** | 0.61 | 100% | 0% | 1.00 s |
| 3v3 | 81.8% → 83.2% | 1.89 | 86.7% | 13.3% | **13.80 s** |
| veteran | 98.4% → **94.6%** | 0.74 | 100% | 0% | 0.75 s |
| 1v3 | 46.1% → 55.9% | 0.74 | 100% | 0% | 0.75 s |

In single-enemy scenarios the charge is once again an **opening move**: with one person in
front of you the opportunity arises once, and that is at the start of the fight. This can now
be read off the rule itself rather than being a measurement artefact — in 3v3 the opportunity
is reborn as the lines break up, and the latest start is 13.80 s.

The charge's contribution is **negative** in two scenarios — these lines are the measurable
proof that the mechanic has a price. In a one-on-one fight the charge is now plainly a bad
idea: the person facing you is the one looking at you and nobody else, and they have the
highest chance of answering head-on.

### What the target's answer carries

What was expected when the rule was written was to tune the price of the charge. The
measurement showed something else: **the target's counter-blow is the mechanism that keeps a
numerical advantage from turning into an avalanche.** The main income of a warrior standing
against three is the counters collected from those coming at them; when that income is cut,
the crowd's advantage compounds and **§5's escape promise collapses** — the player who pulls
out loses more dead, because the comrades left on the field melt away faster.

| Target's counter-blow | 1v3 victory | Death when pulling out / not (3v3) |
|---|---|---|
| 1.0 (certain) | 63.8% | 38.1% / 40.2% |
| 0.7 | 59.0% | 39.1% / 40.3% |
| **0.6** | **55.9%** | **39.6% / 40.3%** |
| 0.5 | 52.6% | 40.1% / 40.1% |
| 0.35 | 47.7% | 41.0% / 40.2% ✗ |
| 0.25 | 44.7% | 41.5% / 40.0% ✗ |

0.6 was therefore chosen not out of taste but out of **constraint**: the lowest value that
keeps every locked promise standing. The forced-timing escape ladder (§5) holds at every
value — the only thing that breaks is the "pull out when health drops" behaviour, which is
what the player will actually do.

### One die per opportunity — the thing that brought `Speed` to life

The charge die used to be rolled **per decision step** (every 0.2 s). The invisible
consequence was this: the charge frequency depended on how long the warrior **lingered** in
the opportunity window — and the length of that lingering is the speed at which the distance
is closed. A fast warrior passed through the window quickly and therefore charged less often:
in 3v3, per fight, **2.20** at Speed 0 and **1.20** at Speed 100.

This exactly undid tying damage to speed (§4 "Reward"). The fast warrior hits harder but less
often, the two curves eat each other, and the `Speed` axis stayed **inert** in the
measurements: victory 83.9% at Speed 0, 84.7% at Speed 100 — noise.

Once the die was rolled once per opportunity, frequency came **completely** loose from speed
and the axis came alive:

| `Speed` | 0 | 25 | 50 | 75 | 100 |
|---|---|---|---|---|---|
| Victory (3v3) | 83.6% | 83.6% | 84.5% | 85.0% | **87.0%** |
| Charges/fight | 1.87 | 1.87 | 1.87 | 1.88 | 1.88 |

As a rule this is also the right one: you decide once when you see an opportunity, you do not
roll a die five times a second while it lasts. The price is that Aggression's power to
discriminate narrows — a band of 0.35-1.00 (2.86×) instead of 0.12-0.45 (3.75×), because the
same frequency had to be produced with fewer dice. `Speed` being a real knob in the dojo is
worth that trade.

**The break criterion changed with measurement.** "A heavy blow breaks it" (§7's threshold)
was tried first and came out at **0.0%**: the blows landing on a fresh warrior almost never
reach that threshold, so the rule was written but never fired. With the rule **every landing
hit breaks it**, 23.6%. Since the warrior cannot evade anyway, this reads as a single
sentence and spawns no new balance number.

**The size of the price varies with the crowd** and that is deliberate: 23.6% of wind-ups
break in 3v3, 31.6% in 1v3, and **0% in a duel** — a single enemy cannot reach you in 0.75 s.
What breaks a charge is a crowd.

### Why the charge does not close the defence

For a while it did: a charging warrior could not evade, could not block, and took an accuracy
bonus on top. Measurement showed that the rule worked **in an unexpected direction**.

In `Domina.Sim`'s 1v3 roster the lone veteran's victory jumped from 45.3% with the charge off
to 73.3% with it on. Our first reading was "the charge favours the outnumbered side"; it was
**wrong**. Even when the lone warrior's own charge was effectively zeroed, victory stayed at
68% — so the difference was not made by the player's charge. Runs where the only thing that
changed was the enemy's charge showed the cause:

| Enemy's charge | 1v3 victory | Enemy deaths |
|---|---|---|
| No charge at all | 45.3% | 70.0% |
| Wind-up 2.0 s (84.7% of charges break) | 54.9% | 72.3% |
| Wind-up 0.75 s | 68.1% | 80.9% |
| Wind-up 0 (charges always complete) | 79.0% | 90.6% |

The better the enemy's charge worked, the more the lone warrior won: three weak enemies were
running **defenceless** at a strong veteran and gifting them unevadable free damage.

**The rule was removed and the diagnosis confirmed.** Once the defence returned to its normal
rate, 1v3 victory fell from 73.3% to **64.6%** — nine points, from removing a single rule.
Putting the price in the closing of the defence produced a penalty that was asymmetric
depending on *who* was charging.

### Speed was tied to damage — and it did not bring the expected balance

While the damage multiplier was a fixed 1.5, the `ChargeSpeedMultiplier` axis was **inert**
in measurement. Tying momentum to real speed (Mount & Blade's couched-lance pattern) was set
up to fix that — **it did not.**

The mechanism works: a fast warrior's arrival blow is measurably harder (bound by a unit
test). But at the balance level the effect washes out, because **two curves move in opposite
directions.** The player side's `Speed` was swept (3v3, charge on minus charge off):

| Player side Speed | Charges/fight | Charge's contribution to victory |
|---|---|---|
| 0 | 2.19 | +3.4 points |
| 50 | 1.72 | +2.5 points |
| 100 | 1.20 | +2.6 points |

A fast warrior charges **harder but less often**: because they close fast, the opportunity
window stays open for less time. The two effects cancel out.

**The change still stands**, because it fixes the model rather than the number: momentum now
comes out of speed, an Oni's and a Tengu's charges are not equally hard, and one constant
replaced another — the tuning count stayed at six. But if we want `Speed` to be a **real
charge lever in the dojo**, the real obstacle is written here: the opportunity window works
against speed.

**The real gain:** the charge is no longer always the right move. Before the rule was
removed it favoured the player in every scenario except `veteran`; now it is **neutral** in a
duel (66.7% → 66.0%) and **harmful** for a well-equipped veteran (98.3% → 96.1%). To be able
to say a move has a price, sometimes it must not be made.

### Combat resolution (fully automatic, no manual aiming)
Every clash is resolved in order:
1. The attacker's **Aggression** determines the attack frequency
2. A die for the defender's **Evasion** → if they evade, **stamina is spent, no damage**
3. If they could not evade, **Defence** reduces the damage
4. The remaining damage comes off HP
5. The direction/angle of the blow is for visual variety, it **does not affect the mechanical
   outcome**

### Target selection (locked 2026-09-03)

"Who hits whom" is not an ordering but the **warrior's own decision**. The old rule was not a
decision: pick the nearest, stay loyal to them until they die. A wounded enemy went
unnoticed, a bare region where the kit had fallen apart went unnoticed, and three warriors
did not know whether they were all piling onto the same target.

At every **decision step** (when starting a new move, not on every tick) the warrior scores
the enemies and picks the highest.

| Item | Weight | What it says |
|---|---|---|
| Distance | −1 point / unit | The road to walk. An enemy within range takes no penalty |
| Wound | +120 × missing health ratio | Felling one enemy is better than wounding three |
| Bare region | +90 × ratio of destroyed pieces | The in-combat counterpart of armour wear (§7) |
| Crowd | −60 / teammate on the same target | While the team chases one enemy, the others should not get free hits |
| Stickiness | +80 (to the current target) | The price of changing direction: the ground already covered is wasted |
| **Opportunity window** | 200 units | The wound and bare-region gains fall to zero at this distance |

**No dice — the scoring is deterministic.** The randomness is in the warrior's identity, not
in the decision itself. Had a die been rolled, the choice would jitter at every step and the
measurement would drown in noise.

**Measured (3v3, 20,000 fights, `never`):** the old rule (distance only) gave 72.28% victory
/ 49.11% death; the new rule **72.17% / 50.30%**. Victory is the same, deaths go up — a team
that focuses kills more and the fight ends more sharply. Against a fully kitted enemy
(`3v3-armored`) the new rule is clearly better: 71.84% → **72.68%**.

> **The opportunity window was added afterwards.** An unbounded wound weight simply turned
> the rule into a difficulty increase: the warrior would leave the healthy enemy beside them
> and walk to a wounded one at the other end of the arena, taking free hits all the way
> (72.29% at weight 0, 71.77% at 120, 70.74% at 200 — monotonically down). Adding the window
> straightened the curve.

> **The bare-region weight is dormant for now.** Because at default durability no piece
> falls apart in a single fight (§7), where the rule bites is kit worn down over an
> expedition. Measured with worn kit, the effect is small and against the player (70.06% →
> 69.91%): the enemy sees the bare region too.

#### The kinds' appetites (Open Decision #3, closed 2026-09-13)

The weights above are what **everyone** runs; what separates a cutthroat from a duelist is only how
much each term is worth to him. `Combat/TargetProfile.cs` is five **multipliers** over the five weights
— never absolute numbers, so a round that retunes what a bare region is worth moves every kind with it
and a profile stays a statement about character. `TargetProfile.Default` is all ones, which is the
behaviour every figure measured before profiles existed was measured on.

| Kind | Profile | What it is |
|---|---|---|
| Collector | crowd ×0.5, wound ×1.2 | He collects in numbers — two of them stand on one man rather than take one each |
| Cutthroat | wound ×1.8, bare region ×1.5, stickiness ×0.6 | He finishes, he does not duel: the knife goes where the blood already is |
| Duelist | wound ×0.4, crowd ×1.8, stickiness ×1.6 | He wants his own opponent and will not leave him — the trial is the point, not the kill |
| Kabukimono | distance ×2.0, wound ×0.6, stickiness ×1.3 | At Speed 28 under a tetsubo, walking the arena is how a fight is spent without landing a blow |
| Senior student | distance ×0.8, bare region ×1.4, crowd ×0.8 | The yari's reach makes the road cheap, so he is taught to take the opening |
| Kurogane | wound ×1.5, bare region ×1.6, stickiness ×0.8 | The head of the school takes whatever is open |

**The dojo's own men carry no profile**, and that is a design line rather than an omission: the player
directs his side, and a hired man who picked his opponent by temperament would be reading the field
against the player's plan.

##### The one exception: a class is a craft, not a temperament (2026-09-20)

The line above holds for the man, not for the **class**. A temperament is something a hired man happens
to have; a class is a craft the player paid a facility for, chose to train and can see on the roster —
and the craft carries its own idea of whom to strike. `ClassAptitude.Targeting` gives one, read by
`Combatant` only when the man carries no kind's profile of his own, so Open Decision #3's six are never
overwritten. `CombatTuning.ClassProfiles` (`--class-profiles`, **off** by default) is the measuring
switch.

| Class | Profile | What it is |
|---|---|---|
| **Dokushi** | wound ×0.5, crowd ×1.4, stickiness ×0.6 | Poison ticks on its own clock, so the dying man is work already being done — the dose wants a fresh body |
| Torite | — | Default until its own round measures one |
| Kyūdō | — | Default until its own round measures one |

**An appetite only speaks on a crowded field, and that is measured.** At three a side the dokushi's
profile changes nothing at all (0 of 12 seeds, identical fights); at six a side it changes 9 of 12. It
is the obvious thing once seen — where every man already has an opponent of his own, there is nothing
to weigh — and it is why the test bed for a profile is six a side.

**Measured at zero, like the kinds' (2026-09-20).** Six seeds × 1600 dojos × 180 days, the armed
dokushi bed, class profiles on against off, paired per seed: last nights won **−0.13** (−0.2, −0.1,
0.0, −0.2, 0.0, −0.3 — never positive, and inside the bed's ±0.4), dojos closed and deaths per
warrior-fight unmoved to the decimal. It is kept for the same reason the kinds' profiles are kept: a
character trait should cost the season nothing, and the fights themselves do come out differently. **It
is not the answer to the dokushi's balance gap** — that gap is a number, and it is answered in §7.

**Measured at zero and kept anyway (2026-09-13).** Six seeds × 1600 dojos × 180 days, profiles on
against profiles off, each seed against its own control: last nights won **+0.07 ±0.84**, dojos closed
**−0.17 ±1.14**, net **−0.07 ±0.41**, deaths per warrior-fight **+0.03 ±0.05**, fight victory
**+0.00 ±0.06**. A season cannot feel it, which is exactly what a character trait should cost — the
kinds are already separated by their stats and weapons, and a manner that also moved survival would be
a difficulty change wearing a personality. The fights themselves do come out differently (a test sweeps
twelve seeds to prove the appetite reaches the field), and the lever is now in place should a kind ever
need to become a threat rather than a manner.

### ~~No classes~~ → Class system (decision round, 2026-09-07)

> **The old decision, now void:** *"A single character class in the base version: samurai.
> Warriors differ not by class but by weapon proficiency."* The decision round broke this —
> a class system is coming in and stands **side by side** with the Path.

A warrior differs across three layers, and the three are tied to different things:

| Layer | What it says | How it is acquired | Reversible |
|---|---|---|---|
| **Class** | What they **can do** — catching, poison, range | Trainable once the relevant **facility** is built in the dojo; rarely a ready-classed candidate appears in the market | No (limb loss reopens the choice) |
| **Path** | What they **lean towards** — pure stat tendency | A single choice after 20 training days | Never |
| **Mastery** | Which **weapon** they wield well | With a weapon-master staff member, and through use | Re-earned on a new weapon |

There are three **Paths** and they have not changed: Blade (Accuracy/Strength ×1.10), Rock
(Defence ×1.15, Health ×1.05), Shadow (Evasion ×1.15, Speed ×1.10). The multiplier enters
`EffectiveStats` and is applied **beneath** disability.

**Class is what unlocks the special mechanics** — and the mechanic works as a product of
`class × implement`:

```
chance = base × class multiplier × implement multiplier
```

| Case | Example (catching) |
|---|---|
| Right class + right implement | Catcher + sai → full strength |
| Right class + wrong weapon or empty-handed | Catcher + katana → **weak but not zero** (~10%) |
| Wrong class + right implement | Non-catcher + jitte → **zero** |

> **Why a product:** let identity belong to the warrior and efficiency to the equipment. A
> master who drops their weapon is weakened but does not become someone else entirely; and
> handing a recruit a jitte does not make a master either. The price: the two multipliers
> must be swept **together** — the old single-axis measurements (jitte 78.00% / katana
> 75.02% and the like) will be retaken under this rule.

**The class list (locked 2026-09-10, in the core since build-order step 4):**

| Class | Opens | The implement that pays it | Closed by |
|---|---|---|---|
| **Torite** | Catching | jitte (`CatchSkill` 1.0), sai (1.25) | losing an arm |
| **Dokushi** | Poison | a poisoned blade or shuriken | nothing |
| **Kyūdō** | Range | the throwing slot, and the **yumi** (written 2026-09-13) | losing an arm |

There is no blunt/stunning class: stunning and dropping a weapon stay open to **everyone** (§7), and
a fourth class would only have widened the balance surface. The numbers of the product:

| Case | Multiplier | Measured (20.000 fights, `losing:0.7`) |
|---|---|---|
| Right class, right implement | 1.0 × the implement | jitte 78.65%, sai 80.47% |
| Right class, wrong implement or empty-handed | `UnskilledCatchImplementFactor` **0.10** | torite + katana 81.07% |
| **No class**, right implement | **0** | jitte 41.76% — the same weapon, no class |
| No class, poison | `UnclassedPoisonFactor` **0.6** | 65.12% against the trained 76.09% |
| No class, range | `UnclassedRangeFactor` **0.85** | 82.37% against the trained 83.52% |

**Catching is the only hard zero.** Poison and range are scaled instead: the dose is on the blade,
and zeroing it would have made the poisoned tantō dead equipment until a facility stood — measured,
a zero dose drops that knife to 6.18%, below the *clean* tantō it is built from (34.89%). The
throwing slot every warrior carries is not turned into a class tax either: 0.85 is the shared,
deliberately shallow penalty, and **the class's depth sits on its own implement instead** — see the
yumi below.

#### The yumi (written 2026-09-13)

The bow is the shuriken's opposite on every axis, and that shape is the whole design: **range 1200
against 700, damage 26 against 12, a quiver of 10 against a handful of 4 — but a draw of 1.5 s against
0.7 and a slower arrow.** A yumi warrior left to shoot settles the fight before it is joined; one who
is closed on has spent it drawing. It is piercing, and it is two-handed, so an arm ends it exactly as
the fitness matrix already said.

**It is the one thrown implement gated on the class.** `ThrownWeapon.UntrainedShare` is 1 for
everything else — a star is a thing anybody can throw — and **0.45** for the yumi, which multiplies the
shared 0.85. A bow in an untrained hand is not a slightly worse bow.

| Fight (20.000 each, the same master, only the slot and the class differ) | Victory |
|---|---|
| Shuriken, no class | 75.72% |
| Shuriken, kyūdō | 76.78% |
| **Yumi, no class** | **77.73%** |
| **Yumi, kyūdō** | **82.77%** |

Read down the table: the class on a shuriken is worth **+1.06** points, and on the yumi **+5.04**.
That is the number the placeholder was standing in for — the range class is not paid by a deeper tax
on everyone's throwing slot but by an implement that only it can draw. The bow is also worth
**+2.01** to an untrained hand, which is intended: it is a real weapon anyone can loose badly, and its
price in gold is what keeps that honest.

⚠️ **The thrown slot is still not sold anywhere.** Nothing in the dojo — market, quartermaster or
recruit — hands a warrior a throwing implement, so the yumi has no price yet and the kyūdō class has
no way to buy its own weapon in a running season. That is a gap in the **shop**, not in the class, and
it is written down in `docs/ROADMAP.md` with the rest of the Phase 4 work.

> ⚠️ **What the measurement then found:** with both arms of the comparison carrying the same class,
> the torite fights **better with a katana** than with his own implement — duel 81.07% against
> 78.65%, in front of ō-yoroi 63.63% against 35.59%. A catch is worth a lot per event, so a rare one
> collects most of the value while the jitte pays 8 damage a strike for the frequency. This is Open
> Decision **#19** widening, and the answer belongs to the implements' prices, not to the class
> layer. Phase 9.

**On being maimed the class is re-chosen, the Path never.** Limb loss makes some classes
impossible; the player chooses from those that remain. The Path is the labour of 20 training
days, and being maimed should not erase it — a man who loses his arm does not lose his
agility; what changes is what he can do.

### Field features (decision round, 2026-09-07)

The arena is not always the same empty plane. Field features enter the resolver **as
multipliers**, they do not open a separate rule set:

| Feature | Effect |
|---|---|
| **Fog** | Vision and target selection degrade, ranged weapons lose value |
| **Mud** | Speed and charge drop; heavy kit is punished twice |
| **Narrow bridge** | Encirclement becomes impossible — a numerical advantage melts away. The men stand in file and **the game decides their order, not the player** (decided 2026-12-23): **the man with the most health left stands first**, and men who tie keep the roster's order. It loses the fewest men of the six orders measured (`engine-bed/2026-12-decisions/`). The enemy's file keeps the order it was sent in |
| **Night** | Accuracy drops, the surprise first blow gets heavier |
| **Tate (pavise)** | A fixed wooden shield planted in the ground: the warrior behind it is protected from ranged attack. There is **no** hand-carried shield; the tate is not equipment, it is part of the field |

The contract says which field it takes place on; the team and the equipment decision follow
from that. The arena draws all five since 2026-12-23, and **the game deals them
out since 2026-12-24, at the user's word**: a third of the board's ordinary jobs are fought on one of the five, equal shares,
fixed by the term's seed and the day of the posting (`Campaign/FieldDraw.cs`). The ground is named on the board and on the
terms sheet before anyone leaves. Bounties, raids and the last night stay on open ground. The difficulty they cost is given
back in §5, "The fields on the board".

### Weapon proficiency

Proficiency is kept **per grip, not per weapon name**. Three lines:

| Line | Scope | Status |
|---|---|---|
| **One-handed** | Katana, wakizashi, tantō, kama, ono, tekagi | Active |
| **Two-handed** | Nodachi, naginata, kanabō, bō/jō | Active |
| **Thrown** | Shuriken, kunai, yumi, fukiya | **Active** — the core gained projectiles on 2026-08-14 |

**Proficiency affects only accuracy and attack speed; it never affects raw damage.** If it
worked on damage too, it would collide with Strength and blow up the balance.

**Growth:** both use in combat and training in the dojo. Training is essential — it is where
a maimed warrior trains a new line from scratch; otherwise the right way to play would be
"if they're going to be maimed, let them die", and §7's "retire or keep them" question would
become a sham.

**Recruit penalty:** at proficiency 0 a weapon **can** be wielded, but accuracy is markedly
low. A "cannot wield below a threshold" rule locks up the roster — a new warrior could hold
nothing.

**No transfer between lines** — proficiency belongs to the grip. Transfer happens indirectly
through stats: Strength, Defence, Evasion, HP and Stamina are not tied to a line and remain
when the grip changes.

> **Why per grip — and why it is risky:** `Disability.BlocksTwoHandedWeapons` already exists.
> Which means **a two-handed master who loses an arm loses a lifetime's work.** That sharpness
> of risk is deliberate; but it is not ruinous: the warrior does not start from zero, they
> keep their stats and their experience — they come back as **a veteran with a recruit's
> accuracy**. The one-handed line must also remain trainable from scratch (the training rule
> above).
>
> Two-handed pays for its fragility with a **damage ceiling**: the Nodachi 34 / Katana 22 gap
> is preserved. The exact numbers are Phase 9's job.

---

## 5. Surrender ("Flee") — The Only Intervention in a Fight

- **One key**, an instant decision. **No** mash/QTE. **No** automatic threshold —
  if the player does not press, the warrior really dies.
- **No pulling out before the fight begins.** The key is **closed until the first hit**: the
  threshold is not a move but blood. Through missed moves the team can still get out cheaply
  — that is what armour buys.
- The command covers **the whole team**: once "flee" is said, all 1-3 warriors on the field
  pull out and all of them lose honour. A single warrior cannot pull out separately.

- **The fight stands still while the question is open** (decided 2026-12-23). Either answer goes on from the
  same moment.
- **The player may also stop the fight and let it go on** (decided 2026-12-23), by the key that stops the
  day. It is not an intervention: no die, no order and no result depends on it. There is no speed-up.
- The command **also ends the expedition**: everything after that room is cancelled, the team
  returns to the dojo and **that expedition's reward is not taken** (see §10).

> **Why team-based:** had it been per warrior, the right way to play would be "pull out the
> moment one takes a wound, carry on with the rest" — a small, lossless, endlessly repeatable
> optimisation. A team-based command makes the decision **rare and heavy**: saving one warrior
> means giving up the expedition and the whole team's honour. The price of the limb-loss
> mechanic is thereby tied to a real price.

### When the key opens

| Moment | Key |
|---|---|
| The fight has started, nobody has struck yet | **Closed** — it reads "FIGHT NOT BEGUN" on it |
| The first hit has landed (whichever side struck) | **Open**, and stays open until the fight ends |

Pressing a closed key is not silently swallowed; the core counts the press and produces an
event, and the interface writes the text:

- **At most 3 times at the start of the game** a short note comes up teaching the rule, then
  it goes quiet. Repeating the known is not information but noise.
- **On the 11th consecutive press in the same fight** a mocking answer comes back and the
  achievement **"Don't roll up your trousers before you see the stream"** unlocks.

> **Why the hit and not the move:** the key needs to open while the enemy drawing a bow is
> aiming from 30 m away; a reach threshold would work wrongly against a ranged enemy. The hit
> threshold says the same thing in melee and at range: *they touched you.*

> **Why closed rather than absent:** had the key been hidden, the existence of the rule would
> not be learned. The player should be wondering not about the key's absence but about when
> it will arrive.

### Animation cancelling (cancel window)
| Situation | Behaviour |
|---|---|
| Idle, approaching, post-attack recovery, block | The command is processed **instantly** |
| **Charge** (§4) | The command is processed **instantly** — the run is cut, the charge is wasted |
| A moment locked into an attack blow | The command is **buffered**, the escape starts when the current motion ends |
| Block stance | Goes to escape almost instantly |

### Block (locked 2026-09-03)

Block is now **a separate state** in the core (`CombatState.Blocking`) — it used to dissolve
into the Defence stat, and this table counted it as separate too. The gap is closed.

| Item | Rule |
|---|---|
| **Decision** | The warrior makes it: chance = `Defence ÷ 100 × 0.45`. No floor — a warrior with Defence 0 never blocks (the same shape as evasion, not as the charge) |
| **Condition** | Not proximity but a **read move**: an enemy within range must have their blade gathered (`AttackWindup` or a running charge). Range is read as the greater of the two — the short-bladed warrior facing a long haft is under threat too |
| **Duration** | 0.8 s, during which the warrior **does not strike**. That is the price of a block, and it is dearer than evasion: evasion erases a blow, a block buys time |
| **Rhythm** | A block does not follow a block. Had the die been rolled again at every step, a warrior with high defence would lock up the fight without ever striking |
| **Frequency** | **Read from the stat** (the decision row above). How often you block is determined by Defence |
| **What it holds** | **Read from the equipment.** 70% of the damage × the weapon's block quality (two-handed 1.0, blunt 0.85, cutting 0.80, piercing 0.70, **fist 0.30** — a warrior who drops their weapon loses their block too) × the shoulder piece's share. The ***ō-sode*** in the shoulder slot carries the armour side of the block: there is no shield in hand, the *tate* is a fixed pavise planted in the ground and enters as a **field feature** (decision round, Section 5). **In the game since 2026-12-23** as the heavy arm pieces: a whole pair adds **0.10** to what a block holds, one of them half of it |
| **Limb** | A blocked blow **does not sever a limb**. The one firm promise the Defence stat gives against the signature penalty |
| **Concussion** | A blunt weapon's share works at 75% despite the stance. With no shield, this is the blunt class's fourth gain: the stance protects you from steel, not from concussion |
| **Flank/rear** | The encircled cannot block — a blow from behind does not see the stance |
| **Escape** | The command cuts the stance **instantly** (the table above) |

**Measured (3v3, 20,000 fights, `never`):** with the rule off, victory 71.21% / death 50.44%
/ limb loss 5.19%; with it on, **72.39% / 49.19% / 4.96%**. 0.20 blows per warrior are met.

> **The first version did not work.** When the stance was taken merely on "is there an enemy
> in range", it was taken blindly: still 0.20 blows met per warrior, but it **lowered**
> victory (71.21% → 70.50%), because stances taken for nothing ate into the attack cycle.
> Turning the condition into "read the incoming blow" flipped the rule's sign.

> **It has no brake of its own; its footing is the stat.** As `MaxBlockChance` grows the
> player gains monotonically (71.61% at 0.25, 72.39% at 0.45, 74.08% at 1.0) — the rule has no
> internal brake. The brake is provided by the Defence stat competing with other stats in the
> dojo. The number will be revisited in Phase 9.

> **Block was not favoured for catching implements.** When the jitte/sai were given the same
> block quality as a two-handed weapon, the measurement broke a locked brake: the jitte
> stopped being the wrong choice in front of an enemy carrying a heavy weapon (jitte-heavy
> 35.38% > katana-heavy 34.96%). The override was removed; both now carry the quality of a
> one-handed blunt implement (0.85).

### The price of escape is a ladder

The key is not a trade — there is no rule that says "give this much and get that". At the
moment it is pressed the outcome is **unknown**; the pull-out ends on one of the rungs
below. The moment you press slides you down this ladder in one direction only.

| Rung | What happens |
|---|---|
| **1** | ~~Everyone fled, nobody was hurt~~ — **no longer reachable**, see below |
| **2** | Everyone fled, there are wounded |
| **3** | Everyone fled, there are limb losses |
| **4** | Part of the team fled, the rest died — those who fled are intact |
| **5** | Part of the team fled, the rest died — those who fled have lost limbs |
| **6** | Nobody got away |

Measured (3v3, 20,000 fights, light kit, the contact rule in force). The columns represent
when the key was pressed:

| Rung | The moment the key opens | 2nd s | Health 50% | When outnumbered |
|---|---|---|---|---|
| 1 · all fled, unhurt | **0.0%** | 0.0% | 0.0% | 0.0% |
| 2 · all fled, wounded | 92.8% | 91.8% | 10.6% | — |
| 3 · all fled, limbs lost | 7.2% | 8.2% | 2.3% | — |
| 4 · partial escape, no limb loss | — | — | 71.1% | 11.1% |
| 5 · partial escape, limbs lost | — | — | 12.9% | 2.7% |
| 6 · nobody got away | — | — | 3.1% | **86.2%** |

> **The first rung was closed (2026-08-29).** Pressing before contact used to bring the team
> home spotless in **35%** of fights; the measurement gave **zero** limb losses and **zero**
> deaths over 20,000 fights. It had a structural branch: the escape die deals at most 12
> damage, against 100 maximum health its severity stays at 0.12 and never crosses the 0.20
> heavy-blow threshold. So the "no limb goes without a weapon touching it" rule made
> pre-contact escape free of charge.
>
> The fix was **not** to add a new die to being maimed, but to delay the key: there is no such
> thing as pulling out before anyone has touched you. No limb is drawn coming off for no
> reason on screen (there is only a `Stumble`, no severing animation) — but the rung is not
> free either: even when pressed the moment the key opens, **7.2%** of teams lose at least
> one limb.

### The three things that made escape no longer free

The top of the ladder gave, at one point, **100% unhurt exits**: fleeing carried no risk at
all. The causes were found one by one and all three fixed together.

| Why it was free | What was added |
|---|---|
| Speed was a single constant; pursuer and fugitive moved at the same speed and the net closing stayed zero | **Speed became a stat.** Oni slow (25), Kappa medium (55), Tengu fast (85). The one fleeing also slows down — they are running with their back turned |
| Melee could not reach the far half of the arena; beyond a certain distance the fugitive was untouchable | **Throwing woke up** (§4). A projectile spends time in the air; during the flight the target can flee, die or leave the field |
| Leaving the arena itself cost nothing | **The escape die.** A twisted ankle, a wound bleeding on the way back. It does not kill — it never takes health below 1 |

> **The chase has a rule of its own.** Normally a warrior locked into a move cannot walk.
> Against a fleeing target this is suspended: the pursuer runs while swinging their blade.
> Without this, the hunter would catch up, begin a move, freeze for the length of it, the
> fugitive would leave range and the blade would come down on empty air **every single time**
> — that is, an enemy who caught up could never strike. During recovery they do stop; otherwise
> the pursuer never slows down and escape collapses entirely (measured: 76% of teams pulling
> out while outnumbered were broken).

> **Pressing early is still the best option** but there is no longer such a thing as a clean
> exit: pressed the moment the key opens, **92.8%** of teams come home wounded and **7.2%**
> with a limb lost. The real price of fleeing is still **the expedition itself** — it is
> cancelled, the reward is not taken, the whole team loses honour.
>
> The price of pressing late is harsh: pulling out after being outnumbered costs the entire
> team in **86%** of fights. What the ladder says is clear — *if you are going to flee, flee
> early.*

### The honour price of fleeing

Pulling out lowers honour. From two separate items:

| Item | Where | Note |
|---|---|---|
| The penalty inside performance | `HonorTuning.EscapePerformancePenalty` | Blended with the hit rate: someone who fought well and then pulled out is still better than someone who fought badly |
| The key's flat price | `HonorTuning.RetreatHonorPenalty` | Independent of performance, applied on every pull-out |

The second item stands apart because on its own the penalty buried in performance let a
sufficiently accurate warrior **gain** honour despite fleeing. The price of pulling out must
be visible independently of how well the fight went.

> **The number has not been decided yet** (Open Decision #8). The value in the code is a
> placeholder; per the measure-before-deciding rule it will settle in Phase 9.

### The escape window (defencelessness)
From the moment the escape starts until leaving the arena:
- The warrior **cannot use Evasion or block**
- The opponent can strike with **increased accuracy**
- **Every enemy in range** gains an opportunity attack — that is, the price depends on how
  many enemies have surrounded you (§4)
- **A faster enemy gives chase** and keeps striking if they catch up
- **A ranged enemy shoots from behind**; if the projectile arrives before you leave the field
  it hits
- The escape ends not on a counter but on **distance**: the warrior really has to leave the
  arena, and stays defenceless for that whole time
- On leaving the arena an **accidental wound** die is rolled (it does not kill)

### The pool that did not bind — re-locked 2026-09-12

Stamina is spent by attacking, evading, blocking and catching, and below **30%** of the pool damage and
hit chance drop to 0.65. Until the tenth round the numbers under that rule made it decoration: an
attack spent **6** against a regeneration of **4 a second**, so a 17-second fight drained about a point
a second out of a pool of 100-180. `MaxStamina` was a stat that changed nothing — which is why the
conditioning drill's second half and the temple's long breath charm both measured as air, and why an
earlier round deleted a regeneration knob after finding it "measured zero" (§7). The knob measured zero
because the pool never bound.

**Re-locked: an attack spends 14, regeneration is 1 a second.** Swept on the 3v3 bed (4000 fights a
row): at a regeneration of 1 the fight runs 16.9 s / 17.8 s / 20.1 s at an attack cost of 6 / 10 / 14,
and only at 14 does the deeper pool decide fights. The low-stamina threshold, the dodge cost (12), the
block cost (5) and the catch cost (16) are untouched — what changed is whether the pool empties at all.
(The catch cost is **8** since 2026-12-24: see "The kit under the pool" below.)

**It moved the season, not only the fight, and the difficulty numbers were re-locked with it.** The
dojo trains stamina toward a ceiling of 180 while an adversary carries a flat 100, so a binding pool
hands the trained roster the long fight: on the measuring bed the Master tier went from 27.7% of dojos
closing and 9.4% of last nights won to **13.2% and 43.7%**. Two numbers answer it, and each touches its
own axis:

| | Was | Now | What it was measured against |
|---|---|---|---|
| `EncounterTuning.PowerPerDay` | 0.0072 | **0.011** | Deaths per warrior-fight back on the locked 4.7% (swept 0.0072-0.016: 2.6 / 4.2 / **4.9** / 5.3 / 6.0 / 7.0%). *It went to 0.010 on 2026-09-13 with the offer queue and came back to 0.011 on 2026-09-15 — see §11's queue block.* **0.0092 since 2026-10-02** — real collision (#25) cost the dojo the season, and this rung gives the death rate and the night back (§11's queue block). **0.0088 on 2026-12-24**, with the kit, and **0.0084** the same day, with the fields (both below) |
| `SeasonTuning.FinalRoundPowers` | 1.8-2.8 | **×1.30 → 2.34-3.64** | The five bouts are where a pool that binds pays most; swept ×1.15 / ×1.30 / ×1.45, nights won 14.2 / **9.7** / 6.0% with closures and deaths unmoved. **×0.95 of these on 2026-12-24** with the kit, and **2.17 / 2.41 / 2.65 / 2.89 / 3.37** the same day, with the fields (both below) |

**The kit under the pool — re-locked 2026-12-24, at the user's word.** The plate, blunt and hook numbers were locked in
September before the pool bound, and it undid them: when damage a swing is what is rationed, plate was an easy choice, cutting
beat blunt against it, and the hooks were worth nothing. Three numbers put the orders back and two give the difficulty back:

| | Was | Now |
|---|---|---|
| Damage reduction of the ō-yoroi cuirass / kabuto / heavy kote and suneate | 14 / 8 / 6 | **12 / 7 / 5** |
| `CombatTuning.CatchStaminaCost` | 16 | **8** |
| `CombatTuning.BaseDisarmChance` | 0.05 | **0.08** |
| `EncounterTuning.PowerPerDay` | 0.0092 | **0.0088** |
| `SeasonTuning.FinalRoundPowers` | 2.34 / 2.6 / 2.86 / 3.12 / 3.64 | **2.22 / 2.47 / 2.72 / 2.96 / 3.46** |

Under the rules the game is played with, 1,600 dojos × 180 days a seed, last nights won and dojos closed read, before and
after: the ordinary bed 27.55 / 23.28% → **26.65 / 22.75%** (six seeds); the rich bed 29.47 / 22.75% → **29.13 / 21.87%**, its Apprentice
37.93 / 15.63% → **38.87 / 15.07%** and its Legend 16.77 / 30.63% → **16.73 / 30.00%** (three seeds). The last night may have come
out up to a point harder. Plate at its price is worth 4 nights and no longer 10, blunt leads cutting against plate again, and the
hooks are worth 2 (all three read before the last two numbers moved; `docs/engine-bed/2026-12-phase-e-kit/`, `2026-12-phase-e-kit-2/`). **Left out on purpose:** armour on the
season's enemies, which costs six nights more, and a stamina price by weapon, which makes the jitte the answer to a two-hander.
**Still open:** a nodachi for everybody is the strongest purchase in the game.

**The fields on the board — 2026-12-24, at the user's word.** Dealing the fields out (§4) made the season harder, and the
two difficulty numbers of the table above moved once more to give it back:

| | With the kit | Now |
|---|---|---|
| `EncounterTuning.PowerPerDay` | 0.0088 | **0.0084** |
| `SeasonTuning.FinalRoundPowers` | 2.22 / 2.47 / 2.72 / 2.96 / 3.46 | **2.17 / 2.41 / 2.65 / 2.89 / 3.37** |

Six seeds of 1,600 dojos × 180 days, last nights won: the ordinary bed 26.65%, **23.07%** with the fields alone, **26.55%** with
the new numbers; the rich bed 29.42 / 25.58 / **29.75%**. Closures and deaths come back with it. Two things do not: a fight pays
about two gold less, and one or two dojos in a hundred more see a man cross the seppuku threshold. The measured dojo does not
read the ground; a player who does should lose less. Apprentice and Legend have not been read with the fields on
(`docs/engine-bed/2026-12-board-fields/`).

The re-locked Master profile on the measuring bed: **30.4% of dojos closed, 10.1% of last nights won,
net 30.1 a fight** (against the old 27.7% / 9.4% / 24.4). The season is a little harsher on the dojos
that fail and a little richer for the ones that do not — which is what a binding pool is: the trained
roster is rewarded and the thin one is punished. **The three tiers were re-swept on 2026-09-13** (six
seeds × 1600 dojos each) and their multipliers stand — the spread survived the new curve and Legend's
floor rose; the figures are in §10.

---

## 6. Honour System (Bushi / Ronin)

### The scale
A permanent 0-100 stat, starting at 50. Slow **decay** towards neutral over time (so a troll
raid is not a permanent penalty; only sustained dishonour should lead to seppuku).

### Chat commands
| Command | Effect |
|---|---|
| `!bushi` | Honour (+) to the warrior(s) in the active fight |
| `!ronin` | Honour (−) to the warrior(s) in the active fight |
| `!bushi-<name>` | Targeted, at a warrior outside the fight (+) — **small effect** |
| `!ronin-<name>` | Targeted (−) — **small effect** |

- The honour change coming from combat performance is **large**; targeted commands have a
  **small** effect (against griefing).
- ~~If the name is not found (dead/absent) it is **silently ignored** — no feedback to chat.~~
  **Void (2026-09-07):** the game now connects to chat through a **bot** and reports the
  command error (§8).
- **One targeted command a viewer a minute** (decided 2026-12-23), whoever it names. More are ignored without
  an answer. A command that found nobody does not use the minute up.
- **Being named moves one man at most 4 honour a day, either way** (decided 2026-12-26, `HonorTuning.NamedHonorADay`). It is the
  day of the dojo and the net of both sides, so a man at the ceiling can still be pulled back by the other side. The minute held a
  viewer and nothing held the crowd: 51 viewers with a line each took a man from 50 below the seppuku threshold. The live
  fight's voices and the seppuku vote have their own bounds and are not counted here.
- A name can belong to **at most one living warrior** at a time → no ambiguity in name
  resolution. (X dies, then a new X can arrive.)

### Economic effect (reward multiplier)
```
bushiRatio = bushi / (bushi + ronin)          // neutral if there are no votes
rewardMultiplier = clamp(0.75 .. 1.25)        // 100% ronin = 0.75x, 100% bushi = 1.25x
```

> **The band was narrowed (decision round, 2026-09-07).** The old band was 0.5-1.5. 0.5 meant
> a silent or hostile chat could sink the economy single-handedly; 1.5 meant hype rendering
> balance measurements meaningless. **Chat should colour the reward, not determine it.** The
> new band will be measured in `Domina.Sim` — since the same ratio is also used for the chance
> of surviving a surrender, that will be re-measured too. *(Since 2026-12-23 it is the core's default,
> `HonorTuning`, and no longer only the watched fight's.)*
The **ratio** is used rather than the raw count → fairness between small and large chats.
The lower/upper bounds prevent spam from dragging it to the extremes.

The same ratio is also applied to the **chance of surviving** after a surrender (an
honourable withdrawal or a cowardly flight).

> **In the game since 2026-12-23.** Every man of ours who got off the field, on the player's order or on
> his own nerve, is judged by the crowd of that fight; with no chat the artificial crowd's ratio goes
> through the same formula:
>
> ```
> chanceToLive = min(1, 0.90 + 0.10 × 2 × bushiRatio)     // 0 → 90%, 0.25 → 95%, 0.5 and above → 100%
> ```
>
> **0.90 is a candidate** (`HonorTuning.SurrenderMercyFloor`): this document gives no number. A crowd that is
> split or silent kills nobody. A man who **yielded** in a match is not judged, §4 has him out of the bout
> alive; nor is anybody after a fight nobody judged, or one that stalled. The die is a function of the
> season's seed, the day and the man, and the chance stands in the journal, so a reload or a replay gives the
> same answer. A condemned man meets the physician like any other mortal wound (§10).

### Seppuku
If honour falls below the threshold the warrior **does not die immediately** → it goes to a
vote.

**Queue mechanics:**
1. A warrior who falls below the threshold enters a **queue**
2. If there is an active fight, they **wait until it ends**
3. When the fight ends the vote opens, and it has **no time limit**: it runs until the player ends it (decided 2026-12-23)
4. There are **never two votes at once** — if more than one warrior falls below the threshold
   they are processed in order
5. While the vote is open `!bushi` / `!ronin` count **only towards this vote**
6. **One vote per user** (spam protection)
7. Bushi majority → **pardon**, honour recovers to a little above the threshold
   Ronin majority → **seppuku** (permadeath)
8. **Even a single vote** is valid; there is no minimum turnout threshold
9. If **zero votes** come in, **the AI decides**

**Cooldown:** a pardoned warrior gains **15 minutes** of immunity. During that time no new
vote is triggered even if their honour falls below the threshold.

**Threshold — provisional number (2026-09-04):** **30** on a scale of 100; a pardon pulls
honour up to **45** (`HonorTuning.SeppukuThreshold`, `PardonedHonor`). The user's decision,
to be played with in playtest — §14 #8 stays open.

> The old 12 was stuck to the bottom of the scale: a warrior only got there through
> back-to-back disasters, so the vote almost never opened and chat's heaviest decision was
> practically absent from the game. 30 puts the warrior a **measurable** distance from neutral
> (50). A pardon at 45: above the threshold but below neutral — a pardoned warrior should not
> fall straight into a new vote, but a pardon is not absolution either; the warrior gets up in
> debt.

**In the dojo since 2026-09-10 — `Dojo/Tribunal.cs`.** The rules above are the **live** half: they run
on the wall clock and were written for a stream. Until this date nothing outside `Honor/` called them,
so honour was a number the game wrote and never read — a broken promise, a rout and a missed week all
cost honour and cost nothing. The dojo's half restates the same rule on the **day**:

- a warrior below the threshold is **summoned when the day closes**, and answered when the **next** day
  closes. The day in between is the crowd's; on a silent dojo it is what keeps the verdict from being
  an execution the player never saw coming
- **one man stands at a time**, exactly as in the live queue
- a pardon pulls him to 45 and buys **14 days** of immunity — the live 15 minutes is nothing to a
  calendar, and a pardon that expired overnight would be worthless
- the sword goes through the roster like any other death: permadeath, the name back into the pool, the
  man counted on the closing screen
- the verdict's die is a function of the **seed and the day**, and the queue and the pardons are in the
  save: a reload is not a reroll and not a way out
- the voices already cast and who cast them (by alias, never by the viewer's name) go into the save with an
  open vote, so a term opened again in the middle of one keeps them and nobody votes twice (2026-12-23)

**One judge a man (decided 2026-12-23).** With the chat connected, its vote opens in the yard for the man who
stands. **It has no time limit:** the day waits until the player ends it with *End the vote*, and the voices settle
the verdict when the day closes. With no chat the day's tribunal decides alone. A vote nobody spoke in falls to
the same draw. If the chat drops in the middle the vote stays open for whoever comes back, and the player may
still end it. Turning the chat off in the settings ends it, and the voices already given stand. A man is asked
about once. `HonorTuning.VoteWindow` belongs to the older `SeppukuArbiter` alone; the dojo's vote does not read it.

---

## 7. Wounds and Limb Loss

### Trigger
It can happen at **any moment** of the fight (including the first blow). Low HP is **not** a
precondition. If a single blow's **ratio to max HP** crosses the threshold, the risk of limb
loss arises.

**Factors affecting the risk:**
- The blow/maxHP ratio (a hard hit = high risk)
- Weapon type: cutting (sword/axe) → limb loss; blunt (mace) → stunning (see "Stunning"
  below)
- Armour/defence level **reduces** the risk (making investment in equipment meaningful)

### Stunning (locked 2026-09-02)

The same **heavy blow** rolls two separate dice: limb severing and **stunning**. Which die
lands depends on the weapon's class — that is the trade:

| Class | Limb-severing multiplier | Stunning multiplier |
|---|---|---|
| Cutting (katana, nodachi) | 1.0 | 0.25 |
| Piercing (yari) | 0.5 | 0.15 |
| Blunt (tetsubo, kanabō) | 0.15 | **1.0** |

**A stunned warrior freezes for 0.9 seconds:** they do not walk, do not strike and **cannot
evade**. The closing of evasion is the rule's real tooth; in measurement it bites harder than
the lost move.

| Number | Value |
|---|---|
| Threshold at which the die is rolled (blow/max health) | 0.20 |
| Base chance | 0.35 |
| Freeze duration | 0.9 s |
| Multiplier for a blow to the head | 2.0 |
| The counted share of the armour's severing resistance | 0.6 |
| Chance that the stunned warrior lets go of his weapon | **0.15** (locked 2026-09-10) |

**A stun also drops the weapon (locked 2026-09-10).** This is the third trigger of dropping a
weapon and the first in which the **defender** loses one — the other two spend the striker's
weapon (a blow bouncing off armour, a blade caught in a hook). The die is read from the weapon in
the **stunned man's own hand** (the tendency to leave the hand: cutting 1.0, piercing 0.6, blunt
0.2), so the blunt class wins the trade a third time: it inflicts the stun, and it keeps its grip
when it is stunned itself. The weapon falls **behind the man who landed the blow**, which is what
makes fetching it expensive — the lesson of the disarm round was that the direction, not the
distance, carries the cost.

> **The number is a budget, not a threshold.** Swept 0 / 0.05 / 0.10 / 0.15 / 0.30 / 0.45 across
> 24 scenarios (20.000 fights, `losing:0.7`): every effect is linear in the chance, there is no
> knee to sit on. 0.15 is where the rule is visible without being paid for twice — 5.06% of the
> player's warrior-fights lose a weapon this way (13% of them are picked up again), the blunt
> master gains +0.48 points (`club` 92.90 → 93.38) while the cutting master does not move
> (`blade` 92.25 → 92.33), the team pays -0.52 (`3v3` 66.80 → 66.28), and the ordinary encounter
> does not feel it at all (`patrol` 96.69 → 96.69). At 0.30 the same lines read +1.18 / -1.30.
> The rule's sharpest effect is exactly where it should be — the heavy blade in front of a club:
> `veteran` (nodachi against a tetsubō) 78.42 → 75.80, and 73.47 at 0.30.

**Two protective rules:**

- **A warrior pulling out cannot be stunned.** Because stunning freezes them, an enemy with a
  blunt weapon could cancel the player's only intervention (§5) on a single die
- **A stunned warrior is not stunned again** — the duration is not refreshed, there is no
  lock-up. When it ends the warrior returns to their normal cycle; a "Flee" key pressed in the
  meantime is **not swallowed**, it is held and processed there

> **Why this rule was written:** the blunt weapon was losing to cutting on the severing
> multiplier (0.15 against 1.0) and getting nothing in return. Measured (same warrior, same
> enemy, only the weapon differing; 20,000 fights): without the rule, cutting takes 91.57% and
> blunt 88.68% of victories — blunt is worse on every axis. At a base chance of 0.35 the two
> are level at 92.06% / 92.08%. At 0.60 blunt pulls ahead, at 1.00 it becomes dominant.
>
> The player pays for it too: in 3v3 the Oni's tetsubo now bites and the player's victory
> falls from 69.31% to 65.20%. Absolute balance is Phase 9's job; the numbers here hold the
> **ratio** between classes.

### Blade catching — jitte and sai (locked 2026-09-03)

§4 rejects the hand-carried shield (the *tate* is a fixed pavise planted in the ground, and
an arm shield was not common in Japanese warfare) and said that the same mechanical need is
met by the **jitte/sai**. The rule is now in the core.

**Catching is the second defensive axis, tried before evasion.** Evasion makes the blow miss
and it ends there; catching **erases** the blow and leaves the attacker exposed for **0.6
seconds** — a locked warrior does not walk, does not strike, cannot evade. **When the lock lets go he
still serves the recovery of the blow that was caught** (decided 2026-12-23); before that he was free to
strike again at once.

The die is fed by three things:

| Multiplier | Where it is read from | Values |
|---|---|---|
| Grip (`CatchSkill`) | The defender's implement | jitte 1.0, sai 1.25, everything else 0 |
| Catchability (`CatchFactor`) | The attacker's weapon | cutting 1.0, piercing 0.7, blunt 0.25, fist 0 |
| Leverage | If the attacker's weapon is two-handed | ×0.75 |

| Number | Value |
|---|---|
| Base chance | 0.24 |
| Lock duration | 0.6 s |
| Stamina cost | 16 |
| Ratio added at Accuracy 100 | 0.5 |

**Catching is tied to Accuracy, not Evasion.** Had both defensive axes fed from the same stat,
the equipment decision would be a copy of the stat decision and the jitte would be merely "the
second defence of a high-evasion warrior".

**Three protective rules:**

- **Only melee is caught** — a projectile arriving through the air does not settle into the
  hook
- **A blow from behind is not caught**: a weapon you cannot see cannot be held, and if the
  rule worked here too the price of encirclement (§5) would be erased
- **A warrior pulling out does not catch** — the twin of the protection in stunning: no new
  die is placed on top of the escape promise

The two implements (22 damage / jitte 1.10 s, sai 1.15 s since 2026-09-19; 15 / 1.00 / 1.05 before it)
are deliberately in the **blunt**
class: neither is sharp, both are for holding and jabbing. The difference between them is not
damage but **volume** — the sai catches 3.71 per fight, the jitte 2.75.

> **Measurement (1v1, 20,000 fights, `losing:0.7`; the control is a katana on the same body):**
>
> | Weapon | Victory | Limb loss | Catches/fight |
> |---|---|---|---|
> | Katana (control) | 73.09% | 0.90% | 0.00 |
> | Jitte | 72.63% | 0.52% | 2.75 |
> | Sai | 72.73% | 0.45% | 3.71 |
>
> The base chance turned here: at 0.15 the jitte gets 61.16%, at 0.20 68.53%, at 0.30 77.22%.
> At 0.24 the katana stays ahead on victory and the catching implements take **not coming home
> maimed** — every option is best at something.
>
> **A heavy weapon is the answer to catching.** When the enemy carries a two-handed nodachi the
> jitte wins 29.37% and the katana 34.78%, and the jitte also loses its limb protection (11.77%
> against 11.42%) — that is, carrying a jitte against a nodachi is simply the wrong choice. At a
> leverage multiplier of 0.5 this hole widened to 14 points (21.04%); 0.75 turns the trap into a
> preference.
>
> **The lock duration does almost nothing in measurement** — the same finding as with the stun
> duration. In 1v1, going from 0 s to 1.2 s only moves it from 72.44% to 73.72%. The window that
> opens coincides with the gap the warrior was already waiting through in their own attack cycle;
> where the rule bites is **the erased blow**. In 3v3 the team value did not separate out either,
> but for a different reason: there, a recruit carrying a jitte sees only ~0.57 **catchable**
> blows per fight (the ceiling was measured with `--catch-chance 1.0`). 0.6 s was chosen because
> it is long enough to read on screen and below the point where the trade turns.
>
> **Weapons being dropped changed this table too (2026-09-03).** The three numbers above were
> measured before that rule. With the rule, katana 75.02% / jitte 78.00% / sai 78.88%: in front
> of a sword-carrying enemy the catching implements are now ahead on victory as well, because
> they wrench the weapon they catch out of the palm. What the katana is "best at" moved — not
> victory but **an armoured enemy** (60.81% against the jitte's 34.14%). The leverage brake still
> stands: against a nodachi, jitte 35.22%, katana 37.84%.
>
> **The stamina cost bites not by making catching rarer but by tiring the warrior.** At a cost of
> 0 victory is 76.85%, at 16 it is 72.63% — but the number of catches is the same in both (2.72 /
> 2.75). At 8 it binds not at all (76.85%), at 30 it is ruinous (41.07%).
>
> **8 since 2026-12-24.** That reading is from before the pool bound; since then 16 left the hooks worth nothing in a season.
> A torite's jitte wins 89.4% against the katana at 8 with the rest of the kit (85.3% before), 49.0% against a two-hander (42.1%).

### Poison (locked 2026-09-03)

Poison is **the only way around damage reduction**. Plate stops a cut, stops a share of blunt
force (0.6 above) and stops poison not at all — a dose works on the blood, not on the armour.
The price of that is that the weapon's own steel is light.

**The rule.** Every hit landed by a poisoned weapon leaves a **dose** on the defender — no die
is rolled; if the edge grazed the skin the poison went in too. A dose eats health once per
second; the damage passes through neither the armour nor the Defence stat. Doses **stack** (up
to the cap), and the duration is reset with every new hit.

| Number | Value |
|---|---|
| Damage per tick (at dose 1) | 2.5 |
| Tick interval | 1.0 s |
| A dose's lifetime | 6.0 s |
| Maximum dose | 3.0 |
| Poisoned tantō | 7 damage / 0.85 s (clean tantō 13/0.85) |
| Poisoned shuriken | 12 damage, 2 rounds of ammunition (clean shuriken 12, 4 rounds) |

**Three limiting rules:**

- **Poison neither severs limbs nor stuns.** Both are consequences of *a blow*; in poisoning
  there is nobody striking. A poisoned weapon takes no share of the game's signature mechanic —
  that is half of the trade
- **Death by poison is a separate cause** (`DeathCause.Poison`): no blow on the field felled
  the warrior
- **The poison in a warrior pulling out does not stop.** Stunning and catching do not apply to
  someone pulling out so that no *new die* is placed on top of the escape promise; poison is not
  a new die but the continuation of a price already paid — the key is not an antidote

> **Measurement (1v1, 20,000 fights, `losing:0.7`):**
>
> | Weapon | Unarmoured oni | Oni in ō-yoroi |
> |---|---|---|
> | Katana (control) | 73.09% | 68.62% |
> | Clean tantō | 31.14% | 1.23% |
> | Poisoned tantō | 72.19% | **77.19%** |
>
> The poisoned blade is level with the katana in an open fight and pulls ahead in front of
> armour. **Wearing ō-yoroi against a poisoner is a loss:** the plate does not read the dose, and
> its weight slows the blow.
>
> **The first setup gave the wrong answer.** With the blade left at 13 damage, poison was merely
> rescuing a weak weapon (74.00% / 55.99%) — it never got past armour at all, because most of its
> output was still steel. Only once the blade was dropped to 7 and the dose raised, so that 60% of
> the output went to poison, was the claim confirmed.
>
> **The real knob is the dose cap:** at 1 the poisoned blade is plainly bad (16.71%), at 2 still
> behind (50.92%), at 3 level, at 5 dominant (82.25%). A dose's **lifetime**, meanwhile, does
> almost nothing past 6 seconds (3 s 52.90%, 6 s 72.19%, 9 s 73.11%): a fast weapon is
> continuously refreshing the duration anyway. The tick interval is not a neutral knob but
> directly the damage rate (94.93% at 0.5 s, 30.40% at 2 s); 1 s, divided into the dose's
> lifetime, makes poison **countable** — six hits.
>
> **Weapons being dropped changed this table (2026-09-03).** The numbers above were measured
> before that rule; with it, the poisoned blade also gets dropped when it strikes ō-yoroi (20.18%)
> and the table becomes: katana 75.02% / 60.81%, poisoned tantō 74.26% / **69.39%**. Poison's
> claim stands — it is still the only real answer in front of armour — but **"wearing heavy kit
> against a poisoner is a loss" is no longer true**: dropping gave armour back the share it had
> lost, and plate now earns 5 points in front of a poisoned blade (14 in front of a sword).
>
> **When the poison is turned on the player** (3v3, the tengu throwing poisoned shuriken; the
> control is the same roster): victory falls from 65.20% to 60.35%, escape from 8.10% to 6.86%,
> death rises from 45.45% to 50.44%, and 1.3% of deaths are directly from poison. §5's ladder
> stands — escape still works, it is just dearer.

### Dropping a weapon (locked 2026-09-03)

Poison went around armour; dropping writes armour's **answer**. Plate now not only lowers
damage, it also **breaks the grip** of whoever strikes it.

**The rule.** It comes from two places:

1. **A blow landing on armour** can knock the attacker's own weapon out of their hand. The die
   comes from the weapon's tendency to leave the hand and the hardness of **the piece struck**;
   hardness is read from that piece's severing resistance. A blow landing on a bare region
   **never** causes a drop — what breaks the grip is not flesh but the shock coming back off
   plate
2. **A caught weapon** can be wrenched out of the palm at the hook. This die does not stack **on
   top of** the lock, it **replaces** it: with the weapon leaving the hand the bind is also
   released, and the attacker comes free — but weaponless

The weapon **does not break, it falls**: it comes to rest at a point in the arena and returns
to its owner when the fight ends. The reason for this is deliberate — breakage would open an
inventory, repairs and a spare-weapon ledger; the game's question is not equipment upkeep but
how **that fight** is going.

**Picking up.** A dropped weapon can be picked up by **anyone with an empty hand**: the one who
dropped it, a teammate, an enemy. There are two limits:

- **Someone with a weapon in hand neither picks up nor looks.** They will not take a single step
  towards the blade on the ground; otherwise the fight would turn into a looting round
- **They do not pick up a weapon they cannot use**: a warrior who has lost an arm walks past a
  two-handed weapon on the ground

A weaponless warrior keeps fighting — with fists (8 damage, range 100). The size of the loss
varies from weapon to weapon: a warrior who drops their nodachi gives up 34 damage and 150 range
at once. While there is a weapon they could fetch they **do not start a charge** (2026-12-23): they do what
they would have done without one. Until then such a man wound up, "ran" and stood still.

| Class | Tendency to leave the hand | Rationale |
|---|---|---|
| Cutting | 1.0 | An edge that lodges in plate twists |
| Piercing | 0.6 | The tip slides, the haft stays in the palm |
| Blunt | 0.2 | A staff bouncing back does not leave the palm |
| Fist | 0 | There is nothing to drop |

| Number | Value |
|---|---|
| Base chance on a blow landing on armour | **0.08** (0.05 until 2026-12-24) |
| Chance a caught weapon is dropped | 0.05 |
| Hardness share (from the piece's severing resistance) | 1.0 |
| Throw distance | 250 units, **behind the opponent** (the engine's fight since 2026-12-23; it was 220 in the code until then, and still is in the reference resolver) |
| Pick-up distance | 60 units |

**Three limiting rules:**

- **A projectile drops nobody's weapon** — what is thrown has already left the hand
- **Dropping does not touch the permanent state.** The core only produces the events
  (`WeaponDropped`, `WeaponPickedUp`); the warrior leaves the fight with their own kit
- **The die is rolled against the attacker's weapon**, not the defender's

> **Measurement (1v1, 20,000 fights, `losing:0.7`, the enemy in ō-yoroi):**
>
> | Weapon | Rule off | Rule on | Drops | Picked up |
> |---|---|---|---|---|
> | Nodachi (cutting) | 94.25% | 87.53% | 11.76% | 7.3% |
> | Tetsubo (blunt) | 90.55% | **89.20%** | 2.73% | 4.8% |
> | Yari (piercing) | 79.69% | 75.48% | 9.86% | 8.4% |
>
> **The trade turns in front of plate.** Without the rule, cutting is ahead even against an
> armoured enemy (94.25% against 90.55%); with the rule, blunt pulls ahead. This is the blunt
> class's third gain, and it appears exactly where armour is thickest.
>
> **The base chance was swept** (cutting / blunt victory): at 0.02 it is 91.50% / 89.77% — cutting
> is still ahead, the rule turns nothing. 0.05 is where the trade flips. At 0.08, 84.09% / 88.78%;
> at 0.20, 72.93% / 86.83%: a cutting weapon becomes uncarriable in front of an armoured enemy.
>
> **0.08 since 2026-12-24.** Once the pool bound, 0.05 no longer turned the trade: a nodachi read 80.6% against plate and a
> tetsubo 77.9%. With the rest of the kit it is 79.4% against 82.5%.
>
> **What carries the price is not distance but direction.** If the weapon falls behind its owner,
> the walk to pick it up pulls the warrior back out of the fight, and in front of a **slow** enemy
> a drop becomes a free breather — measured: as the throw distance grew the player's victory
> *rose* (94.30% → 94.55%, against 94.25% with the rule off). Being thrown sideways comes to the
> same thing (94.4%). When it falls behind the opponent the price becomes real, because going for
> the weapon means walking through the enemy. Distance itself is no longer a knob after that: 150,
> 250 and 400 units give the same result (87.43% / 87.45% / 87.48%).
>
> **Picking up does not work one-on-one, it works in a crowd:** in 1v1, 7.3% of dropped weapons
> are recovered; in 3v3, 40.4%. Because the targeting is split, in a crowd you can get to your
> weapon — that is, the rule's price varies with the shape of the fight rather than being a fixed
> penalty.
>
> **The drop chance on a catch was swept separately** (`jitte`/`sai`/`katana`, the enemy armed
> with a sword and unarmoured): at 0, 74.87% / 75.22% / 75.02% — a catching implement gains
> nothing from dropping weapons. At 0.05, 78.00% / 78.88% / 75.02%. **At 0.10 the brake breaks** —
> the jitte becomes the right choice against a nodachi too (38.27% against the katana's 37.84%)
> and `CatchTwoHandedFactor` becomes meaningless.
>
> **The rule does not make catching the superior weapon**, because two brakes still stand:
>
> | Matchup | Jitte | Katana |
> |---|---|---|
> | Sword-armed, unarmoured oni | **78.00%** | 75.02% |
> | Oni carrying a two-handed nodachi | 35.22% | **37.84%** |
> | Oni in ō-yoroi | 34.14% | **60.81%** |
>
> Every option is still best at something: the jitte against the sword, the katana against
> armour, the sai for limb protection (0.48%).
>
> **The team price** (3v3): when all the enemies wear full kit, victory falls from 67.32% to
> **65.35%** and 9.32% of the player's warriors drop their weapon during the fight. Without the
> rule, armouring the enemy **helped** the player (65.20% → 67.32%; heavy kit slows the blow); the
> rule inverts that. Because 40% of dropped weapons are recovered in a crowd, the wall is not as
> hard as it is one-on-one.

### Armour is slot by slot

Armour is not a single number; it consists of separate pieces for **head / body / sword arm /
off arm / right leg / left leg** — six slots. Damage reduction and limb-severing resistance are
read from the piece for **the region the blow lands on**.

| Set | Head | Body | Sword arm | Off arm | Right leg | Left leg |
|---|---|---|---|---|---|---|
| Light keikogi | — | keikogi | — | — | — | — |
| Dō-maru | — | dō | kote | kote | suneate | suneate |
| Ō-yoroi | kabuto | ō-yoroi cuirass | heavy kote | heavy kote | heavy suneate | heavy suneate |

> **Why limb by limb (2026-09-02):** a single "arm" slot counted the two vambraces as one piece
> and could not represent the remaining arm of a warrior who had lost one. Split apart, it becomes
> possible to armour a single arm and the loss itself becomes sided: the sword arm and the off arm
> are separate losses (see "Permanent penalties" below).

> **Why slot by slot:** as long as resistance stays a single scalar, "good armour" advances on one
> axis and the genuinely interesting equipment decision — **a heavy cuirass, bare arms**: cheap and
> fast, but with a high chance of coming home armless — never exists at all. This shows directly in
> measurement: because the dō-maru leaves the head open, eye loss only halves, unlike arm and leg
> loss.

### The weight of armour — locked (2026-09-02)

As long as armour has no in-combat price, kit is not a **decision** but a wallet check: in
measurement ō-yoroi raises victory from 69% to 92%, lowers death from 45.5% to 21% and limb loss
from 7.45% to 0.61%, and pays nothing in return. Its only brake was price, and that does not exist
until the economy numbers (Open Decision #5) arrive.

Weight carries this onto the field. Every piece has a weight; the set's total **lengthens the
attack cycle**.

| Piece | Weight | | Set | Total |
|---|---|---|---|---|
| Keikogi | 1 | | Unarmoured | 0 |
| Dō-maru cuirass | 4 | | Light keikogi | 1 |
| Ō-yoroi cuirass | 7 | | Dō-maru | 7 |
| Kote / heavy kote | 1.5 / 3 | | Ō-yoroi | 16 |
| Suneate / heavy suneate | 1.5 / 3 | | | |
| Kabuto | 3 | | | |

| Number | Value | What it does |
|---|---|---|
| `ArmorWeightAtFullPenalty` | 16 | The weight at which the full penalty applies — complete ō-yoroi |
| `ArmorAttackSlowdownAtFullWeight` | 0.75 | How much the attack cycle lengthens in full kit |

**0.75 is the threshold at which the trade turns.** All three tiers end up best at something: the
dō-maru wins the fight (71.8% victory, 40.3% death), ō-yoroi buys not coming home maimed (0.82%
limb loss against 3.38%), and light kit is cheap and weightless. (Read before the pool bound. On 2026-12-24, 3v3: light 58.8%, dō-maru
73.2%, ō-yoroi 75.6%, which was 80.1% before its pieces went to 12 / 7 / 5.) At 0.60 ō-yoroi is still ahead on
every axis (76.3% victory, 37.0% death); at 0.90 heavy kit is plainly bad (64.3% victory).

### Armour wear and destruction (locked 2026-09-03)

Armour had two prices: cost and weight. This is the third — **armour is a consumable.**

**The rule.** A piece wears by as much damage as it stops: every point it absorbs comes off its own
durability pool. When the pool runs out the piece **falls apart on the spot** and that region is
bare for the rest of the fight; a destroyed piece is **gone permanently**. The difference from
weapons is deliberate — a dropped weapon comes back at the end of the fight, a shattered plate does
not.

**Wear belongs to the warrior, not to the fight.** A piece is not used up in a single fight; it
wears down over expeditions and one day falls apart in the middle of a fight nobody expected. The
core does not touch the permanent state: it writes the wear and the destroyed slots into the fight
summary (`ArmorDestroyed`), and the dojo keeps the ledger — the same path as with limb loss.

**The pool is reduced by the damage absorbed, not by the damage incoming.** What wears a piece is
the blow it stops. Had it come off the incoming damage, thin cloth and thick plate would be used up
at the same rate and the tier difference would exist only on paper.

| Piece | Reduction | Durability |
|---|---|---|
| Keikogi | 4 | 40 |
| Dō-maru cuirass | 9 | 110 |
| Ō-yoroi cuirass | 14 | 180 |
| Kote / heavy kote | 4 / 6 | 45 / 75 |
| Suneate / heavy suneate | 4 / 6 | 45 / 75 |
| Kabuto | 8 | 90 |

A destroyed piece **also leaves its weight behind**: a warrior whose protection is gone gets their
speed back. In the same way it leaves its hardness behind — a region left bare no longer knocks the
enemy's weapon out of their hand.

> **Measurement (3v3, 20,000 fights, `losing:0.7`):**
>
> | Kit | Wear per fight | The team's total durability | Lifetime |
> |---|---|---|---|
> | Light keikogi | 5.4 | 40 | ~7 fights |
> | Dō-maru | 20.2 | 290 | ~14 fights |
> | Ō-yoroi | 38.7 | 570 | ~15 fights |
>
> The numbers confirm the rule's real claim: **the kit that absorbs the most is the kit that wears
> the most.** Ō-yoroi absorbs seven times the damage of light kit and carries slightly more than
> seven times the durability in return — expensive kit buys protection, and not for free.
>
> **No piece falls apart in a single fight** (zero across 20,000 fights at default pools); the
> moment of destruction comes when you take the field in worn kit. That moment was measured by
> scaling the pools down: at 0.25, 0.12 pieces are destroyed per warrior (victory 69.92%, limb loss
> 0.94%); at 0.1, 0.89 pieces (victory 67.55%, limb loss **1.93%**). That is, going into a fight in
> worn armour is not just taking more damage but **doubling limb loss** — the price of not renewing
> the kit shows up in the roster.
>
> **The end of the chain:** an enemy whose armour has fallen apart no longer knocks anyone's weapon
> out of their hand. With all the enemies in full kit the rate at which the player's weapon is dropped
> is 1.81%; when they enter in worn kit it falls to 1.41% (victory 65.35% → 63.83%). As the armour
> goes, the fight becomes **deadlier but cleaner**: more cuts, fewer dropped weapons.

### Two lines that were tried and dropped

Weight could have bitten in three places; two fell in measurement.

- ~~**Stamina recovery: measured zero.**~~ Cutting regeneration by 90% in full kit moved 3v3 victory
  from 92.34% to 92.33%. Stamina was not binding in that fight, and the knob was deleted.
  **Void 2026-09-12 (tenth round):** the reading was true and the conclusion was the wrong way round —
  regeneration measured as nothing *because* the pool never bound, so the finding was about the
  stamina numbers and not about regeneration. See §5, "The pool that did not bind".
- **Walking speed: the gain could not be measured, and the price was §5's promise.** A speed penalty
  did not move victory at all but rendered the "Flee" key useless: because the escape ends on
  **distance** rather than a counter (§5), a kitted warrior is caught before they can leave the
  arena. The death difference the key buys fell from 2.0 points to **0.0 points** at a 25% penalty
  (46.35% pulling out, 46.44% not; without the penalty, 44.32% against 46.33%). That is why weight
  does not touch walking.

The one remaining line is attack speed, and the reason is the same in both cases: **the fight is
decided by the exchange of damage**, and any penalty that does not touch that exchange does not
measure.

### Hit region

Every hit lands on a region. The weights are deliberately unequal:

| Region | Weight |
|---|---|
| Body | 45 |
| Leg (12.5 each) | 25 |
| Arm (10 each) | 20 |
| Head | 10 |

> **Why the body dominates:** had the regions been equal, body armour would be just one of four
> pieces and would lose its value; armour investment would turn into a flat "spread it evenly"
> optimisation. With the body dominant, body armour becomes the main investment and limb armour a
> specialisation decision.

The region concerns **damage and armour**; not the outcome tree. A heavy blow to the body also costs
a limb — the severed limb is then chosen from among the remaining limbs with the same weights.

> **The measured reason:** when "a blow to the body should not sever" was tried, intervention became
> almost riskless and the player's victory went from 36% to 53% (10,000 fights, 3v3). Whereas §7's
> promise is "pressing the key saves a life but **is not free**". The region is not allowed to
> override the outcome tree.

### The outcome tree

When a heavy blow lands the severing die, what decides is **whether the blow is lethal**:

```
heavy blow + severing die landed
  ├─ health > 0  → the limb goes, the warrior stays on the field, THE FIGHT CONTINUES
  └─ health ≤ 0
       ├─ the player pressed "Flee" → they lose the limb but LIVE
       └─ did not press             → DEATH (gore/finisher animation)
```

| Case | Outcome |
|---|---|
| Light/medium blow | HP damage only, no permanent effect |
| Heavy blow, not lethal | **They lose the limb and keep fighting** — no key needed |
| Heavy blow, lethal + the player surrendered in time | **They live but lose the limb** — permanent stat penalty + visual change |
| Heavy blow, lethal + no intervention or too late | **Death** |

> **Why this was split in two.** Under the previous rule limb loss only occurred while
> `PlayerIntervened` was set; and that flag is only raised by the "Flee" key, which per §5 **ends
> the expedition**. The result: **winning while losing a limb was mathematically impossible.**
> 20,000 fights were measured, victory + limb loss: **0 times**. Every warrior who came home maimed
> was a monument to an abandoned expedition; a one-armed champion could never come home. This
> contradicts the "retire them or keep using them" decision below — that decision assumes the maimed
> veteran has won something.
>
> The weight of the key is preserved. But the key is **not a trade**: "turning death into limb loss"
> is only one branch of the tree. The key starts a **pull-out** whose outcome is unknown at the
> moment it is pressed; its price lands somewhere on the ladder in §5.

### How often it should happen

Limb loss is the game's signature mechanic; it should not be a rare surprise but **a regularly
experienced outcome**. The rate is **not a single number but a function of the kit** — a well
armoured warrior comes home intact, one in cheap kit does not.

Measured (3v3, 20,000 fights, `losing:0.7` player model, weight locked). This table is the balance
target:

| Kit | Exposed | Weight | Death | **Limb loss** | Victory |
|---|---|---|---|---|---|
| Unarmoured | all | 0 | 45.5% | **7.45%** | 69.1% |
| Light keikogi | arms, legs, head | 1 | 42.5% | **6.04%** | 71.3% |
| Dō-maru | head | 7 | 40.3% | **3.38%** | 71.8% |
| Ō-yoroi | — | 16 | 41.6% | **0.82%** | 71.5% |

A mixed mid-game roster (mostly in light/medium kit) thus produces roughly **5%** maimed — but that
is not a constant, it is the result of the player's equipment spending.

> **The key does not determine the rate; it determines deaths.** In the same kit, the limb loss of a
> player who never pulls out and one who pulls out early is almost identical (8.8% against 8.0%),
> while deaths fall from 48% to 29%. Before the rule changed the opposite held and the rate depended
> entirely on when the key was pressed — and back then victory + limb loss was impossible.

**16.5%** of won fights bring home a maimed warrior (light-kit measurement): a maimed roster is now
the record not only of abandoned expeditions but of **dearly bought victories** too.

### Permanent penalties
| Loss | Effect |
|---|---|
| Sword arm | Attack strength ×0.65, cannot use two-handed weapons, switches to the one-handed animation set |
| Off arm | Attack strength ×0.85, still cannot use two-handed weapons |
| Leg (each) | Evasion ×0.55, walking speed ×0.60, limping animation |
| Eye | Hit rate ×0.75 |

**A limb is missed from the moment it is lost** (decided 2026-12-23): the same multipliers apply for the
rest of that fight, and a lost arm ends a two-handed weapon there and then.

Losses compound: a warrior who loses both legs has their speed down to ×0.36. The reason the sword
arm and the off arm are separated is that the first is the blow itself and the second is balance —
both end two-handed weapons, but for someone fighting one-handed the loss of the off arm is a
bearable one.

A warrior does not become unusable — they stay in a middle state, "weakened but able to serve". It
leaves the player with the decision: **"retire them or keep using them"**.

### Visual implementation
A modular character: limbs as separate meshes/bones. At the moment of severing, a special
dismemberment animation + blood VFX. Afterwards it switches **permanently** to the missing-limb
model and the altered animation set.

### Recovery
- A wounded warrior cannot go on an expedition for X days (the length depends on the severity of the
  wound)
- Natural recovery is slow; an **infirmary/physician building** + a **medicine resource** speed it up
- Medicine is added to the economy as a new resource type

---

### A fight that hits the stall guard (locked 2026-09-13, build step 8)

`CombatTuning.StallGuardSeconds` (900 s) is a safety ceiling, not a rule of the fight: `Battle.Run()`
is a loop whose only ordinary exit is one side finishing the other, and two sides that can neither
close nor finish would run forever. Reaching it is **an anomaly, not a result** — in the sim it is a
counted stall with a seed to reproduce.

In the game it still has to end somewhere, so the **dojo** answers it: the encounter closes as
**unresolved**.

| | What happens |
|---|---|
| Reward | **None** — nobody held the field |
| Honour | **Unchanged**, in either direction. The province saw no fight it could read; a resolver failure must not push a man toward the seppuku threshold |
| Morale | **No swing**. Nobody won and nobody was beaten — but a man who broke still carries his panic, and a comrade who fell is still a funeral |
| Wounds, wear, the fight's lesson | **Stand**, exactly as in any other fight |
| The day | **Eaten**, and the week's compulsory fight counts as filed: the party did take the field |

Nothing about it is balanced around, and the sim's anomaly count is untouched — if this line ever
shows up in play, it is a bug to reproduce, not a tactic.

## 8. Chat Integration

### Participation (opt-out — the Domina model)
- **Everyone in chat is in the pool by default.** When a new recruit slot opens the system draws at
  random from users who have spoken in chat.
- A user who types **`!no`** leaves the pool (as in Domina) — consent is preserved
- **`!join`** is a priority signal ("move me up"), not a requirement
- If the pool is empty (single-player, or nobody has spoken) → it generates from the **Japanese name
  pool**
- A generated/drawn name is **always editable by the player**
- A man who takes a viewer's name, or any other, **keeps the face he had** (decided 2026-12-23)
- The gate lets a viewer's man in when the food in store **and the food the purse can still buy that day** feed
  him with the rest (decided 2026-12-23). Nothing is bought at the gate, and no gold is counted that is not there
- **A username filter is mandatory** — profane/inappropriate names are not taken into the pool
  (necessary for a game published on Steam)
- **The streamer's own blocked words** go through the same filter (decided 2026-12-23): `word` blocks a name that
  is that word or has it set apart, `*word*` blocks it anywhere. They are kept with the settings, not with a term.
  A man who already goes by a viewer's name that a new word blocks is renamed at once
- **One press strikes a viewer's name** off a man, with no second question (decided 2026-12-23): he takes a
  generated name, the change is journaled, and that viewer is not drawn again until the game is closed

> **Why opt-out and not opt-in:** the power of the mechanic is **surprise**. Opt-in kills the
> surprise and also leaves out the lurkers who are the majority of chat → in small streams the pool
> is permanently empty and the system always falls back.

### Bits: the community goal (decided 2026-12-23)
**Built and switched off** (`BitsGoal.IsOn` in `Domina.Chat`) until Twitch answers in writing. While it is off there
is no setting and no text on the screen, and Bits change nothing in the yard.

- The whole channel's Bits fill **one bar**. At **150** an ordinary recruit comes to the gate, at most **one every
  7 days** and **six a term**
- He is a recruit of the market's kind. **The amount no longer decides anything about him**: the older rule, that a
  donation set the starting training level, is withdrawn
- He goes by the name of one of those who gave, drawn from the season's seed, through the same filter and the same
  `!no`. The player still decides at the gate, and a man sent away is spent
- What is given above 150 is kept for the next man, and so is what comes in during the 7 days or while no bed is
  free. After the sixth man the bar takes no more
- Permadeath and limb loss **apply exactly as usual**
- The screen never prints what Bits are worth in gold, and never calls them a purchase or a donation
- The older hero scale (`HeroScale`) stays in the code with no scale set, so it lets nobody in. The goal replaces it
- Kick's Kicks fill nothing: Kick chat is not wired

### Scope rule
All chat interaction affects **only that streamer's own session**. There is **no** shared/global
economy, channel-points system or real-money betting (compliance with Steam policy).

---

## 9. AI Audience (Single-Player Equivalence)

When there is no real chat **or** when a vote receives no votes at all, the AI steps in.

- The AI looks at the **same performance signals** real chat would look at: hit rate, aggression,
  damage taken, how "showy" the fight was
- It produces its own bushi/ronin ratio → the same reward multiplier formula runs
- In a seppuku vote it decides with a **weighted probability** based on the honour level (the lower
  the honour, the higher the chance of seppuku)

The result: single-player is **mechanically equivalent** to stream mode. No system stays shut off.

**But fake chat is not generated (2026-09-07).** In single-player, a fake conversation stream with
invented usernames is not shown; the crowd is read as a single **aggregate indicator** — a mood and
the multiplier in force (e.g. *displeased ×0.82*). Invented names cannot stand in for the real
viewer names the player knows; an honest indicator was preferred over an empty imitation. The
indicator stays readable in stream mode too, next to the real chat stream.

**In the game since 2026-12-23** (`Honor/Audience.cs`). The onlookers read a watched fight's hit rate, aggression,
damage and showiness and go through the chat's own formula and band. One real vote silences them; a stalled fight gives
nothing, and bounties and the last night have no fee effect. The reading rolls no die and is journaled, so a replay never
asks again. Its numbers are candidates (`AudienceTuning`, `docs/engine-bed/2026-12-ai-crowd/`).

**A bounty's reward stays the sum it was promised at (the user's decision, 2026-12-24).** Neither the crowd nor the clerk's
standing moves it, though both move the fee of the board's work. It is a price on a head, named when the word is given. This is
on purpose and not a gap to be closed.

**The seppuku vote also opens when the fight ends in real time.** The time model moved to pausable
real time (§10) but the queue mechanics were kept: a warrior who falls below the threshold waits, the
vote opens when the fight ends and runs until the player ends it (§6), and there are never two votes at once. Stopping the
fight for a chat vote would break the rhythm of automatic combat and turn every seppuku candidate
into an interruption.

---

## 10. Expedition, Roster and Dojo

### Time: pausable real time (decision round, 2026-09-07)

> **The old model, now void:** the discrete day. The code that built day closing, event triggering
> and chat voting around the discrete day will be reworked.

- Time **flows and can be stopped** (the Domina model). The core still advances on a **fixed tick**
  and determinism is preserved — real time is only the clock driving the tick
- **In the game since build-order step 8 (2026-09-13).** The core was **not** touched: `AdvanceDay()`
  is still the atomic unit and every number measured against it stands. The pacing lives in
  `Domina.Presentation/DayClock.cs` and in `DojoHub`:
  - **Speeds** ‖ / 1× / 2× / 4×, on the navigation bar, and the **space bar** pauses from any screen.
    `SecondsPerDay = 60` — **not a measured number**, and it cannot be one: 180 days is three hours at
    1× and about three quarters of an hour at 4×, before a fight is watched. A playtest number
  - **A hold is not a pause.** The game holds the clock while the arena is open or while a party is
    half picked; the player pauses it with his own key. Releasing a hold gives him back the speed he
    chose, and his pause cannot clear a hold
  - **The flow stops for what has to be answered** (`DayInterrupt`): a happening, a tribunal verdict, a
    move on the map, an unanswered raid, a payroll that emptied, hungry men, a broken promise, the
    season changing gear. It does **not** stop for a building finished or a man out of the infirmary —
    a clock that stops every morning is the button-driven day with extra steps. The rollovers queued
    behind an interruption are dropped rather than run past it, and a long frame can never close more
    than three days
  - **The dojo's day does not run under a fight.** The expedition already paid for that day, and a
    player watching the arena cannot answer anything the morning would bring
  - **A window clicked away from does not spend the season.** Losing focus holds the clock and getting
    it back releases it, so the player returns to the speed he left rather than to a paused game
  - **"Spend the day in the dojo" became "Skip to tomorrow".** The dojo works through the day either
    way; the button now only refuses to wait for it
- **A season is 180 days**, and the days remaining are shown on screen. A fixed countdown
- **Events land at the turn of the day:** they do not pop up in the middle of the flow. In the
  morning the player sees all the offers and events together (event probability 15% per day, to be
  re-measured)
- **One 7-day tick, two consequences (2026-09-10).** The compulsory-fight rule **stands** and the
  rival's move counter runs on the **same** tick — the move counter was briefly written as a
  replacement for it; that is now void, the two sit together on one clock:
  - **The honour penalty stays.** A week in which the dojo files no fight costs the **roster's
    honour** (not gold). The money penalty was rejected for the reason it always was: a rich player
    would simply **buy** the safe training loop and the endless-training exploit would stay open.
    Because honour also pushes towards the seppuku threshold (§6), the price of hiding accumulates
  - **The rival's move lands on the same day.** A `Next move: n days` counter stands on screen and the
    move takes a settlement one step further from you (see "The rival school and the settlements"
    below). Every settlement he holds on day 180 is men he brings to the final
  - **Why both:** the honour penalty is the rule that was **proven** to close the exploit and it bites
    immediately, on the dojo itself; the move counter bites slowly, on the map, and can be answered by
    a player who is willing to lose ground. One is the floor, the other is the pressure. The fiction
    carries both without strain — the week you file no work is the week the province reads your school
    as idle **and** the week he moves unopposed
  - **In the core since build-order step 7 (2026-09-10), and the honour number is locked.** The rule
    as measured is not "a quiet week costs honour" but **"a week you chose to sit out costs honour"**.
    What the penalty finally reaches is the **tribunal** (§6), which was written the same day: until
    then nothing in the game read the honour number at all, so this penalty — locked at 5 precisely
    because honour pushes toward the seppuku threshold — was arithmetic with no consequence:

    | Number | Value | How it was settled |
    |---|---|---|
    | Missed-week honour penalty | **5** per living warrior | 200 hiding dojos against 200 ordinary ones, 180 days each. Honour's own decay (0.5/day = 3.5 a week) sets a hard floor: at **4 or below the rule is inert** — the hiding dojo settles at honour 41 and nobody ever reaches the seppuku threshold. At 5 the hider ends at 22 and 99% cross by day 91, while the ordinary dojo ends at 47 and its crossing rate goes 8.5% → 21%. At 6 it is 41.5% of **ordinary** dojos below the threshold, at 8 it is 59%. **Read again 2026-12-25, unchanged:** with the map off 4 is still inert and at 5 89% of hiders cross, on day 91; the ordinary dojo crosses 12.8 / 16.3 / 25.3 / 33.9% of the time at 4 / 5 / 6 / 8 (`engine-bed/2026-12-phase-e-reread/`) |
    | Grace weeks | **1** | The first quiet week of a run is free. It was written as the item that would separate hiding from bad luck and **the measurement said otherwise** — the ordinary dojo's longest run of quiet weeks is 12.9, one block at the end of the season, the same shape a hider's is. It stays as a small mercy, not as the rule that closes the exploit |
    | Days with somebody fit | **4** of the 7 | This is what actually separates them. Without it the ordinary dojo pays for 12.3 of its 13.4 quiet weeks, because its quiet weeks **are** the weeks its party is in the infirmary; with it, 5.1. A roster lying in bed is not choosing anything. Swept 1-7 the number itself barely moves (paid weeks 5.5 → 4.9): a decision knob, not a survival one |

    ⚠️ **Still unmeasured:** whether the map pressure adds anything on top of the honour penalty —
    the settlement map is not in the core yet, and what step 7 put on screen is only the shared
    counter (`Next move: n days`)
- **Difficulty tiers:** Apprentice / Master / Legend. "Master" is the base of the balance
  measurement; the others are derived by multipliers, not by a separate measurement run.
  **In the core since 2026-09-10** (`Campaign/Difficulty.cs`): two multipliers, both 1 at Master —
  enemy power and what the work pays — plus the share of the province the rival opens with. They pull
  together on purpose: an easier tier that only weakened the enemy would pile up gold and turn the
  dojo's decisions into formalities. **Nothing** touches death, dismemberment or the seppuku threshold
  — a tier changes how often the player is in trouble, not what trouble means. The tier is written to
  the save (it is the player's decision, like the seed); its multipliers stay in the code, so a
  retuned patch reaches an old save.
  **Re-measured and re-locked on the 0.0072 curve (2026-09-12)**, 4000 dojos × 180 days: the first
  numbers (±0.15 on both axes, map 0.33 / 0.67) had been read off a curve calibrated for a 60-day
  season, and on the real one they broke the rule above — Legend's net per fight was **−2.9 gold**,
  its best man ended at 1.6% mastery and it won the last night **0.2%** of the time against Master's
  8.8%, which is the season's second half removed rather than a harder road.
  Locked: **Apprentice 0.93 / 1.07 / 0.42**, **Master 1 / 1 / 0.5**, **Legend 1.07 / 0.93 / 0.58**
  (enemy power / reward / the rival's opening share). On the 0.0072 curve those rungs read: dojos
  closed 19.9% / 27.5% / 35.2%, the last night won 16.4% / 8.8% / 3.0%, net per fight +27.4 / +20.8 /
  +11.4, deaths per warrior-fight 3.5% / 4.7% / 6.2%, mastery on the best man 25.3% / 15.1% / 6.9%.
  **Those five lines are historical** — the curve has moved since; the current readings are below.
  **Re-measured on the current curve (2026-09-13) and the multipliers stand.** The tenth round's note
  that these figures were "partly void" is discharged: the curve moved when the stamina pool was made
  to bind (§5), so the three tiers were swept again — **six seeds × 1600 dojos × 180 days** each,
  because a single seed's reading of the last night swings about ±1.3 points. Apprentice / Master /
  Legend now read: last night won **22.8% / 13.7% / 5.2%**, dojos closed **21.2% / 28.3% / 35.5%**,
  net per fight **+41.3 / +31.4 / +19.0**, deaths per warrior-fight **3.5% / 4.8% / 6.5%**, mastery on
  the best man **33.0% / 21.3% / 10.3%**. The spread survived the new curve and **Legend's floor rose**:
  on the old curve the hard tier had a negative net and a 0.2% night, which was the season's second
  half removed; it is now a road that can be walked to the end (positive net, a man who ends at 10%
  mastery, one night in twenty won). The multipliers are therefore **unchanged** — 0.93/1.07/0.42,
  1/1/0.5, 1.07/0.93/0.58 — and those figures held until the curve moved again.
  **Swept a third time (2026-09-15) and still unchanged.** `PowerPerDay` went back to 0.011 and the
  spoils round changed what a fight pays, so all three tiers were read again — **three seeds × 1600
  dojos × 180 days** on the rich bed (the documented bed plus `--charms on --thrown-fit everyone
  --retire maimed --class-fit torite --train-classes on`), which is why the Master column here does
  not match the plain-bed figures elsewhere. Apprentice / Master / Legend read: last night won
  **29.1% / 20.2% / 9.2%**, dojos closed **20.4% / 28.4% / 36.6%**, net per fight **+46.5 / +37.0 /
  +22.4**, deaths per warrior-fight **2.9% / 3.8% / 5.2%**, mastery on the best man **39.4% / 28.4% /
  15.0%**. Every column still separates cleanly and monotonically; the gap narrowed slightly with the
  richer season (Apprentice is 1.44× Master's night, against 1.66× on the previous curve) and
  **Legend's floor rose a second time** — a positive net of +22.4 and a best man at 15% mastery. The
  multipliers stay where they are, and those figures held until the fight's ground changed.
  **Read a fourth time (2026-10-02) and still unchanged**, after real collision (#25) and `PowerPerDay`
  0.0092 — six seeds × 1600 dojos × 180 days on the same rich bed (`docs/baselines/2026-10-slide/`).
  Apprentice / Master / Legend read: last night won **37.1% / 28.0% / 16.6%**, dojos closed **14.8% /
  22.1% / 29.3%**, net per fight **+46.1 / +38.6 / +27.7**, deaths per warrior-fight **2.8% / 3.7% /
  4.8%**, mastery on the best man **46.6% / 35.7% / 23.1%**. Every column still separates monotonically;
  the spread narrowed again (Apprentice is 1.33× Master's night, against 1.39× on the old ground) and
  **Legend's floor rose a third time** — one night in six won. The multipliers stay where they are.
  **Read a fifth time (2026-12-24) and still unchanged**, under the game's own rules and the re-locked kit, three seeds on the
  same rich bed: last night won **38.9% / 29.1% / 16.7%**, dojos closed **15.1% / 21.9% / 30.0%**.
  **Read a sixth time (2026-12-25) and still unchanged**, with the fields on the board, six seeds on the same rich bed: last night won
  **38.4% / 29.8% / 18.1%**, dojos closed **15.6% / 21.1% / 28.8%**, net per fight **+42.8 / +36.8 / +27.1**, deaths per
  warrior-fight **2.7% / 3.5% / 4.7%** (`docs/engine-bed/2026-12-phase-e-reread/`). This row is the current one.


### The end of the season: the bounty gate and the final tournament

- **Three bounties must be completed to enter the final** (the same number as Domina's "3 Regional
  Champion" gate). It stands on screen as `1/3`. The number is deliberately small: bounty hunting is
  hard as it is — a selective dojo was only entering 0.69 contracts in 60 days in measurement, and
  5 bounties would turn the gate into a wall
- **The fifth bout is the head of the rival school** (2026-09-10). The final is not an anonymous
  ladder: three of its seniors, **the player's elder brother**, then the man himself (the fourth bout
  was given a name by the story on 2026-09-11 — its power and crowd do not change). Whether the night
  takes the form of the appointment contest or of his raid on the dojo, it ends with him. Who strikes
  the last blow is a choice, below
- **The final: 5 consecutive rounds, no recovery in between.** A new team can be formed for each
  round (the expedition limit is still 4) but the wounded and the exhausted accumulate — the final
  tests **roster depth**. Domina runs a single championship with 15 gladiators at the end of the
  year; 15 would not work for us, but a single fight would not carry the weight of 180 days either
- **Losing the final ends the game.** A definitive ending; the game does not carry the player to
  victory
- **Losing within the season is also possible:** when the treasury and the roster run out the dojo
  closes, and the closing screen gives the season summary (days, victories, the dead, and **the men who
  walked out free** — those released during the season plus everyone alive on day 180, whose term the
  season outlived)

**In the core since build-order step 7 (2026-09-10).** `Campaign/Season.cs` holds the clock and the
books, `Campaign/FinalNight.cs` the five bouts. What the code fixes about the design:

- **The gate is read on the last day and nowhere else.** Three heads brought in on day 12 are worth
  exactly what three brought in on day 179 are — the gate asks whether the season did the work, not when
- **A bout is not a day.** No day closes between the bouts: no infirmary day burns, no upkeep is paid,
  no reward is collected. Gold on the last night would be gold with nothing left to buy; the night's
  only currency is the men still standing
- **A won bout that leaves nobody able to stand is a night lost**, decided on the spot rather than
  reported one bout later
- **A roster that runs out closes the dojo the same day**, whatever day it is: with nobody to send,
  the remaining countdown is one the player cannot act on
- **A stranded dojo closes at the end of the day (2026-12-23).** The same reason, for a dojo with men still in it: nobody
  is fit to be sent out, one man's food and water for a day are beyond the store and the purse together, and there is no
  charm left to sell. A wounded man heals only on a day he eats, so nothing in the yard can change it. While the gate is
  open and somebody's wound is short enough for the last night, the doors stay open. A warrior a viewer might send is not
  waited for
- **The five bouts** come at powers **2.17 / 2.41 / 2.65 / 2.89 / 3.37** against **2 / 3 / 3 / 4 / 1** men.
  The fifth is `Adversaries.KuroganeHead`, deliberately kept **out of** the encounter pool: he is met
  once, at the end, or not at all
- **A wound is carried onto the field as health, not as a refusal (2026-09-10).** "No healing between
  the bouts" had to be given a body. The dojo records a wound in **days**, and the first version of the
  night simply refused anybody carrying one — measured, that made the night unplayable: three quarters
  of the dojos that reached it could field **nobody**, and dropping the bouts below day 1's power did
  not move it. So a man who can stand, stands, with what is left of him: **5% of his health per
  infirmary day**, and past **10 days** he cannot be carried to the field at all
- **There is no withdrawing from a bout.** Pulling out is losing it, and losing it ends the run

**Measurement of the last night (2026-09-10, 200 dojos × 180 days per row, the party rested for the
last week, no retreat on the night).** It took two passes, and **the first pass was measuring the
wrong dojo**: against a policy that never built a facility, never filled a post and never chose a
path, the night was unwinnable, and the bouts were softened to 1.8-2.8 to compensate. Re-measured
against a dojo that plays the game, that softened night was won by 78% of well-stocked dojos — the
ending had become a formality. The powers went back to the design's own line (at and above the
curve's ceiling of 2.2) and the calibration moved onto the **crowd**, which is the axis that actually
carries it: between powers 2.2-3.2 and 2.6-3.6 the night moves three points, between two men in a
bout and four it moves forty. Past a point power only adds health and strength — an enemy's accuracy,
defence and evasion are capped at 95 — and a developed party answers that with its kit.

| The dojo that walks into the night | Won all five |
|---|---|
| built its school, filled its posts, chose its paths — **eight** men | **38.5%** |
| the same dojo with **six** men | **13.5%** |
| built none of it — six or eight men | **0%** (never past the fourth bout) |

> **Re-derived 2026-09-12: the powers are now `1.8 / 2.0 / 2.2 / 2.4 / 2.8`.** Two rules landed after
> the calibration above and both hit the night hardest. The adversaries stopped breaking and running
> (§5), which took away an advantage the player never knew he had; and the same round made a match's
> panic a **yield on both sides**, because with the rival's men standing and the dojo's running the
> asymmetry fell on the player exactly where he is outnumbered — which is every bout of the night
> after the first. The outnumbered trigger itself was then taken out of matches altogether: the
> numbers of a bout are agreed in front of witnesses, so walking into three men is not a line
> breaking. Even with all that, the old powers left the night won by **3.8%** of the dojos that
> reached it. Swept ×1.0 / 0.9 / 0.8 / 0.7 → **3.8 / 7.2 / 13.2 / 18.0%**, and the ladder settled on
> the ×0.8 rung rounded to a clean line. The night now runs at **11.2%** on the documented policy —
> back on the 10-11% the quarters branch left it at, and the fourth bout is still the gate.

So the night asks for two things at once: **a school and the depth to use it**. Bodies alone do not
buy it and neither does a school with nobody left to send. The fourth bout — four of his seniors at
once — is the gate (29% survival at six men, 51% at eight); raising the crowd one further step
(3/4/4/5) shuts it outright at 0.5%, which is a wall rather than an ending. ⚠️ The sim's night policy
is still crude (the strongest men standing, bout after bout; it does not hold a fresh man back for
Kurogane), so a player should beat these figures
- **Release** is now a thing the player does: a man whose term is ended walks out alive, off the roster
  and onto the closing screen's other column. A man in the infirmary cannot be released — releasing a
  mouth before a hungry day and taking him back after it would buy the upkeep rule off

#### The vendetta: naming the man (2026-09-12)

The story (`STORY.md`) opens with a raid dressed as banditry: everyone knows who sent it, nobody can
write it down. A registered vendetta is a **licence to kill one named man**, and on day 1 the player
has no name to put on it. This decision is what produces the name.

- **Testimony is the currency, and it comes from the province.** A settlement that comes over to you
  may hand over **testimony** as its one-time gift, alongside the rice, the medicine, the free repair
  and the tip-off it can already give (§10, "The rival school and the settlements"). Named story
  bounty targets can carry it too. It is a flag, not a resource: a settlement either gave it or did not.
- **Two testimonies, not one.** The clerk's office will not enter a name on one man's word — one
  witness is a grudge, two is a file. Two also means the season has to have been played: a dojo that
  freed nothing never files.
- **Filing costs a day and no gold.** It is an action at the clerk's office, taken whenever the player
  likes once the second testimony is in. It is **entirely optional**; nothing in the game asks for it.
- **Filing spends the rival's deniability.** This is the price, and it uses the number that already
  exists: the register is public, so the moment the name is on it your intent is on record and his move
  ladder accelerates (§10, step 4 arrives sooner). Filing early buys the last night and pays for it with
  the eighty days in between.
- **It changes nothing in combat.** No bonus, no penalty, no difficulty change. It is read **once**, on
  the last night, and it decides only whether the final choice below is offered at all.
- **It is not written to the save as a fight outcome** but as two booleans — testimony count and whether
  the filing was made — for the same reason the bounty board records only the word given and the head
  taken.

**Why it is gated behind the province rather than sold.** Gold would make it a purchase, and the story's
whole line is that the settlements cannot pay you and what they give instead is their word. Making the
vendetta run on exactly that turns the game's one act of charity into the only thing that unlocks its
ending — without paying for it, because the ending it unlocks has no mechanical reward.

#### The final blow (2026-09-12)

The fifth bout is won. Before the night closes the game asks the player **one question, once per run** —
the only physical act the player has in 180 days:

- **"Let the roster finish it."** Always available, including when nothing was filed. The post is won.
  The closing screen records the head as taken by the warrior who took it.
- **"Take it yourself."** Offered **only if the vendetta was filed**, because the law's whole point is
  whose hand it was (`STORY-RESEARCH.md`, the Igagoe case: help is lawful, the blow is not delegated).
  The player crosses the floor and uses the short blade the beaten man still carries.

Three things this deliberately is not:

- **It is not a fight.** No resolver call, no roll, no stats. The player character has none, and a rolled
  outcome would be either a formality or a coin flip thrown after 180 days of real decisions. The bout
  was already won by the roster; this is what happens after it.
- **It is not rewarded.** No gold, no honour, no unlock, no better ending screen. It changes the closing
  text and nothing else — the same rule as releasing a man: the season does not pay for it.
- **It is not a moral scoreboard.** Neither answer is the good one. One leaves the roster carrying the
  debt; the other closes it in front of the province with the only thing the player's body has left.

**Architecture note.** All of this sits above the resolver: `Campaign/FinalNight.cs` gains a filed flag
and a post-bout choice, and the combat core is untouched. The rule that the resolver knows no story
holds.

### The dojo: facilities and staff

A **facility** = a physical building that is put up (gold up front, permanent, cannot be sold back,
and construction takes **time** — no speeding it up with gold). **Staff** = the person who runs that
building (a daily wage + per-head stores; you can cut them any day, the building stays).

- **No slots.** The natural ceiling is one person per building; the real constraint is the **daily
  wage**. Domina's "3/6 staff at a time" number is an artificial ceiling; with us the constraint is
  set by the economy itself, and **cutting staff in a crisis is the economy's gearbox**
- **A purse that falls short loses only the posts it cannot pay (2026-12-23).** The posts are paid in full or not at all,
  in a fixed order: the three teachers, the physician, the smith, the steward, the broker, the bard, the monk, the cook,
  the diviner. One the purse cannot cover walks out, a cheaper one behind it may still be paid, and what is left stays in
  the purse
- **An empty facility works at half efficiency** — the construction investment is never wasted;
  staff bring it to full efficiency. Some gates are still conditional on staff (a smith for
  ō-yoroi): those do not open at half efficiency, they either exist or they do not
- **Buildings are physical and fixed in place.** No free placement and no adjacency bonuses — no
  layout-planning game is being opened
- **The roster's ceiling is a building (2026-09-10).** The dojo opens with room for **six** — the
  ceiling docs/STORY.md gives the dead master's school, and where the roster **starts** rather than
  where it ends. The **quarters** branch raises it: barracks 300 gold / 8 days and long house
  600 / 12, **+2 beds each**. No post (a roof needs nobody) and no half-efficiency (half a bed houses
  nobody). Hiring is refused when the beds are full; the dead and the released free theirs.

  **Measured** (300 dojos × 180 days, Master, full school): a dojo with **eight** beds from day one
  wins the last night **29.7%** of the time and one with ten **35.0%**, while a dojo that opens at six
  and buys its way to nine wins **10.7%** — and one that builds quarters and nothing else wins
  **0%**. Two things fall out of that. Beds alone are not a strategy: men with no school behind them
  never pass the fourth bout. And **a bed bought in the fifth month holds a raw recruit** — instant
  construction moved the night by three tenths of a point, so it is not the calendar, it is that the
  men who win the last night are the men who had a season to grow. Depth bought late converts gold
  into bodies rather than into wins, which makes the branch an **early** commitment competing with the
  school tiers for the same purse — the honest shape of the system, not a number to be tuned away
- **Classes are unlocked by facilities:** once the relevant facility is built, that class becomes
  trainable (the counterpart of Domina's 400-500 gold, 16-17 turn class research)

**In the core since build-order step 5 (2026-09-10).** The school tree **is** the facility tree —
the tiers stayed as upgrades and every node became a building:

| Number | Value | How it was settled |
|---|---|---|
| Build time | 6 / 10 / 14 days by tier, 12 for a class hall, 5-8 for a situational building | Swept ×0-×2: it moves **occupancy** (51 post-days against 26), not survival |
| Branch post wage | **6 gold a day** (situational **4**) | Swept 0-16 over 1500 dojos: post-days 44 → 19, dojos closed 64.3% → 65.9%. A decision knob, not a survival knob |
| Empty building | **half** its own bonus (×1.30 becomes ×1.15) | Swept 0-1: survival flat; the rule stands on the design promise, not on a measured edge |
| Physician: a mortal wound turned around | **0.25** | 0 → 79.2% of dojos closed, 0.15 → 71.8%, **0.25 → 66.2%**, 0.40 → 60.0% |
| Physician: no medicine bill | a gate | Needs the person; an empty infirmary still buys medicine |
| Bone setter: a limb kept | 0.25, **measured as nothing** | Limbs are lost on ~5% of warrior-fights; a quarter of that is invisible in a season |
| Class hall | 450 gold, 12 days | Swept on its own axis 2026-09-15 (`SchoolTuning.ClassHallPriceFactor`, `--class-price`) and **kept** — see the note below |

> **The class hall's price is not the class branch's problem — measured 2026-09-15.** Step 5 left the
> hall unswept, and the 2026-09-15 school round proposed the branch's weakness was **reach**: only 3.1
> men of an eight-bed roster are ever classed, so the halls looked like the binding constraint. The
> halls were therefore given a price factor of their own so the question could be asked without moving
> the nineteen buildings that are not halls. Three seeds × 1600 dojos on the documented bed, every
> development switch on, nothing else touched:
>
> | Hall price | Classed men a season | Won the last night |
> |---|---|---|
> | classes never trained | 0.00 | 19.1% |
> | **×1.00** (450 gold) | **3.13** | **20.2%** |
> | ×0.75 | 5.24 | 18.6% |
> | ×0.50 | 7.14 | 20.3% |
> | ×0.30 | 11.07 | 22.2% |
>
> **Reach was bought and almost nothing followed.** Three and a half times the classed men buys about
> **+2 points** of last night, and the whole branch — halls at a third of their price, against a dojo
> that never trains a class — is worth **+3.1**. For comparison the same round's ladder cut was worth
> +7.5 on this bed. So the branch is weak per man rather than priced out, and the price is left where
> it is: cutting it would sell more of something that does not pay. The class layer's own strength is
> a **design** item (Phase 9), and `ClassHallPriceFactor` stays at 1.0 as a measuring instrument.

> **Build time re-measured 2026-09-15 and kept at 6/10/14.** On the curve above, halving every
> building's construction time is worth **+1.9 points** of last night (20.2% → 22.1%) and removing it
> entirely **+2.9** (23.1%), with closures and deaths unmoved. It is second-order exactly as the
> school-price round found, and what it buys in exchange is the design's own meaning: a facility
> decided on is a facility that is not there yet.

> **The infirmary trap, closed on the second attempt.** The branch was rebound to **limbs** first and
> that measured as nothing at all — worse than an empty infirmary once the physician's wage was
> counted (79.2% against 75.5%). What drives a dojo under is **death**, so the branch was bound
> there. The branch that used to sell time now sells the one loss training cannot undo.

> **What the forge does not pay for — answered 2026-09-12.** Measured branch by branch at step 5, the
> equipment branch changed nothing (79.2% closed, the same as no school at all): repair money is a
> small line beside food and replacing a dead man, and the gate it was supposed to carry did not
> exist. The branch now has its two upper tiers — **plate works** (450 gold, the ō-yoroi gate) and
> **sword forge** (700, a weapon reforged into a better one of its kind) — and with a policy that uses
> them the branch is worth committing to: on the corrected curve, an equipment-only dojo closes
> **61.8% → 29.5%** of the time and reaches the last night 37.0% → 69.2%.
>
> What it is **not** is a free upgrade. Against a dojo that spends on the whole school, fitting full
> plate and reforging blades costs — dojos closed 25.8% → 27.0%, nights won 9.5% → 8.0%, kit spending
> 11.8 → 32.5 gold a fight — because ō-yoroi is heavy as well as expensive (§7's attack slowdown). The
> branch is a commitment, not an addition, and that is the trade it was missing.
>
> The forged weapon's share was swept at 0.05 / 0.15 / 0.30 → nights won 0.5 / 1.8 / 3.5%, and it is
> kept at **0.15**: it is the third tier of a branch, not a second difficulty curve. Its real price is
> not the gold — the reforged blade carries a **new name**, so the mastery the warrior built on the
> old one stays with the old one (§10).
>
> **The rack does not go through this branch (2026-09-17).** Buying a man a *different* weapon is
> ungated — no building, no smith, no facility — and it is done on his own page rather than at the
> armoury (§11, Open Decision #21). The forge and the rack answer different questions: the forge makes
> the weapon in the hand better and needs the branch's third tier to do it, while the rack decides
> **which** weapon is in the hand and is the counter the class layer was missing. Both cost the same
> thing beside the gold — a new name, so the mastery stays with the weapon it was learned on. Since
> 2026-12-23 the forge asks a second time before it takes the blade, and says what is lost.

#### Professions — 11 roles (profession round, 2026-09-07)

Three of the 14 roles in the draft were dropped: the **bonesetter** went into the physician's 3rd
tier, and the **fixer** (dirty work / theft / betting) and the **groom** (there is no horse-and-cart
activity) never made it in at all.

| Role | What it gives | Own branch |
|---|---|---|
| **Drill master** | Training speed multiplier. The dojo's **free starting staff member** | ✅ speed ×1.30 → two drills the same day → speed once more |
| **Kata master** | Raises the stat **ceiling** (+4 / +20 for health and stamina) **and multiplies the stats gained from fighting** | — |
| **Weapon master** | Gives warriors **permanent mastery per weapon**; the mastery stays with the warrior and does not go if the master is cut | — |
| **Physician** | Turns a mortal wound around **and** removes the medicine expense | ✅ mortal wound → medicine expense zero → limb loss ×0.75 |
| **Smith** | Makes repairs cheaper and faster; **is the requirement for ō-yoroi** | ✅ repairs ×0.7 → ō-yoroi unlocked → special weapons forged |
| **Steward** | **The expense side only**: stores ×0.80, warriors ×0.75, repairs ×0.80. **No** reward multiplier | ✅ purchases ×0.90 → ×0.80 → store +50% |
| **Broker** | **Does not touch prices** — changes *what the market puts out*: the number and quality of candidates, the frequency of classed candidates | — |
| **Bard** | Daily morale gain, slows morale decline; sings a **lament** for a fallen warrior | — |
| **Monk** | **The temple's hand inside the dojo**: opens omamori slots, conducts the funeral rite, raises the temple relationship. Gives **no** passive stats | — |
| **Cook** | **Does not produce, cuts consumption**: daily food consumption ×0.75 | — |
| **Diviner** | **No curses, but information**: reveals the enemy's stats, weapon and behavioural tendency in offers; partial reading in a blind fight | — |

The four roles that carry a branch correspond to the dojo's four continuous expenses:
**training, health, equipment, supply.** The remaining seven are situational staff.

##### The last three posts were written on 2026-09-12

Until then the weapon master, the monk and the diviner drew a wage against nothing (the bard was
closed with morale at build-order step 6). All three are now in the core, and `Facilities.IsInert`
lists nobody.

**Weapon master — mastery (`Model/WeaponMastery.cs`), taught in the armoury.** Mastery belongs to the **pairing** of one
warrior and one weapon, not to the man: put a katana man behind a yari and he starts at nothing, while
the katana keeps what he had. It grows as a share of the gap to full (0.03 a drill day, 0.06 a fight),
it is **zero without the inner dojo** (the hall is the whole system; an empty hall teaches at half),
meditation buys none of it, and a lost arm takes the mastery of a two-handed weapon with it. What it
buys is **Accuracy alone**, ×(1 + 0.10 × mastery).

| Number | Value | How it was settled |
|---|---|---|
| What full mastery is worth | **+0.10 Accuracy** | 20.000 fights per point: `3v3` victory 69.64% at mastery 0 and **72.22%** at 1; the band sweep was linear (0.05 → 70.95, 0.10 → 72.22, 0.20 → 74.73, 0.30 → 77.39), so the number is a budget, not a threshold |
| Where it is worth most | the **armoured** enemy | `jitte-armored` +3.20 points against `duel` +2.50 and `patrol` +0.56 — accuracy is scarcest where the plate is thickest, which is the lean the design asked for |
| The drill day / the fight | **0.03 / 0.06** | The same shape as training's two roads: the risky one pays double |

> **Measured, then repriced (2026-09-12).** As the inner dojo's post — the training branch's third
> tier, 700 gold — mastery changed **nothing** over a season: 93.2% of dojos closed with it on or off.
> A dojo that survives to buy the third tier has about a month left to use what it teaches. The post
> moved to its own building, the **armoury** (support branch, 200 gold, 6 days), and on the corrected
> difficulty curve the best man now ends the season at **24.8%** mastery instead of 0.0%. Switching it
> off costs the run **2.7 points of last-night wins** (11.2% → 8.5%) and 2.7 gold a fight.

**Monk — the omamori and the funeral rite (`Model/Omamori.cs`).** Five charms (steady hand, iron gate,
long breath, quiet mind, swift foot), each adding **points to one stat** — points, never a multiplier,
because morale and mastery are already multipliers and a third one would compound past measuring.
**The prices are per charm and were measured (2026-09-13): iron gate 120, swift foot 80, steady hand
40, long breath 40, quiet mind 30.** **The size of the blessing is per charm** and was measured
(2026-09-12): iron gate **+4** defence, swift foot **+8** evasion, steady hand **+12** accuracy,
quiet mind **+9** will (6 until 2026-12-23), long breath **+15** stamina. The points carry the difference where the stat can
convert one; where it cannot, the **price** carries it — a fair exchange rate rather than one shelf
price, because with one price the strongest charm is the right answer for every man and the shelf
stops being a choice. They are transferable and sellable back at **half**. The slots are
whole, not halved: **no shrine, no charms**; an empty shrine opens **one** slot, the monk the
**second**. A released man leaves his charms in the store, and a dead man's come home **only if the
field was won** — the same rule his kit follows. The rite takes **half** a comrade's death off the
survivors' morale.

| Number | Value | How it was settled |
|---|---|---|
| The blessing, per charm | **iron gate 4 · swift foot 8 · steady hand 12 · quiet mind 9 · long breath 15** | One size for all five was measured on 2026-09-12 (4000 dojos × 180 days, every system on, each run with every man wearing the same charm) and the five stats turned out not to be worth the same point for point. At +6 each and **at zero price**, last nights won: iron gate **32.8%**, swift foot 19.3%, steady hand 14.1%, quiet mind 9.9%, long breath 9.6% — against a charmless dojo's 9.8%. So the equal prices were a lie the points were telling. Swept per charm at the full 120 gold, iron gate **+4** and swift foot **+8** land level with each other (nights won 15.5% and 15.2%, dojos closed 24.1% and 23.4%, against the charmless 9.8% and 28.0%) and that is the rung the charm is meant to sit on: clearly worth buying, never a landslide. The prices were then measured charm by charm on 2026-09-13 — the row below |
| ⚠️ Three charms that points cannot fix | **steady hand, quiet mind, long breath** | They saturate below the rung: accuracy goes 8.8 → 10.2 → 9.9 → 9.8% of nights won at +6 / +12 / +18 / +30 (the hit chance runs out of room), while will and stamina sit **on or below** the charmless dojo's figures at any size (+20 will 7.4%, +40 will 7.5%, +40 stamina 6.7%) — Will is **clamped to 0-100** wherever it is read and training already carries a man to 90, so most of a large blessing is thrown away, and a fight ends long before a bigger stamina pool binds. Will and stamina are therefore **left at their small sizes (+6, +15; quiet mind went to +9 on 2026-12-23, the row below)** rather than inflated along a flat curve: a +40 on the temple's stall would read as the best buy on the shelf while doing nothing. The honest reading is that **a stat point is the wrong currency for these three**: what they need is a job that is not a stat — the drill's mastery rate, the panic check inside the dojo, the recovery between fights. That is a design decision and it is **open**, not guessed at. **Re-measured 2026-09-12 (tenth round), on the written-down bed of `docs/PROGRESS.md` (1600 dojos × 180 days, `--accept-ratio 2.0`, every system on): at the sizes above and the full 120 gold, against a charmless dojo's 9.4% of nights and net 24.4 — iron gate **14.7% / 22.9**, swift foot **13.0% / 23.0**, steady hand 8.8% / 21.4, quiet mind **5.9% / 18.4**, long breath **5.6% / 18.2**. Standard error is about ±0.75 points, so steady hand is noise on a 120-gold bill and the two dead charms are **worse than wearing nothing**: the gold leaves and nothing comes back. **Then the jobs were given (tenth round, the same day): will buys the drill's rate (§11) and the stamina pool was made to bind (§5).** Re-measured on the re-locked bed (800 dojos, charmless 10.1% of nights / 30.4% closed / net 30.1): quiet mind **9.8% / 29.0% / 23.0**, long breath **9.0% / 27.3% / 23.1**. Both have stopped being **worse than nothing** — they now buy survival (fewer dojos closed) rather than nights — but neither clears its 120 gold: the charm-buying run also trains less, because the gold spent on the stall is gold the school does not get. **Closed 2026-09-13: the price carries the rest.** All five were then priced one charm at a time, and the single-seed readings quoted earlier in this row were re-taken over six seeds — a one-seed campaign reading of the last night carries about ±1.3 points of its own, so the "±0.75" above was optimistic. The prices and the paired figures are in the row below. |
| The stall, closed 2026-09-13 | **iron gate 120 · swift foot 80 · steady hand 40 · long breath 40 · quiet mind 30** | Measured one charm at a time, **six seeds × 1600 dojos × 180 days**, each seed against its **own** charmless control. The protocol is part of the finding: a single seed's reading of the last night swings about **±1.3 points** run to run — wider than the binomial error earlier rounds assumed — so a one-seed sweep cannot tell a 2-point effect from nothing, and every figure here is a paired mean over six seeds. **The rung is read in nights won**, against a charmless dojo's **13.7%**: a charm turns gold into victories and the net it costs per fight is the price of that, not a fault. At the locked prices the gains are iron gate **+3.4**, swift foot **+3.8**, steady hand **+3.7**, long breath **+3.7**, quiet mind **+2.8** — one rung, five charms, no landslide. **One price for all five fails in both directions**: at 120 gold steady hand is *worse than wearing nothing* (**−2.1** nights, −5.8 net) and quiet mind (+0.6) and long breath (+1.1) are noise, while at 40 gold iron gate is a landslide (**+10.5** nights, 13.7% → 24.2%, dojos closed −4.9) and the shelf collapses into a single right answer. The sweep behind each price: iron gate 40 / 60 / 120 = +10.5 / +7.9 / +3.4, swift foot 40 / 80 / 100 / 120 = +7.6 / +3.8 / +2.6 / +2.1, steady hand 40 / 60 / 120 = +3.7 / +1.2 / −2.1, quiet mind 20 / 30 / 40 / 120 = +3.1 / +2.8 / +2.2 / +0.6, long breath 40 / 120 = +3.7 / +1.1. Quiet mind at 20 and at 30 are the same reading inside the noise, so the **dearer** of the two was taken. **Quiet mind gives +9 since 2026-12-23, still for 30** (the user's word): on the engine's fight +6 bought +2.9 ± 0.9 nights where steady hand and long breath buy +5.2 and +5.5, and +9 buys +5.4 ± 0.6. A term played with +6 replays with +6 (`engine-bed/2026-12-decisions/`). **Read again 2026-12-25 on the engine's fight and the game's own rules, prices unchanged:** against a charmless dojo's 26.6% of nights, iron gate **+8.4**, swift foot **+6.7**, long breath **+5.2**, steady hand **+5.0**, quiet mind **+4.6** (± 0.5 to 0.9). The three cheap ones share a rung and the two dear ones stand above it; iron gate at 40 / 160 / 200 gold reads +15.2 / +6.2 / +4.9. One price for all five still fails in both directions (`engine-bed/2026-12-phase-e-reread/`) |
| The funeral rite — **rebound 2026-09-12** | the **temple collects its dead** | The morale side of it measured as exactly nothing, twice: swept 0 / 0.25 / 0.5 / 0.75 / 1 on the old bed (89.8 / 89.8 / 89.8 / 89.2 / 89.5% closed) and again on the corrected curve (26.8 / 25.0 / 25.5%). Morale is too weakly coupled to a season's outcome for a share of one loss to show up. So the post was rebound the way the infirmary was: with the shrine standing **and** a monk in it, a dead man's charms come home **even from a field that was lost** — the temple collects its dead whoever held the ground. The morale share stays at 0.5 as the rite's colour, with both sweeps on the record |

**Diviner — the reading (`Campaign/Divination.cs`).** The post sells **information** and nothing else,
and it never lies: an empty hut names each enemy and his weapon, a diviner in it prints the stat block
too. It is the one place the screen is allowed to see the enemy roster, and only as far as the dojo
bought the right to see it. The day screen hides the panel entirely when there is no hut, so a dojo
that has not paid is not shown what it is missing.

> **Why there are no flat passive bonuses:** a bonus like "+2 stats to the whole roster" is the most
> dangerous thing in a staff economy — every dojo keeps it, and it stops being a decision. Domina's
> Sacerdos **consuming nothing** confirms this too: a bonus with no price is not a decision but a
> default.

#### A retired warrior can become staff

A retired warrior **draws no wage** — that is the reward of the long game. But they cannot do every
job:

| Tier | Roles |
|---|---|
| **Good** (better than hired) | Drill master, Kata master, Weapon master |
| **Medium** | Steward, Broker, Monk |
| **Weak** (half efficiency) | Smith, Bard |
| **Not at all** | **Physician, Cook, Diviner** — outside staff required |

> **The ban is an economic decision:** if free retirees could fill every facility, no facility would
> stand empty, staff wages would be pulled out of the economy and the "cut the staff, keep the
> building" gear would spin free. The three banned roles keep wage pressure permanently on.

**One man, one post (2026-12-24).** The rule above assumed it and the code did not hold it: one retired warrior could stand in
every building he was allowed into, all of them free. He now holds one post at a time and has to leave it to take another. A term
saved with him in several keeps the first, and the load says which stand empty.

### Leaving the roster — only honourable paths

- **Retirement (in the core since 2026-09-12):** a warrior with **12 victories** behind him, or one the
  field has already maimed, leaves it for good and becomes a **master of the house** — he eats nothing
  more from the day's bill, draws **no wage**, never takes the field again, and can hold a post at
  GDD's own tier table (better than a hire in the three he was trained for, half in the two he half
  understands, barred from the physician, the cook and the diviner). It is irreversible, like every
  other way off the roster, and the gate is what keeps it a career's ending rather than an answer to a
  bad week.

> ⚠️ **Measured, and it is never the profitable move (2026-09-12).** 400 dojos × 180 days on the
> documented policy: retiring **every** eligible man takes dojos closed from 25.0% to 36.5% and the
> last night from 11.2% to 0.0%; retiring **only the maimed** — the policy a player would actually run
> — still costs, 28.7% closed and 4.0% of nights. Raising what a master is worth in his post does not
> touch it (1.15 / 1.4 / 1.8 → 28.7 / 28.0 / 28.7%), because this economy is **roster-bound**: a body
> in the party beats a multiplier in a building, and a maimed warrior still fights. So retirement
> stands as the honourable exit it was written to be and not as an optimisation. What would move it is
> making a maimed man genuinely unusable or making the wage and food lines bite harder — both Phase 9,
> both written down rather than guessed at here.
> **Read again 2026-12-25, and it still never pays:** nobody / everybody / the maimed closes 23.7 / 42.8 / 27.9% and wins
> 26.6 / 0.0 / 18.7% of last nights (`docs/engine-bed/2026-12-phase-e-reread/`).
- **Seppuku** (§6) and **sending them on their way**
- **Release — walking a man out under his own name (2026-09-10).** A warrior joins on a **fixed-term
  service contract** (the story's *nenki hōkō*): the market price settles the claim standing over him,
  and what he gives back is the term. Releasing him early ends the term. **It costs no gold** — the
  price was already paid at the stall, and charging a second time would be the player paying himself.
  What it costs is the man: the roster slot, every training day invested in him, and — if he was the
  best in the dojo — the market ceiling that follows him (`BestFollowCeiling`, §11). Nothing comes back
  for it except the **roster's honour** (§6), which is the school's name. Keeping him is always the
  profitable move; that is the point of the item, and it is the only thing in the game that answers
  the rival's argument (`STORY.md`)
- **Nothing else is attached to it.** No leaving gift, no severance, no travel money: an optional gold
  line here would only be a second, smaller version of the same decision, and the decision is already
  made when the man walks out
- **Selling and killing are not included.** A student is not property. The "a maimed warrior eats
  food forever" leak is closed by retirement
- **What passes on from the dead:** their equipment — and only **if the fight is won** (someone has
  to survive to carry the body)

### NPC relations — three parties, five tiers

The **regional lord** (the owner of the offer queue), the **merchant guild** (market prices and
stock), the **temple** (omamori supply, the funeral rite).

> **The lord is away all season; his clerk's office issues the work (2026-09-10).** The story puts the
> lord in Edo for the whole 180 days, so nobody meets him until the appointment. The relationship is
> still **written to him** — the office files in his name and the file is what he reads on his return.
> What the player deals with day to day is the **deputy's clerk's office**, the administration running
> the province in his absence. That the deputy is the rival's patron does not make the office a
> faction to court: the clerk stamps licensed work, and the relationship number tracks the file, not
> the man. No fourth party is added and the rival's axis stays separate (below). A single number for each, five tiers:
Hostile / Cold / Neutral / Pleased / Loyal. Only that number is written to the save.

- **Raised by:** finishing a contract on time (large), a gift (small, with diminishing returns), a
  decision in an event in that party's favour, rising honour (all three at once, very small)
- **Lowered by:** losing or pulling out of a contract taken from them, never taking their offers
  (accumulates)
- **Not included:** selling secrets, blackmail, fixing a fight's outcome — the fairness of automatic
  combat must remain readable. **Patronage was also not taken**: an NPC does not cover a warrior's
  upkeep
- **Abandoning a contract eats from two places at once:** the roster's honour drops **and** the
  relationship tier drops. Taking a contract is giving your word

**In the core since 2026-09-12 (`Dojo/Standing.cs`).** Three numbers, five tiers, and each tier buys
something on a **different axis** — the clerk's office is what the work pays (×0.06 a tier), the guild
is what every price asks (×0.05), the temple is what a charm costs (×0.10). The prices are recomputed
in the same place the school is applied, so a bill can never be worked out with one and not the other.
A finished contract is worth **+8** to the party that issued it, a broken promise **−12**, a week with
nothing filed for a party **−2**, and a gift **+6 falling by 0.55 each time** — the diminishing return
is what stops a rich dojo buying three Loyal tiers in a week. The monk is the one standing raised by a
wage rather than by work: **+3 a week** to the temple while he is in the shrine (GDD's own third line
for the post), enough to hold a tier against neglect and not enough to climb one.

| Number | Value | How it was settled |
|---|---|---|
| What the whole system is worth | **~4% of income, and no closure** | 400 dojos × 180 days on the documented policy, tiers worth something against tiers worth nothing: income per fight **123.3 → 128.3**, last nights won 9.5% → 10.5%, dojos closed 25.8% → 26.2% (noise). That is the intended size — the parties steer which work a season takes, they do not decide whether it survives |

> **Why the effects are small and separate.** Three parties exist so that the days spent on one are
> days the others count as neglect; if each tier also moved survival, the right play would be to court
> whichever is cheapest and the choice would collapse into arithmetic.

**Omamori** (a temple charm) is the counterpart of Domina's Jupiter cards: it is fitted to warriors
**and to staff**, can be removed and passed on, and can be sold. That transferability is known to
be open to exploitation (gathering them all on one warrior before an expedition) — to be measured in
the balance round.

### The rival school and the settlements (decision, 2026-09-10)

Open Decision #17 was closed by the story (`STORY.md`). The rival **Kurogane school** funds itself by
selling protection to the province's settlements and manufactures the trouble it then sells
protection from. The season is the tug-of-war over those settlements.

**Settlements — 12.** Each carries: who it pays (`His` / `None` / `Yours`), a warning level (0-2) and
the day of the last reprisal. They live in `Core/Dojo`, advance inside `AdvanceDay()` and go into the
snapshot. Engine-free and deterministic, as everything else in the core.

Twelve, not sixteen: 180 days ÷ 7 = **25 moves**. Against 12 settlements that is defensible-in-part,
which is the point; at 16 most of the map would never be touched.

**The starting state varies from run to run** (the only source of run variety — see "What was
deliberately left out" below): how many settlements the rival already holds, and the size of the
starting roster — **3-5 warriors**, never above the starting roster ceiling of 6. A set of numbers, not
a system.

> **The starting roster is a range, not a fixed 4 (2026-09-10).** The economy was measured on four
> warriors, so 4 stays the middle of the band and the band is deliberately narrow: at 3 the first week
> is tighter, at 5 the wage and food line starts higher. It cannot cross the roster ceiling, because a
> run that opens at the ceiling has no room to hire and the market would be dead on day 1.
>
> **A starting debt was rejected (2026-09-10).** It was on the list of run-variety numbers and is now
> struck: §11 has no debt item — the treasury cannot go negative — so a debt would need a whole
> mechanic (a creditor, a due date, what happens on default) for one number of variety. What the
> master left behind varies through the **starting capital and the roster**, not through a liability.

**What a settlement gives — never gold.**

The settlements have paid a heavy protection fee for years; they are drained, and a freed one does
not start paying the player instead. This is deliberate on two counts: it keeps the treasury tied to
contracts, so the measured economy is untouched, and it answers the "are you just the next racket"
question with the balance sheet rather than with dialogue — you protect people who cannot pay you.

1. **On liberation, one guaranteed thing — and that is all a settlement ever gives.** Whatever it
   still has: the last of the rice, a bundle of medicine, one free repair from its smith, a man who
   signs with no claim to settle, or **the name of the rival's next target** (which makes the move
   counter visible for one turn). Once. Never again.
2. **The real return is the offer queue.** Each held settlement widens it: more offers standing at
   once, better paid. **Who pays is not the settlement (2026-09-10):** a settlement you hold does not
   pay you, it **speaks for you**. The gold comes from the parties in the province who can still pay
   for a named job — the merchant moving a caravan through it (the guild), the temple, a headman with
   a granary left — and above all from the work that used to go to the rival: with the settlement out
   of his hand, that work is offered to you **at his rates**. That is why a held settlement makes the
   queue not only wider but better paid, and it keeps the line the story draws intact — you take his
   trade, never their fee. This sells the player the one axis measurement showed to matter — the **right to
   be selective** (the dojo that refuses nothing loses its roster, the one that refuses everything
   heavy loses its treasury).

> **A weekly trickle of stores was proposed and dropped (2026-09-10).** At a 20% weekly chance per
> settlement it came to ~1.6 parcels a week at eight settlements — between 10% and 28% of an
> eight-man roster's weekly upkeep (3 gold per warrior per day). Three grounds for dropping it:
> stores are gold in another form, so it reintroduced through the back door the unmeasured income
> the "no gold from settlements" rule exists to keep out; it scaled with the number of settlements
> held, so it paid most in the late game, when the player needs it least; and it contradicted the
> fiction it was meant to serve — settlements drained by years of protection money do not have a
> parcel to send every week. The one-time gift already carries the feedback.

**How a settlement changes hands.**

The rival's move each 7 days picks a target — the player's settlements first, highest warning among
them:

```
move            -> that settlement's warning +1
move at warning 2 -> the settlement goes back to him, warning resets
```

So a settlement needs **three uncontested moves** to fall. With 25 moves against 12 settlements the
player cannot hold everything and must choose — which is the intended shape of the season.

The player's answer: take that settlement's contract, or hit the collectors on the road. Either gives
**warning −1** and pushes the next move back **2 days**. The tempo runs both ways.

Winning one: finish **2 contracts** for a `None` settlement and it becomes yours; a `His` settlement
must first have its warning brought to 0, then **3 contracts**.

**The rival needs one stored number, not a relationship.**

- **His strength is derived**, not stored: it is the count of settlements he holds, and it is what he
  brings to the final night.
- **One new stored value — deniability.** He killed the master once; openly destroying a second
  licensed school in an appointment year would end his candidacy, so how far he can go is bounded.
  Killing his men spends that bound down, and as it approaches zero the fourth step of the ladder (a
  direct attack on the dojo) opens.
- **Deniability is the only gate the night raid has (2026-09-10).** Losing a story fight does **not**
  summon a raid of its own; it **spends deniability**, and the raid comes out of the ladder like every
  other move he makes. The fiction carries it: finishing a school that is already losing costs him
  little, because nobody files a complaint on behalf of a school the province has written off. One
  system, one stored number, one ladder — and the felt rule the player learns is unchanged: lose to
  him and he comes to your gate.
- **The number is never shown raw.** What the player reads is the province: his collector seen at the
  gate, a rumour in a settlement, the tone of the offers. A visible bar would turn the season's one
  hidden pressure into arithmetic.

**The three-party relationship system is not touched.** The lord, the guild and the temple keep their
five tiers; the rival is not a fourth party of the same kind, because there is no such thing as good
relations with him. The "relationships spoil one another" model that #17 previously rejected comes
back **only on his axis**: taking a settlement lowers what he holds and raises what the player holds,
and nothing propagates to the other three.

**In the core since 2026-09-12 (`Dojo/Province.cs`), and measured.** The twelve settlements, the
warning ladder, the contracts, the rival's one stored number and the raid all advance inside
`AdvanceDay()` and go into the save. The move is deterministic — his target is the player's
settlements first and the most pressed among them — so a season replays identically and the map can be
run tens of thousands of times.

| Number | Value | How it was settled |
|---|---|---|
| Whether the map adds pressure at all | **it does, and it is the biggest single number this project has measured** | The hiding dojo — the exploit written as a policy — closed **7.5%** of the time with the map off and **72.8%** with it on (400 dojos × 180 days). **Read again 2026-12-25: 91.7% and 100%**, because a stranded dojo closes now (No. 27); without that rule 8.4% and 69.6% (`engine-bed/2026-12-phase-e-reread/`). Days survived 176 → 159, training days 48.3 → 24.0. A dojo that never fights hands him the province, and a province run out is him at the gate |
| What it costs a dojo that does fight | **~1 point** | The same bed with an ordinary fighting policy: 89.0% → 90.2% closed. The map presses the player who ignores it and barely touches the one who answers — which is the shape the season wanted |
| Warning levels before a settlement falls | **2** (three uncontested moves) | Swept: at 1 the map is gone almost at once and 97.2% of dojos close; at 2, 91.5%; at 3, 89.2%. The cliff sits between 1 and 2, and 2 is the first value on the safe side of it |
| Deniability | **8** | Swept 4 / 8 / 12 / 20: raids per dojo 1.07 / 0.30 / 0.26 / 0.26. Above 8 the bound stops binding — every raid left is the map running out, not his patience |
| Contracts that win a village | **2 free / 3 of his** | Swept once the map was winnable at all: 1 → **4.07** villages held on an average day, 2 → **1.85**, 3 → **1.03**. Closure barely moves (93.8 / 91.8 / 91.0%), so the threshold does not decide survival — it decides how much of the map a season can hold, and 2 is the value that keeps it genuinely contested (~15% of the province) instead of collectable |
| The days an answered move is put back | **2** | Swept 0 / 2 / 4 / 7: raids per dojo 0.53 / 0.46 / 0.45 / 0.38, closure 91.8 / 91.8 / 88.8 / 88.8%. Above 2 the map starts **buying survival** — the player is paid for fighting by the pressure that exists to make him fight, which is the one thing this rule must not do |
| What a held settlement adds to the day's pay | **0.03** | Swept 0 / 0.03 / 0.06 / 0.10 at ~1.85 villages held: income per fight 71.4 / 75.9 / 80.7 / 87.2 gold, net −13.5 / −12.2 / −11.1 / −9.6. Real income, and no effect on closure at any value — which is the economy's own old finding restated: what closes a dojo is the roster, not the purse |

**The rule the measurement changed.** The ladder originally had a step where he held the whole province
and there was simply nothing to press. Measured, that step made the map ignorable by the one player it
was written for: a dojo that never fights never kills his men, never spends his bound, and so was never
raided. Now, **when there is nothing left to press, the next thing to take is the school** — the
fiction carries it (nobody files a complaint on behalf of a school the province has already written
off), and it is what turns 7.5% into 72.8%.

**Is a raid winnable? Only if it comes early (measured 2026-09-12).** The sim learned to go out and
meet him (`--meet-raids`), and the answer is that the raid's difficulty is a question of **when**, not
of how many men he brings:

| The dojo that meets him | Raids met / season | Won |
|---|---|---|
| Fighting dojo, bound spent early (deniability 2) | 1.52 | **50.2%** |
| The same at deniability 3 | 0.93 | 37.8% |
| The same at deniability 5 | 0.32 | 1.6% |
| Hiding dojo, raided after the map fell (~day 90) | 0.40 | 0.0% (17.1% if he brings only two) |

At the locked bound of 8 he arrives late, against the curve's top end, and is usually lost or ignored —
which is the intended shape: the raid is what a dojo that has already lost the province pays, and an
answerable fight for one that took the field early and often. The size dial (`RaidBase` 2,
`RaidPerHoldings` 4, `RaidMost` 5) barely moves it: two men instead of five only lifts a hiding dojo
from 0.0% to 17.1%, because what beats it is the day's power curve, not the headcount.

**What a raid costs if it is not met.** The raid is the day's offer and cannot be declined like one.
A day that closes with him still standing in the yard is a **sack**: a third of the treasury and a
third of the store, and **10 honour off every man** — heavier than the missed week's 5, because a
missed week is a school that did nothing and a sack is a school seen doing nothing while its own gate
was forced.

**A rule the measurement changed, twice.** The first was the ladder's quiet step (above). The second
was **which village a contract answers for**. Written as a draw from the twelve per contract, two
contracts landing on the same village inside one season was a coincidence and the map measured as
unwinnable — 0.56 villages held over 180 days, with the thresholds, the delay and the settlement share
all unable to move anything. The province now decides it instead of the board: **the work already
begun first, then the village he is pressing** (`Province.ContractTarget`), which is what GDD's own
"take that settlement's contract" always meant. Same bed, same policy: **0.56 → 1.85** villages held,
and all three numbers became measurable.

**What was deliberately left out (2026-09-10):**

- **Passive income from settlements**, in gold or in stores. It would open a "grow rich without
  fighting" line and void the measured economy. A settlement gives one thing, on the day it comes
  over, and nothing after that.
- **Per-settlement traits** (a smith, a ferry, a gambling house). Rejected as unnecessary; the twelve
  are equal.
- **Doctrines for the rival** (pressure / terror / poaching the player's contracts). Rejected; he has
  one strategy.
- **A debt lever against the death spiral.** A roster broken on day 60 stays broken: the school is
  struck from the register and the run ends. No rescue loan.
- **A settlement board** as a screen the player acts on. If one is built it is a **picture only** — no
  travel, no routing, no fight started from it — and Open Decision #2 gets a footnote saying so.

### The expedition

- The base: the dojo — training grounds, infirmary, the trainer's (sensei's) skill tree
- **At most 4 warriors** are sent on an expedition; the number is the player's decision. Some
  encounters (duel, raid) **impose an exact number** — that encounter writes its own rule, but the
  upper bound is still 4
- **An expedition = one room, one fight** (direction set 2026-08-29). There is no run through
  consecutive rooms; one encounter is chosen in the daily cycle, the fight ends, the team returns to
  the dojo
- **Surrendering ends the expedition:** the fight is abandoned and that expedition's reward is not
  taken (§5). In a single-fight expedition these two are the same sentence — pulling out erases that
  fight's reward, nothing else
- Warriors left at the base are safe; **only the team on the expedition** is at risk of permadeath
- Permadeath: a fallen warrior is gone permanently

> **The consequence of a single-fight expedition:** because there is no chain, there is no
> room-by-room attrition. Difficulty has to come from the single encounter itself; it cannot be built
> out of health erosion. On the balance side this is good news — `Domina.Sim` already simulates a
> single fight, no chain modelling is needed.
>
### Fight types (decision round, 2026-09-07)

| Type | Rule |
|---|---|
| **Scheduled contract** | Taken from the timed offer queue; travel + the fight consume real time |
| **Blind fight** | The opponent is unseen, the reward high. You decide without knowing what equipment to take. **No betting** — uncertainty is a risk decision, not a shortcut to money |
| **Bounty hunt** | Fixed named story targets + ordinary generated bounties in between. Three of them open the gate to the final |
| **Drill match** | **Inside the dojo only.** No deathless exhibition fights against outsiders: inside the dojo is safe, every fight that goes outside is lethal |
| **Night raid** | The dojo itself is defended (below) |
| **Final tournament** | 5 rounds, no recovery, losing ends the game |

**No special events:** mini-games requiring a separate rule set, such as horse races or beast fights,
are not opened. Variety comes from contract types and field features; everything uses the same
resolver.

### The story cast and the night raid

- **The main story characters are the same in every game:** identity and stats are fixed, so they can
  be learned and prepared for (like Domina's fixed regional champions)
- **Some of them carry testimony (2026-09-12).** A named target beaten in the season can be the second
  voice that lets the vendetta be filed (§10, "The vendetta: naming the man"). It is a flag on the
  target, not a drop: the fight is unchanged whether it carries one or not
- **A defeated target does not get stronger, it grows.** If you lose an intermediate story fight the
  target's stats **do not change** — memorisation is preserved; instead men are added alongside them
  (defeat 1: +2 of his men, defeat 2: +4). A stat multiplier was rejected: a target that becomes
  unreachable closes off the counter-move, whereas a crowd can be answered with encirclement and
  field features
- **Defeat makes the dojo a target — through deniability, not on its own (2026-09-10).** Losing a
  story fight no longer schedules a raid directly; it spends the rival's deniability, and the raid
  arrives as the fourth step of his move ladder (§10, "The rival school and the settlements"). The two
  triggers written separately are now one gate. What happens on the night is unchanged: if you are
  unprepared, the store is plundered and the wounded in the infirmary die; if you are prepared (a
  warrior on watch + a wall facility) the raid turns into a fight — but one that begins tired and
  half-equipped

### The price of entering an encounter (locked 2026-08-29)

- **Entering costs a day** — even if you flee. It requires no resource bookkeeping, works while the
  economy numbers are still open, and time is the scarcest resource anyway. This is the item that
  closes the "enter–look–flee" loop
- **The enemy roster is partly visible:** before entering, only a rough threat marker is readable
  (the enemy kind or a difficulty band). The full roster and stats are not visible — the choice is
  informed, the surprise does not die
- **One encounter offer per day:** take it or leave it. If it is not taken the day passes in the
  dojo. There is no list/map screen

> Entry costing a day, the honour price of fleeing (§5) and the key being closed until first contact
> together close the scouting loop: entering to look means risking a day and a fight.

### How the day's offer is generated (2026-09-04)

The offer is a **pure function of the day and the expedition's seed**: the same day and the same seed
always give the same offer. That is why the offer is not written to the save file — the day and the
seed are in the file, and the offer is recomputed on load. Nor can you change an offer you do not
like by reloading the save.

### The gate is a one-way door (2026-12-24)

Nothing used to be written between the party leaving and the books closing, so a player who saw a fight going wrong
could close the game and have the morning back, men and all: the retry after losing the vision rules out. Now **the
term is saved as the party leaves**, with who went, to what, and the fight's seed, and again at every press of the pull-out key.

- A term loaded with a party still out **fights that fight to its end before the yard opens**: the same men, the same seed,
  the same presses, so it ends the way it would have ended on screen. The aftermath sheet opens and says so.
- It holds for the board, a raid, a bounty and a bout of the last night, and for leaving to the title as for a crash.
- What the player had not yet done, he has not done: a pull he never pressed is not pressed for him. The chat is not
  there any more, so the artificial crowd judges (§9).
- A departure the dojo cannot put together again (a damaged file) is dropped, and the load says so.

- **Power** is a single curve: on day 1 `StartingPower`, rising by `PowerPerDay` each day, with a
  fluctuation for that day on top. **The slope was re-derived on 2026-09-12: 0.02 → `0.0072`.** The old
  value was calibrated on a **60-day** campaign and was never revisited when the season became 180
  days: at 0.02 the curve reaches its ceiling of 2.2 on about **day 65** and the remaining 115 days are
  all fought at the top of it. Measured, that is what the "the campaign bed is brutal" figure always
  was — 400 dojos × 180 days on the documented policy: **hungry days 65.0%, net −12.1 gold a fight,
  52.5% of dojos closed, and the last night won by nobody**. At 0.0072 — which is `(2.2 − 0.9) ÷ 180`,
  the ceiling arriving at the end of the season rather than a third of the way through — the same bed
  gives **hungry days 23.7%, net +42.7, 25.0% closed, and the night won by 11.2%**. Nothing else was
  touched to get it. The fluctuation is essential — had the curve been a straight line,
  the same offer would come every day and the "leave it" decision would mean nothing; the meaning of
  leaving it is that tomorrow can be different.
- **Roster size** is unlocked by power (a second enemy, then a third) but does not stick to the upper
  bound: the same power sometimes means one heavy enemy and sometimes three. The two are not the same
  fight — one tests target selection, the other endurance.
- **A crowd does not divide the power:** three enemies are three times the enemy. Had it divided, a
  crowded offer would carry the same threat with less health, i.e. sell the same risk for less reward
  — reward is tied to enemy health (§11).
- **Enemy kinds take their place on the curve:** collector and cutthroat from the start, duelist after
  power 1.2, kabukimono after 1.5, senior student after 1.8.
- **Duel:** some offers impose exactly one warrior (§10's "the encounter writes its own rule" item).
  This is the most expensive item in measurement — with a single warrior there is nobody to share the
  damage.

Power scales health and damage **directly**; accuracy, defence and evasion by the **square root**.
With linear scaling the curve turns into a wall at some point: the enemy becomes unmissable while the
player starts missing, and the difficulty increase is counted twice.

**The numbers are not locked** (the steepness of the curve, the fluctuation margin, the duel rate).
The measurement below says what was measured, not which curve is right.

### "Take it or leave it" was measured (2026-09-04)

500 dojos × 120 days, with generated offers. The only difference is the policy's right to filter
offers:

| Policy | Dojos closed | Days survived (median) | Death / warrior-fight | Hungry days | Turned down |
|---|---|---|---|---|---|
| Takes every offer | 99.2% | 54 | 9.2% | 7.1% | 0% |
| Turns down heavy offers when short-handed | 0.4% | 120 (all) | 7.1% | 50.8% | 67.7% |

The two failures are each other's opposite: **the dojo that never refuses loses its roster, the dojo
that refuses everything heavy loses its treasury** (the latter ends with 0 in the treasury and spends
half its days hungry). The key itself is thereby proven — refusing is not an escape but a trade made
between a day and a warrior.

> The measurement's second result confirms the limit of the economy round (§11): once deaths per
> warrior-fight reach 9%, no price tuning keeps the dojo standing.

### The difficulty curve — no bosses (2026-08-29)

Because there is no expedition chain, no separate structure is **built** for a boss rhythm.
Encounters get harder **on a single curve** as the days pass; there is no separate boss encounter, no
boss calendar and no threat counter. The named men of the rival school (its
seniors) are for now merely strong enemies at the upper end of the curve. The boss idea can
be reopened later; right now it is not a rule.

### Skill tree depth
| Layer | Depth |
|---|---|
| **School + Trainer** | **Advanced/deep** — training speed, facility unlocks, economy bonuses, infirmary improvements |
| **Warrior** | **Simple** — basic stat/ability progression |

Rationale: let the real long-term investment be in the school → so that a warrior's death does not
feel like the loss of a huge investment, balancing the sting of permadeath.

**Written (2026-09-04):** `Domina.Core/Dojo/School.cs` and `Model/WarriorPath`.

**The school — three branches, three tiers per branch** (200 / 400 / 700 gold; order is compulsory
within a branch):

| Branch | 1st tier | 2nd tier | 3rd tier |
|---|---|---|---|
| **Drill hall** | Drill hall: training speed ×1.30 | Kata master: stat ceiling +4, health/stamina ceiling +20 | Inner dojo: speed ×1.30 once more |
| **Infirmary** | Infirmary: natural healing +1 day/day | Herbalist: medicine burns +1 day | Bonesetter: the share of damage counted as a graze +0.10 |
| **Steward** | Steward: daily stores ×0.80 | Patron: victory reward ×1.15 | Broker: warriors ×0.75, repairs ×0.80 |

- **A facility is paid for up front and cannot be sold back.** Had it been reversible, the player
  would rearrange the tree before every expedition; the school would then be not an investment but a
  settings panel.
- **There is an order within a branch.** Without the order the tree would not be a tree but nine
  independent buttons.
- **The bonuses apply to all readings:** `DojoState.Tuning` and `Economy` now return the
  **school-processed** form rather than the raw tuning. Code that read the raw value in half the
  places would silently apply half the bonus.
- **A discount rounds down and never goes below 1.** Had it rounded to nearest, 2 gold of food ×0.80
  = 1.6 → still 2, and the steward branch would never touch the store at all.
- **Only which nodes have been taken is written to the save**; the size of the bonuses is a balance
  number and does not go into the file (§2). A corrupt save cannot skip a branch's order.

**A warrior's path — one choice, three options.** Blade (Accuracy ×1.10, Strength ×1.10), Rock
(Defence ×1.15, Health ×1.05), Shadow (Evasion ×1.15, Speed ×1.10). It is chosen once and cannot be
undone; the lock is opened by **20 training days** — a path is not bought, it is earned by work. The
multiplier enters `EffectiveStats`, that is, **the fight only reads its result**; it is applied
**beneath** the disability multiplier (a path does not enlarge the penalty for a lost limb; the
penalty cuts the path).

The reason the warrior side is kept shallow is the same as the rationale above: a deep warrior tree
turns permadeath into the loss of a huge investment and the player would avoid putting their warrior
on the field. The measurement is in §11.

---

## 11. Economy

> ⚠️ **All the numbers in this section are invalid (2026-09-07).** The move to real time, stat gain
> from fighting, staff wages, classes and morale removed the ground the measurements below rested on.
> The texts stand as a **historical record** — they show which number came from which measurement and
> what was tried and dropped. Re-measurement will be done **as each system enters the code** (not as
> one big measurement round): for early feedback, at the price of repeating some sweeps.

### Economy decisions from the decision round (2026-09-07)

- **Start:** 600 gold + **three days of food and water** + 4 warriors. The store no longer starts
  completely empty: you plan your first expedition without going hungry, and supply pressure sets in
  from day 4. (Domina starts you with 1000 gold and a full store.) Opening the first day with a
  supply crisis did not make the game harder, it made it more **confusing**
- **A won fight is paid in stores as well as coin (decided 2026-09-15):** a beaten band leaves
  **4 food and 1 water per enemy put down**
  (`EconomyTuning.VictoryFoodPerEnemy` / `VictoryWaterPerEnemy`). Only a victory is looted — a party
  that withdrew or was routed left the field. The point is the **channel**, not the size: a fee
  answers the treasury, and the store answers the **calendar**, which is what actually stops a dojo
  (a roster that cannot eat does not heal, and one that does not heal cannot take the field).
  - The number is the last free step. Swept 0-8 against the documented policy (10.000 dojos × 180
    days, `--accept-ratio 2.0`): the treasury's gain saturates at 4 (net per fight 38.8 → **45.2**,
    then 45.4 at both 5 and 6), while what the food is spent on keeps paying — training days 65.2 →
    **73.9**, the best man 256 → **273**. Past 4 the closure rate starts to move for real (20.7% at
    5, 22.0% at 8, against 18.5% with none) and buys no more nights won.
  - **What chose it was the replication, not the table.** At 4 the closure cost across three seeds is
    +0.7, −0.2 and +0.5 points — astride zero — while the training gain, the best man's score and the
    night repeat in all three.
  - Water is a quarter of the food because **food is the scarce good** (it costs 2, water 1), not
    because a measurement asked for it: water on its own moves almost nothing.
  - **The reference does this too**, which was not known when the item was first considered: Domina's
    victory screen has a `Rewards` panel paying `Coin 213 · Food 75 · Wine 2 · Water 12` on one
    ordinary fight. Its magnitude is far larger than ours and is deliberately not copied — a 364-day
    season with a bigger roster and cheap food is a different bed. See `REFERENCE-DOMINA.md` §3.
- **The roster ceiling is tiered** (starting at ~6) and is raised by dojo upgrades; each tier brings
  a gold cost and a daily stores burden. The expedition limit is still 4
- **Staff expenses enter the economy:** a daily wage + food/water per head. The price of growing your
  management is linearly rising expenses
- **The market:** 10 candidates, refreshed daily, 150 gold base × talent, bitten by a ceiling that
  follows your best warrior. The main stock is **classless recruits**; now and then a **ready-classed**
  and markedly expensive candidate drops — a shortcut around the facility investment, but at a price.
  Its frequency must sit where it does not render the facility branch meaningless
- **Contracts:** instead of a single daily offer, a **timed offer queue** — several offers hang at
  once, each with an expiry, and an expedition consumes real time. **Blind fights** are in (the
  opponent hidden, the reward high); **betting is not**
- **In the core since 2026-09-13, and the board's life is locked at 2 days**
  (`EncounterTuning.OfferLifeDays`). Yesterday's posting still stands beside today's, each with its own
  last day printed on it; taking one strikes it off for good, and the only thing written to the save is
  **which postings were taken** — every job is still its posting day's own pure function of the seed, so
  a reload can neither reroll the board nor hand back a job already done. A **raid stands alone**: he is
  at the gate, and a board offering yesterday's patrol work beside him would be reading the day wrongly.
  - ⚠️ **The queue is not free, and the measurement is the reason the life is 2.** A standing job was
    posted on an earlier day, so it carries that day's power: weaker, and — because the reward follows
    enemy health — **cheaper**, while eating a whole day just the same. Added on top of everything else
    it took the last night from 17.1% to 8.9% (life 2) and 6.1% (life 3), and the net per fight from
    28.1 to 21.9 and 18.0, over three seeds × 1600 dojos. Three policies were tried — take the newest
    acceptable, take the best-paying, and wait for the wounded because the job will still be there
    tomorrow — and all three landed in the same place. The board is not more dangerous, it is
    **poorer**: it fills the season with cheap work on days the dojo would have trained.
  - **The curve was re-derived under it**: `PowerPerDay` 0.011 → **0.010**, which puts the season back
    where it was (last night 16.4% against 17.1, dojos closed 25.6% against 26.8, deaths per
    warrior-fight 4.1% against 4.5, net per fight 27.8 against 28.1). The sweep is in
    `EncounterGenerator.PowerPerDay`.
    - ⚠️ **Reverted 2026-09-15: `PowerPerDay` is back on 0.011.** The rung was bought with the death
      rate to patch an **income** hole, and the spoils round filled that hole from the other side — a
      won fight now leaves food behind and the school costs three quarters of what it did, so the same
      bed pays **43.7** a fight against the 21.9 that made 0.010 necessary. The death rate is the one
      number §11 anchors, so it is given back: swept over three seeds × 1600 dojos, deaths per
      warrior-fight run 4.07 / **4.67** / 4.87 / 5.50% at 0.010 / 0.011 / 0.0115 / 0.013, and 0.011 is
      the rung that lands on the locked 4.7% — and on the tenth round's 30.4% closure figure with it.
    - **Re-derived 2026-10-02 under real collision: `PowerPerDay` 0.011 → 0.0092** (the user's call). When
      a body began stopping where it meets another (#25) the larger side lost part of its numbers, and in
      the campaign that is the dojo: on the rich bed the season #24 left fell from 29.1% of last nights to
      20.2% and rose from 3.60% to 4.53% deaths per warrior-fight. Swept there over six seeds × 1600 dojos,
      0.0092 / 0.0094 / 0.0096 give 3.65 / 3.75 / 3.85% deaths and 28.0 / 27.1 / 26.0% of last nights;
      0.0092 gives both back without touching the night's own power (a ×0.97 on it, which would have read
      30.0%, was the alternative put to the user). It does not give back the rich bed's net per fight (38.6
      against 41.9 — a weaker enemy pays less), and the plain bed, which the collision cost less, comes out
      easier than before (27.5% of last nights against 24.0%). The figures: `docs/baselines/2026-10-slide/`.
    - **0.0092 → 0.0088 on 2026-12-24**, together with the night's powers ×0.95: the re-locked kit had made the ordinary
      season 5.5 nights harder. Neither dial does it alone; the curve moves closures and the powers move the night (§5).
    - **0.0088 → 0.0084 the same day**, with the night's powers about 2.5% lower, to answer the fields on the board (§5).
  - **Decided 2026-09-13, and the other way round: a standing job pays less, not more**
    (`EncounterTuning.StaleFeePerDay` 0.25 a day, floored at 0.4 of the posting-day fee). The open
    proposal had been that the clerk sweetens work nobody takes; it was **rejected**, because a posting
    that improves with age makes *hoard the board and come back when the roster is strong* the correct
    play, and the day a job arrives stops being the day to answer it. The rule the queue is built on is
    that **taking a job the day it is posted is always its best price**; a standing job is the fallback
    for a day the dojo could not meet the fresh one, never a plan.
    - The old posting was already the slightly worse deal — it carries its posting day's power, so it
      is weaker and, the reward following enemy health, cheaper — but at `PowerPerDay` that is about
      1% a day, far below what a player can feel. The fee loss is the same pull written large enough
      to read on the card, and the board says so in words (`standing, reduced fee`).
    - **The floor is the point of the floor:** a job that decayed to nothing would be a line of dead
      text, not a fallback.
    - **Measured, and the curve did not need re-deriving.** Same bed (3 seeds × 1600 dojos): net per
      fight 29.6 at fee 0 → **28.7** at 0.25 → 27.9 at 0.5; last night won 11.3% → 10.5% → 10.5%;
      dojos closed 28.6% → 29.0% → 28.2%. The rule costs about a gold a fight because the policy
      takes the newest posting anyway — which is exactly what it is for: it does not tax ordinary
      play, it removes the waiting strategy. Against the policy that waits (`--offer-pick patient`),
      taking the newest posting stays the better-paying play at every fee tried.
- **Some contracts forbid pulling out** and pay more (Domina's `Surrender Allowed: No` line). The
  decision is made not in the fight but **when taking the contract** — this does not conflict with the
  sanctity of the surrender key; what closes the key is the player's own signature. If it appeared on
  every contract the rule would become less a choice than a tax; its frequency will be measured
- **No surrender threshold.** A Domina gladiator surrenders automatically when health drops below
  10%; with us **pulling out stays the player's decision**. An automatic threshold would take away
  the one intervention automatic combat leaves the player. The price is accepted knowingly: a
  forgotten warrior dies
- **Armour is a continuous expense item:** a worn piece is repaired with gold, a destroyed one does
  not come back (§7). The repair price is tied to the smith staff member

Domina's model is taken as the reference:
- Income: fight rewards (scaled by the chat honour multiplier), optional risky matches
- Expenses: equipment, resources (food/water), **medicine/treatment**, buying warriors
- Random events can drain resources → pressure to keep a buffer
- Optional risky matches **can be declined** (as in Domina, risk is optional)

### A single currency: gold (locked 2026-09-04)

Food, water and medicine sit in the store as countable stock but are bought from the market with
**gold**. The reason: if the economy's scarce resource is not divided, the "what do I spend on today"
decision looks at a single number. The treasury **cannot go negative** — there is no such item as
debt; a purchase you cannot afford is not made.

### Prices (locked 2026-09-04)

| Item | Number | What it scales with |
|---|---|---|
| Victory reward | **0.45 gold / enemy health** | The encounter itself — the same enemy pays the same money |
| Pull-out / rout reward | **0** | §10: surrendering erases that expedition's reward |
| Armour piece | **1.50 gold / durability point** | Keikogi 60, dō-maru 165, ō-yoroi cuirass 270 |
| Repair | **0.90 gold / wear point** | No more than the piece's pool is paid |
| Thrown implement | **1.40 gold / point of the quiver** (damage × ammunition), **+150%** for a full dose of poison | Shuriken 67, poisoned shuriken 84, throwing spear 73, yumi 364. Locked 2026-09-13 — see below |
| Food / water | **2 / 1 gold**, one each per warrior per day | Roster size |
| Medicine | **12 gold**, one per warrior in the infirmary per day | Number of wounded |
| Buying a warrior | **150 gold** | — |
| Starting capital | **600 gold** | — |
| Starting roster | **3-5 warriors** (drawn per run, 4 is the measured middle), free | §10, run variety |

**The rack (2026-09-17, a price that is a proposal).** A melee weapon can now be bought for a man who
is already on the roster, and it is bought **on his own page** — the roster's detail column, under his
path and beside his charms — not at the armoury counter. Until this day nothing in the dojo sold one:
armour, the throwing slot and repairs were for sale and the forge only reworked the blade already in
the hand, so a torite trained in the dojo's own hall could never be handed a jitte (Open Decision #21).

The rack prices a weapon by its **output rate** — damage divided by the attack cycle — because damage
alone would sell the nodachi (34 a swing, 1.60 s) far above the katana (22, 1.10 s) when the two put
out nearly the same work per second. What the rate cannot see is paid for as a share: the grip that
catches (`WeaponCatchPremium` 0.5, scaled by the implement's catching skill) and the dose on the blade
(`WeaponPoisonPremium` 1.5).

| Weapon | Rate | Rack price |
|---|---|---|
| Tantō | 15.3 | 123 |
| Yari | 18.5 | 149 |
| Tetsubo | 19.4 | 155 |
| Katana | 20.0 | 160 |
| Poisoned tantō | 8.2 | 165 |
| Nodachi | 21.2 | 170 |
| Jitte | 20.0 | 240 |
| Sai | 19.1 | 249 |

At `WeaponGoldPerDamageRate` **8** a change of weapon stands beside a new man (150) and well under
reforging the blade already in the hand (a katana, 264), which is the intended ordering — the rack must
not be the cheap way past the forge. **The size is not locked and was not swept**, because the first
sweep on it found that arming a class with its own implement is a loss at any price (#21, #19): a price
cannot be measured for a purchase nobody should make yet. Two rules come with it, both the counter's
own: nothing is bought back, and the **mastery does not travel** — it is kept per weapon name, so a
veteran who changes weapon gives up what he built and gets it back untouched if he ever buys that
weapon again.

**The throwing stall (locked 2026-09-13).** Until this day nothing in the dojo sold a throwing
implement: a shuriken or a yumi could be fought with, saved and loaded, and never bought — so the
kyūdō class could not be fielded in a real season, and no measured season had ever had a warrior with
a full throwing slot. The stall prices the **quiver** — damage × ammunition — because that is the axis
the four implements differ on; **range and draw time are deliberately not in the price**, since they
are what the class is for and charging for them at the stall would sell the kyūdō's payoff to a dojo
that never built the hall. A dose of poison adds a share rather than a flat sum, because a poisoned
star carries half the quiver and would otherwise be the cheapest thing on the stall.

The number was swept with a policy that fills every warrior's throwing slot, four seeds × 1600 dojos
× 180 days, against a control that fills none:

| Gold per quiver point | A handful of stars | Last night won | Dojos closed | Net per fight |
|---|---|---|---|---|
| — (nobody throws) | — | 17.3% | 26.5% | 28.2 |
| 1.1 | 53 | **22.0%** | 22.5% | 31.7 |
| **1.4 (locked)** | **68** | **20.5%** | **24.1%** | **30.1** |
| 1.65 | 80 | 18.4% | 25.0% | 28.2 |
| 2.2 | 106 | 17.0% | 27.2% | 25.8 |

**The trade turns at about 1.65**, where the slot pays for itself and no more; at 2.2 filling it is
worse than leaving it empty. 1.4 sits one rung below the turn on purpose — at 1.1 the slot is so cheap
that buying it is not a decision, and at the turn the stall is decoration. At 1.4 a dojo spends about
536 gold a season there, which puts the stall beside the temple's charms (693) as a real competitor
for the school's money.

⚠️ **Two things this did not measure.** The **poison premium (1.5)** is unswept: the measuring policy
buys clean stars and bows, never poisoned ones, so the number is a price relation rather than a
measured one. And the **yumi** still cannot be priced over a season — a policy that buys bows only for
its range class spends 27 gold a dojo, because the class hall arrives too late in a 180-day season to
put many trained hands on the field. It is the same shape as the weapon master's hall, and it is a
statement about the hall's place in the season rather than about the bow.

The starting roster is the same size as the measurement's roster (four warriors) and comes free: the
600 gold stands there for the first day's decisions, not for the roster itself. Had another number
been chosen, the dojo being played would no longer be the dojo whose economy was measured. The store
starts **empty** — the first day's food is bought by the day's closing.

**Repair is always cheaper than replacement** (0.90 < 1.50). Had it been equal or dearer there would
be no repair decision left: everyone would use a piece until it fell apart and buy a new one. The gap
between them is the whole of the "repair early or use it to the end" decision — in measurement the
two extremes come out almost level (over 60 days the early repairer finishes with 959 gold, the one
who uses it to the end with 1012), but the dojo that uses it to the end loses 3.36 pieces per fight
**in the middle of the fight**. When the gold is equal, choosing which side carries the risk is the
player's decision.

### Medicine is not a compulsory tax but an accelerator

A day without medicine still burns an infirmary day; a day with medicine burns two. Medicine is
therefore the biggest item in the economy: two thirds of the daily 34.5 gold consumption comes from
medicine, and its price directly sets the calendar — with free medicine the idle-day rate is 28.3%,
at 12 gold 33.8%, at 24 gold 59.1%. That is, the item that creates the "expedition today or
infirmary today" pressure is the price of medicine.

### The price of scarcity is time, not death

If the store is short, **those in the infirmary eat first**. A warrior left hungry neither heals nor
trains that day; nobody starves to death. The order could not be arbitrary: leaving the wounded
hungry would turn scarcity into a penalty with no recovery. Medicine does nothing for a man who has not
eaten, so none is drawn for him (2026-12-23).

### The warrior market (2026-09-04)

Buying a warrior is a **choice**, not a button. With a fixed-stat, fixed-price warrior there is no
"who should I buy" question; if you have the money you buy, if not you do not. The model was taken
directly from Domina's slave market:

- **Candidates come with different stats, and the stats are visible before purchase.** There is
  nothing hidden in the bargain; the decision is made between the visible stats and the price.
- **The price comes out of the stats themselves** — how much better the candidate is than a base
  warrior sets the price. A fixed price would make a good candidate free and a bad one a robbery.
- **The market follows the roster's level** (`RosterFollow` 0.7): in the early game no master warrior
  goes on sale, and as the roster develops so does the market. Without the following, either
  everything could be bought from the start (training would mean nothing) or the market would become
  meaningless in the late game. Even if the roster dies entirely the market drops to **recruit level**,
  not to zero — otherwise a collapsed dojo would have no way back.
- **The market cannot exceed the best in your roster** (`BestFollowCeiling` 0.75). The following says
  where the market *sits*, but not how far up it can *go*: when the jitter struck from above, a single
  candidate could exceed the best in the roster. The ceiling cuts that off — a bought warrior cannot
  exceed 75% of the score of the best warrior trained in the dojo.

  The reference is **the best warrior, not the average**: had it been tied to the average, the market
  could be exploited by buying two cheap recruits to drag the average down. The best warrior cannot be
  dragged down, only lost by dying — and it is right that the ceiling drops when they die.

  Below the ceiling there is a **floor**: the ceiling never falls below the recruit score. Without this
  floor the ceiling bit from the very first day and the market was selling a recruit-level roster men
  weaker than recruits; measured, **all** 400 dojos zeroed their treasury and the idle-day rate rose to
  93.7%. That is, the ceiling only comes into play once the best warrior has clearly passed the recruit.

  A candidate hitting the ceiling is **not clipped but scaled**: all the stats shrink by the same
  coefficient. Clipping one by one would turn every candidate at the ceiling into the same flat profile
  and the "who should I buy" question would disappear; scaling preserves the candidate's shape and only
  lowers their weight.

  Rationale: a trained warrior should be the player's **work**. If the market can copy them, training
  means nothing. The market is a tool for **replacement**, not for **progression** — the route to
  progression is buying a raw candidate and training them, and the only thing the market can sell at
  full strength remains `Talent`.
- **Talent (`Talent`) is the second axis:** how fast a warrior benefits from training, an innate and
  unchanging share (0.6-1.4). Two candidates arriving with the same stats do not develop at the same
  rate. It enters the price but with less weight than the stats: talent is a **promise**, a stat is
  what you have. **The fight does not read it**, only training does — it directly multiplies a training
  day's gain (see "Training" below).
- **The list refreshes every day** (`RefreshDays` 1) and **freezes within the day**. Daily refresh is a
  **locked decision** (2026-09-04): waiting already has a price — waiting a day costs a day (the stores
  are paid, no expedition goes out that day) — so keeping the stall stagnant on top would be a second
  penalty. Had it not frozen within the day, then, because the market follows the roster average,
  buying one candidate would change the remaining ones and the list could be cycled as much as you
  liked.
- **Ten candidates stand at the stall** (`Candidates` 10, decided 2026-09-05). The same scale as the
  reference game's stall — the number does not come from a written source but was seen in the game
  itself; none of the written sources swept (Steam guides, gameskinny, gameplay.tips, namu.wiki,
  Grokipedia, three reviews, forums — 2026-09-04) mentions the stall size. **Measurement says the
  number is not a balance lever:** across 400 dojos × 60 days, 4 / 6 / 8 / 10 candidates give the same
  band (final treasury 1184 / 1258 / 1301 / 1285, death 10.0% / 9.8% / 9.7% / 9.7%). What binds the
  market is not the list length but the stat ceiling and the treasury; so this number is a **feel**
  decision, not a balance one: buying should be a matter of choosing, not of making do with what you
  have.
- **Buying does not cost a day and is not limited in number** (`DojoState.HireRecruit`): the market is
  open all day, and as long as the treasury and the stall allow, more than one warrior can be bought.
  What costs a day is going on an expedition or spending the day in the dojo. Had a separate ceiling
  been put on the number of purchases, two warriors could not be put in place of two dead on the same
  day — and that is exactly the market's job. The limit is **gold**, not a counter.
- **A bought candidate is removed from the stall and recorded.** Because the list freezes within the
  day, without this record the same candidate would be sold an unlimited number of times: a single
  person would become the entire roster. It cannot be left to the screen's marker — reloading the save
  and buying the same man again is the same door, so the purchased rows are written to the save file.

**Measurement — the price of a daily stall (400 dojos × 60 days, `patrol`, `--market-pick value`):**

| Stall | Final treasury | Preserved their capital | Warriors bought | Dojos closed |
|---|---|---|---|---|
| Every 2 days, 3 candidates (old) | 1254 | 51.7% | 7.98 | 17.5% |
| Every day, 3 candidates | 1288 | 54.5% | 7.87 | 14.5% |
| Every day, 4 candidates (new) | 1184 | 50.5% | 8.29 | 19.2% |
| Every day, 6 candidates | 1258 | 55.2% | 8.61 | 17.0% |

The stall's frequency and breadth are **not a balance lever**: at this sample size the difference
between the four rows stays within the noise. The reason is that what binds the market is not the list
but two other items — the stat ceiling (above) and the treasury. The measurement also shows a limit of
the measurement policy: the simulation buys at most one candidate per day, whereas the rule allows more
than one; the "two warriors in place of two dead on the same day" behaviour will only be seen by
playing.

**Measurement (400 dojos × 60 days, `patrol`):** two buying strategies were compared.

| Buying policy | Final treasury | Preserved their capital | Deaths (per dojo) | Dojos closed |
|---|---|---|---|---|
| Fixed price, fixed stats (old) | 815 | 60.8% | 6.21 | 1.5% |
| From the market, **most stats per gold** | 354 | 26.5% | 7.16 | 11.8% |
| From the market, **the best you can afford** | 705 | 52.2% | 5.93 | 4.8% |

Two things show. First, the old model was **subsidising replacement**: a veteran-quality warrior came
for 150 gold, and once the market pulls that to a realistic price the dojo struggles. Second and more
importantly, the "buy a cheap raw candidate" strategy was clearly losing that day — because a raw
candidate did not develop: training's effect on stats had not been written yet. That the two strategies
should be rivals is the design goal; the gap between them (354 against 705 gold) was the measure of the
hole the training system had to close. Training was written the same day and narrowed the hole — see
the "Training" heading below.

**The measure of the ceiling (same setup):** after the ceiling was added the same two strategies fall
to 147 (9.8% preserving their capital, 18.8% closing) and 204 gold (13.0%, 13.2%); deaths rise from
5.93 to 7.08. The mechanism is clear — because the replacement warrior is weaker, more of them die.
This is not a balance failure but the **price** of the ceiling: like yesterday's 354-705 gap, it too is
part of the shortfall training is meant to close.

The ratio was **locked at 0.75**. In the `patrol` roster, 0.75, 0.85 and 0.90 give the same result
because the recruit floor dominates (the best warrior's score is 387, the floor 355): the ceiling only
starts to speak once the best warrior's score passes ~473, and you only get there through training. So
what is measured today is the price not of the ratio but of **the ceiling itself**; the ratio is one of
the numbers that will need re-measuring once training is written.

### Bounty contracts (2026-09-04)

The daily offer (§10) is generic on its own: the same kind of job arrives each day, the type and band
change, and the decision is always "do I go in today". A **named target** changes that decision.

The contract does not **replace** the daily offer, it **stands beside** it. A day still costs one job;
which job you do is the decision.

- **The target is named and singular.** A kind from the adversary list (§10), an epithet on top
  ("Rib-Breaker") and a party who issues the contract ("a village headman"). Because there is a single enemy, team
  size is not imposed: how many you go with is the contract's real decision — sending one is choosing
  the risk, piling on all four is choosing to leave the dojo defenceless that day.
- **It has a duration** (`PostingDays` — posted every 4 days, `OpenDays` — stays open for 3). The
  duration gives the campaign the one thing it has lacked so far: **a plannable future**. "Let me not
  take the cheap job today and keep the roster fresh for the big job in two days." A contract without a
  duration would be a warehouse rather than a decision. Because the two numbers are separate there are
  **days with no contract**; had a contract been posted every day the ordinary offer would become
  meaningless.
- **Accepting is giving your word.** Accepting does not cost a day, it buys **time**: if you have not
  returned by the last day the **entire** roster loses honour (`BrokenHonorPenalty` 10). The penalty is
  written against the roster rather than the ones going on the expedition, because it was the dojo that
  gave its word — had it been written against one person, the player would dump the penalty on a warrior
  they had already written off. The price of fleeing is written against the whole team for the same
  reason (§5).
- **The team that brings the head back gains honour** (`HonorReward` 6). The gain to those who go, the
  debt to the roster: one is the return on labour, the other on the word given.
- **A contract whose head has been taken comes off the board.** Because the board is pure, a contract is
  regenerated every day until its duration expires; without this record the same target would appear
  posted again the next day and the same head would be sold twice (measured: 12.7 bounty hunts per dojo
  in 60 days).
- **Generation is pure**, like offers and the market: the same seed and the same day always give the
  same contract. The contract is not written to the save; the only things written are **whether the word
  was given** and **whether the head was taken**. Otherwise the player could escape their word by
  reloading the save.

**Measurement (400 dojos × 60 days, `patrol`, offer mode, market open):** a dojo entering every open
contract regardless of its band was compared with one entering none.

| Acceptance limit | Bounty hunts | Final treasury | Preserved their capital | Deaths | Dojos closed |
|---|---|---|---|---|---|
| `dire` (enter everything), no hunts | 0.00 | 4 | 0.0% | 8.37 | 75.5% |
| `dire`, hunts on | 7.44 | 1 | 0.0% | 9.62 | 80.8% |
| `rising` (selective), no hunts | 0.00 | 393 | 20.8% | 1.26 | 0.0% |
| `rising`, hunts on | 0.69 | 412 | 22.2% | 1.25 | 0.0% |

The shape is the shape we wanted: **the one who chooses wins, the one who jumps at every job sinks.**
The selective dojo profits from bounty hunting (393 → 412 gold, deaths unchanged); the dojo that enters
every contract raises deaths from 8.37 to 9.62. The contract became not an easy-money tap but an item
whose risk the player chooses.

The numbers are **not locked**. The real question the measurement raised is `PowerMultiplier` (1.8): with
the target this strong the band comes out `Heavy`/`Dire` most days and a selective dojo only enters
**0.69** contracts in 60 days — that is, the system works correctly but is almost never seen. Sweeping
power together with the reward multiplier was left to the measurement round after training's stat effect
is written.

### Training (2026-09-04)

The market ceiling (above) locked replacement into the recruit band: a bought warrior cannot exceed 75%
of the best one trained at home. That leaves progression in a single place — **training**. The rule is
this:

- **A day costs one job.** Training spends the same day as going on an expedition; its price is not gold
  but **time and opportunity**. No separate fee was set: an idle day already eats food and brings no
  reward.
- **Four drills, eight stats.** Strike (Accuracy + Aggression), Guard (Defence + Strength), Footwork
  (Evasion + Speed), Conditioning (Health + Stamina). Each drill has a primary and a secondary stat; the
  secondary takes **half a share**. Had a single stat been drilled, warriors would converge on the same
  flat profile in eight days; the secondary share gives the drills shape and makes "what do I drill
  today" a real question.
- **The gain is a share of the remaining gap**, not a fixed increment: one day closes `GapClosedPerDay`
  of the warrior's remaining distance to the ceiling. Diminishing returns are **inside** the rule; the
  ceiling is not exceeded, only approached. The ceiling for the percentage stats is **90**, for health
  and stamina **180** (their scales differ; had they been tied to the same ceiling, conditioning would
  bite from the first day).
- **Talent multiplies the gain directly** (`Talent`, 0.6-1.4). It was the only thing the market could
  sell at full strength; now it has a payoff.
- **Willpower multiplies it too — that is Will's job outside the fight** (`TrainingTuning.WillFocus`,
  **0.5**, locked 2026-09-12). The factor is `1 + 0.5 × (will − 50) / 100`, so a recruit's 35 learns at
  0.93 and a drilled 90 at 1.20, and the weapon master's rate is scaled by the same number — one day,
  one rate. Before this, will was trained by a drill and then read nowhere but the panic check, which
  is why a blessing on it measured as nothing at any size: it had no job to be better at. The will
  read is the **effective** one, so the charm he wears and the spirits he is in both reach the
  training ground. Measured (800 dojos × 180 days, every system on): at 0 / 0.25 / 0.5 / 1.0 the best
  man ends the season at a score of 298 / 300 / 307 / 338 and the last night is won 9.2 / 10.8 / 10.1
  / 13.8% of the time. **0.5 over 1.0 on purpose** — at 1.0 meditation starts to be the answer to every
  question, and Will would become the stat every dojo trains first.
- **No randomness.** Training is the player's investment, not their gamble; had a die been rolled, the
  decision would hide behind the die.
- **Raw stats are written, not effective stats.** The disability multiplier continues to be applied on
  top: a maimed warrior who trains recovers but does not get their arm back (§7).
- **A hungry warrior does not progress.** The price of scarcity is time (§11's upkeep rule) — and
  training eats from that same time.

**Measurement (400 dojos × 60 days, `patrol`, fixed scenario, market open):** three buying policies in
the same setup, with training off (rate 0) and on (0.04).

| Buying policy | Treasury without training | Treasury with training | Dojos closed (off → on) |
|---|---|---|---|
| Most stats per gold | 147 | 392 | 18.8% → 13.0% |
| The best you can afford | 204 | 435 | 13.2% → 6.5% |
| **The most talented** you can afford | 112 | 370 | 15.5% → 11.8% |

The third policy was **added** in this round: the real basis of the "buy a cheap raw candidate and train
them" strategy is not cheapness but `Talent`, and the policy looking at stats per gold did not read
talent at all — so it did not represent that strategy.

Two things show. First, training **narrowed the gap but did not close it**: buying a ready-made warrior
is still ahead (435 against 392), with the gap down from 57 gold to 43, proportionally from 39% to 11%.
Second and more importantly, the reason for the remaining gap is not the weakness of training but
**roster turnover**: in this setup there are ~7 deaths per dojo in 60 days and a trained warrior dies
before accumulating anything (only ~27 total training days per dojo). In a dojo played selectively (the
`rising` band, offer mode) the same number rises to 128 training days and the best warrior goes from 387
to a score of 465 in 60 days. **Training is a long-term investment; what makes it visible is surviving.**
This is the same constraint §11 already stated: the binding resource is not gold but the roster.

**The rate was locked at 0.04.** The rationale closes on itself: at this rate a well-running dojo brings
its best warrior to a score of ~465 in 60 days, i.e. right up against the ~473 limit at which the market
ceiling starts to bite — the market replaces up to a point, beyond that only training gets you there. At
0.02 the ceiling never speaks (training stays decorative); at 0.08 the dojo rescues itself through
training (treasury from 147 to 941, dojos closed from 18.8% to 3.0%) and the price of playing badly
disappears.

The **school tree** was layered on top of this rate (the same day, below): the drill-hall branch
multiplies the rate by ×1.30 and the inner dojo by ×1.30 again, and the kata master raises the ceiling.
0.04 is the base itself, not the rate of a facility-equipped dojo.

### Growth from fighting (2026-09-10)

Until this rule existed the only road to growth was training, and going on an expedition was **pure
loss**: the warrior spent a day, took wounds, wore his armour and came back the man he left as. The
decision round reversed the tempo — a fight grows him, and **faster than a drill does**. The
compulsory fight of the season stops being a punishment and becomes an opportunity.

- **The fight chooses the lesson, not the player.** The four counters of the fight are read as they
  stand — swings, blocks, dodges, blows taken — and the largest one names the drill the fight
  amounted to: a warrior who spent it swinging learns to strike, one who spent it being hit gets
  tougher. The counters all count **events**, so they need no scaling against one another.
- **The shape is the drill's shape** — one primary and one secondary stat, the same secondary share,
  the same ceilings. So the two roads are directly comparable and the ratio of two numbers says how
  much faster the risky one is. **The wall is shared:** a dojo that does not build cannot grow a
  warrior past the facility ceiling however hard it fights.
- **A fight that touched him teaches; standing on the field does not.** All four counters zero (pulled
  out before contact, never reached the enemy) means no lesson.
- **The dead learn nothing**, and the wounded do: the lesson is written before the infirmary days,
  because a warrior who comes back hurt still comes back having learned.
- **Talent multiplies it**, as in training. The raw stat is written, so a disability's multiplier
  still sits on top (§7) — no amount of fighting gives an arm back.
- **A fight counts as a day of schooling** for the path requirement
  (`TrainingTuning.PathTrainingDays`): the path is unlocked by what the warrior has been through,
  and fighting is the harder way through.

**The rate was locked at 0.08 — twice the training rate.** Two beds, 400 dojos × 60 days:

| Fight rate | Fixed `patrol`: best warrior (gain) | Deaths / dojo | Purse | Offer mode: best warrior (gain) |
|---|---|---|---|---|
| 0 (the old rule) | 423 (+36) | 5.74 | 3200 | 469 (+82) |
| 0.04 (= training) | 468 (+81) | 3.98 | 4005 | 508 (+121) |
| **0.08** | **493 (+106)** | **3.16** | **4454** | **529 (+142)** |
| 0.16 | 514 (+127) | 2.35 | 5019 | 553 (+166) |

Every line is linear in the rate — **there is no knee here either**, so the number is a budget. Two
things fixed it. First, the design requires the risky road to pay better than the safe one, which
rules out anything at or below 0.04. Second, the rule feeds back into survival — a dojo that grows
faster loses fewer men (5.74 → 3.16 deaths per dojo) — and at 0.16 that feedback has taken 60% of
the base difficulty out, which is the same failure the training lock rejected at rate 0.08 ("the
dojo rescues itself and the price of playing badly disappears"). 0.08 keeps the reversal of tempo
while leaving permadeath its teeth.

**Training did not become decorative** — that was the brake tested first, and it holds. Best-warrior
score with training on against off, at each fight rate: +37 (rate 0), +37 (0.04), +32 (0.08), +30
(0.16). Fights only teach the one or two axes the fight consisted of, and the idle days are still
there; drilling remains the only way to **shape** a warrior rather than let the fight shape him.

> ⚠️ **This rule moves a landmark the training rate was calibrated against.** The 0.04 training rate
> was locked because a well-running dojo reached ~465 in 60 days, just under the ~473 at which the
> market ceiling starts to bite. With fights teaching, the same dojo reaches 493 (and 529 in offer
> mode), so the market's replacement role now ends earlier in the season. Nothing was retuned here:
> the two rates share one ceiling and only their **ratio** matters, so the training rate is
> re-examined when facilities land (build-order step 5), which is where the ceiling itself becomes a
> purchase.

### The school tree and the warrior's path (2026-09-04)

The rule is in §10. The question here is a single one: **which branch pays for itself?** A branch is only
visible when it is run alone; when all of them are taken, the money leaving the treasury hides which
branch it served. That is why the measurement got its own switch (`--school-only`).

**Measurement (400 dojos × 180 days, `patrol`, fixed scenario, market open, path on):**

| School | Final treasury | Preserved their capital | Fights | Deaths | Dojos closed |
|---|---|---|---|---|---|
| none | 731 | 21.0% | 55.4 | 9.95 | 9.8% |
| **Drill hall** only | 1299 | 28.7% | 58.2 | **6.36** | 7.2% |
| **Infirmary** only | 86 | 3.2% | 36.5 | 9.03 | 14.5% |
| **Steward** only | **1718** | 33.8% | 60.8 | 11.27 | 9.8% |
| all (cheapest first) | 461 | 8.2% | 38.8 | 8.17 | 9.2% |

It says three things.

**The drill hall sells survival:** deaths fall from 9.95 to 6.36, dojos closed from 9.8% to 7.2%. It ends
up in the same place as the training round's finding — a trained warrior does not die, and a warrior who
does not die accumulates.

**The steward sells money, not safety:** the highest treasury (1718) but **deaths rise** (11.27). The
mechanism is clear — a cheaper dojo goes on more expeditions (60.8 fights) and pays the difference in
blood. That the two branches do not substitute for each other is exactly what is wanted.

**The infirmary in this form is a trap.** What it sells is **time**, but in this economy time is
plentiful (67% idle days) and what is scarce is gold and health. What is more, a dojo that heals fast goes
on expeditions more often, so the infirmary **increases exposure**: 786 gold is spent and dojos closed
rise from 9.8% to 14.5%. Nor is it the price — when reduced to 150/300/500 the table did not improve (188
gold, 15.5% closing). **It is a framing problem, not a number problem:** as long as the branch's output is
time, it sells nothing in a dojo where time is plentiful. It stands as an open item; a possible direction
is to tie the infirmary's output to **health** (a badly wounded warrior brought back from death) or to
**gold** (treatment standing in for medicine).

**Spreading out is worse than focusing:** the "all" row (461 gold) is below both rows that invest in a
single branch. This is a desired property — but in the form measured it is partly a product of the
policy: the sim policy takes the **cheapest** of the open nodes, i.e. it sprinkles money across three
branches.

**The warrior's path — small and in the right direction.** On the same bed, with the path off, 573 gold
and 6.3% deaths per warrior-fight; with the path on, 731 gold and 6.0% (1.05 warriors per dojo get to
choose a path). With the lock lowered to 10 days, 800 gold, 5.8% and 2.94 choices. **The lock was left at
20 days:** on a harsh bed most warriors die before they can see the path, while in a healthy (selective)
dojo 3.87 of four warriors see it in 60 days. That is the sentence we want — **the path is what surviving
buys you.**

None of the school's numbers are **locked**; the only thing locked is what the branches sell.

### The long horizon: the curve's ceiling and the risk premium (2026-09-04)

A side finding from the school round: a dojo that looked healthy over 60 days **went bankrupt over 180** —
treasury 0, 83% idle days, 83% of offers turned down. Digging it out produced two separate faults, one in
the measurement tool and one in the design.

**The measurement fault: the net calculation was not counting replacement.** `NetGoldPerBattle` deducted
kit and store expenses from income but did not count the warrior bought to replace the dead one — whereas
the binding constraint is the roster anyway (§11). Once the item was added the table changed: the old
economy measurement's "net 31.3 gold per fight" becomes **18.5 gold** once replacement is deducted too;
in offer mode it is **negative** even over 60 days (−0.9). That is, the daily-offer economy never paid for
itself; the 60-day window hid this because the dojo spent most days idle.

**The design fault: the curve's ceiling was far above the dojo's ceiling.** The dojo's growth has limits
(stat ceilings 90/180, a four-man roster, kit tiers); the curve's was 3.0, and every enemy came at that
power, up to three of them. The result: past a certain point no offer is worth taking and the dojo wastes
away from unemployment.

Two numbers were locked.

- **`MaxPower` 2.2** (formerly 3.0). The ceiling was placed at the same point as `DireThreshold`: **Dire
  is not the curve's destination but the fluctuation at its peak.** The first 60 days are unaffected — the
  curve does not touch the ceiling until day 66, so the numbers locked earlier stand.
- **A risk premium of 0.25, past 100 health** (`RiskPremium`, `RiskFreeEnemyHealth`). As long as the
  reward stays strictly proportional, the upper end of the curve is **never** worth taking: three strong
  enemies carry three times the *health* but more than three times the *risk* (all three strike at once,
  escape is harder). The premium leaves ordinary work as it is and pays more than proportionally for
  heavier work.

**Measurement (400 dojos, `patrol`, offer mode, market + school + path on, a policy that accepts offers up
to 1.5× its roster):**

| Setting | Days | Final treasury | Preserved their capital | Refusal rate | Hungry days | Dojos closed |
|---|---|---|---|---|---|---|
| old (ceiling 3.0, no premium) | 60 | 283 | 8.5% | 29.6% | 0.3% | 0.5% |
| **new (2.2 + premium)** | 60 | 326 | 11.0% | 29.3% | 0.3% | 0.8% |
| old (ceiling 3.0, no premium) | 180 | 75 | 3.5% | 64.7% | 30.1% | 8.5% |
| **new (2.2 + premium)** | 180 | **2288** | **40.0%** | 53.7% | 18.6% | **2.5%** |

The early game does not move, the long horizon straightens out: the number of fights rises from 57.7 to
79.5 and the refusal rate falls from 64.7% to 53.7% — that is, the point is not "easier" but **the offer
being worth taking again**.

Two notes:

- **A dojo that sticks to a fixed band still wastes away**, and that is correct. A policy that enters no
  offer above the `rising` band records −17.9 gold per fight over 180 days and spends 57% of its days
  hungry but **does not close** (1.0%): the price of refusing growth is not death but slow decay. The
  threat band is deliberately absolute — saying "hard for you" would hand the player's decision to the
  game (§10) — so a player who plays by the band has to raise that band **themselves**.
- **The fixed-scenario bed now reads richer** (1226 → 3146 gold over 60 days): `patrol` offers a heavy
  three-enemy encounter every day, and the premium lands exactly there. That bed measures an upper bound,
  not the game itself; the economy's real bed is offer mode.

### Random events (2026-09-04)

There is a **15%** chance per day of a mishap. There are five types. All of them subtract — no donations,
no treasure, no good news: §11 describes events as buffer pressure, and a two-way table would remove that
pressure.

| Event | Effect |
|---|---|
| Theft | **At most 12%** of the treasury goes; nothing is taken from an empty treasury |
| Spoiled provisions | That day's food costs **at most double** |
| A fouled well | That day's water costs **at most double** |
| Mouldy medicine | Those in the infirmary go without medicine that day — healing drops to its natural rate |
| Illness | A healthy warrior falls into the infirmary for **1-3 days** without fighting |

**The severity is not fixed; it is drawn each time between zero and the upper bound.** A fixed rate would
turn the mishap into a calculable tax: if the player knew the loss in advance, keeping a buffer would not
be a decision but arithmetic.

**Theft falling flat on an empty treasury is deliberate (decided 2026-09-04).** An empty treasury is not a
permanent state: the moment the player starts saving for armour, a repair or a new warrior, the treasury
fills — and theft bites at exactly that moment. That is, the event works as the price of the decision to
save. Producing an alternative for an empty treasury (reaching for the provisions instead) would break
that link and punish a sinking dojo a second time.

**The effect hits the treasury and the calendar, not the store.** Because the daily shopping fills the
store to exactly what is needed (no stock is accumulated), stolen provisions would amount to nothing;
that is why events either take gold, or enlarge that day's need, or take a warrior's day. A mishap is
processed **before upkeep**: spoiled provisions should make that day's shopping more expensive, not be
deferred to the next day.

Like an offer, an event is a **pure** function of the day and the seed (it is not written to the save and
cannot be changed by reloading) but it is generated with **a separate salt**: had the same salt been used,
the day a heavy offer arrived would always bring a theft too, and the two systems would collapse into one.

**Measurement** (400 dojos × 60 days, `patrol`): the mishap rate eats into the buffer but does not end the
game on its own.

| Daily event probability | Final treasury | Preserved their capital | Hungry days | Dojos closed |
|---|---|---|---|---|
| 0% | 945 | 66.2% | 4.8% | 1.2% |
| **15% (chosen)** | **815** | **60.8%** | **6.1%** | **1.5%** |
| 30% | 562 | 44.8% | 9.4% | 3.0% |

At 15%, about a seventh of the buffer goes to mishaps — the pressure is felt, but the item that determines
the treasury is still medicine and warriors. (The numbers belong to the randomised-severity version; in the
first measurement with a fixed rate the loss was larger: 766 gold, 58.5%.) The number is **not locked**;
the rate and the severity will be settled in Phase 9 together with the other numbers.

### Measurement (1000 dojos × 60 days, the `patrol` scenario)

The economy was measured in a separate scenario. The other scenarios are each a **balance probe** and are
deliberately set up harsh — death rates per warrior-fight in the 38-49% band. Such a fight cannot be
fought every day; a price measured with that roster would really be measuring the price of warriors.
`patrol` is the ordinary day's encounter: victory 98.6%, death per warrior-fight 7%.

| Measure | Result |
|---|---|
| Income / kit expense / net per fight | 114.5 / 31.1 / **31.3 gold** |
| *(2026-09-04 correction)* net, with replacement also deducted | **18.5 gold** — see "The long horizon" |
| Daily consumption | 34.5 gold |
| Fights in 60 days | 39.4 (per dojo) |
| Idle days (roster not enough for an expedition) | 33.8% |
| Hungry days | 4.4% |
| Deaths / warriors bought (per dojo) | 6.48 / 5.90 |
| Dojos preserving their capital | 66.4% |
| Dojos closed | 1.2% |

The reward curve is narrow: at 0.35 only 14.3% of dojos preserve their capital and 10.4% of days are spent
hungry; at 0.70 the treasury rises to 3719 gold and money stops being a constraint. 0.45 is the knee
between the two — the dojo stays standing but does not get rich, and a third of its days pass waiting on
the infirmary.

> **What the measurement really says:** the economy's binding constraint is not gold but the **roster**.
> Once encounter difficulty goes above 20% per warrior-fight, no price tuning keeps the dojo standing —
> income goes into replacing warriors and the roster starts to melt. That is why the difficulty curve (§10)
> is also the economy's curve.

---

## 12. Visual Style

**Dark Edo woodblock print × layered paper theatre.**
Ukiyo-e is the aesthetic reference; paper theatre is the production language.

### The split: clean assets, textured screen

Texture is **not baked into the assets, it is applied to the screen as a shader**.

| Layer | Content |
|---|---|
| Assets (limb drawings) | Flat colour, hard-edged two-tone shading, thick outline, **no gradients**, transparent background |
| Full-screen overlay (`CanvasLayer`) | Paper grain, slight ink bleed, edge vignette |
| Global colour (`CanvasModulate`) | Time of day (dawn/day/night) — **the blood/vermilion tint stays out of it** |

Rationale: the rig rotates 15 pieces at runtime. If texture and light are baked into a piece, the light
direction becomes wrong when the limb rotates and every piece has to be lit individually — unaffordable in
a one-person production. With the texture coming from the screen, the assets stay clean and the woodblock
feel comes from a single place and for free. The same layer also produces the day-cycle variants for free.

### Why paper theatre

It turns the rig's weakness into a style. When a flat limb rotates mechanically, on a painted figure it
reads as "why is the drawing turning like that"; in paper cutout it reads as "a paper piece is turning".
The same motion becomes acceptable.

### The palette — seven roles

| Role | Use |
|---|---|
| Paper / ground | Warm off-white — the scene's base value |
| Ink / shadow | Pitch dark — outline and shadow mass |
| Stone / metal | Neutral grey |
| Indigo | **The player's team** |
| Ochre | **Enemies** |
| Earth / wood | Structures and furniture |
| Vermilion | **Blood and critical emphasis only** — used nowhere else |

The value gap is between the figure and the ground: the scene is light paper, the figure a dark mass.
Because the distinction is one of **value** rather than colour, it survives being scaled down.

### Armour tiers are distinguished by silhouette, not by colour

Distinguishing by colour is not possible: the palette has to tell the two teams apart at the same time. The
difference comes from **volume and shape**, and the silhouette grows markedly with each tier:

| Tier | Silhouette |
|---|---|
| Bare | Narrow, soft, draping cloth |
| Leather | Fitted to the body, sharp-edged |
| Wooden boards hung on cord | Flat plates hanging from the shoulder — clumsy, irregular, standing off the body |
| A piece of iron | A single plate; part of the body is metal, the rest cloth |
| Half iron | Body and shoulders in metal, arms/legs open |
| Full iron | Armour covering everything; broad shoulders, a horned kabuto, the silhouette nearly doubled |

> **A note on tone:** this list looks less at the court samurai than at the world of the **ramshackle
> rōnin** (boards hung on cord, a single piece of iron). That is deliberate: the dojo starts poor, and as
> the equipment gets richer the silhouette gets heavier. Visual progression becomes the direct counterpart
> of the economy.
>
> **The tier list is an example, not locked.** What is locked is the rule: the material vocabulary will be
> shared across all slots (so a mixed set looks like character, not accident) and the silhouette will grow
> visibly at every tier.

### Armour is worn slot by slot

Armour is not a single piece; it is worn and upgraded **per slot**: helmet · body · shoulder (right/left) ·
arm (right/left) · skirt/hip · shin (right/left).

- A blow lands on a region (see §7 → Hit region); **the damage and the limb-severing risk are determined by
  that region's armour**, not by the warrior's average
- The side (right/left) determines **where you were struck**, not what the penalty is: whichever arm is
  severed, the stat penalty is the same
- With a limited budget the decision of **which limb to protect** arises; this ties directly to the weapon
  proficiency in §4 — protecting the arm of a two-handed master is protecting a lifetime's work

> Reference: in Domina armour works exactly like this — helmet, body, shoulder guard, skirt and greave are
> separate pieces, and "each piece of armour absorbs damage when the wearer is struck in that region". With
> us the **limb-severing risk** is read from that piece too.

The production cost is not additional: §12 already says "a base body + equipment pieces hung on the bones",
and slot-by-slot armour is the natural consequence of that.

**Production:** no new body is drawn per tier. A single **base body** + **equipment pieces** hung on the
same bones (kabuto, shoulder guard, cuirass, skirt, arm/shin protection). Thus a tier = a combination of
pieces + palette; colour and material become the cheap axis, and only adding a new **shape** is expensive.
The piece-by-piece wearing that Open Decision #4-D wants comes free too.

The number of silhouette classes is kept limited — at 128 px what is distinguished is shape, not colour.
Within the same silhouette there can be as many colour/material variants as you like.

### Joint and severing rules

- The **shoulder pivot** stays under the *sode* (shoulder guard) drawn on the body
- The **hip pivot** stays under the *kusazuri* / hakama skirt
- **Severing happens only at the shoulder and the hip.** The elbow, knee, wrist and ankle **move but do not
  come off**: in the core `BodyPart` recognises only `Arm / Leg / Eye`, and there is no mechanical difference
  between severing at the wrist and severing at the arm — both render that arm unusable
- The hand and the foot **do not have to be separate drawings**; `RigPose` gives them no separate angle, they
  inherit their parent's rotation. If they are merged into the forearm and the shin, four drawings per tier
  are saved
- Every limb piece carries an **overlap margin** at its upper end; it is hidden beneath the parent piece
- The cut surface: **a flat dark outline + a flat vermilion disc**. No bone/anatomy detail — it disappears at
  128 px. What carries the severing is not the stain itself but **the silhouette of the missing chain**

### Art reference

Ukiyo-e woodblock print (the Total War: Shogun 2 interface, Muramasa), Trek to Yomi (contrast), Okami (paper
texture). Sumi-e was **eliminated**: a grey figure over a grey wash, the warrior does not separate from the
ground and four armour tiers do not read in monochrome.

---

## Idea Book (not decisions)

This is for ideas that have not been decided but should not be forgotten. None of them is work that has
entered the plan; it should not be confused with the Open Decisions table.

### Prosthetics and gear for maimed warriors

Disability is currently one-way: the warrior weakens and there is no way to compensate (§7 "Permanent
penalties"). If compensation is ever wanted, its shape would be a **prosthetic slot**: pieces such as a
tekagi (a claw for the one-armed), a wooden leg, or a helmet with a scope for someone who has lost an eye
partly give back the disability's multiplier. The valuable part is that it turns §7's "retire them or keep
using them" decision into **"do I invest in them"**: the maimed veteran becomes a character money is spent
on. A richer version would also load each piece with its own price (a tekagi gives strength back but cannot
block, and so on).

Not written for now: the measurable half of 4-D (weight, slots) is locked, while this means a new equipment
slot and a new measurement round.

---

## Open Decisions

> **State after the decision round (2026-09-07).** Some rows of the table below were reopened in the round
> or added as new rows. The round's own record and rationale are in `docs/COMPARISON-DOMINA.md` → `# 12` and
> `# 13`; the text there is a **historical record**, and what binds is this file.

| # | Topic | Note |
|---|---|---|
| ~~**13**~~ | ~~**Engine-free core — reopened**~~ | **Closed 2026-10-01 — option (c): the fight's resolution moves into the engine.** The user's call, taken at the moment this row named (build step 8 closed 2026-09-13), with the cost counted first in `docs/PLAN-ENGINE-RESOLUTION.md`, which is now the active plan rather than a shelved one. **What the engine is asked to carry:** Godot physics and collision for movement, projectiles and the weapon on the ground; the blow landing on the frame the animation connects; the arena, the weapons' motion and the rig authored in the editor as content; and the fight and its picture held in one structure instead of a core that computes and a scene that agrees. **What does not move:** the dojo layer (`Dojo/**`, `Campaign/**`, `Model/**`, `Honor/**`) stays engine-free; the contract stays `BattleSetup` in, `BattleResult` and the `BattleEvent` stream out, and those types stay in `Domina.Core`; randomness stays seeded, one `SeededRandom` a fight. **Determinism is narrowed, on purpose:** the same seed gives the same fight **on the same machine and the same build**; across machines or Godot versions it is not promised, and a journal replayed on another build warns rather than drifting silently. **Measurement does not end:** `Domina.Sim` is run inside a headless Godot (the "engine bed"), slower but sweepable, and the plan's first phase — the harness, its throughput and its determinism — is a **gate**: if it fails, the work stops and comes back with the numbers. **Order:** Open Decision #24 is answered on the old resolver first and a baseline of every locked number is taken on it, then the port begins; `Combat/Battle.cs` stays as the reference resolver until a later release deletes it. The record as it stood before the call, kept struck: ~~Item 9.1 of the decision round. The rule is in force for now (the resolver knows no engine, is seeded, produces an event stream) but the user has not made the decision. Three options are on the table: (a) it continues as is, (b) the decision stays in the core but position/distance/animation timing are left entirely to Godot, (c) resolution is moved into the engine. **(c) conflicts with the "measure as each system enters" decision** — no sim means no measurement. **The biggest open item of this round**; it determines both the architecture and the ROADMAP. **Leaning after the 2026-09-08 round: (a), with one rider** — real time lives in Godot while the core stays on a fixed tick, so the engine carries the pausing, the speed and the flow of the day without the resolver moving. Three grounds were written down: (1) "measure everything first, then move to (c)" is not a saving — every system has to be written into the engine-free core to be measurable at all, so (c) would be a second implementation of the same rules; (2) once the sim is gone a ported number cannot be shown to still hold — real-time float timing, frame order and collision order drift, and the drift is invisible without a rig; (3) balance is not a single pass — every new enemy kind or weapon reopens the numbers, and without a sim retuning is playtest only, which a 180-day permadeath run makes slow and noisy. What (c) would save is **already paid for**: position, distance, projectile flight and the weapon on the ground are written and tested (`Combat/ArenaPoint.cs`, `Projectile.cs`, `GroundWeapon.cs`); the core work left (classes, staff, morale, season) is bookkeeping, which an engine barely helps with. **Not locked** — the user deliberately left it open. The right moment to reconsider (c) is **after the build plan's step 8**, once every system is written and measured and the game can be played end to end, as a rewrite decision rather than an architecture decision taken now.~~ |
| ~~**14**~~ | ~~**Scarcity and a fourth resource**~~ | **Closed 2026-09-10 with build-order step 6.** Sake **is** the fourth stock, and it is the only one the day's bill never buys: it sits in the store until the player calls a **feast** (one measure per living warrior, +15 morale to the roster, then a 7-day wait). Scarcity works through morale rather than through a second hunger counter — a hungry day costs morale, and a dojo that cannot feast cannot buy its way out of a bad week. A daily sake drain was rejected: it would only have been a second food |
| ~~**15**~~ | ~~**A save backup must not be an undo gate**~~ | **Closed 2026-09-12.** The backup is rolled on every write (`dojo.json.bak`) and read in exactly one case: the current save **cannot be read at all**. It is never offered as a choice, there is no "go back to the previous day" anywhere in the game, and a save that loads with warnings is a save that loaded - merge-on-load has already done its work on it. When the fallback fires it **says so**, the same honesty merge-on-load owes. Deleting the save deletes the backup with it, so a new season cannot fall back into a dead one. A player who insists can copy a file on disk; that line is deliberate and it is outside the game. The fallback lives in the core (`DojoSaveFile.LoadWithBackup`) so it is tested, while the file handling stays in Godot |
| ~~16~~ | ~~The opponent pool~~ | **Closed (2026-09-10). The enemy is human; there are no monsters.** The story (`STORY.md`) makes every fight in a season part of one rival school's protection racket, and a creature encounter belongs neither to that racket nor to the 180-day clock — it would be filler. The change cost nothing mechanically: an enemy is only a stat block, so the five kinds kept their numbers and only their identities were rewritten (`Campaign/Bestiary.cs` → `Campaign/Adversaries.cs`, `YokaiKind` → `EnemyKind`; kappa → collector, kitsune → cutthroat, tengu → duelist, oni → kabukimono, jorōgumo → senior student). **Every measurement taken before the rename still holds.** §1 and §3 were rewritten with it |
| ~~17~~ | ~~Rival dojos and the village~~ | **Closed (2026-09-10)** — the full decision is in §10, "The rival school and the settlements". In short: 12 settlements with a three-state allegiance and a 0-2 warning level; the rival moves every 7 days on the **same tick** as the compulsory-fight rule, which stays (the move counter was briefly written as a replacement for it — void 2026-09-10); settlements never pay gold or stores on a schedule (one guaranteed item on the day it comes over, and a wider offer queue as the real return); the rival stores one number only (deniability) and his strength is derived from the settlements he holds; the opposite-pole model comes back **only on his axis** and the three-party system is untouched. Rejected with it: passive income, per-settlement traits, rival doctrines, a rescue loan. **The numbers are proposals awaiting measurement** |
| ~~**19**~~ | ~~**The catching implements are priced wrong**~~ | **Closed 2026-09-12 — one point of damage.** *(Superseded since: #19's later rounds took both to the katana's steel, 22 damage — `Model/Equipment.cs`, §4.)* The jitte and the sai went from **14 to 15**, and both halves of the item closed with it: in a duel the catching warrior is now level whichever he carries (jitte **77.07%** against katana **76.13%**, 40.000 fights a row), and against a two-handed enemy the **brake is back** — jitte **33.39%** against the same warrior's katana at **32.46%** and the classless control's **30.37%**. The armoured enemy stays the katana's (38.31% against 56.24%), which is where §7 already put it, and the hard zero holds: a classless jitte is still 42.20%. The curve is steep enough that the number had to be found rather than reasoned — at 14 the implement loses the duel by 4.7 points, at 16 it wins it by 5.7. **The original finding:**  Measured 2026-09-10, and **not** caused by the stun-drop rule: with that rule switched off and 100.000 fights (the 20.000-fight bed cannot resolve a margin this thin — its standard error is ±0.34 points), `jitte-heavy` takes **34.65%** against `katana-heavy`'s **34.38%**. The catch round had locked the opposite as a brake — "the catching implement is still the wrong choice against an enemy carrying a nodachi" — and block later thinned that margin to 0.24 points; it has now crossed zero. `CatchTwoHandedFactor` (0.75) therefore no longer holds anything back. Nothing was re-locked on the strength of one measurement: this is a Phase 9 item, and the lesson is that a margin under ~0.5 points cannot be defended on a 20.000-fight bed. **Widened 2026-09-10 (build-order step 4):** with the class layer in, the comparison can be made between two warriors of the **same** class, and the catching implement then loses everywhere — the torite wins 81.07% with a katana against 78.65% with a jitte in a duel, 63.63% against 35.59% in front of ō-yoroi, 36.65% against 34.67% versus a two-handed enemy. The cause is that a catch pays **per event**, so the weak 0.10 floor collects most of its value while the jitte pays 8 damage a strike for the frequency. The item is now "the catching implements are priced wrong", and it is answered with their damage/speed/disarm share, not with the class numbers  **Reopened 2026-09-17 by the rack's first campaign reading.** The gold price was closed with one point of damage on the battle bed; the season disagrees. With a counter that can finally arm a trained torite (#21), arming him is a **loss** — his last night falls 19.1% to 1.8% and the dojo's net per fight 35.7 to 20.6, and the same collapse happens when the weapon is given away for 9 gold, so it is the implement and not its price. The item is therefore not the shelf price but the **combat** numbers: the jitte's and the sai's damage, speed and disarm share, and the dose that stands beside them. Phase 9. **Measured 2026-09-19, and the first finding is that the 2026-09-12 record above is stale by 21 points:** on today's build the same duel reads katana **72.14%**, jitte **55.17%** (40.000 fights). The knockout battery names the cause — the **catch's own stamina price**. With `--catch-stamina 0` the jitte beats the katana 77.72% to 72.02%, and with stamina never scarce (`--stamina-regen 100`) it beats it 79.89% to 73.39%; at the locked 16 it reads 55.13%. Cheaper *attacks* make it worse (attack stamina 8 → jitte 44.18%), because that saving is spent by the enemy too. **The proposal, not locked:** implement damage **15 → 18** (duel parity at 73.65%, and ahead of the katana against a two-handed enemy, 28.19% to 23.26%) and `CatchStaminaCost` **16 → 8**. The season still refuses it — 800 dojos × 180 days reads 10.5-12.2% of last nights won against a control's 19.1-20.2% — because the night is five sudden-death bouts against armoured enemies and armour subtracts a **flat** amount (`Battle.cs:1653`), which punishes a low-damage implement superlinearly; only damage 22, the katana's own, closes the season (20.4%), and that ends the trade. The gap left is therefore a **policy** question, not a number: `--arm-fit class` arms a man for the whole season including the night he is worst at, and the next measurement is a situational arm policy. The dokushi's failure is separate and is about **time**: the poisoned knife wins its duels (83.30% / 71.56% armoured) and still collapses the season, because the dose lengthens the fight — deaths per warrior-fight 3.9% → 4.5% and only 6.0 men reach the last night instead of 8.9. Knobs now exist for all of it: `--implement-damage`, `--implement-cycle`, `--blade-damage`, `--dose`. Details in `docs/PROGRESS.md` → 2026-09-19. **Closed 2026-09-19 — the trade is gone, at the user's call.** The implements take the katana's steel: **jitte 22/1.10, sai 22/1.15** (they were 15/1.00 and 15/1.05). What the grip costs is now **gold and a class**, not damage — the rack asks 240 and 249 for them against the katana's 160. The cycle is the katana's on purpose: at 22/1.00 an *untrained* hand with a jitte beat a katana (76.58% against 72.02%) and the implement would have been the best weapon in the game for everybody; at 1.10 the untrained hand is level (72.62%) and the class is what the grip is worth. A trained torite reads **83.40%** in the duel and **40.62%** against a two-handed enemy, against the katana's 72.02% and 23.26%, and over a season the armed dojo takes **17.5 / 19.8 / 18.2%** of last nights against a control's 19.1 / 20.2 / 19.2% — the purchase is no longer a punishment. **Still open beside it**: the dokushi's knife (its failure is time, not damage) and `CatchStaminaCost` 16, which is what made the old trade unpayable and is left alone now that the damage answer is in. **Both closed:** the knife in #23, the catch cost at **8** on 2026-12-24 (§5). |
| ~~**20**~~ | ~~**The temple's stall, after the two dead charms were given jobs**~~ | **Closed 2026-09-13 — the answer is a fair exchange rate, not one shelf price.** Opened 2026-09-12: will and stamina had been given jobs and had stopped being worse than wearing nothing, but neither paid for its 120 gold. Measured charm by charm on 2026-09-13 (six seeds × 1600 dojos, each seed against its own charmless control), the question turned out to be larger than those two: at 120 gold **steady hand is worse than wearing nothing** and at 40 gold **iron gate is a landslide**, so a single price is wrong at both ends. Each charm is now priced at the rung where it is clearly worth buying and never the only answer — **iron gate 120, swift foot 80, steady hand 40, long breath 40, quiet mind 30**, giving +3.4 / +3.8 / +3.7 / +3.7 / +2.8 points of last nights won against a charmless dojo's 13.7%. This **supersedes** the equal-price rule of §10: that rule assumed the points could do all the ranking, and three of the five stats cannot convert a bigger blessing at all (accuracy saturates, Will is clamped, the stamina pool outlives the fight). The design's own intent — five answers to five weaknesses, the man deciding which — needs prices proportional to strength, because at one price the strongest charm is the right answer for every man. Full table in §10 |
| ~~**21**~~ | ~~**The dojo cannot buy a melee weapon**~~ | **Closed 2026-09-17 — the counter was built, and the first measurement on it says the premise was wrong.** The dojo can now arm a man: `Quartermaster.EquipWeapon` sells any weapon on the rack (`EquipmentCatalogue.Rack` — everything but the fists) and **the rack hangs on the man's own page**, the roster's detail column, beside his charms and under his path. That is a fourth way out, taken over the three the row opened with: the reference game sells the gladiator his weapon from the gladiator panel (`docs/REFERENCE-DOMINA-UI.md` §3, the PRIMARY slot), and arming a man is a decision about the man rather than about his kit — the armoury counter stays what it is, six regions and their wear. The price is read off the weapon's **output rate** (damage ÷ attack cycle × `WeaponGoldPerDamageRate` 8), with a share for the grip that catches and another for the dose (§11); the mastery does not travel, so changing weapon costs a veteran what he built on the old one and gives it back untouched if he buys that weapon again. **What the measurement then said:** arming the two melee classes with their own implements is a **loss at every price**. Six seeds × 1600 dojos × 180 days, paired per seed, on the documented rich bed with `--train-classes on`, the policy rearming every taught hand against a control that rearms nobody — the torite's last night falls **19.1% → 1.8%**, dojos closed **28.8 → 34.2%**, net per fight **35.7 → 20.6**; the dokushi's night **19.1% → 3.7%**, closed **28.9 → 32.4%**, net **35.6 → 21.1**. **Price is not the cause:** at `--weapon-gold 0.01` — about **9 gold** for the whole season instead of ~780 — the collapse is the same (torite 0.8 / 1.2 / 2.1%, dokushi 3.4 / 3.1 / 3.8%). So the class layer's campaign weakness was never the missing counter; it is the implements' own combat numbers, which is **#19 widened** (a torite fights better with a katana than with a jitte at equal mastery, measured 2026-09-12). This row closes and hands its remainder there: the jitte's and the sai's damage/speed/disarm share, and the dose's, are Phase 9 work. `WeaponGoldPerDamageRate` therefore stands as a **proposal, not a locked number** — a price cannot be swept for a purchase nobody should make yet |
| ~~**22**~~ | ~~**The pull-out order in a played season**~~ | **Closed 2026-09-19 — `--play` takes the order at its word.** Opened 2026-09-17 by six hand-played seasons: five of the six players reported `pull:` as broken. They were reading the behaviour correctly — the order was the core's `RetreatWhenLosing`, which fires only when the party is **both** under its health share **and** outnumbered on the field (`Combat/IRetreatPolicy.cs`), so a party of four against one or two enemies could not trip it until three of them were down, and a lone man never could. It was first closed the same day by stating the rule instead of changing it; the user reversed that on 2026-09-19. **`pull:0.5` in a played season is now `RetreatBelowHealth`: pull out when the party is under that share of health, whatever the count on the field.** The **batch bed keeps `RetreatWhenLosing`**, and for the reason it was written: an order watching health alone abandons more than 80% of 3v3 fights, and the victory rate then measures the policy rather than the balance. **Not carried into the game**: the arena's own key (`Battle.CommandRetreat`) is unconditional and immediate, and stays that way — the harness's order is a stand-in for a hand that is not there, not a copy of the key |
| ~~**23**~~ | ~~**The dokushi's knife, and the sickness proposed for it**~~ | **Closed 2026-09-21 — a move, and a little of a medicine beside it.** `PoisonBackstepSeconds` **1.0**, `PoisonBackstepHeadroom` **1.0** and `PoisonAccuracyPenaltyAtMaxDose` **0.15**; Evasion and the slow stay at **0**, measured rather than skipped (Evasion moves the duel 0.14 points, the slow measures *negative* against armour, 71.56 → 70.49%). **The move waits on the dose cap, not on a clock** — the user's correction, and the rule the row closed on: a poisoner steps out of reach only while his *own target* is carrying so much poison that the next strike's dose would be thrown away, and he goes looking for an opening the moment a fresh dose would land. The seconds are only a ceiling on the wait. Reading the nearest body instead of his own target was the bug in the first version: on a crowded field the nearest man is usually a teammate's fight, and he would walk away from a fresh man he could have poisoned. On the locked build the poisoned knife reads **87.87%** in the duel, **81.55%** against an armoured enemy — the best armoured reading of any setting measured — and **77.79%** unclassed, with the steel untouched (tantō 26.13%). In the season the armed dokushi reads **16.57%** of last nights against a 16.20% control, **+0.4**, which is the armed torite's own band (+0.6, re-measured on the same three seeds); standing still cost 2.3. The sickness fell from 0.25 to 0.15 when the rule changed, because the better move carries more of the weight: at the locked ceiling the season reads 15.77% with no sickness at all, 16.57% at 0.15, 17.13% at 0.25 — and the last of those puts the knife clear of the torite, which ends the trade. **The charge was measured first and is not the answer**: silencing the dokushi's charge (`PoisonChargeAppetite`, `--class-charge`, left at 1.0) lifts the duel to 89.55% and the whole season line by 2.7 points but lifts the *unarmed* dokushi by exactly as much, so the knife's cost stayed 2.2. It leaves a finding for a round of its own: for the dojo's own men the charge wins duels and loses seasons. **Left open beside the close, both Phase 9:** the step wants a different length by enemy (0.2 s in the open, 1.2 s in front of ō-yoroi) and today it is one number, and a poisoned *thrown* weapon does not trigger it because the gate reads the melee weapon. Details in `docs/PROGRESS.md` → 2026-09-21. **The original row:** Opened 2026-09-20, split off #19's close. The poisoned knife wins its fights (duel **83.10%**, against an armoured enemy **71.95%**, against the katana's 72.02 / 26.01) and still costs the season, because the fight it wins is **long** and a long fight is paid for in the blood of the man who wins it. **First finding: most of the old collapse was a bug, not the knife.** The rack compared weapon names and the forge renames what it reworks, so an armed dojo rebought and reforged the implement every day — about a thousand gold a season and a mastery that never settled (`docs/PROGRESS.md` → 2026-09-20). Fixed with `Weapon.SameKind`. Re-measured, 6 seeds × 1600 dojos: the armed dokushi reads **14.17%** of last nights against a control's **15.60%** — 1.4 points, not the 3.7-against-19.1 of 2026-09-17. **What the lever is not:** the dose (doubling it buys 0.6 points, the cap eats the rest) and the blade's steel (7 → 15 buys 4.7 points but ends the trade the knife is built on). **What it is:** *when* the dose is paid. The same total in half the window (tick 1.0 → 0.5 s, lifetime 6 → 3 s) reads **15.90%**, level with the sword, while the control that keeps the throughput and only splits the ticks moves nothing (14.17%). **The user's answer, and the one this row is really about: the dose is a sickness.** Nausea and a swimming head rather than more damage — three shares scaled by how far the dose has gone (`PoisonAccuracyPenaltyAtMaxDose`, `PoisonEvasionPenaltyAtMaxDose`, `PoisonSlowAtMaxDose`, `--sick-accuracy` / `--sick-evasion` / `--sick-slow`), which do not shorten the fight but make its length **harmless**: the poisoned enemy strikes worse while he dies. Measured: Accuracy 0.5 alone **15.83%** (duel 88.03%, armoured 75.93%), the three together at 0.2 / 0.3 / 0.15 **15.73%** (87.77 / 72.45), both level with the sword; Evasion alone does nothing and slowing alone is negative against armour. The sickness lifts the **unclassed** dose too (74.56 → 78.90%), so the class gap stays the thin ~8 points §4 flagged, while the 3 s window widens it to 15.0. **The three choices left to the user:** (a) the sickness alone at 0.2 / 0.3 / 0.15, (b) Accuracy 0.5 alone, (c) half the sickness plus the 3 s window — wide class gap, 1.1 points ahead of the sword, the band the armed torite sits in (+0.5). At the time of writing the three shares still defaulted to **0**. **A fourth answer, measured 2026-09-21, and it is a move rather than a medicine: hit and run.** `CombatState.Backstep` — once the dose is in, the poisoner walks out of the enemy's reach and waits there; he does not strike while he walks and the step ends when the dose does (`PoisonBackstepSeconds`, **0** by default, `--backstep`). On the duel bed it is worth 11 points in the open (83.30 → 94.98% at 0.2 s) and 14 in front of ō-yoroi (71.56 → 86.16% at 1.2 s), and the two beds want opposite lengths because armour decides whether the blade is still doing work. In the season, at 1.5 s, the armed dokushi reads **15.77%** of last nights against the nobody-armed control's 16.20% — **0.4 points, inside the bed's noise**, where standing still costs 2.3. It reaches only the man carrying the dose: with `--arm-fit none` the season is identical seed by seed with the move on and off. **The charge was measured first and is not an answer** — silencing the dokushi's charge (`PoisonChargeAppetite`, `--class-charge`) lifts the duel to 89.55% and the whole season line by 2.7 points, but lifts the unarmed dokushi by exactly as much, so the knife's cost stays 2.2. It leaves a finding for a round of its own: for the dojo's own men the charge wins duels and loses seasons. The four the call was made from: (a) the sickness at 0.2 / 0.3 / 0.15, (b) Accuracy 0.5 alone, (c) half the sickness plus the 3 s window, (d) the backstep at ~1.5 s — **and the answer was (d) with a quarter of (b)**, which is the close at the head of this row. |
| ~~**24**~~ | ~~**The charge was locked on a bed that cannot see what it costs**~~ | **Closed 2026-10-01 — the ceiling, at the user's call: `ChargeChanceAtMaxAggression` 1.00 → 0.50.** Re-measured on the rich bed written out in `docs/PROGRESS.md` (2026-10-01), six seeds paired: silencing the dojo's own charge is worth **+22.3** points of last night (19.5% → 41.8%), the enemy's +1.6; armed, every class reads the same (+24.4 torite, +26.0 dokushi, +23.9 kyūdō), so it was never a class question. §11's five numbers were swept on the season and one rule reads off all of them — whatever makes the charge more violent burns the side that keeps its wounds (speed 2.5 −8.4, arrival damage 0.9 −8.8, counter 0.9 −2.6). Four answers were put to the user — the ceiling, a softer charge, a stance the player sets (which measured no upside to charging, so "hold" would have been a dominant answer), or a lower appetite for the dojo alone — and the ceiling was chosen: **+9.6 points** (19.5% → 29.1%), dojos closed 28.9% → 24.0%, the charge itself untouched. **The easier season is kept** (the user's call, the same day): the difficulty table, tuned under the old ceiling, is not re-read. The record as it was opened, kept struck: ~~**Opened 2026-09-21**, out of #23's close, and it is the largest single number this project has measured. Every charge figure in §11 — the appetite curve, the windup, the speed, the arrival damage, the counter — was locked on a 20.000-fight duel bed, which asks one question (did he win) and closes the books when the fight ends. The season asks a different one: *with what left*. `PlayerChargeAppetite` / `EnemyChargeAppetite` (`--player-charge` / `--enemy-charge`, both **1.0**, nothing changed yet) were written to separate the two, because `--charge-chance` moves both sides at once and therefore measures a different fight rather than a different policy. On the documented rich bed, 3 seeds × 1600 dojos × 180 days, sweeping **only the dojo's own side**: last nights won **15.97% → 19.40 → 26.07 → 33.63 → 44.13%** at appetites 1.0 / 0.75 / 0.5 / 0.25 / 0, dojos closed **31.0 → 16.2%**, deaths per warrior-fight **4.67 → 3.03%**, net per fight **41.0 → 63.3**. Monotone, every seed, no knee. **The same duel bed sees almost none of it:** with the player's charge alone silenced, 3v3 moves −0.15 points, katana-armored −0.67, and the tantō and the poisoned knife actually *gain* (26.13 → 30.34%, 87.87 → 92.95%). **The asymmetry is the finding.** Silencing the *enemy's* charge instead is worth only +2.9 points of last night (15.97 → 18.83%), an order less than silencing the player's own; with both sides silenced the season reads **61.67%** of last nights and 1.93% deaths. So the charge is a loss for whoever throws it, and it costs the dojo far more because the dojo's men are the ones who carry the injury into the next day — the enemy is rebuilt free every fight, which is exactly the cost a duel bed cannot price. **What is not being claimed:** that the charge should go. It is a real decision with a real payoff inside one fight, chat watches it, and §11's numbers were not wrong about the fight they measured. What is claimed is that the appetite curve (0.35-1.00, read off Aggression) was calibrated without its season price, and that price is ~28 points of last night. **The round owed:** re-measure §11's five numbers on the campaign bed, decide whether the cost belongs in the curve, in the windup's exposure, or in an AI policy the player can set; and give the other classes the sweep the dokushi got. Phase 9, and it should come before any further class balance — the classes are being tuned inside a behaviour that costs more than any of them. Details in `docs/PROGRESS.md` → 2026-09-21.~~ |
| ~~**25**~~ | ~~**The engine's ground is a different rule, and the rule moves the season**~~ | **Closed 2026-10-02 — (a): real collision stays, and the season is re-tuned on it.** The user's call. A body stops where it meets another and slides along it, on the engine and off it: the rule is written engine-free in the core (`Combat/SlideArenaSpace.cs`) and is the fight's default ground everywhere — the watched arena, the unwatched fights, the sim — so the core bed measures what the engine plays at the core's speed. The old push-out (`KinematicArenaSpace`) stays as a measuring switch (`CombatTuning.Ground`, `--ground kinematic`), the way the target profiles' and the class appetites' switches do. **Every campaign figure in §10 and §11 was read on the old rule** and is re-measured on the new one; the numbers that moved are re-decided, the difficulty table and the last night's bouts first. **Re-tuned the same day: `PowerPerDay` 0.011 → 0.0092** (the user's call, over adding ×0.97 on the night's power): the rich master bed is back on its death rate (3.65% against 3.60) and inside a point of its night (28.0% against 29.1); the tiers' multipliers stand (§10); the rich bed's net per fight does not come back (38.6 against 41.9). The engine's ground reads inside the new baseline's noise, so Phase B's movement passes (`docs/baselines/2026-10-slide/`, `docs/engine-bed/2026-10-phase-b-parity/`). The record as it was opened, kept struck: ~~Opened 2026-10-02 by Phase B's parity reading (`docs/engine-bed/2026-10-phase-b-parity/`), and it is #13's first real price. The fight's movement on Godot's physics server is deterministic and gives the sim's baseline back wherever the rule does not matter — but a real body **stops** where it meets another and keeps only the sideways part of its step, where the engine-free kinematics let a man walk his whole step and then pushed him back out, so men flowed round each other. Two equal sides do not notice (every 3v3 scenario inside noise, every 1v1 identical fight for fight); the side with more men loses part of its numbers (the ambush's lone veteran dies in 28.1% of fights instead of 33.2%), and in the campaign that is the dojo. **All 36 campaign figures fall outside noise, the same way:** last nights won −3 to −9 points (rich master 29.1% → 20.3%, plain master 24.0% → 20.5%), deaths per warrior-fight +0.4 to +0.9, net per fight −3 to −7, dojos closed +1.6 to +4.3. The rule written engine-free reproduces the engine within 0.13 points of last night, so the cost is the rule's, not the engine's. A campaign seed also costs five times the core's on the engine (76.5 s against 15.4 s). **The choice:** (a) **keep real collision** and re-measure and re-decide the campaign's numbers on it — the difficulty table and the last night's bouts first — on the engine-free copy of the rule, at the core's speed; or (b) **keep the old rule**: the movement stays on `KinematicArenaSpace`, parity holds by construction, and the physics server takes the fight's other pieces (reach, projectiles, walls) but not the bodies' collision — part of #13's first goal given up. **Nothing is changed yet:** the fight's default ground is still the kinematics, and the engine's ground runs only on the bed~~ |
| **18** | **Numbers that arrived with the round** | ~~the weapon-drop chance from stunning~~ (**locked 0.15 on 2026-09-10**, §7); ~~the `class × implement` multipliers~~ (**locked 2026-09-10**, §4: catch floor 0.10, classless dose 0.6, classless throw 0.85) and the rest, still awaiting measurement: the weapon mastery bonus, ~~the reward band 0.75-1.25~~ (**closed 2026-12-23**: the fee is multiplied by it since the crowd was wired in, and 0.75-1.25 is the core's default), ~~staff wages~~ (**locked 2026-09-10**: 6/day for a branch post, 4 for a situational one), ~~facility construction times~~ (**locked**: 6/10/14 by tier), ~~class facility prices~~ (**locked**: 450 gold, 12 days), ~~the frequency of classed candidates in the market~~ (**measured 2026-09-12 against a policy that does train classes** — `--train-classes on`: at 0 / 0.05 / 0.25 the night is won by 9.8 / 11.8 / 12.2% and 29.2 / 26.5 / 25.5% of dojos close, so the shortcut is real and saturates at **0.05**; the row above was stale, not open), the reward multiplier of a surrender-forbidden contract, ~~the honour penalty for a missed mandatory fight~~ (**locked 2026-09-10**: 5 per living warrior, 1 grace week, charged only on a week the dojo had men standing for 4 days; §10) |
| ~~1~~ | ~~Party size~~ | **Locked (2026-08-29).** The upper bound is **4**, the number is the player's decision; encounters such as duels/raids can impose an exact number (§10). The core already supports N warriors. **Follow-up work:** a four-warrior arena will cause camera and readability problems in 2.2 |
| ~~2~~ | ~~Expedition/map structure~~ | **Closed (2026-08-29).** An expedition is one room/one fight; **one encounter offer** per day, take it or leave it; no map screen. **No boss structure is being built** — difficulty rises on a single curve (§10). **Footnote (2026-09-10):** the settlement board of §10 does not reopen this. It is a **picture, not a screen you act on** — no travel, no routing, no fight started from it; contracts still arrive in the offer queue and the board only reads back what the season has done |
| ~~3~~ | ~~Adversary behaviour~~ | **Closed 2026-09-13.** The behaviour is `Combat/TargetProfile.cs`: five multipliers over the target-selection weights of §4 — the road to be walked, the wounded man, the bare region, the teammate already on that target, and the cost of turning away. No kind has a code path of its own; a kind is numbers plus an appetite, and `TargetProfile.Default` (all ones) is the behaviour every figure measured before this existed was measured on. The six: **collector** halves the crowd penalty (he collects in numbers), **cutthroat** weighs a wound 1.8 and a bare region 1.5 and holds no loyalty to his fight (stickiness 0.6), **duelist** wants his own opponent (crowd 1.8, stickiness 1.6, wound 0.4 — the trial is the point, not the kill), **kabukimono** counts the road double (distance 2.0: a man at Speed 28 carrying a tetsubo spends a fight walking), **senior student** is taught to pick (distance 0.8 on the yari's reach, bare region 1.4), **Kurogane** takes the opening (wound 1.5, bare region 1.6). The dojo's own men carry no profile on purpose — the player directs his side, and a hired man who chose his opponent by temperament would be reading the field against him. **Measured at zero, deliberately kept:** six seeds × 1600 dojos × 180 days, profiles on against off, paired per seed — last nights won +0.07 ±0.84, dojos closed −0.17 ±1.14, net −0.07 ±0.41, deaths per warrior-fight +0.03 ±0.05, fight victory +0.00 ±0.06. It moves nothing a season can feel, which is what a character trait should cost; the fights themselves do come out differently (a test sweeps twelve seeds to prove the appetite reaches the field). The lever is now in place if a kind ever has to become a threat rather than a manner |
| 4-A | Equipment — melee weapons | **Locked.** They fit the existing `Weapon` model (a factory + a balance number): wakizashi, tantō, naginata, kanabō, kama, bō/jō, ono, tekagi. The grip lines are in §4 |
| 4-B | Equipment — those requiring new rules | **Stunning locked (2026-09-02)** — the rule and the numbers are in §7; the blunt class now has its payoff (where cutting was 91.57% and blunt 88.68%, both are now ~92%). **Blade catching locked (2026-09-03)** — the jitte/sai now fill the gap the shield left: base chance 0.24, lock 0.6 s, ×0.75 against a two-handed weapon; all three options are best at something (the katana at victory, 73.09%, the sai at limb protection, 0.45%). **Poison locked (2026-09-03)** — the dose goes around armour: 2.5 per tick, tick 1.0 s, lifetime 6.0 s, maximum dose 3.0; the poisoned tantō is level with the katana in an open fight (72.19% against 73.09%) and ahead in front of an armoured enemy (77.19% against 68.62%). Poison neither severs limbs nor stuns, and does not stop for someone pulling out. **Dropping a weapon locked (2026-09-03)** — armour's answer: base chance 0.05 on a blow landing on armour, 0.05 on a caught weapon, tendency to leave the hand 1.0 cutting / 0.6 piercing / 0.2 blunt. The weapon does not break, it is thrown 250 units behind the opponent; anyone with an empty hand (the one who dropped it, a teammate, an enemy) can pick it up, and anyone with a weapon in hand neither picks up nor looks. In front of an enemy in ō-yoroi the trade turns (nodachi 87.53%, tetsubo 89.20%); pick-up is 7.3% one-on-one and 40.4% in 3v3. **The item is closed** — the rule and numbers are in §7. **No shields:** a hand-carried shield was not common in Japanese warfare (the *tate* is a fixed pavise planted in the ground); the same mechanical need is met by the jitte/sai |
| 4-C | ~~Equipment — those requiring space/projectiles~~ | **Closed (2026-08-14).** The core gained projectiles: a `ThrownWeapon` is carried in a separate slot, the throw spends time in the air, and during the flight the target can flee/die/leave the field. The yumi and the fukiya come by the same route — only the range/speed/ammunition numbers differ. Makibishi is still open: that is a consumable, not a projectile |
| ~~4-D~~ | ~~Equipment — armour and the maimed warrior~~ | **Armour wear added (2026-09-03):** a piece wears by as much damage as it stops, falls apart on the spot when its pool runs out, and is **gone permanently**; wear accumulates on the warrior and is not used up in a single fight (ō-yoroi ~15 fights, keikogi ~7). The rule and numbers are in §7. **Locked (2026-09-02).** Armour comes in three tiers (keikogi / dō-maru / ō-yoroi) carried in **six slots**: head, body, sword arm, off arm, right leg, left leg. A kit has a **weight** and lengthens the attack cycle (`ArmorAttackSlowdownAtFullWeight` 0.75, full ō-yoroi = 16) — the table in §7. The maimed warrior's penalties were sided: sword arm ×0.65, off arm ×0.85, each leg ×0.55 evasion / ×0.60 speed. **Equipment specific to the maimed (prosthetics) was not written** — it stands in the "Idea Book" as an idea, not an open decision |
| ~~5~~ | ~~Economy numbers~~ | **Locked (2026-09-04).** A single currency, gold; prices and daily consumption are tabulated in §11. Victory reward 0.45 per enemy health, armour 1.50/durability, repair 0.90/wear, medicine 12, a warrior 150, starting capital 600. Measured over 1000 dojos × 60 days (the `patrol` scenario): net 31.3 gold per fight, 33.8% idle days, 1.2% of dojos closing. **The constraint the measurement revealed:** the binding resource is not gold but the roster — once encounter difficulty goes above 20% deaths per warrior-fight, no price keeps the dojo standing. **Random events were also added (2026-09-04):** 15% per day, five types, all subtractive; the measurement is in §11 (~a fifth of the buffer). **Long-horizon correction (2026-09-04):** the net calculation was not counting replacement — corrected, the net on the same bed is not 31.3 but **18.5**; the curve's ceiling was pulled to **2.2** and a **risk premium** (0.25, past 100 health) was added to the reward, measurement in §11 "The long horizon". **Still open:** optional risky matches (§11) |
| ~~6~~ | ~~Visual style~~ | **Locked 2026-08-13 — see §12** |
| 7 | The game's name | Not yet ("Domina" is only the folder name — not the final name) |
| ~~2b~~ | ~~The end of the campaign~~ | **Closed (2026-09-07).** A fixed 180-day countdown, a mandatory fight every 7 days (penalised in honour), a 3-bounty gate, a 5-round final tournament, losing the final = game over. The rule and rationale are in §10 |
| ~~2c~~ | ~~Are there classes~~ | **Closed (2026-09-07).** The class system is in and stands side by side with the Path; classes are unlocked by facilities, and the special mechanics work as a `class × implement` product (§4) |
| ~~12~~ | ~~Is block a separate state~~ | **Locked (2026-09-03).** A separate state: `CombatState.Blocking`. The decision comes from the Defence stat (`Defence ÷ 100 × 0.45`), the condition is reading the incoming blow, the duration is 0.8 s, and what it holds is 70% of the damage × the weapon's block quality. A blocked blow does not sever a limb, and 75% of blunt concussion gets through. Measured: victory 71.21% → 72.39%, limb loss 5.19% → 4.96%. The rule and numbers are in §5. **The rule has no brake of its own** — as `MaxBlockChance` grows the gain is one-way; the brake is the stat competing in the dojo, and the number is Phase 9's job |
| ~~8~~ | ~~Honour threshold numbers~~ | **Measured and locked 2026-09-12** (400 dojos x 180 days, documented policy). **Seppuku threshold 30**: swept 20 / 30 / 40 -> dojos closed 22.0 / 26.2 / **36.5%**; above 30 the tribunal starts eating rosters a season would otherwise carry. **Honour decay 0.5 a day**: swept 0 / 0.5 / 1.5 -> closed 36.5 / 26.2 / 19.5% and dojos crossing the threshold 46.0 / 21.2 / 3.0% - at 0 a bad week never heals, at 1.5 honour stops meaning anything. **Retreat penalty 8**: it measures as nothing against a policy that rarely pulls out, so it was swept against one that flees at 60% health - 0 / 8 / 20 -> closed 43.2 / 55.2 / 67.5%, first seppuku on day 34 / 9 / 5. A bug was found doing it: the **aftermath built its own honour engine on the defaults**, so the dojo's honour numbers reached the tribunal and not the fight, and every earlier sweep of these two moved nothing. One engine now. Playtest can still move all three; what they are not any more is guesses. **Read again 2026-12-25 on the engine's fight, all three unchanged:** threshold 20 / 30 / 40 -> closed 21.2 / 23.7 / 34.4%; decay 0 / 0.5 / 1.5 -> closed 33.1 / 23.7 / 20.5%, crossing 37.8 / 16.3 / 3.8%; retreat penalty 0 / 8 / 20 -> closed 72.8 / 82.0 / 90.9%, first seppuku on day 25 / 9 / 5. The last row is higher because a stranded dojo closes now (No. 27); without that rule 8 reads 52.9% (`engine-bed/2026-12-phase-e-reread/`). **Original note:**  The decay rate, the effect coefficient of targeted commands — through playtest. **The honour price of fleeing is here too** (`RetreatHonorPenalty`, §5): the rule is locked, the number is not. **The seppuku threshold was set provisionally (2026-09-04):** **30** out of 100, a pardon at **45** (§6). The user's decision — not locked, to be played with in playtest |
| ~~9~~ | ~~Partial reward on escape~~ | **Dropped (2026-08-29).** If an expedition is a single fight there is no such thing as loot collected in earlier rooms; pulling out erases that fight's reward, and that is all (§10) |
| ~~10~~ | ~~The up-front price of an expedition~~ | **Closed (2026-08-29).** Entering costs **a day** (even if you flee), and the enemy roster is **partly** visible — only a threat marker (§10) |
| ~~11~~ | ~~Charge numbers~~ | **Locked (2026-09-02)** — the table is in §4. *(Superseded since: the figures that follow are the ones locked that day; later measurement moved them, and §4 and `Combat/CombatTuning.cs` hold today's.)* Distance 320, probability 0.40, wind-up 0.75 s, speed 1.6, damage 1.5. During the measurement a **wind-up phase was added**: the charge's price was only written down, and because the run took 0.6 s it was never measured. Also added during the measurement were the **re-ignition** and **stats + crowd** rules; the charge is no longer an opening move and the decision comes out of the warrior's identity. **Follow-up work:** in the adversary behaviour decision (#3), "who it charges" can be used as a character trait — an enemy that charges recklessly pays the price of defencelessness |
