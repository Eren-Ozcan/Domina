# Plan: the TR/EN text layer

> **Status 2026-12-27: a proposal, written on night duty and not yet read by the user.** Steps 0 to 5 leave the English output
> as it is and are going ahead. Steps 6 and 8 wait for the user: the fonts have to be downloaded, and Turkish text in the
> repository needs the language rule in `CLAUDE.md` amended. Line numbers are those of commit 7fd90cb.

**In short:** an engine-free table of typed `Phrase` pairs in `Domina.Presentation`. `Domina.Core` stays English, because its
names are identifiers. The fonts must be re-subset before any Turkish reaches a screen.

## 1. Inventory

Counted by a scan for literals, so within about 15%.

| Project | Strings | Heaviest files |
|---|---|---|
| Game/Scripts | ~865 | RosterScreen 145, SettingsScreen 91, SchoolScreen 65, ArmouryScreen 59, DayScreen 56, SeasonEndScreen 48, DojoHub 45, UiKit 41 (some are theme names), MarketScreen 40, Yard 38 |
| Presentation | ~550 (180 interpolated) | HudModel 47, Homecoming 39, TribunalModel 38, SortieModel 34, OfferModel 31, FightLog 30, GateModel 30, CrowdModel 28, GuideModel 28 |
| Core | ~110 shown | School, Equipment, Bounty, RandomEvents, Omamori, Adversaries, load warnings |
| Chat | ~12 | `ChatSession.cs:153,168,825-839`; `UsernameFilter.cs:87-97` |
| Sim | ~835 | A developer's tool; stays English |

**The worst cases for Turkish**

| Where | Problem |
|---|---|
| `Words.cs:21-47` | `one + "s"`, st/nd/rd/th; `Days`, `When` and `Men` feed most models |
| `Words.cs:66-78` | Makes plurals with `Replace` inside a finished sentence of the core |
| `Homecoming.cs:73`, `LostOf` | Lowercases "Lost an arm" and glues it after a name; a/an chosen by the first letter |
| `FightLog.cs` | `{Name}'s hands`, `{Name}'s {Piece}`, "knocks {Name}", his/her limb; `FightFold(Before, After)` fixes the word order |
| `ChatTidings.cs:128-145`, `CrowdModel.cs:145-187` | Chains of clauses, then `Capital()` |
| `QuartermasterModel.cs:302` | "his mastery of the {weapon}" |
| `SeasonModel.cs:160-190`, `SortieModel.cs:165-208`, `HudModel.cs:173-179` | Ends of sentences handed on as fragments |
| `OfferModel.cs:280-287` | An "a, b and c" list |
| `ArmouryScreen.cs:402-411,430` | A lowercased slot name in a sentence; "Reforge the X of Y" |
| `TurningPoints.cs` | "one man / N men" as an object |
| `GateModel.cs:136`, `ProvinceScreen.cs:270`, `DayScreen.cs:342` | An enum's `ToString()` shown to the player |

## 2. Strings that are not only display

| String | Evidence | Consequence |
|---|---|---|
| Weapon, armour and thrown names | Saved (`DojoSnapshot.cs`), journalled (`Quartermaster.cs:109-122,246`, `DojoState.cs:1320`), looked up on replay (`MoveReplay.cs:297-312,502-518`) | Never translated at the source |
| A weapon's name as the mastery key | `Warrior.cs:109,135`, the save's `Mastery` | Translating it would lose the mastery |
| The `"Forged "` prefix | `Equipment.cs:275,285,298` | Parsed |
| Name equality | `Quartermaster.cs:240`, `QuartermasterModel.cs:238,282`, `Combat/Armour.cs:64` (moves the fight) | The same |
| Art looked up by an English substring | `ItemArtKind.cs:120-153` | Must be given the core's name |
| A mishap's description | `DojoState.cs:641,654` | Journalled as a note, not compared on replay (`MoveJournal.cs:171-176`) |
| Bounty target, recruit and village names | `Expedition.cs:428`, `DojoState.cs:730,1325` | Stay as written |
| Load warnings | Shown at `DojoHub.cs:835-841`, journalled at `:847` | A code for the screen, English for the journal |
| The default school and instructor names | `NewTermScreen.cs:158,166` | Saved as the player's text; never translated again |

