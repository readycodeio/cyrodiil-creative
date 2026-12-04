# Cyrodiil Creative

Creative building for [OblivionMP](https://docs.ready.mp/oblivion-mp/docs/what-is-oblivion-mp), multiplayer Oblivion
Remastered on the ReadyM platform. Every player gets an island of their own, flat to begin with, and builds on it with
the game's own pieces: about 9,000 of them, from fort walls and Ayleid columns to chairs, braziers and trees.

It is a server mod with a client half, a server half and one page over the game.

## Status

A first playable: one player has built on an island in the game. What is checked outside the game and what was seen
in it are two different things:

- **Outside the game:** the C# tests and the page tests pass, and the packed mod starts on a real Linux server
  (`tools/smoke/run.ps1`): the server loads its DLLs, its SQLite library and its config, and makes the island store.
- **In the game** (at 3440x1440): the slab stands, the player arrives on it, pieces stand at the crosshair, the bar and
  the catalogue show with their pictures, and the view of a flying builder stands still.

Much of the code is newer than the last session in the game: what of it has not run there is under
[Not checked in the game](#not-checked-in-the-game).

What is in:

- **An island a player.** A slab of 128 by 128 m, building room 128 m up and 16 m down, 2,000 pieces. Kept in SQLite
  through EF Core, written as each change is made.
- **Building as in a creative mode** ([audit](docs/audit-controls-2026-12-03.md)). The player sees their character
  (third person, F5 for the others), walks, and flies with Space twice. Building is on as they arrive on an island they
  may build on. The piece in hand hangs at the crosshair where it would stand. Pieces pass through each other freely:
  nothing is ever refused for touching a neighbour.
- **A grid on the game's own measure.** A tile is 128 game units, what the game's building kits are modelled on, so a
  kit's walls and floors meet without gaps. Whole, half and quarter tiles, or off.
- **Turn, size, raise.** Any of three axes, sizes from 0.1x to 10x, a height that can be held while a row is laid.
- **Pick, remove, undo, redo.** The crosshair takes a piece away or takes its like into the hand.
- **A catalogue** of every piece by style pack and by words, with pictures, and a bar of nine under the keys 1 to 9.
  Chips narrow it to a kind (structures, furniture, containers, doors, lights, plants) and a size, or put the pieces
  the game's own world places most first.
- **Moving what stands.** M takes the piece at the crosshair into the hand as itself, and the next press puts it down
  somewhere else. N stands the next piece of a row, edge to edge with the last at any angle.
- **Lights and fire.** A light form stands as the game's own candle or lamp, which shines and burns. Seven fires of
  the Remaster's (a campfire, a hearth's fire, a torch's flame) are pieces too, each with a light of the catalogue's
  own. A plant is walked through.
- **House kits.** The parts of the game's own town houses, a kit a house: the walls, roofs, floors, beams and insides
  of Bruma's houses, the town house, Anvil's coastal cottages and town house, 467 parts in 11 kits. They are bare
  meshes and no forms, so the asset catalog has no pictures of them: the game draws each as the page first shows it.
- **The precise tool** (P): the mouse's cursor in place of the crosshair, for the builder who wants a piece exactly
  so. A click picks a piece, Ctrl and a click picks more, a drag draws a box round several. A gizmo over what is
  picked moves it along an axis or turns it round, snapped to steps the panel sets, and everything picked changes
  together as one step of undo. Duplicate, drop to the floor, walk through, a list of the island's pieces by name. The
  right mouse button held, or Tab, gives the mouse back to the game to look and fly.
- **Changes show at once.** A piece stands in the builder's game ahead of the server's answer, and is taken back if the
  server refuses it.
- **The island's settings.** The catalogue's Islands tab, the owner's alone, lists the island's sections in its left
  column as the Catalogue tab lists the packs, each with how it stands (the weather, how many backups are saved, who may
  come), and shows the one picked beside it. It opens on the section it was last on.
- **The island's weather.** In Weather the owner holds the island in a weather (clear, cloudy, overcast, fog, rain,
  thunderstorm, snow) for everyone on it, or gives it back to the game's own. Kept with the island. Each weather shows
  the catalog site's picture of it, and the world shows through the tab, so a change is seen as it comes. The time of
  day is one clock for the whole server and not the island's to set.
- **Favourites and Recently used.** A tile's star keeps a piece in Favourites (200 at most), and Recently used lists
  the last 50 pieces placed. Both are the account's, kept on the server for every machine it plays on, over the packs
  in the catalogue, and searched and filtered as a pack is.
- **Backups.** Three slots in the Islands tab's Backups: a slot saves the island's pieces and its weather under a note
  (Enter saves it, Esc lets it go), says how it differs from the island now, is saved over or emptied after a question,
  and is brought back by holding its button. Bringing one back changes only what differs, for everyone on the island,
  who are put in flight first, and ends everyone's undo and redo. Two saves are five seconds apart at least, two
  bringings back ten. Never the island's other settings. An island with no pieces is not saved, but can be brought
  back to a slot. What the server refuses is said over the catalogue while it is open.
- **Saved groups.** In the precise tool, 2 to 250 pieces picked are saved as a group under a name (Save as group, or
  Ctrl+G), with each piece's place round the group's bottom centre, turn, size and whether it is walked through. The
  account keeps 50, on the server, for every island; Saved groups in the catalogue's Yours shows them as cards (the
  picture of the largest piece, the size, the pieces), renamed and deleted there. A click puts a group in hand: it
  hangs at the crosshair whole, turns with Q and E round the upright line, raises with F and V, and a click stands all
  of it as one placing, one step of undo, or nothing when the island has no room or a piece would stand outside it. It
  stays in hand for the next one. P right after a stamp picks its pieces.
