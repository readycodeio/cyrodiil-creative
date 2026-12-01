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

- **An island a player.** A slab of 128 by 128 m, building room 128 m up and 16 m down, 2,000 pieces. Kept in SQLite,
  written as each change is made.
- **Building from the player's own view**, flying. The piece in hand hangs at the crosshair where it would stand.
  Pieces pass through each other freely: nothing is ever refused for touching a neighbour.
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

What is not in yet: other players on an island (the protocol and the server already send every change to every visitor,
but nothing brings a visitor to another's island), taking a whole house of the game's apart into its kit's parts,
standing a kit's part upright by itself (some kits are modelled lying down: tip the part with R or the precise tool),
and turning many pieces together round any axis but the upright one.

## Keys

| Key | What |
|---|---|
| B | Building on and off |
| H | Fly or walk (walking waits until the island's ground stands, some seconds after a load) |
| W A S D, Space, Ctrl, Shift | Fly: along the view, up, down, faster |
| Left mouse | Place the piece in hand |
| Right mouse | Remove the piece at the crosshair |
| Middle mouse | Take the like of the piece at the crosshair into the hand, turned and sized as it stands |
| M | Take the piece at the crosshair into the hand as itself, to put it down somewhere else. Again, or right mouse: back where it stood |
| N | The next piece of a row: the like of the last one stood, edge to edge with it, toward where the builder looks |
| 1 to 9, 0 | A slot of the bar into the hand, 0 for the empty hand |
| Q, E | Turn (15 degrees on the grid, 5 off it) |
| R | Next axis: around, tip forward, tip sideways. Held: straight and whole again |
| X, C | Smaller, bigger |
| F, V | Raise, lower |
| Alt (held) | Keep the piece at the height it has |
| G | Grid: whole, half, quarter tile, off |
| Z, Y | Undo, redo |
| T | The last piece placed, as it stood |
| L | Everything of the page away, and back: for a look at the island alone |
| P | The precise tool, and back |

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
| Z, Y | Undo, redo |
| Esc | Let go of what is picked, then leave. P leaves at once |
| Tab | The catalogue |

## Layout

| Path | What |
|---|---|
| `src/CyrodiilCreative.Common` | What both halves read: the RPC contract (`CreativeContracts`), an island's shape and frame, a piece's spot and its wire form, the grid, the aim, the flight, and the catalogue of pieces (`Pieces/pieces.tsv`, built in) |
| `src/CyrodiilCreative.Server` | The islands (`Islands/`), the rules of building (`Building/BuildDesk`), the store (`Storage/IslandStore`), `config.json` |
| `src/CyrodiilCreative.Client` | The island in a game (`Islands/IslandModel`), the tool (`Building/BuildTool`), its keys (`BuildKeys`) and its page (`BuildOverlay`), the flight |
| `ui/` | The page: Vue 3 and Vite. The HUD and the catalogue |
| `tools/catalogue/` | Builds the catalogue's two files from the asset catalog's bundle, the fires (`fires.mjs`) and the house kits (`kits.mjs`) |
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
the island is in the mode's own store, and the rest starts as the game's does at every visit.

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
cd ui; npm run dev      # http://127.0.0.1:5183, and #catalogue, #idle, #full, #empty for other scenarios
npm run shots           # pictures of every scenario into ui/test-results/shots, "npm run shots -- all" for every size
```

### The SDK

The code compiles against the six `ReadyM.SDK.*.nupkg` packages in `.sdk/`, one version of them, named by
`nuget.config`. The client half needs the SDK of oblivion-mod's `rp-framework` branch (`ILocalProps`, `ICamera`,
`ILocalCharacter`, key binds that come before the game). A server must be built with the same SDK: `pack.ps1` refuses
another. The chat mod's client API comes from nuget.org (`ReadyM.Oblivion.Chat.Client`). It asks for the released SDK
1.2.0, which NuGet counts as newer than a build of the branch, so the client project silences that one warning
(NU1605) and uses the SDK of `.sdk/`.

### The catalogue

`tools/catalogue/build.mjs <bundle>` reads the props of the [OB:MP asset catalog](https://catalog.obmp.readym.io)'s
bundle and writes `src/CyrodiilCreative.Common/Pieces/pieces.tsv` and `ui/src/data/catalogue.json`. It leaves out what
there is nothing to build with: collision helpers, quest triggers and markers, the developers' test pieces, and meshes
the game ships untextured. Both are in the repository, so a clone builds without the bundle. The catalogue page shows each piece's picture from the public catalog site. Without
a connection a piece shows its name.

A piece's key is kept by every island that holds it: never change what a key means. The tool holds to it: it reads
the `pieces.tsv` that is there first and writes nothing when a key of it would be gone or would stand as something
else, unless `--allow-drop` or `--allow-remap` says that is meant. The catalogue itself refuses a key written twice.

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
| `hideFlyers` | A flying player's character is drawn by nobody (see below) |

## Not checked in the game

Seen working in one session: the slab stands and is lit, the shipped origin is open water off the coast, the player
arrives on the island, the tool's keys and Tab are heard, and the catalogue's pictures load from
`https://catalog.obmp.readym.io` in the game's browser.

Still open, in the order to check them:

0. **What the cleanup of the code changed**, none of it run in the game:
   - a click with Alt, Ctrl or Shift held places, removes and picks (the binds are registered for every set of them);
   - a piece that is walked through, and a fire, is found by the crosshair and by the cursor (by its box);
   - a change made before the server answered the last one stays as made, a copy can be moved or removed at once,
     and a refused change falls back to what the server holds (`IslandDraft`);
   - L and then P shows the precise tool's page;
   - the gizmo and the box drawn round pieces sit on the pieces (the view's eye is where two of its lines cross);
   - H does not set a flyer down before the server would let them walk, and a piece let fall says why it did not;
   - the server's side: a game that asks again for the same pawn, more changes than one game may ask in a while
     (`TooFast`), a player the platform would not put in their island's world (kicked, with an error in the log).
1. **What SDK `1.2.0-rp.d7b38c78` brought** (the repository is on `1.2.0-rp.1ca78aca` since), which everything below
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
6. **Worlds of their own.** Written against the platform's code and its test mod, run in no game: that a player
   put in a dimension as they connect joins the island's world with no reload (the server's log says
   `Island #... stands in a world of its own`, and the platform's `... created` and `... moved from ... to ...`), that
   the island and the character's arrival are as before in it, that two players do not see each other, and that
   the world goes as its player leaves (`... is empty`, `... deleted`).
7. **The mouse.** The platform cannot take mouse buttons from the game: a click is heard by the mod and by the game
   both, and the game swings the character's arm (its log shows the swings). `hideFlyers` hides a flying character so
   none of it shows. Is that enough, and does anything else react to the clicks?
8. **Ctrl**, down in flight, cannot be taken from the game and also toggles its sneaking.
   **The view rocked in flight**, up and down by 5% of the screen's height every 1.6 s, and stood still on foot
   (measured on a recording of 2026-11-30). It was the game's: a character the server holds frozen has no movement
   mode, the game takes it to be in the air, and its settings name a camera shake for that (`BP_InAirCameraShake`).
   A mod cannot change that. SDK `1.2.0-rp.3ffe6f38` holds a frozen character's state machine in the game's
   standing state, so that the game does not take it to be in the air at all (`LocalPlayerMovementControl`). Seen in
   the game on 2026-11-30: the view no longer rocks, the game's log says
   `The state machine of ... is held in State.Character.Locomotion.OnGround.Idle` as the flight starts and
   `... runs again` as it ends, and after the flight the character casts and swings again. Not looked at: that the
   body stands instead of falling in third person. A held character takes none of the game's character states, so
   the arm's swing on a click and the sneaking on Ctrl (points 7 and 8) may be gone in flight as well: the log of
   that session has no swing in flight and one on foot, nobody looked.
   **Going from flying to walking** dropped the character, which cried out as it landed though it takes no harm. The
   flyer is now set down first, onto what is under it (`Flight.Land`): not run in the game.
9. **How smooth it is with a full island.** With a handful of pieces it runs well. Not measured: an island of
   hundreds of pieces. The platform holds a solid piece back until the pawn has settled, 5 seconds after a join or a
   load, and then stands every one of them in a single tick (`PropControl::Tick`): a big island comes up in one frame.
   Spreading that is the platform's to do, a mod cannot.
10. **How many pieces an island can hold.** Each piece is an actor of its own. The limit of 2,000 is a guess until an
    island of that size has been stood in a second player's game.

## Conventions

Lines end with LF. No em-dash anywhere: a test checks both. Comments say why, in plain sentences.
