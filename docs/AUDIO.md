# Sound

Decided 2026-12-24 (the user's call): CC0 recordings for now, the sound of the place, and music that fits the theme.
The scene stays cold (docs/STORY.md): sparse music that never swells.

**The recordings are not in this repository.** They stand in `src/Game/Audio/`, which is gitignored, on the machine that
builds the game; an export carries them. Without them the game plays silent and the settings sheet says so.

## Names

The game looks for a file by its name and takes `ogg`, `wav` or `mp3`. A cue has up to six takes, numbered from 1 without
a gap (`cut_1.ogg`, `cut_2.ogg`); one is picked at random and never the same twice running.

| File | Heard when |
|---|---|
| `swing_N`, `heavyswing_N` | a blow misses or is evaded; heavy is the nodachi, the yari and the tetsubo |
| `cut_N`, `blunt_N` | a blow lands on a body with no plate on it |
| `plate_N` | a blow lands on a plated cuirass, or a piece breaks |
| `clash_N` | a blow is blocked or caught |
| `bow_N`, `throw_N`, `pierce_N` | an arrow leaves, a star or a spear leaves, any of them goes in |
| `sever_N` | a limb comes away |
| `grunt_N` | a man is hurt badly |
| `fall_N`, `drop_N` | a body, a weapon reaches the ground |
| `run_N` | a charge |
| `drum_N` | the fight opens and closes |
| `wind`, `fire`, `crowd` | loops: always; where flames are drawn; where a crowd judges |
| `music` | loop under the fight, gone when it ends |

The cues come from the fight's events (`FightCueReader`); `FightSound` plays them. Two volumes are on the settings sheet, the
fight's and the music's.

## Sources

Every recording is written down here with its title, author, page and licence before it is used. All of these are from
opengameart.org and **CC0 1.0** (`licenses/cc0-1.0.txt`); the licence field of each page was read on 2026-12-24, just before
the download.

| Title | Author | File | Heard in |
|---|---|---|---|
| [Fantasy Sound Effects (Tinysized SFX)](https://opengameart.org/content/fantasy-sound-effects-tinysized-sfx) | Vehicle | `tinysized.zip` | `heavyswing`, `cut`, `clash`, `pierce`, `fall`, `run` |
| [20 Sword Sound Effects (Attacks and Clashes)](https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes) | StarNinjas | `sword_clash_-_starninjas_0.zip` | `clash` |
| [20 Sword Sound Effects (Attacks and Clashes)](https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes) | StarNinjas | `sword_-_starninjas_1.zip` | not used |
| [Swishes Sound Pack](https://opengameart.org/content/swishes-sound-pack) | artisticdude | `swishes.zip` | `swing`, `heavyswing`, `throw` |
| [37 hits/punches](https://opengameart.org/content/37-hitspunches) | Independent.nu | `independent_nu_ljudbank-hits_and_punches.7z` | `blunt`, `cut`, `plate`, `pierce`, `sever`, `fall` |
| [15 vocal male strain/hurt/pain/jump sounds](https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds) | qubodup | `slightscreams.7z` | `grunt` |
| [75 CC0 breaking / falling / hit sfx](https://opengameart.org/content/75-cc0-breaking-falling-hit-sfx) | rubberduck | `sfx_breaking_and_falling.zip` | `plate`, `sever`, `drop` |
| [Ripping Into Meat](https://opengameart.org/content/ripping-into-meat) | Eldritch Grim | `rippingintomeat_0.mp3` | `cut`, `sever` |
| [Fireplace Sound loop](https://opengameart.org/content/fireplace-sound-loop) | PagDev | `fire.wav` | `fire` |
| [Cinematic percussion loop](https://opengameart.org/content/cinematic-percussion-loop) | Marwan Antonios | `Cinematic percussion loop 2.wav` | `drum` |
| [Self Discipline](https://opengameart.org/content/self-discipline) | Tsorthan Grove | `self_discipline.flac` | `music` |
| [Oriental Somber](https://opengameart.org/content/oriental-somber) | Tozan | `orientalsomber_0.ogg` | not used |

The music is the user's call too (2026-12-24, after a recording of one fight): "Self Discipline" stays.

`bow` and `wind` have no recording: the script makes them. `crowd` has none either and is silent, because no crowd with a
clear chain of rights was found.

## Every file and what it is made of

All 62 files the game plays. A name after the colon is the recording inside that pack; the pack's author, page and licence
(all CC0 1.0) are in the table above.

| File | Made of |
|---|---|
| `swing_1` | Swishes Sound Pack: `swish-3` |
| `swing_2` | Swishes Sound Pack: `swish-9` |
| `swing_3` | Swishes Sound Pack: `swish-7` |
| `swing_4` | Swishes Sound Pack: `swish-1` |
| `swing_5` | Swishes Sound Pack: `swish-6` |
| `swing_6` | Swishes Sound Pack: `swish-4` |
| `heavyswing_1` | Swishes Sound Pack: `swish-3`; Fantasy Sound Effects: `tube-plastic-whoosh-01` |
| `heavyswing_2` | Swishes Sound Pack: `swish-9`; Fantasy Sound Effects: `tube-plastic-whoosh-02` |
| `heavyswing_3` | Swishes Sound Pack: `swish-7` |
| `heavyswing_4` | Swishes Sound Pack: `swish-8` |
| `cut_1` | 37 hits/punches: `hit26`; Fantasy Sound Effects: `apple-cut-01`; Ripping Into Meat |
| `cut_2` | 37 hits/punches: `hit26`; Fantasy Sound Effects: `apple-cut-02`; Ripping Into Meat |
| `cut_3` | 37 hits/punches: `hit26`; Fantasy Sound Effects: `apple-cut-03`; Ripping Into Meat |
| `cut_4` | 37 hits/punches: `hit26`; Fantasy Sound Effects: `apple-cut-01`; Ripping Into Meat |
| `blunt_1` | 37 hits/punches: `hit14` |
| `blunt_2` | 37 hits/punches: `hit15` |
| `blunt_3` | 37 hits/punches: `hit17` |
| `blunt_4` | 37 hits/punches: `hit22` |
| `blunt_5` | 37 hits/punches: `hit31` |
| `blunt_6` | 37 hits/punches: `hit33` |
| `plate_1` | 37 hits/punches: `hit28`; 75 CC0 breaking / falling / hit sfx: `bfh1_metal_hit_02` |
| `plate_2` | 37 hits/punches: `hit23`; 75 CC0 breaking / falling / hit sfx: `bfh1_metal_hit_05` |
| `plate_3` | 37 hits/punches: `hit27`; 75 CC0 breaking / falling / hit sfx: `bfh1_hit_11` |
| `plate_4` | 37 hits/punches: `hit30`; 75 CC0 breaking / falling / hit sfx: `bfh1_metal_falling_05` |
| `clash_1` | 20 Sword Sound Effects: `sword_clash.1` |
| `clash_2` | 20 Sword Sound Effects: `sword_clash.10` |
| `clash_3` | 20 Sword Sound Effects: `sword_clash.2` |
| `clash_4` | 20 Sword Sound Effects: `sword_clash.4` |
| `clash_5` | Fantasy Sound Effects: `sword-clash-02` |
| `clash_6` | Fantasy Sound Effects: `sword-clash-01` |
| `bow_1` | made by the script |
| `bow_2` | made by the script |
| `bow_3` | made by the script |
| `throw_1` | Swishes Sound Pack: `swish-10` |
| `throw_2` | Swishes Sound Pack: `swish-11` |
| `throw_3` | Swishes Sound Pack: `swish-2` |
| `pierce_1` | Fantasy Sound Effects: `apple-cut-01`; 37 hits/punches: `hit32` |
| `pierce_2` | Fantasy Sound Effects: `apple-cut-02`; 37 hits/punches: `hit26` |
| `pierce_3` | Fantasy Sound Effects: `apple-cut-03`; 37 hits/punches: `hit12` |
| `sever_1` | 37 hits/punches: `hit37`; 75 CC0 breaking / falling / hit sfx: `bfh1_wood_breaking_04`; Ripping Into Meat |
| `sever_2` | 37 hits/punches: `hit25`; 75 CC0 breaking / falling / hit sfx: `bfh1_wood_falling_01`; Ripping Into Meat |
| `sever_3` | 37 hits/punches: `hit10`; 75 CC0 breaking / falling / hit sfx: `bfh1_breaking_02`; Ripping Into Meat |
| `grunt_1` | 15 vocal male strain/hurt/pain/jump sounds: `slightscream-03` |
| `grunt_2` | 15 vocal male strain/hurt/pain/jump sounds: `slightscream-05` |
| `grunt_3` | 15 vocal male strain/hurt/pain/jump sounds: `slightscream-08` |
| `grunt_4` | 15 vocal male strain/hurt/pain/jump sounds: `slightscream-09` |
| `grunt_5` | 15 vocal male strain/hurt/pain/jump sounds: `slightscream-10` |
| `grunt_6` | 15 vocal male strain/hurt/pain/jump sounds: `slightscream-15` |
| `fall_1` | Fantasy Sound Effects: `boots-leather-jump-01`, `cloth-pouch-shake-01`; 37 hits/punches: `hit17` |
| `fall_2` | Fantasy Sound Effects: `boots-leather-jump-01`, `cloth-pouch-shake-02`; 37 hits/punches: `hit22` |
| `fall_3` | Fantasy Sound Effects: `boots-leather-jump-01`, `cloth-pouch-shake-01`; 37 hits/punches: `hit18` |
| `drop_1` | 75 CC0 breaking / falling / hit sfx: `bfh1_metal_falling_05` |
| `drop_2` | 75 CC0 breaking / falling / hit sfx: `bfh1_metal_falling_03` |
| `drop_3` | 75 CC0 breaking / falling / hit sfx: `bfh1_falling_07` |
| `run_1` | Fantasy Sound Effects: `boots-leather-step-01`, `soil-steps-01` |
| `run_2` | Fantasy Sound Effects: `boots-leather-step-01`, `soil-steps-01` |
| `run_3` | Fantasy Sound Effects: `boots-leather-step-01`, `soil-steps-01` |
| `drum_1` | Cinematic percussion loop; the ring after the stroke is made by the script |
| `drum_2` | Cinematic percussion loop; the ring after the stroke is made by the script |
| `wind` | made by the script |
| `fire` | Fireplace Sound loop: `fire.wav` |
| `music` | Self Discipline: `self_discipline.flac`, its first 105 s |

## Cutting them

`scripts/cut-audio.py` turns the downloads into the files above: it cuts to the moment of the blow, lays sounds over each
other and sets the loudness. The downloads as they came stand in `tools/audio-sources/` (gitignored too); unpack them to an
empty folder first.

    python -I scripts/cut-audio.py <unpacked downloads> src/Game/Audio

Godot plays only what it has imported. After the files are put there, import them once, or the game stays silent and the
settings sheet says "none in this build":

    tools/Godot_v4.7-stable_mono_win64/Godot_v4.7-stable_mono_win64_console.exe --headless --path src/Game --import

## Measured (2026-12-27)

On the recording of the seed 1373 fight, the fight at 8 of 10 and the music at 6 of 10. Times are against the frame on which
the rules land the blow, which is the frame that draws it; they are not read off the picture.

| What | Reading |
|---|---|
| Blows in the fight | 28; 22 stand far enough from the one before to be timed one by one |
| Sound after its blow | median 16 ms; 19 of the 22 within 8-19 ms |
| The other three | their sound starts by 20 ms too; the loudest rise comes later (a cry, a second blow, a layered sound) |
| Loudest peak of the whole mix | -2.2 dB, no sample at full scale: nothing is clipped |
| Average of the whole mix | -26.0 dB |
| Music alone (worked out from its file and the two volumes) | average -34.9 dB, peak -19.3 dB |
| A blow's loudest 50 ms | median -16.3 dB, between -22.6 and -11.6 |
| A blow over the music at that moment | median 18.7 dB, never under 7.9 dB |

Nobody speaks in the game, so there is no voice for the music to cover. How it sounds to the ear is not measured.
