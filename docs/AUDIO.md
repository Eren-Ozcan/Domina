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

Every recording is written down here with its title, author, page and licence before it is used. None yet.
