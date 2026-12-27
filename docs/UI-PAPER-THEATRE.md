# The paper theatre — how the design canvas landed in the game

The interface was designed on a canvas of its own (boards 5a–10a; the local copy is
`design/paper-theatre/Main.dc.html`). This file records what that design decided, what
the build now does about it, and what is still a gap. The canvas is the picture; this is
the account of the build.

## What the design decides

- **The world is a lit night and everything readable is paper laid over it.** Square
  corners, a hard cast shadow down and to the right, ink printed on paper. No rounded
  cards, no soft glows.
- **There is one hub and it is a place.** The dojo yard. Every destination is a thing
  standing in it — the board, the rack, the post, the cart, the men, the gate — and a
  destination names itself in chalk under the cursor, with exactly one clause saying what
  it does (through a player's first term the names stand all the time, see *The guide to the yard*). No navigation bar, no menu, no tooltip cards (7b, 8a).
- **Three overlay sizes, one rule: the ground stays visible.** A slip for one fact and
  one act, a sheet for the common case, and the whole stage for the two places the player
  walks to — the province and the ground (7a, 7c).
- **Four decision shapes** (7a): indigo for the one act a sheet exists for; outlined
  paper for the way out; paper pressed flat, in place, with the number that refuses it,
  for a blocked act; and a shape cut out of the night with a brick edge for an act that
  cannot be taken back. A cut shape never says *Close*, and *Close* is never cut.
- **Nothing pops; the world reports.** Notices are slips set down at the edge of the
  yard, three at most, oldest gone first, never dismissed (7b).
- **Blood is not an interface colour.** Brick is the interface's red; vermilion means
  something has been cut, and nothing legible depends on telling those two apart (6d).

## What the build does

| Design | In the build |
| --- | --- |
| The kit — pigments, type, paper, the four decision shapes | `src/Game/Scripts/UiKit.cs` |
| The yard, its objects, their chalk names, its notices, the first-term introduction (8a, 8b) | `src/Game/Scripts/Yard.cs`, `YardArt.cs` |
| The strip along the top (day, stores in days, the hour, the clock's speed) | `DojoHub.BuildStrip`, `StripModel` in `Domina.Presentation` |
| Sheets over the yard; the two screens that take the whole stage | `DojoScreen.BuildPage`, `TakesTheStage` |
| The board: every job still standing, and the one chosen among them | `DayScreen.cs`, `OfferModel` and `BoardChoice` in `Domina.Presentation` |
| Title, the yard at night (6a) | `TitleScreen.cs` |
| Opening a school — province, the two names, seed, what the seed opens with (6b) | `NewTermScreen.cs`, `NewTermModel` |
| Settings (6d) | `SettingsScreen.cs`, `GameSettings.cs`, `Hands.cs`, `KeyBook` in `Domina.Presentation` |
| The paper itself: grain, inked edges, and the hour washed over the yard | `PaperOverlay.cs`, `DayTint` in `Domina.Presentation` |
| The world stopped, and the four acts about it (6e) | `PauseScreen.cs` |
| The fight: two sides in pips, the stream in English, the one order (5a) | `BattleHud.cs`, `FightLog` in `Domina.Presentation` |
| The pull-out, with its cost stated first (5b) | `BattleHud.Confirm` |
| The fight standing still, on the player's key or while the pull-out is asked | `BattleHud.TellPace`, `FightPace` in `Domina.Presentation` |
| The aftermath, opened over the yard (5d) | `AftermathScreen.cs` |
| The province as a drawn map, with the villages pinned on it (5c) | `ProvinceScreen.cs` |
| The hut: who is on the mats, and who is called to stand (6f) | `HutScreen.cs`, `TribunalModel` |
| The final night, announced rather than listed (6g) | `FinalNightScreen.cs` |
| The term counted, the letter, and what carries over (6h) | `SeasonEndScreen.cs` |
| The term lost, cut rather than printed, and where it turned (9a) | `SeasonEndScreen.cs`, `TurningPoints`, `TermMark` in the core |
| Someone at the gate, and what taking him in costs (9b) | `GateScreen.cs`, `GateModel`, `ViewerGate` in `Domina.Chat`; `GateCalendar` says on which day one may come |
| The crowd in a fight and in the aftermath: the chat's votes, or the onlookers' mood where nobody types | `BattleHud.cs` (`CrowdStrip`), `AftermathScreen.cs`, `CrowdModel`, `WatchedFight` in `Domina.Chat` |
| Whether chat is live or lost, in the strip; what it did between fights, on one slip in the yard | `DojoHub.HearChat`, `ChatStanding`, `Yard.PostChat`, `ChatTidings` |
| The chat's vote on a man, standing in the yard until the player ends it | `Yard.ShowVote`, `DayScreen.cs`, `HutScreen.cs`, `TribunalModel` |
| The streamer's own blocked names, on a slip off the settings sheet | `SettingsScreen.ShowBlocked`, `UsernameFilter` in `Domina.Chat` |
| *Strike this name*, wherever a viewer's name is first on a man | `UiKit.Strike` in `GateScreen.cs`, `MarketScreen.cs`, `RosterScreen.cs` |
| The chat's goal and its bar, built and switched off | `Yard.ShowGoal`, `GoalModel`, `BitsGoal` in `Domina.Chat` |
| What viewers can type, with a switch for each, on a slip off the settings sheet | `SettingsScreen.cs`, `ChatWords`, `ChatCommands` in `Domina.Chat` |
| How much gore is drawn, a row under the picture settings | `SettingsScreen.cs`, `GoreModel` in `Domina.Presentation` |
| A viewer's name no font can print is not given to anybody | `ChatLetters.cs` |
| An order that came back undone (10a) | `DojoScreen.Returned`, used by the rack's refusals |
| Three terms kept, and an overwrite shaped unlike a load (6c) | `SavesScreen.cs`, `SaveSlot` (three slots) |
| The man's own figure beside his numbers, and his path named under it | `WarriorPortrait.cs`, `WarriorRig.Stand` |
| One clause about whatever the hand is over, printed at the foot of a sheet | `UiKit.ChalkLine`, `UiKit.Explains` |
| Keys and pad: which sheet has the hand, where it starts, what Esc and B close | `SheetHold.cs`, `SheetPile` in `Domina.Presentation` |
| The second act before anything that cannot be taken back | `CutConfirm.cs` |
| Men drawn apart when the rules let them stand on one spot | `FieldSpread` in `Domina.Presentation`, `FieldMarks.cs` |

The two faces the canvas uses are bundled, subsetted to the glyphs the screens print:
`src/Game/Fonts/`, listed in `THIRD-PARTY-NOTICES.md`.

### What draws what

Everything on the screen is cut in code but the warriors' bodies, which are the bundled drawings
(`src/Game/Art/Warrior`). There are four kinds of drawing, and each has one place:

| What | Cut by | Printed from |
| --- | --- | --- |
| Paper: sheets, slips, buttons, seals, rules, the focus band | `PaperBox`, `PaperMarks`, over the fibre of `PaperStock` | the style of the panel, so nothing is laid out differently for it |
| The small pictures on the sheets, and the province's map | `PaperPictures`, `PaperMap`, with `PaperPen` | `PaperPicture`, drawn into the room it is given |
| Weapons, armour, charms, stores, and the ten-part gauge | `ItemArt`, `ItemArtGauge`, with `ItemArtInk` | a texture at the pixel size it is shown at |
| The sword in a man's hand | `HeldSword` | shapes on the rig itself |
| Heads | `FaceArt` on the same `ItemArtInk`; `FaceArtTraits` turns a man's look into features | the same |
| The yard, the title, the field and its grounds, the three provinces of a new term | `YardArt`, `SceneryYard`, `ArenaArt`, `SceneryProvince`, with the knives of `Scenery` and the pigments of `SceneryInk` | `SceneryBlock`, one run of triangles, carved once and kept |

What holds them together, and why:

- **One contour, two or three flat tones, light from the upper left.** The bodies set the manner; everything beside
  them is cut to it, or the men look pasted on.
- **Paper colours stay in `UiKit`, the night's pigments in `SceneryInk`.** The interface's red is brick, and the
  scenery has no red at all, so blood is the only red on a field.
- **A thing is printed at the size it is shown at.** A contour scaled down from a large print goes grey, and at
  1280x720 grey is what makes a list unreadable.
- **What is printed is kept, and printed ahead.** `ItemArtWarm` works through the men, both sides of the fights on the
  board and the goods while the yard is open, one print at a time off the main thread. A fight prints whatever is
  still missing before its first frame. Neither changes what is drawn, only when.
- **The men are lit like what stands beside them.** `CutoutShade` lays a two-point contour, a lit edge and a shaded
  side over the drawings, in points of the screen, so a small man in the yard has the line the roof behind him has. It
  only darkens and lightens, or the two sides would stop being two colours.
- **A held sword is broader than its bodies' drawing had it.** It has a contour, a lit edge, a guard and a bound grip,
  and is as long as before: the picture still ends where the fight has the blade end.
- **When the fight is over the living finish the stroke they were in and stand** (`RigAnimator.Settled`). The record
  keeps the state each of them ended in; only the drawing goes on.
- **Scenery is fixed.** Its unevenness comes from `SceneryCarving`, a function of the place on the drawing and not of a
  random source: two recordings of one seed must show one field.
- **The hour's wash lies over the yard and under the sheets.** Small writing in the yard is therefore set whiter
  (`UiKit.UnderTheWash`), and a clause has a strip of ink under it, which keeps it over 4.5:1 at every hour with the
  large letters. The sheets need neither, and the
  notices and the chat's slip in the yard lie on a layer over the wash, because they are paper too.
- **The body face is the medium weight.** The regular one keeps its colour only in large letters: at fifteen points of
  the screen its strokes are thinner than a pixel and come out at half their contrast.
- **A list that goes on is wiped out at its foot** (`PaperFold`), so a row cut in two is a page to turn and not a
  mistake. The wipe is not there at the end of the list, nor over the thing the hand is on.
- **The screens that take the whole stage stand before the yard** with its light let down (`YardScreen.Set`), and the
  hut's own picture is a cut of the same scenery with as many men against its window as lie on its mats. The other
  sheets with room to spare print the thing they are about in the same way (`YardScreen.Mounted`): the post, the cart,
  the gate before a party is chosen. Such a print is cut to its frame and placed by its middle (`NightStage.Print`),
  because the engine leaves out a block whose own origin lies above the screen, however much of it would show.
- **The large letters take a tenth of the room, and the frame gives it back, not the text:** thinner gaps, a lower
  foot, a smaller picture (`GameSettings.LargeText`). The act at the foot of a sheet has to be on it.

### Where the build says no to the canvas

- **The pull-out is the party's, not one man's.** Board 5b draws *Pull Ren off the
  field*. GDD §5 decides that surrender is a single key that pulls everyone, because a
  per-man version makes the right play "pull the wounded one and fight on with the rest".
  The confirm sheet is built, with the cost stated first; the order it gives is the
  party's.
- **The term is 180 days, not 60.** The canvas's eyebrow and its save cards say sixty;
  the season's own tuning says otherwise, and the screens read the tuning.
- **Nothing carries into a next term (6h), because there is no next term.** The canvas's
  closing sheet hands the men, the chest and the buildings on. The game is **one term**: the
  campaign ends at the final tournament and nothing is played past it (`docs/GDD.md` §10,
  closed decision 2b). The sheet therefore counts what the school ended holding and says the
  book closes there; a new school is opened from the title with a seed of its own.
- **A sheet answers "what is this for" on a chalk line, not in a card.** The canvas refuses
  floating tooltip cards (7b, 8a) and the build keeps that refusal, but it stops printing the
  clause under every row: it is fetched by hover **or** keyboard focus and printed in one fixed
  line at the foot of the paper. The grounds are in `docs/DESIGN-REFERENCES.md` §7.
- **The province's money is called gold on every sheet.** The canvas writes koku; the GDD and the
  glossary write gold, and so does the core.
- **The artificial crowd is one mood, never a count.** Where no viewer has typed, the fight's strip prints
  "The onlookers: displeased ×0.94" and what that does to the men's honour, live from the first blow. It has no
  votes, no bar and no names, because nobody voted. The first real voice puts the chat's two counts in its place
  for the rest of the fight. A bounty and the last night print the mood without a multiplier, since no fee
  follows it. The aftermath heads its block "What the onlookers made of it" or "What the chat made of it", and
  with a silent chat it says that nobody in it spoke.
- **The hut says who decides.** The line under the tally says that a live chat votes until the player ends it and
  gives the verdict if one viewer speaks, and that otherwise the game draws it by the man's honour and his will.
- **An open vote never looks like a stuck game.** It has no time limit (GDD §6). While it is open a paper stands at
  the upper right of the yard with the man's name, the count, how long it has run, the line "the day waits until you
  end it" and *End the vote*. The board and the hut carry the same act and it is the first thing the keys and the
  pad land on there; the acts that would close the day stand grey beside it. The strip prints the time run and the
  count, and leaves out the hour's trough, which stands still. Ending asks no second question.
- **A viewer's name comes off in one press.** *Strike this name* stands beside the man at the gate, under a man just
  bought at the cart, and at the head of his page in the roster, where larger letters cannot push it out of sight.
  It is there only for a name that came from the chat, and it does not ask twice, because the name is on a stream.
- **Settings offers no switch it cannot honour.** The window, its size, the frames, the paper, the
  letters, the guide to the yard, and the keys and pad buttons all work and are kept; everything can be
  put back. The Twitch chat has a switch, a channel name and a line that says how it stands; it is off
  until it is turned on, and it is kept in `settings.cfg` and never in a term. So are the blocked names, which
  *Put everything back* leaves alone; the slip says the game has a short list of its own and does not print it,
  because the sheet may be on a stream. Sound and Kick chat are
  named on the sheet and said plainly to be unwired, rather than given switches that move
  and change nothing.
- **Bits bring nobody yet.** The yard prints that Bits came and that they change nothing. The chat's goal (GDD §8)
  is built, bar and all, and stays off by one constant until Twitch answers in writing; off, it prints nothing.

### The guide to the yard

The guide is two things: the slips of a player's first days, and the names of the seven places standing in chalk all the time. `YardGuide`
(`Domina.Presentation`) holds the rule and `settings.cfg` keeps it, because it is about the player and not
about a term.

- **What it tells, each thing once.** The first morning opens with four slips: what the term asks for, the board, the
  rack and the post. Six more come when they first matter: the hour, the first job, the first fight, the first return, a
  week about to close with no fight in it, and Kurogane's first move. `YardGuide` holds when and `GuideModel` the words,
  with the term's own figures and the key or button in use; the screens print them on a night slip, or in the fight's foot
  band. What has been told is kept in `settings.cfg`.
- **It lasts through the player's first term** and ends by itself when that term reaches its closing sheet,
  won or lost. A term that is only left does not end it.
- **It can be skipped at any moment.** *Skip the guide* stands on the slips and at the lower left of the
  yard, within reach of the keys and the pad. Settings has the same switch, so it can be turned back on.
- **Without it a name shows only under the cursor or the focus.** With it the clause is still said by one
  place at a time, the last one reached.
- **Known:** the slip of the week and the one about Kurogane lie under the day's notices and cover the name of the post
  and part of the hut while they lie there.

### The province and the men

- **Whose a village is reads by value first:** a pale card under a tall banner is the player's, a black one under a split
  flag is the rival's, the dun of old paper pays nobody. A diamond beside the name is one push it stands, filled when he has
  made it; the village he moves on next carries a brick band, which says so when that move takes it
  (`ProvinceModel.Pressure`). The roads carry no brick, because brick is his.
- **On a man's page** the man, what he has on him and every order stand on the first screen at either size of letters; the
  rack and the charms lie side by side under them. The arrows and *Strike this name* stand on the summary's line and do
  not scroll.

### Hands: mouse, keys and pad

- **Everything the mouse reaches, the arrows and the D-pad reach.** Controls go through the input
  actions in `project.godot`, and `SettingsScreen` prints them and lets five of them be given another
  key or button. `KeyBook` holds the rules: a key already in use changes places with the one asked for,
  so no act is ever left without one, and a file that does not read whole is not read at all. They are
  kept in the settings file, beside the picture and apart from the terms. A sheet takes the focus when it opens,
  holds it while it is on top and gives it back when it closes. Esc and pad B close the topmost sheet
  and nothing under it.
- **Focus is one shape everywhere:** ochre with an ink edge under it (`PaperBand`). On a sheet it is one line round the control; in the yard,
  where nothing is a rectangle, it is four brushed corners. The seven
  things in the yard take it too, and chalk the same line they chalk under the cursor.
- **A refused control can still be stood on.** It is pressed flat and answers with its reason on the
  chalk line, by hover or by focus (`DojoScreen.Shut`).
- **A cut act asks twice, and the second press is somewhere else.** `CutConfirm` starts the hand on
  the way back and takes no answer in its first moment, so a double click ends nothing. Reforging a weapon
  asks this way too, and names the mastery that is lost. Sending nobody and giving a promise stay one press.

### Reading the fight

- **The field is kept clear.** The cards stand in a band under the strip, the log and the order in a
  band under the near edge. With the large letters the field is drawn smaller, never under a band. The foot band is
  170 deep at either size of letters: four lines of the log fill it exactly, and a deeper one would cover the feet
  and the rings of the men in front.
- **Theirs carry a number, ours a name,** on the card and over the head alike: four men of one school
  carry one name. A shortened name keeps what tells its man apart: ours the number at its end (*Kaede 2*), theirs the
  last word (*Headman*, *Two-Faced*). Two men on their side never share a face while there is another to give
  (`WarriorLook.Apart`), and the hut's reading of the road gives them the same ones.
- **Brick in the log is a loss of ours:** a man, a limb, a weapon, a plate. A blow taken is told in the ordinary ink.
- **A dropped weapon lies where the fight says it fell,** and the hand that lost it is empty until something is picked
  up. The picture is read from the fight (`EngineFight.OnTheGround`) and tells it nothing.
- **The spread is drawing only.** The rules let men share a spot. `FieldSpread` moves the figures
  apart by a bounded step and a ring and a line keep the true spot marked; no position, event or
  result is touched, and the resolver never hears of it.
- **A plate gives way to a face.** `PlateSpread` finds each name plate the nearest place that covers neither another
  plate nor a head, and ties it to its man by a line while it is away from him. The fallen come to rest clear of one
  another, and a missile that missed stays in the ground behind its man.
- **The confirm sits in the foot band,** and the fight stands still while it is open: the field stays in
  sight, so the question is answered by looking at it. It counts the men still standing and promises
  nobody's life. *Let it stand* goes on from the same moment, or back to the player's own pause.
- **The player can stop the fight.** Space or the pad's start button stops it and lets it go on; so do Esc
  and pad B, and a button on the strip for the mouse. All of them follow the key book. Under the pull-out
  question Space does nothing and Esc closes the question. There is no faster speed.
- **The ground of a job is drawn** (`ArenaArt`), from the resolver's own numbers where it has them. Fog lies
  in pale banks, the far men behind more of them; mud has ruts and pools; the bridge is a deck as wide as
  `BridgeWidth` over water, with the figures kept on the planks; night is a veil with the torches low; the
  tate stands in the middle and the patch it covers is as wide as `TateCover`. Names, rings and cards stay
  above all of it. A third of the board's jobs carry a ground since 2026-12-24.

### Size of the letters

The smallest size in the kit is 18, which is 12 px in a 1280x720 window. Words on paper keep 4.5:1
against the sheet they lie on; the paper's edge darkening lies under the sheets, not over the words.

## The man's own face — where it appears

A warrior is drawn by one rig (`src/Game/Scripts/WarriorRig.cs`) on every screen. `WarriorLook`
(`src/Domina.Presentation/WarriorLook.cs`) is the small set of dials that tells one man from another — stature, build,
head size, a shade on the team tint, hair, beard, a headband, a scar, a sash colour. `FaceArt.Dress` puts the head cut
from them on his shoulders and the weapon he owns in his hand, and everything that stands a man up goes through it:
the yard, the field, the plate on his page and the head on his card are one man.

- **It is derived, not stored.** The dials come from the **name he arrived with**, so the same man is the
  same figure in every screen, across a reload. A man who is renamed keeps that first name as his face
  (`Warrior.Face`), and only then is it written to the save; an older save has none and reads as before.
- **The name and not the id.** A market candidate is a `RecruitOffer` and has no id until he is
  bought; keying the look on the id would change his face at the moment of the purchase, which is the
  one moment the player is looking at him. A name belongs to one living warrior at a time (GDD §6),
  so two men of one face can meet only when one was renamed and a later recruit took the name he left.
- **The skeleton is untouched.** The dials scale the bones and the drawing's width and hang marks on
  the head joint; the part list and the joints the animations run on are the same, so no animation is
  invalidated (ROADMAP, phase 2).

`WarriorPortrait` prints him at three crops — `Full`, `Bust`, `Head` — by pushing the rig's root below
the plate and letting the stage clip. Cropping rather than shrinking is what keeps a 30-pixel chip
readable. Where each one sits:

| Screen | Crop | Where |
| --- | --- | --- |
| Roster | Full | the plate beside his numbers, path under it |
| Roster, day screen (party) | Head | in the unit card's 44px square, which was an empty frame |
| Gate | Full | the man standing in the gateway, pale on the night |
| Market | Bust | beside the candidate's stats, the man being weighed |
| Market, aftermath | Head | in each list row's card, the man being chosen or counted |
| Yard | Full | each man on the trodden ground, at the drill he was set to |
| Armoury | Bust | at the head of the counter, so armour is fitted to a man |
| Hut | Head | on each tribunal card and each line on the mats |
| Final night | Head | on each man's card, the same card the terms sheet uses |
| Season end | Head | over each name on the stone, printed in ash |
| Terms of going out | Full | each man going, and each of theirs the hut read |

The arena needs no wiring: it builds the same rig, so the man on the field is the man on the sheet.

### The ground they fight on

`src/Game/Scripts/ArenaArt.cs` cuts the field in the yard's own manner: the night and its hills, the town's men
watching from among the pines, the roped edge, the trodden ground, a torch at each end and a dark apron at the foot
for the cards to lie on. It is drawn from `ArenaLayout`, the same record the choreography stands the men on, so the
ground and the men cannot drift apart.

The ground is a cool grey because the two sides are indigo and ochre, and both have to be read against it. Mud is
the exception and goes brown, or it reads as stone; it stays lighter than the indigo, and the sky's grey is kept in
its pools. The last night has its own dressing over the same ground.

### The work on the board

A job stands two days (GDD §10), so most mornings two hang in the column *the work on the board*. Each is
a row, the newest first: who is on the road, and under it what the job pays today and how it stands, *28
gold · posted today* over *27 gold · standing, reduced fee · the last day*. The newest is chosen until the
player picks another, and each morning begins with its own. The terms, the hut's reading and the act
under the rows are the chosen job's. The hut's reading is one sentence here, who they are and what they
carry; a line and a half a man pushed the rows off the page. His numbers stand beside his figure on the
terms sheet.

- **One job is not a list.** With a single posting there are no rows and the column prints its terms alone.
  A raid stands alone in the same way: nothing else can be picked while he is at the gate.
- **The chosen job is handed on, never looked up again.** `BoardChoice` says which it is; the terms sheet,
  the seats, the verdict, the fight and its books are each given that posting. No screen asks the dojo for
  "today's offer", because with two standing that question printed one job and sent the men on the other.
- **An empty board says so.** *No work is posted today*, and the act is pressed flat with the reason on the
  chalk line. The contract, the gifts and the skipped day stay open.
- **The hand starts on the act, and up from it are the jobs.** The way between them is set by hand: left to
  the engine, it ran sideways into the contract's column.

### The terms of going out

`src/Game/Scripts/SortieScreen.cs` is the sheet held up at the moment of sending, with
`SortieModel` (`src/Domina.Presentation/SortieModel.cs`) behind it. The day's board already carried
the same figures, but they were read among every other decision the morning brings, and the party was
picked out of a list of names. The sheet puts the whole bargain on one page: **who walks out** down
the left at full height, **the men going** facing **what is on the road** beside it, **what it pays**
and **what it costs** under them, and two answers at the foot — *Not today* and *Open the gate*. When
the seats are taken the other cards are shut and say how many the work wants (`OfferModel.SeatsFor`).

The layout is the reference game's terms-of-the-bout page (REFERENCE-DOMINA-UI); its widgets are not.
Ours differs in three ways:

- **It decides nothing.** The party was judged by `OfferModel.Judge` before the sheet opened;
  refusing leaves the day exactly as it was, with the same men still ticked.
- **An unread road says so.** A dojo with no diviner sees one card marked *unread*, not an empty
  column — an empty column would read as a road with nothing on it (GDD §10: only the band is free).
- **The pull-out is a term.** Where the reference asks whether surrender is allowed, ours states the
  standing rule: the party may be pulled after first blood, and a man mid-strike finishes it first.

The party is **ticked on this sheet**, not on the board behind it. Picking men and reading what the
road pays used to be two screens apart, which asked the player to choose his men before anything had
told him what the job was worth; the roster now sits beside the two facing columns, each tick reprints
the terms, the count and the verdict, and the day's board has three columns — the work, the contract,
the parties — each with its own act at its foot. Refusing hands the ticked men back, so the
board remembers them, and the clock is held for as long as the sheet stands.

`sortie.tscn` (`SortieDemo`) stands the sheet up against the demo roster with two men already ticked,
so the layout can be looked at without playing a day to it — the same arrangement as `roster.tscn`.

### The men on the ground

The roster itself stands in the yard (`src/Game/Scripts/YardMen.cs`): one rig a man, wearing what the player bought
him, working at whatever he was set to this morning. The destination is **the trodden ground under them**, which takes the cursor and chalks its name like every
other post in the yard.

The poses come from `DrillAnimator` in the engine-free assembly, the same way the fight's come from
`RigAnimator`; nothing in the engine decides what a drill looks like. The five drills are five things
to look at from across the yard — the sword raised and cut down (strikes), presses on the ground
(guard), hops with the guard up (footwork), running on the spot with the knees high (conditioning),
and a man sitting still (meditation, the one drill with no motion in it, because it is the day the
sword is not touched). A man in the infirmary stands among them faded and not working, because the
yard is where the player counts who is available today.

Each man is given his own offset into the cycle, or eight men press to the same beat and the ground
reads as one drill performed by a chorus. The ground holds eight; past that the roster sheet is the
screen for reading a whole roster. The figures are rebuilt when the roster can have changed — the same
moments the strip is reprinted — and not per frame.

The press-ups are what `RigPose.RootOffsetY` was added for: a body laid flat pivots on the feet and
ends up lying *on* the ground, with the arms that are meant to be holding it up reaching down through
it. The lift is applied before the topple, so it is straight up and down in the scene whatever the
body is doing, and every other pose leaves it at zero.

### What he wears and carries

`WarriorKit` (`src/Domina.Presentation/WarriorKit.cs`) is the second set of dials, beside the look:
the look is the man and never changes, the kit is what he happens to have on today. It carries a
**weapon shape** (blade, short blade, long blade, spear, club, hook, empty hands) and a **plate step**
per region (bare, cloth, plate, the smith's plate), and the rig draws both — a cuirass over the torso,
sode off the shoulders of an ō-yoroi, a kabuto with its neck guard, sleeves down the arms, suneate on
the shins. The shape is for the pose; the weapon itself is drawn by its name (`WarriorRig.Carry`).

- **It is read off the core, never guessed.** The weapon is `Warrior.UsableWeapon`, so a man who lost
  the arm his nodachi needed is drawn with empty hands, the same as he fights.
- **The plate is drawn on the man's own tint,** not in a lacquer palette of its own: the tint is what
  says which side a figure is on, and a kit with a colour of its own would read as a third team. The
  three steps differ in value, which survives being made small and being made grey.
- **Three steps, not the piece.** A kote and a heavy kote differ by a pixel at the size of a list
  chip; what has to read is bare, cloth, plate — and that the plate is the smith's.
- **The zero of every field is the old bare figure,** so a screen that knows only a name (a candidate
  at the stall, a viewer at the gate) passes nothing and gets what it always got.

Every plate is hung on the bone under it and **added last**, because the rig is addressed by child
index — a drawing slipped between a limb and the joint below it moves the elbow one place along and
the arm stops bending.

### Who came back

What the player wants from the aftermath is which of the four did not come back. The party travels with the
fight (`RoadFight.Party`) and the sheet reads those men off the roster **after** the books are
closed, so each of them gets the same card the roster prints: his face, his wound, his days in the
hut, or the vermilion bar of a man who did not walk back. The lines of the report are kept underneath,
because the expedition's own accounting is not about the men.

The days in the hut are one figure, the days he has **left** once the day has closed (`Homecoming`).
The fight writes a longer one down, and the day it was fought on heals part of it, so printing both
contradicted itself. Between two bouts of the last night no day closes, so the sheet says he is hurt
and names no days. A panel with nothing to say is not drawn, and the sheet is as tall as what it holds.

The market's rows carry the same card. A candidate was a line of text with a price on it, on the one
screen where the player is choosing a **man**; the bar on his card carries his talent, which is the
only thing about him that training cannot give him later. Beside the list the man under the hand is set
against the best man in the yard, in columns: what he has, what yours has, and the difference.

### Wide windows

The sheets, the title and the yard are laid out on a stage 1920 across that stands in the middle of the
window (`NightStage`), and what is behind them, the sky, the hills, the ground, the sea and the ropes of
the arena, is drawn on past it to both edges. Nothing the player reads or presses moves out there.

## Gaps — what the canvas has and the build does not

- **Kick chat, and the chat's goal switched on.** Twitch chat is read (in the table above: the fight's strip, the
  aftermath, the hut, the gate); Kick is not, and the settings sheet says so.
- **Sound.** There is none, so the settings sheet names the panel and leaves it unwired.
- **The three player-pressed ends of the tribunal (6f).** GDD §6 gives the verdict to the crowd, with
  an artificial crowd standing in when nobody is watching, so the hut prints what each end costs and
  the player's own act is to send the yard to bed.
- **The per-man pull-out (5b).** GDD §5 makes the order the party's; the confirm sheet states the cost
  first, as the design asks, but the order it gives pulls everybody.
- **The shrine, the desk and the ledger (4e, 4f).** The canvas's lower boards (2a–4g) were not in the
  file that was handed over, so those destinations are not in the yard — nothing in the yard leads
  nowhere.
