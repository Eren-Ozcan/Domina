# Domina: Vision
Last updated: 2026-12-06 · Status: approved (2026-12-06) · Working title; the final name is open (GDD.md:3426)

## One sentence
You are the sensei of a small dojo in early Edo: you train warriors, send them out, and can only watch their fully automatic fights, with one choice left: pull them out. Over 180 days you must earn three proven works to stand in a contest that decides the province's sword-instructor post. (inferred, from README.md:6-9, STORY.md:15-30)

## Pillars (priority order; the higher one wins a conflict)
1. **Every loss is yours.** Warriors are people, not property: they die for good, come back maimed, and you answer for it. A student is not property (GDD.md:55-56). `[flexible]` (inferred; permadeath itself is firm below)
2. **Authority without a hand on the sword.** You prepare, choose and decide; you never steer the fight. The one lever is the pull-out, and its cost is stated first. `[flexible]` (README.md:6-9, GDD.md:716-738; pillar framing inferred)
3. **A cold, ticking climb.** The 180-day clock, the weekly rival move and the final night are played cold, with no swelling music and no admiring camera. `[test]` (STORY.md:302-303, GDD.md:1699; inferred as a pillar)
4. **The crowd has a say.** Chat names warriors, judges fights and votes on seppuku; with no stream an AI crowd runs the same systems. `[flexible]` (README.md:11-14, ROADMAP.md:584-593)
5. **Everything readable, like paper under a lit night.** Who is winning stays readable; dark Edo woodblock x layered paper theatre; blood is the only vermilion. `[test]` (UI-PAPER-THEATRE.md:10,26, GDD.md:3265,3299; priority inferred)

## The finished game (1.0)
- Platform Steam, Windows first, Godot 4 / C#. `[firm]` (GDD.md:64-66)
- One term: 180 days, 3 bounties gate a 5-bout final, losing the final ends the game. `[firm]` (GDD.md:3427 #2b, 1786-1800)
- Combat fully automatic; one team-wide pull-out key; permanent death with limb loss. `[firm]` (GDD.md:716-738, README.md:6-9)
- Human opponents only, 12 settlements, rival school moves every 7 days. `[firm]` (GDD.md:101-106, 2226, 3407)
- Look: 2D cutout, runtime skeleton, dark Edo woodblock style. `[firm]` (GDD.md:71-87, 3425 "Locked 2026-08-13")
- Twitch and Kick chat adapters plus an AI crowd; Kick is not a release blocker. `[flexible]` (ROADMAP.md:579-580)
- Steam integration (achievements, cloud saves), TR/EN localisation, real art, gore filter, sound. `[flexible]` (ROADMAP.md:597-622)
- Early Access or full release. `[test]` (ROADMAP.md:635, undecided)

## Never
- No monsters or yokai; no boss structure (GDD.md:101-106, 2504-2510)
- No selling or killing warriors, no patronage (GDD.md:55-56, 2156-2181)
- No driving a fight by hand, no mash QTE (GDD.md:47, 716-717)
- No betting, real-money or shared economy (GDD.md:1637-1639)
- No retry or lowered difficulty after losing; no rescue ending; not a good-vs-evil or war story (STORY.md:318-321, 367-373)
- No settings switches that do nothing; no floating tooltip cards (UI-PAPER-THEATRE.md:59-79)

## Open questions
- Early Access or full release; monetization model (user)
- Final game name, chosen before the Steam page goes up (user)
- Session length: SecondsPerDay=60 is not measured (data)
- Honour thresholds, event rate, economy, round numbers (data, Phase 9)
- Does the province have a face; what the post means if you win; can the brother be spared (STORY.md:383-396) (user)

## Change log
- 2026-12-06: first draft extracted from README, GDD, ROADMAP, STORY; pillars inferred, awaiting user approval.
- 2026-12-06: approved by the user in one batch, with the recommended answers to the open questions.