- **Who may come.** In the Islands tab's Access the island is private (as a new one is), by invitation (those asked,
  while the owner is there) or public. Anyone else on it is sent home with a click, or barred after a question in their
  row, which keeps their account out until the bar is taken back from "Barred". A change that would send people home
  asks first, and the question goes once they have all gone. "Guests arrive here" has everyone who comes from elsewhere
  arrive where the owner stands over the slab, looking the way they look; Reset puts it back over the middle of the
  slab. The island card shows a sealed letter or an open gate by its name while the island is not private. Kept with
  the island; a backup never changes it.
- **Visiting** ([plan](docs/plans/06-visiting-and-co-builders.md)). The Islands tab's Visit islands lists the islands
  the player may go to: those they were invited to, those they build on whose owner is connected, then those open to
  anyone (of an owner not connected only with 10 pieces or more, 50 at most, those with people on them first), each with
  its weather's picture, who is on it, its pieces and Visit. A private island is never listed. Visit loads the island,
  and the player arrives where its owner set, in flight. Away from home the HUD says VISITING and the island card
  "Valen's island"; B opens the Islands tab, where Back to your island is at the top. Eight at most on an island: the
  owner's place is always kept. Under the island card, "Martin came" as someone comes.
- **Inviting.** The owner invites a connected player from the access card. The invited player's line says so at the top
  of the screen for twenty seconds, and the invitation waits in their Visit islands for five minutes, letting them on
  an island by invitation while the owner is there. Never onto a private island. One still on the island as it ends
  stays until they leave; after that only a new invitation lets them on.
- **Co-builders.** The owner lets someone on the island build (Co-builder in their row), up to 16, kept with the island
  and listed on the access card. A co-builder builds only while the owner is on the island, with their own bar,
  favourites, saved groups and undo; the owner's undo never takes their change back, and nobody's undo takes away or
  moves a piece another builder moved since. They move or remove 20 pieces at most at once, have no Pick all, and never
  change the weather, backups or access. As the owner leaves, their building ends, what they held is let go, and a line
  says why; another says when they may build again. Visit and Back to your island end building at once, and nothing is
  built until the other island has loaded: every island stands in the same place.
- **First steps** ([plan](docs/plans/07-first-steps.md)). The first time an owner arrives on their own island, after a
  moment of open sky, black bands slide in, the game darkens, and a card says what the island is, that building is on at
  once (the mouse places and removes, Tab opens the Catalogue), and that Space twice flies. Then, on an island with no
  pieces, a small checklist under the island card ticks itself off: a piece placed, turned, the Catalogue opened; done,
  it glows and goes, once the HUD shows it. The first time the precise tool opens, a card of its own. Each once an
  account, kept on the server, so never again on another machine; an owner who had built before never sees the welcome
  or the checklist. Space, Enter, Esc or a click closes a card, and only as the key comes up again, so nothing of it
  reaches the game; a key held as the card rose does nothing. A card never rises over a menu of the game's own, and a
  "?" in the Catalogue's header and in the precise tool's panel shows it again.