**Display text that code takes apart** (to be untied first): `DayScreen.cs:311` splits the season line and colours it by index;
`BattleHud.cs:624` looks for `"seed "`; `SeasonEndScreen.cs:203` takes out `"day "`; `MarketScreen.cs:371` tests
`"health" or "stamina"`; `PaperPictures.cs:534-548` tests the first word for gold, rice and water; `HudModel.cs:213` splits on
the dash, which survives if Turkish keeps the dash.

**Tests** hold about 139 lines of literal text in Presentation, 51 in Chat, 47 in Sim, 29 in Core and 2 in Game. They pass
unchanged while English is the default. The sim references the core only, so its reports cannot move while the core's strings do not.

## 3. Mechanism

| Option | For | Against |
|---|---|---|
| **C# `Phrase` pairs (recommended)** | A missing language does not compile; tested without the engine; one file an area, so work can run side by side | A translator edits C# |
| `TranslationServer` | The locale switch is built in | Needs the engine, so Presentation can neither use nor test it |
| `.resx` | Standard tools | String keys, silent fallback, satellite assemblies in the export |

```csharp
namespace Domina.Presentation.Text;
public enum Language { English, Turkish }

public sealed class Phrase(string en, string tr) {
    public static Phrase Todo(string en);              // tr == en, IsTodo = true
    public string In(Language l, params (string Name, object? Value)[] holes);
    public string With(params (string Name, object? Value)[] holes); // Speech.Now
    public override string ToString();                 // no holes, Speech.Now
}
public static class Speech { public static Language Now { get; set; } } // default English
```

- `{n:one|many}` prints the figure and the English plural; `{x:0.0}` formats a number.
- `{name~gen}`, `~acc`, `~dat`, `~loc` and `~abl` call `TurkishCase`: vowel harmony, buffer letters, an apostrophe after a
  proper name. Viewers' names with digits or without vowels are unreliable, so a sentence that keeps the name bare is better.
- The core's names go through `Names.Weapon(coreName)`, `Names.Enemy(...)`, `Names.Epithet(...)`; an unknown one comes back as
  it is, and `Names.Weapon` takes care of "Forged ". Models keep the core's name; only the label is translated.
- **The language** is written to `settings.cfg` by `GameSettings`, which sets `Speech.Now` on load. Never in the save or journal.
- **Statics that would freeze** the first language hold a `Phrase` or are computed: `ChatStanding.cs:139`, `NewTermModel.cs:36`,
  `KeyBook.cs:71`, `TribunalModel.cs:156,168`.

**The day log in mid-season.** It is not saved: `DayLog.Lines` builds it from a `DayReport`, and term marks are structured.
`DayEvent.Description` is the exception and is rebuilt from `Kind`, `Gold`, `RecoveryDays` and a new optional `TargetName` that
is not journalled. On a change the strip, the yard and the open sheet are rebuilt from the `settings.Changed` hook
(`DojoHub.cs:1782`). A slip already posted keeps its old language.

**Tests:** every static `Phrase` has both texts, the same holes and valid selectors; the count of `Todo` may only fall and ends at
zero; every catalogue entry has a name; a scan finds no prose literal outside `Text/`, by an allow-list that shrinks; a save made
in English, loaded in Turkish and saved again is the same file, and an old journal replays under Turkish. Tests that set
`Speech.Now` share one xunit collection that does not run in parallel.

## 4. Fonts

