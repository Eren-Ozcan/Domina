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

## Cutting them

`scripts/cut-audio.py` turns the downloads into the files above: it cuts to the moment of the blow, lays sounds over each
other and sets the loudness. The downloads as they came stand in `tools/audio-sources/` (gitignored too); unpack them to an
empty folder first.

    python -I scripts/cut-audio.py <unpacked downloads> src/Game/Audio