What is not in yet: taking a whole house of the game's apart into its kit's parts, standing a kit's part upright by
itself (some kits are modelled lying down: tip the part with R or the precise tool), and turning many pieces together
round any axis but the upright one.

## Keys

| Key | What |
|---|---|
| B | Building off and on (it is on as the player arrives on an island they may build on). On an island the player may not build on: the Islands tab, with the way home |
| Space twice | Fly, or come down onto what is under the flyer and walk (walking waits until the island's ground stands, some seconds after a load). The first press is the game's jump |
| W A S D, Space, Ctrl, Shift | Fly: along the view, up, down, faster. Ctrl held down onto the ground lands there |
| Left mouse | Place the piece in hand, or all of the saved group in hand |
| Right mouse | Remove the piece at the crosshair. With a saved group in hand: let it go |
| Middle mouse | Take the like of the piece at the crosshair into the hand, turned and sized as it stands |
| Mouse wheel | The next or the last slot of the bar, round |
| M | Take the piece at the crosshair into the hand as itself, to put it down somewhere else. Again, or right mouse: back where it stood |
| N | The next piece of a row: the like of the last one stood, edge to edge with it, toward where the builder looks |
| 1 to 9, 0 | A slot of the bar into the hand, 0 for the empty hand |
| Q, E | Turn (15 degrees on the grid, 5 off it). A saved group turns round the upright line alone |
| R | Next axis: around, tip forward, tip sideways. Held: straight and whole again |
| X, C | Smaller, bigger |
| F, V | Raise, lower |
| Alt (held) | Keep the piece at the height it has |
| G | Grid: whole, half, quarter tile, off |
| Ctrl+Z; Ctrl+Y or Ctrl+Shift+Z | Undo, redo |
| T | The last piece placed, as it stood |
| F5 | The view: first person, third person, third person further back |
| F1 | Everything of the page away, and back: for a look at the island alone |
| H | The key hints away, and back; the page keeps which for the next start. The hand's keys are under the bar, the mode's (B, Space twice, Tab, P, F5, F1, flight) in a column at the right |
| P | The precise tool, and back. Right after a saved group was stamped: with its pieces picked |

While building, the mouse's buttons and wheel, F1, F5 and the tool's keys are taken from the game, which otherwise
attacks and blocks on the buttons, switches the view on the middle one, and opens its menus on Tab and F1. B, Space and
H are heard and still reach the game, which jumps on Space. Building off, every key is the game's again.

In the precise tool the page has the mouse and the keys:

| Key | What |
|---|---|
| Left mouse | Pick the piece under the cursor. With Ctrl or Shift: one more, or one less. A drag: every piece in the box |
| Right mouse (held), Tab | The game has the mouse and keys: look and fly. Tab again: back to the cursor |
| A drag on the gizmo | Move along that axis, or turn round the upright one. With Ctrl: leave what is picked and place a copy |
| W A S D, arrows | Move what is picked a step: W is away from the builder |
| F, V | Raise, lower |
| Q, E, mouse wheel | Turn what is picked together, round its middle |
| X, C | Smaller, bigger |
| T, R, G | The gizmo: move or turn. Its axes: the world's or the piece's own. The grid |
| Space | Let the one picked piece fall onto what is under it |
| K | Walked through, or blocking the way |
| Ctrl+D, Ctrl+A, Delete | Duplicate, pick all, remove |
| Ctrl+G | Save what is picked as a group |
| Ctrl+Z; Ctrl+Y or Ctrl+Shift+Z | Undo, redo |
| H | The key hints away, and back |
| Esc | Let go of what is picked, then leave. P leaves at once |

On a guide's card the page has the mouse and keys: Space, Enter, Esc or a click closes it, as the key comes up again.
A key held as the card rose does nothing until it comes up.

## Layout

| Path | What |
|---|---|
| `src/CyrodiilCreative.Common` | What both halves read: the RPC contract (`CreativeContracts`), an island's shape and frame, who may come to it (`Islands/AccessWire`), visiting and the islands listed (`Islands/VisitWire`), a piece's spot and its wire form, a saved group's (`Pieces/GroupWire`, `Building/GroupStamp`), the grid, the aim, the flight, and the catalogue of pieces (`Pieces/pieces.tsv`, built in) |
| `src/CyrodiilCreative.Server` | The islands (`Islands/`), putting a player on one, a visit, the way home and sending one home (`Islands/IslandGate`), who is on each and what they may do there (`Islands/IslandPeople`), the islands to visit (`Visiting/IslandDirectory`), the rules of building (`Building/BuildDesk`), the islands' backups (`Backups/IslandBackups`), who may come onto them, invitations and co-builders (`Access/IslandAccess`), the accounts' piece lists, saved groups, guides seen and nicknames (`Accounts/AccountLists`, `Accounts/AccountGroups`, `Accounts/AccountGuides`, `Accounts/Nicknames`), the store (`Storage/IslandStore`), `config.json` |
| `src/CyrodiilCreative.Data` | The store's tables as EF Core rows (`IslandsDb`) and their migrations (`Migrations/`), which the store applies as it opens the file. A file made before the migrations (schema 1 to 3 in `user_version`) is refused: move it away |
| `src/CyrodiilCreative.Client` | The island in a game (`Islands/IslandModel`), the tool (`Building/BuildTool`), a saved group in its hand (`GroupHand`), its keys (`BuildKeys`) and its page (`BuildOverlay`), going to other islands (`OwnVisits`), the guides seen (`OwnGuides`), the flight |
| `ui/` | The page: Vue 3 and Vite. The HUD, the catalogue, the precise tool's panel and the guides (`guides.js`) |
| `tools/catalogue/` | Builds the catalogue's two files from the asset catalog's bundle, the fires (`fires.mjs`), the house kits (`kits.mjs`) and the list of pieces the game's line cannot hit (`nohit.tsv`) |
| `tools/smoke/` | Starts the packed mod on a real server and reads its log |
| `tests/` | The C# tests |
| `.sdk/` | The SDK packages the code compiles against |

### How an island reaches a game

A piece is named by its catalogue key (the game form's editor id) and stands in the island's own measures: centimetres
from the middle of the top of its slab. So an island stands the same wherever the server puts it.

Each island in use stands in a world of its own: a dimension of the platform's (SDK `1.2.0-rp.1ca78aca` brought them)
over every area, made as the island's first visitor comes and deleted by the platform once nobody is in it
(`IslandWorlds`). So every island stands in the same place, and nobody meets another island's players or what they
did to the game's world. A player is put in their island's world as they connect, before their game joins an area;
one found outside it later is put in it again, and the platform has their game reload. Such a world is not saved:
the island is in the mode's own store. It is not seeded either (`DimensionOptions.Seed` off), so the server holds none
of the game's own actors and things in it: seeded, every island's world took a copy of all of them (2,242 actors the
one visitor's game then ran, 10,110 other refs, about two seconds of the server's one thread at each first visit).

The weather is an area's, and each island's world has its own area, so each island can be held in a weather of its
own (`IslandSkies`): put on the area as it comes into use and as the owner changes it. A game applies the area's
weather over its sky and rolls no other while it holds it. The game of the area's master client still says what its
sky shows whenever that differs, and says the weather before for a moment after a change: a report of another weather
than the island's is refused. Given back to the game's own, the weather already set stays until the island's world is
made anew, at the next visit.

A game asks for its island after every new pawn (a join, the end of a load). The server answers with the island whole
and from then with changes only, a piece at a time. Each game stands the pieces itself, as meshes of its own
(`ILocalProps`), since a prop the server places for everyone would stand in every player's world.

## Build and run

Requirements: .NET SDK 10, Node.js 22 or newer, PowerShell 7, and for the smoke test Docker.

The server must run the platform's chat mod (`OblivionMP.Chat`, which a server package ships): the mod asks it whether
the chat's line has the keyboard, so that typing there does not turn a piece or undo a change.

```powershell
./pack.ps1 -PackOnly       # the mod into out/mods/CyrodiilCreative
./pack.ps1 -PackOnly -Test # the tests first
./pack.ps1 -ServerDir <an unpacked oblivion-server-* folder>   # build and install, with the build's config.json
```

Tests on their own:

```powershell
dotnet test tests/CyrodiilCreative.Tests
cd ui; npm ci; npx vitest run
./tools/smoke/run.ps1 -ServerDir <an unpacked oblivion-server-* folder>   # after ./pack.ps1 -PackOnly
```

The page in a browser, with a stand-in for the game behind it:

```powershell
cd ui; npm run dev      # http://127.0.0.1:5183, and #catalogue, #island, #backups, #access, #visit, #invite, #visitor, #here, #cobuilder, #groups, #stamping, #savegroup, #welcome, #guideagain, #preciseguide, #checklist, #idle, #full, #empty for other scenarios
npm run shots           # pictures of every scenario into ui/test-results/shots, "npm run shots -- all" for every size
```

### The SDK

The code compiles against the six `ReadyM.SDK.*.nupkg` packages in `.sdk/`, one version of them, named by
`nuget.config`. The client half needs the SDK of oblivion-mod's `rp-framework` branch (`ILocalProps`, `ICamera` with
the game's views, `ILocalCharacter`, key, mouse button and wheel binds that come before the game). A server must be
built with the same SDK: `pack.ps1` refuses another. The chat mod's client API comes from nuget.org
(`ReadyM.Oblivion.Chat.Client`). It asks for the released SDK 1.2.0, which NuGet counts as newer than a build of the
branch, so the client project silences that one warning (NU1605) and uses the SDK of `.sdk/`.

### The catalogue

`tools/catalogue/build.mjs <bundle>` reads the props of the [OB:MP asset catalog](https://catalog.obmp.readym.io)'s
bundle and writes `src/CyrodiilCreative.Common/Pieces/pieces.tsv` and `ui/src/data/catalogue.json`. It leaves out what
there is nothing to build with: collision helpers, quest triggers and markers, the developers' test pieces, and meshes
the game ships untextured. Both are in the repository, so a clone builds without the bundle. The catalogue page shows each piece's picture from the public catalog site. Without
a connection a piece shows its name.

A line of `pieces.tsv` is a key and an asset, and then what else holds of the piece: `walk` (walked through: a plant, a
fire), `light=red,green,blue,reach` (a fire's light) and `nohit`. The crosshair and the precise tool's cursor find a
piece by the game's line through the screen (`ILocalProps.TryTraceScreen`, on Visibility without complex collision),
which hits only a mesh's simple collision. A `nohit` piece is one whose mesh has none in the game itself: shrubs,
ferns, ivy, roots, cobwebs, the bodies of some doors, some parts of the house kits, 100 pieces in all. The mode finds
those by their boxes, as it does a fire and a piece walked through, and no other piece: the line through an arch would
find the arch's box. `tools/catalogue/nohit.tsv` lists them and says how they were found, from the game's cooked
packages; the tool reads it.

A piece's key is kept by every island that holds it: never change what a key means. The tool holds to it: it reads
the `pieces.tsv` that is there first and writes nothing when a key of it would be gone or would stand as something
else, unless `--allow-drop` or `--allow-remap` says that is meant (`nohit` may change: it is how a piece is found, not
what it stands as). The catalogue itself refuses a key written twice.

## Configuration

`mods/CyrodiilCreative/server/config.json`:

| Key | What |
|---|---|
| `database.path` | The SQLite file. Not absolute: from the server's own folder. Outside the mod's folder, which a deploy replaces |
| `island.area` | The area every island stands in (`L_Tamriel`). The server cannot move a player to another area |
| `island.originX`, `originY`, `originZ` | The middle of the top of every island's slab, in centimetres. Shipped: over the Abecean Sea south-west of Anvil |
| `island.side`, `height`, `depth` | The slab's side, the building room over it and under its top |
| `island.mostPieces` | The most pieces an island holds |
| `island.arrivalHeight` | How high over the slab a player arrives |
| `noHarm` | Nobody takes harm |
| `hideFlyers` | A flying player's character is drawn by nobody. Off as shipped: the builder sees their character |

## Not checked in the game

Seen working in one session: the slab stands and is lit, the shipped origin is open water off the coast, the player
arrives on the island, the tool's keys and Tab are heard, and the catalogue's pictures load from
`https://catalog.obmp.readym.io` in the game's browser.

First, the controls of the [audit of 2026-12-03](docs/audit-controls-2026-12-03.md), none of it run in the game. They
need the platform's build they were written against: the SDK in `.sdk/` is `1.2.0-rp.c5cf78c4`, oblivion-mod's
`rp-framework` at `c5cf78c4`, packed on this machine, and the game needs that build's mod as well as the server its
SDK:

- the view is third person as the game comes up, and after a load the view the player had; F5 goes through the three;
- arriving, the player hangs in the air until the island stands, then comes down onto it and walks; after a backup
  is brought back, which puts everyone in flight, the same once the island has risen again, and not before; Space twice
  flies, twice again comes down, and Ctrl held down onto the ground lands there, each time without the game's cry of a
  fall (the game's middle of a character is taken to be at most 110 cm over its feet, `FlightRules.MiddleHeight`);
- Ctrl never crouches the character while building or flying, Ctrl+Z neither, and the Ctrl of an undo does not take
  a flyer down (Ctrl goes down only once held 0.2 s alone, `FlightRules.DownAfterSeconds`);
- a flyer faces where the camera looks, in third person and to the others, and nobody's character is hidden;
- building is on as the player arrives on an island they may build on, B turns it off there, and a visit asked does
  not have it come back before the load;
- a click while building places, removes or copies and the game does nothing with it: no swing, no guard, no change
  of view, with Alt, Ctrl or Shift held too, and a double click alike; the wheel goes through the bar and does not
  zoom the game's camera; F1 hides the page and opens no menu; F5 saves nothing, and Ctrl+Shift+F5 reloads the pages
  without changing the view;
- in the precise tool, while looking round, a click does nothing at all; H hides the hints there too.

Still open, in the order to check them:

0. **What the cleanup of the code changed**, none of it run in the game:
   - a piece that is walked through, a fire, and a piece whose mesh the game's line cannot hit (`nohit`: a shrub, a
     cobweb, a door's body) is found by the crosshair and by the cursor (by its box);
   - a change made before the server answered the last one stays as made, a copy can be moved or removed at once,
     and a refused change falls back to what the server holds (`IslandDraft`);
   - F1 and then P shows the precise tool's page;
   - the gizmo and the box drawn round pieces sit on the pieces (the view's eye is where two of its lines cross);
   - Space twice does not bring a flyer down before the server would let them walk, and a piece let fall says why it
     did not;
   - the server's side: a game that asks again for the same pawn, more changes than one game may ask in a while
     (`TooFast`), a player the platform would not put in their island's world (kicked, with an error in the log).
1. **What SDK `1.2.0-rp.d7b38c78` brought** (the repository is on later SDKs since), which everything below
   was written against and nothing of it has run on in the game: that light forms shine and burn, that a fire's
   effect plays where its piece stands and its light is the right brightness, and that pieces left alone turn Static
   (the game's log says so).
2. **Moving and rows.** M lifts the piece at the crosshair and the next press puts it down. N stands the next piece
   edge to edge: that the longer side of the game's measure of a mesh is the side a wall runs along.
3. **The precise tool.** That the page gets the mouse and keys as the catalogue does. That the right mouse button held
   gives them to the game and its release is seen (`IInput.IsKeyDown` on a button pressed while the page had the
   mouse): if not, Tab does the same. That the gizmo stands over what is picked: the page draws it where the mod
   works out each point shows, from a view read off three of the game's lines through the screen (`ScreenView`,
   `ILocalProps.TryTraceScreen`), not asked of the game a point at a time, which cost Cyrodiil Roleplay's gizmo most of
   its frames. That a drag
   along an arrow moves the way the arrow points and a drag round the ring turns the way the mouse goes, that the
   game outlines what is picked, and that Space lets a piece fall onto what is under it (`ILocalProps.FindRest`): the
   game's sweep says a piece that stands in another is blocked, and pieces here pass through each other freely, so a
   piece that touches a neighbour may not fall at all.
4. **The house kits' pictures** (`ILocalProps.DrawPicture`), half a second each, and that a part stands as modelled.
5. **The slab underfoot.** One engine cube (`/Engine/BasicShapes/Cube`) at scale 128: that it is solid to walk on (H).
   It is plain grey: a mesh of the mod's own with a game material is the next step.
6. **Worlds of their own.** Seen with one player (2026-12-01): the world is made as they connect, the island and the
   arrival are as before in it, and it goes as they leave (the server's log says `Island #... stands in a world of
   its own`, and the platform's `... is empty`, `... deleted`). That world was a seeded one, and the frame rate was
   worse than before. Not seen: an empty world (`Seed` off, as it is now), whether the frame rate is back with it,
   what the game's own actors do where the server holds none of them (the place a character stands in before the
   island), and that two players on two islands do not see each other.
7. **The mouse.** Before the audit's SDK the platform could not take mouse buttons from the game: a click was heard by
   the mod and by the game both, and the game swung the character's arm (its log showed the swings), so `hideFlyers`
   hid a flyer. Now building takes them (see the audit's list above) and `hideFlyers` is off.
8. **The island's weather.** That a weather picked in the catalogue shows at once for everyone on the island and stays
   (the game's own weather does not take over), that it is there again at the next visit, and that the server's log
   has no stream of refused weather reports. Written against the platform's code (`WeatherSyncSystem`,
   `WeatherControl`), run in no game.
9. **The island rising after a load** ([plan](docs/plans/01-island-loading.md)). Needs the platform's build with
   oblivion-mod's `b1839d42`: that a big island rises over a few seconds with no frame over 33 ms (the game's log says
   `[PropControl] Stood <n> prop(s) in <ms> ms; the longest frame ...`), nearest first, plants and fires last; that the
   island card says RAISING ISLAND with the count; that building and walking wait for the whole island and then work;
   and that walls block after the 5-second re-stand. With the platform build the servers run now, the card shows
   RAISING for the 6 s the pawn takes to settle and the island still comes up in one frame.
10. **Ctrl**, down in flight, is taken from the game while flying (the audit's SDK), so it no longer toggles the game's
   crouch. **The view rocked in flight**, up and down by 5% of the screen's height every 1.6 s, and stood still on foot
   (measured on a recording of 2026-11-30). It was the game's: a character the server holds frozen has no movement mode,
   the game takes it to be in the air, and its settings name a camera shake for that (`BP_InAirCameraShake`). A mod
   cannot change that. SDK `1.2.0-rp.3ffe6f38` holds a frozen character's state machine in the game's standing state, so
   that the game does not take it to be in the air at all (`LocalPlayerMovementControl`). Seen in the game on
   2026-11-30: the view no longer rocks, the game's log says `The state machine of ... is held in
   State.Character.Locomotion.OnGround.Idle` as the flight starts and `... runs again` as it ends, and after the flight
   the character casts and swings again. Not looked at: that the body stands instead of falling in third person. A held
   character takes none of the game's character states, so the arm's swing on a click and the sneaking on Ctrl (points 7
   and 8) may be gone in flight as well: the log of that session has no swing in flight and one on foot, nobody looked.
   **Going from flying to walking** dropped the character, which cried out as it landed though it takes no harm. The
   flyer is now brought down first, onto what is under it (`Flight`): not run in the game.
11. **How smooth it is with a full island.** With a handful of pieces it runs well. Not measured: an island of
   hundreds of pieces as the platform now raises them, over a few frames (item 9).
12. **How many pieces an island can hold.** Each piece is an actor of its own. The limit of 2,000 is a guess until an
    island of that size has been stood in a second player's game.
13. **Favourites and Recently used** ([plan](docs/plans/02-favourites-and-recent.md)). That a star sticks and both
    lists are there again after the game is started anew, on another machine too; that placing (a click, N, a
    duplicate in the precise tool) fills Recently used and taking pieces into slots does not; that the server's log
    has no line saying the piece lists of a player could not be read. The store on EF Core runs on the Linux server in
    the smoke test, with no player.
14. **Backups** ([plan](docs/plans/03-backups.md)). That a save, an emptying and a bringing back answer at once, the
    slot stamps and a save sounds as a book put down; that bringing back an island of hundreds of pieces leaves alone
    the pieces that did not change (none blinks) and stands the rest through the island's rising, with no long frame;
    that the island card says RAISING and then "Island brought back"; that a visitor walking on a floor the backup does
    not hold is in flight before the floor goes, and does not fall (the server puts everyone in flight before it sends
    the change, and which of the two reaches a game first is the platform's); that Ctrl+Z does nothing after it; that
    the weather comes back; that all of it is there after the server restarts; and that after a reconnect the card
    shows once the server has sent the backups again, not before. The server's side runs in the tests, the card and a
    refusal over the open catalogue in the page's tests and pictures.
15. **Saved groups** ([plan](docs/plans/04-saved-groups.md)). That Ctrl+G and Save as group in the precise tool keep
    the picked pieces and say so; that the card's size is the group's as it stands; that a card's click puts the group
    at the crosshair, every piece where it stood, with a box round it that turns red at 1,995 pieces or past the
    island's edge, and that the line through the screen never aims at the group itself; that Q and E turn the whole
    group round its bottom centre and a group of walls saved on the grid stands on it again; that a group held still
    stands still and one moved has no long frame (a group of 250 moves 250 meshes whenever it moves more than half a
    centimetre); that a click stands all of it at once and Ctrl+Z takes all of it back; that a slot taken while a
    group's pieces are on their way stays in hand; that P right after picks the stamp; that renaming and deleting
    stick, and the groups are there after the game is started anew on another machine. The server's side runs in the
    tests (store, limits, refusals, a saved group's pieces stamped as the game stands them, as one undo), the hand's
    meshes against a stand-in of the game's props, the cards, the save card and the readout in the page's tests and
    pictures.
16. **Who may come** ([plan](docs/plans/05-access.md)). With one player: that a new island's card says Private, that
    a mode picked shows once the server has it and is there again after a restart, that the island card shows the
    seal or the gate, that "Guests arrive here" over the slab is taken and past its edge refused with a line over the
    catalogue, that the store's `accounts` table holds the player's nickname, and that the server's log has no error.
    That a player who comes onto the island from off it arrives at the spot set, looking the way the owner looked: the
    server writes the character's yaw with its position (`main.Rotation`), and that the game turns the view with it is
    unseen. Needs two players (item 17): that a guest sent home, barred or made to leave by Private is home after the
    load with the line saying why, arrives at their own island's spot, and that a barred one cannot come back.
    The server's side runs in the tests (the gate, sending home, a guest whose own island cannot be read kicked while
    the rest still go home, bars across a restart and named by the last nickname, the arrival spot, who is on the
    island told to the owner, nicknames cleaned), the card, the question, the line and the island card's sign in the
    page's tests and pictures.
17. **Visiting and co-builders** ([plan](docs/plans/06-visiting-and-co-builders.md)). Never run with two players. That
    Visit loads the game into the other island's world and the player arrives at its spot, in flight, with the island
    whole, and Back to your island the same at home; that the other players on it see each other and every change at
    once; that the island card says "Valen's island" and the chip VISITING or CO-BUILDER; that B opens the Islands tab
    for a visitor and the game's Tab still opens its own menu then; that an invitation's line shows for twenty seconds
    and the island waits in Visit islands; that "Martin came" shows as someone comes; that a co-builder builds while
    the owner is there, each one's Ctrl+Z takes back only their own, and building ends with a line as the owner leaves
    or drops, with nothing left in hand; that Visit and Back to your island end building at once and a click before the
    load places nothing on either island; that a co-builder's page never shows the owner's settings, not even for a
    moment after the load; that an eighth guest is refused and the owner still gets on; and that the server's log has
    no error. The server's side runs in the tests (the list, invitations and their end, co-builders across a restart,
    the room of eight, visits refused or unread, the roles told, nothing built on the way), the game half's in a test of
    the tool and of what a co-builder hears, the page in its tests and pictures.
18. **First steps** ([plan](docs/plans/07-first-steps.md)). With a new account: that the welcome rises a moment after
    the island stands, with the game's sound of a new place found (and from the "?" with none), and not over the
    inventory, the map or the chat's line; that while it is up B, H, the tool's keys, the flight and the mouse do
    nothing; that closing it with Space does not lift the flyer, with Esc does not open the game's menu, and with a
    click places nothing (the card closes on the key's release, and the game lets go of the input a frame after); that
    the checklist ticks on a placing, a turn and Tab, glows and goes; that the precise tool's card rises at the first P
    and the "?" brings each back; that none of it shows again after the game is started anew, on another machine too,
    and that an account that had built before this build never sees the welcome (the migration that marks it ran in the
    tests and on the smoke test's empty file only). That a card the page raised over a menu of the game's own is sent
    back (`CardAway`) rests on the game's cursor being reported a frame late, which nobody has watched.
    **Keys held as the welcome takes the input** (W to fly on, Shift to go faster, Space to rise): that the card does
    not close as one of them comes up (the game's browser says a held key down again and again, never as a repeat, and
    the card takes a key it hears down in its first 0.6 s for one held from before), and whether the game's own walking
    or flight is left stuck going on once the card is closed, since their releases went to the page and not the game.

## Conventions

Lines end with LF. No em-dash anywhere: a test checks both. Comments say why, in plain sentences.