Checked with fontTools: all five files (143 and 141 code points) lack **every** Turkish letter, and ō as well, so "Tantō" already
falls back to a system font. No source font was found on this machine. The five files have to be downloaded from google/fonts (the
user's approval), then subset with today's code points, the Turkish set, âîû, ōū with their capitals, and the layout features kept.
The subsetting script goes in the repository, and `THIRD-PARTY-NOTICES.md` is brought up to date.

## 5. Numbers and case

- `ScreenCulture.cs` sets the invariant culture for the whole assembly and stays; `Phrase` formats numbers. Turkish uses a cloned
  invariant `NumberFormatInfo` with a decimal comma, not `new CultureInfo("tr-TR")`, since the build is globalization-invariant.
- `%{n}` or `{n}%` belongs to the sentence. No calendar date is shown.
- `ToUpperInvariant` turns "i" into "I": `ChatTidings.cs:138`, `CrowdModel.cs:187`, `Homecoming.cs:73`, `ArmouryScreen.cs:411`.
  Whole phrases are written instead; where a capital cannot be avoided a helper maps i to İ and ı to I.
- Invariant casing stays in `ChatCommand.cs:54`, `UsernameFilter`, `ViewerName`, `ItemArtKind.cs:177` and `Equipment.cs:275`.

## 6. Where there is least room

Judged from the code, not from pictures: BattleHud (order buttons of 150-232 px, clipped names), the DojoHub strip, SchoolScreen
(clipped node titles), SeasonEndScreen (a 76 px date column), SettingsScreen (92 and 168 px key buttons), MarketScreen (64 px
cells, a 210 px button), SortieScreen's cards, RosterScreen (140 px cells), ArmouryScreen (clipped names). Tested with the large
text on.

## 7. Steps

| # | Files | Strings | Verified by |
|---|---|---|---|
| 0 | A golden test: Presentation text over seeded days and fights, the English baseline kept in the repository | 0 | Passes on today's code |
| 1 | `Text/Phrase.cs`, `Speech.cs`, `TurkishCase.cs` and tests | 0 | Unit tests |
| 2 | Untie the parsing: SeasonModel, HudModel, TurningPoints, MarketModel, StripModel, DayScreen, BattleHud, SeasonEndScreen, MarketScreen, PaperPictures, DojoHub | 0 | Golden, pictures |
| 3 | `Text/Names.cs`, Words, OfferModel; an added `TargetName` in RandomEvents | ~130 | Golden, coverage, save and journal tests |
| 4a | FightLog, HudModel, KeyBook | ~95 | Golden |
| 4b | DayLog, Homecoming, SeasonModel, TurningPoints | ~90 | Golden |
| 4c | CrowdModel, ChatTidings, ChatStanding, GoalModel, TribunalModel; ChatSession and UsernameFilter return codes | ~130 | Golden, Chat tests |
| 4d | The remaining Presentation models | ~200 | Golden |
| 5a | RosterScreen | ~145 | Source scan, pictures |
| 5b | ArmouryScreen, MarketScreen, SchoolScreen | ~165 | The same |
| 5c | DayScreen, SortieScreen, ProvinceScreen, HutScreen, GateScreen | ~130 | The same |
| 5d | BattleHud, FinalNightScreen, AftermathScreen, SeasonEndScreen | ~110 | The same |
| 5e | TitleScreen, SavesScreen, NewTermScreen, PauseScreen, DojoScreen | ~95 | The same |
| 5f | UiKit, Yard, DojoHub, codes for load warnings (DojoSaveFile, DojoState) | ~140 | The same, save tests |
| 6 | Fonts, the subset script, notices | 0 | A cmap test |
| 7 | SettingsScreen, GameSettings, DojoHub: the language row and the rebuild | ~91 | Switched by hand in mid-season |
| 8 | The Turkish in `Text/*`, `Todo` to zero, layout fixes | all | Tests, every screen in Turkish with the large text on |

**Where it stands (2026-12-27):** steps 0 to 5 are in: every screen speaks in phrases, and a load says what it
could not carry as a code (`LoadWarning`), worded by `LoadLines`; the journal keeps the English line. Step 7 is in too: the
language is kept in `settings.cfg`, the title, the yard, the acts beside it and the settings are written over again in place, and
`SettingsLines.OffersLanguages` keeps the row off the sheet until step 8. Left: 6 and 8.
A load warning that quotes the system's own message quotes it in English.

- 4a to 4d can run side by side, then 5a to 5f. Each writes its own `Text/<Area>Text.cs`; `Words.cs` is frozen after step 3.
  5f and 7 both touch DojoHub and stay in order.
- Steps 4 to 7 use `Todo`, so the English does not move and Turkish never half appears. The language row is hidden until step 8.
- **Riskiest:** step 3 (a translated name getting into the save, the mastery or the art lookup), step 2 (colours tied to places in a
  split line), Turkish suffixes on viewers' names, and the screens in `src/Game`, which have almost no text tests today.

**Not translated:** the weapon and armour terms of `GLOSSARY.md`; torite, dokushi, kyūdō, omamori, seppuku, bushi, rōnin, dojo,
sensei, kabukimono, nenki hōkō; `!bushi` and `!ronin`; Kurogane; village and recruit names; Bits, Twitch; seeds, the journal, stall
reports, CSV and the sim's output. **Translated:** the adjectives around a term ("Poisoned", "Heavy", "Forged"), "Fists", "Throwing
spear", the names of charms, buildings and enemies, epithets, patrons.

## 8. For the user

1. The language rule in `CLAUDE.md` says there is no exception to English in the repository. Turkish strings need it amended.
2. The font download.
3. The language on first launch: always English (recommended), or the system's.
