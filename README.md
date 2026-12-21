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
- **The island's size** (`IslandSizes`). In Size the owner makes the island small (64 m), medium (128 m, as every
  island was and a new one is) or large (192 m), for everyone on it and at any location. It changes at once, with no
  load: the island keeps its middle, and a new slab lies under the old one's pieces before the old one goes. The room
  over it stays 128 m high, and every size holds 2,000 pieces. No piece is ever lost to it: a size some piece would
  stand outside of lies flat and says how many are in the way, and an undo of pieces the island has no room for now is
  refused and kept until it is larger. An arrival point that is no longer on the island goes
  back to the middle. A backup does not hold the size, and one whose pieces need more room than the island has is
  refused until it is larger. Nothing over 192 m: the slab lies off Anvil's lighthouse, and by the 2006 game's terrain
  one of 256 m would have a corner in its headland.
- **Where the island stands.** Its owner picks a location (`IslandLocations` in Common, a key kept with the island):
  Start from scratch, the slab over the Abecean Sea every island began on, or a place of the game's own world, where
  the land is the island's ground as it lies, with what the game stands on it, and there is no slab. There are 301
  places, all in Tamriel, each a spot the game itself stands a character at, taken from the asset catalog's places:
  the first eight where a door of the game lets one out (Kvatch, which is the hilltop before the ruined city's gate
  and not the city's own small world spaces behind it, Anvil Lighthouse, Lake Rumare, Weatherleah, Bruma, Water's
  Edge, Shardrock and Niben Bay), and 293 map markers the catalog has a still of, where a fast travel ends:
  settlements, camps, inns and stables, landmarks, fort ruins, Ayleid ruins, caves, mines, Daedric shrines and
  cities. The first screen is nine tiles: Start from scratch, Kvatch, six places picked for the ground they give a
  builder (Lake Rumare, Weatherleah, Applewatch, Water's Edge, Shardrock, Varus Camp), and More places, with the
  game's own map of Cyrodiil on it, which opens every place: picture cards by name that scroll, a search by name,
  region or kind, chips for the ten regions and the ten kinds, the place picked large beside them as on the first
  screen, the arrows from card to card, and Esc back. A place's picture is the catalog site's still of it; from
  scratch's is drawn by the page. The first time an
  owner stands on an island with no pieces, "Where will you build?" is asked over the game, with from scratch picked:
  a moment after the welcome is closed, or a moment after the island stands for an account that saw the welcome
  earlier. Later the island's panel has it under Location: the section shows the place the island stands
  at, and Change location opens the places wide over the game, with Back or Esc to the narrow panel. A move
  of an island with pieces or guests asks first, and the question says so where the owner's arrival point goes back. A move changes nothing of the pieces, which are measured from the
  island's middle and stand the same way round it on the other ground, nor the weather, the backups or who may come;
  only the arrival point ("Set arrival point here") is the place's own again. Everyone on the island goes along
  through a load, and as anyone arrives at a place its name stands over the game for a moment. The panel's Visit tab says where
  each island stands and shows the place.
- **Kvatch without its gate and its wall.** A location may name things of the game's own world it stands without
  (`IslandLocations.Without`, written by hand in `Islands/without.tsv`): the server takes them out of the world of
  every island that stands there, as it makes that world (the platform's `IHiddenReferences`). Kvatch stands without
  270 references read from the game's plugins. Its gate to Oblivion and what came with it: the gate, its map marker,
  39 rocks and blades of the planes of Oblivion strewn down the road and inside the wall, and a stump. And the city
  as far as it is references: the 88 pieces of its wall, with the towers, the gate and the door in it, the 59
  pieces of the road's wall, the guards' barricade (20 spiked walls and the 36 unseen boxes that block the way
  round it), 10 posts, the vines and the two fires on the wall, a burnt body and the four rocks on top of the gate.
  Of the rocks of Oblivion the 14 talon rocks are probably drawn by the Remaster as foliage, which a hidden
  reference does not take: they may stay. Nobody brings any of it back. What stays at Kvatch: the buildings inside
  the wall, which are no references (the Remaster draws the city from outside as one actor of merged meshes,
  `BP_CVista_Kvatch_Large`, that nothing of the platform's hides yet), the burnt trees, stumps and logs, the
  hill's own rocks, and the scorched ground where the gate stood, which is the land's own.
- **Nobody of the game's own, and no quests** (`IslandQuiet`). The people and the creatures of the game's world are
  put away on every island, at every location, so nobody walks through a build, talks or attacks: Kvatch is without
  its guards and Water's Edge without its people. Their houses stay. No quest of the game's runs its script for
  anyone on the server, so none starts or moves on by itself. What a player summons stays theirs. `noNpcs` and
  `noQuests` in the config turn either off for the whole server.
- **The game's own things removed.** At a location the place comes with what the game stands there: rocks, walls,
  ruins, houses. A builder takes one away with the hold that takes a piece away: the right mouse button held for
  half a second with the crosshair on it. The game outlines none of its own things, so the page says it: a plate
  under the crosshair reads "Surroundings, hold to remove" while the aim is on one with an empty hand, and the
  hold's ring closes in amber where a piece's is red. What a press takes is decided as the button goes down: on a
  piece, pieces alone, as ever; on a thing of the game's, those alone, each next one after a hold of its own, so a
  sweep over pieces never eats the land behind them. It is gone for everyone on the island, at every visit, and it
  is a change like any other: Ctrl+Z brings the last one back and Ctrl+Y takes it again. The island's panel's
  Surroundings says how many are removed and brings all of them back with a held button, the owner's alone, as one
  change the owner's undo takes back. 1,000 at most at one location. Co-builders remove too and undo their own;
  visitors do not. What is removed is kept for the location (`island_cleared`, a ref id and the location's key):
  moved elsewhere the island finds that place whole, moved back the same things are gone again. A backup does not
  hold it. Not removed: trees, bushes and the rocks the Remaster draws as foliage, the land itself, and the people
  and furniture of a place, which the server holds as entities of its own (the tool takes only what the game's line
  says is the world, `ScreenHit.World`). The
  server cannot tell where a thing of the game's stands: it takes the builder's game's word for where the crosshair
  hit it, and holds that to the island's room, so a game that lies removes something far off, in the world of the
  island it builds on and in no other.
- **Building as in a creative mode.** The player sees their character
  (third person, F5 for the others), starts on foot, and flies with Space twice. Building is on as they arrive on an
  island they may build on. The piece in hand hangs at the crosshair where it would stand. Pieces pass through each
  other freely: nothing is ever refused for touching a neighbour.
- **On foot from the start.** A player arrives standing on the slab (`island.arrivalHeight`), held there until the
  island's ground stands in their game, about six seconds after a load: the HUD says "Arriving: you can walk in a
  moment", the keys move nothing, and then they walk. Space twice in that time makes it a flight of their own. The
  wait is the platform's: a solid prop a mod stands within moments of a load blocks nothing, so the platform stands
  the solid ones again once the character has been in the world for 5 seconds (`PropControl::PawnSettle` in
  oblivion-mod), and until then the slab and every floor on it are air. The mod waits a second longer
  (`IslandWorld.GroundSettleSeconds`) and holds the character meanwhile, who would fall into the sea.
- **A grid on the game's own measure.** A tile is 128 game units, what the game's building kits are modelled on, so a
  kit's walls and floors meet without gaps. Five sizes, from two tiles a step down to an eighth of a tile, or off.
  G tapped turns the grid off and on again at the size it had. G held shows the five sizes side by side over the bar,
  each by the length of its step (3.7 m down to 0.23 m), and the mouse wheel picks one while the key is down.
  Round the piece in hand: a see-through gold pad on its ground plan, and with the grid on its tile lines in a circle
  about 4.6 m round (each as long as the circle is wide there), with a finer step's own lines across the plan
  and a step past it, a third as thick and of a duller colour, so the two read as one grid with its divisions. The lines are dark on snow and the plain slab, light on the other grounds.
- **Turn, size, raise.** Round the upright line or tipped, sizes from 0.1x to 10x, a height that can be held while a
  row is laid. Q or E held goes on turning by itself, and with Ctrl a turn is one degree. With Ctrl held the wheel
  turns too, a notch a step: players looked for the turn on the wheel, where other building games have it, and the
  wheel alone is the bar's. F and V raise and lower, and so does the wheel with Alt held, up for higher.
- **Building on a level** (`BuildAim.FindLevel`). Alt held keeps what is in hand at the height it has, and it slides
  over that level: it stands where the aim's line crosses the level of its foot, wherever that is nearer than what
  the line hits. So a floor goes on past the edge of the floor beside it, from above and from below, and does not
  jump to the ground far under that edge, which is where the line ends and where a held piece used to go. With Alt
  held the middle button takes the height of the piece at the crosshair, and the hand keeps what it holds: what is
  in hand stands as high as that piece does, origin level with origin, as the game's kits are laid (a storey's
  floors and walls share a height). F, V and the wheel then move the level and the piece's own height with it, by
  the same steps: the piece keeps what it gained once Alt comes up, over whatever it then rests on. The Height chip says "locked at +366 cm", the level over the island's ground, and the
  plate under the crosshair says Match height where it says Copy. Players had said that building level with pieces
  stood at a height was hard: aimed at such a piece the hand's own went on top of it, and aimed beside it, down to
  the ground.
- **A tilt goes by where the builder looks** (`BuildTilt`), whatever way the piece was turned before. R picks what Q
  and E do: turn the piece round the upright line, tilt it forward, or tilt it sideways. Forward, E tips its top away
  from the builder and Q toward them. Sideways, E tips its top to their right and Q to their left. The piece turns in
  the world round a level line, the builder's right for forward and the way they look for sideways, and the view
  counts as the nearest of the piece's own four sides: a builder who stands a little off a wall's front still tips
  it round its own edge. In the view from above, forward is up the screen. A piece with its back to a wall (T) goes
  by the side it shows. A piece that stands on a surface (T) is tilted as it would be on a floor, and the surface's
  own lean comes on top. The hand keeps the yaw the builder gave the piece as the frame for this (the heading),
  since a piece tipped round both lines has another yaw in its numbers: so a step back undoes a step, and a piece
  brought back upright reads as upright. What is saved of a piece is its pitch, yaw and roll as before.
- **Holding to a surface.** T sets how the piece in hand holds to what the aim is on: not at all, standing on it
  (its own up is the way the surface faces: a candle stands out from a wall, a crate lies on a slope), or with its
  back to it (upright and turned to face away from a wall, as a torch in its holder). The builder's own turn is added
  to it. Such a piece stands where the aim is and not on the grid, and a saved group never holds to a surface. A
  piece taken into the hand as one stands (a copy, a piece being moved) has its turn already, so the hold goes off
  with it: T holds it to a surface again.
- **Past the island's edge** a piece aimed at the open sea slides out on the height of the island's ground and shows
  that it may not stand there. It does not jump back before the builder's face: only a look that is level or up, at
  the open air, has the piece hang a fixed way ahead, for a floor over nothing.
- **Pick, remove, undo, redo.** The right mouse button held for half a second on the piece at the crosshair takes it
  away, with a ring closing round the crosshair meanwhile, and held on, each next piece the crosshair comes onto after
  a hold of its own. A click of it takes nothing away: it only lets go of what the hand carries. The middle mouse
  button takes the like of the piece at the crosshair into the hand.
- **A catalogue** of every piece by set and by words, with pictures, and a bar of nine under the keys 1 to 9. The
  Pieces window asks two questions, each once. Its left column says where a piece is from, its set: the fort ruins,
  the Ayleid ruins, the castles, the Imperial City, the towns and farms, the house kits, the homes of the upper, the
  middle and the lower class, the temples and graves, the caves and mines, the prison and sewers, the planes of
  Oblivion, the Shivering Isles, the ships, the wilderness, and General for what is of no one place (a candle, a
  sack). Its chips say what a piece is, its kind (structures, doors, furniture, containers, lights,
  decoration, traps and switches, plants, rocks and rubble), and how big. No word stands in both, so
  Everything and the Furniture chip is every chair of the catalogue, and the Castles and the Doors chip a castle's
  doors. A kind's chip says how many pieces it would show as the set, the words and the size stand, and a chip that
  would show none lies flat. The order the pieces come in is a control of its own beside the chips: by set, the
  pieces the game's own world places most first, by name, or the smallest first. A tile says its piece's name, which
  leads with what the piece is ("Courtyard Wall" for the game's `RF1xCrtyrdWall`), then where it is from (its set,
  or the part of it: a town, a region) and its size in metres. Search reads the name, the set, the part and still
  the game's own id, so "rf1x" and "ICBasement" find what they found. Tab brings the window back as it was left: the
  set, the words searched (picked whole, so typing starts a new search), the chips, the order, and how far it was
  scrolled.
- **Moving what stands.** M takes the piece at the crosshair into the hand as itself, and the next press puts it down
  somewhere else.
- **Rows.** N stands the next piece of a row, edge to edge with the last at any angle, and the row goes on the way it
  began. Held, N shows the next piece where it would stand, on the side of the last one nearest the way the builder
  looks (on along it, out from its face, onto its top or under it), and stands it there as the key comes up.
- **Lights and fire.** A light form stands as the game's own candle or lamp, which shines and burns. Seven fires of
  the Remaster's (a campfire, a hearth's fire, a torch's flame) are pieces too, each with a light of the catalogue's
  own. A plant is walked through.
- **Effects.** 219 of the game's effects that play on and on stand as pieces: fireflies, mist and fog, smoke,
  sparks, magic glows, portals, waterfalls' spray. Each is a Niagara system of the asset catalog's
  (`tools/catalogue/effects.mjs`, keys `fx.` and the catalog's slug), walked through, with no light of its own, and
  found and outlined by a box at its foot as a fire is (`PieceEntry.IsEffect`). Left out: an effect made to burn on
  a body, a weapon, a bow or an item, one that plays once, the developers' tests and decals.
  An effect is from no place and is no kind of piece, so the Pieces window gives the effects a place of their own:
  a row, Effects, under the label Atmosphere, between the account's lists and the sets, and their word on no chip.
  In that place the chips say what an effect shows (fire, smoke and
  fog, water, dust and sparks, wildlife, magic, portals) and how big it looks (hand-sized, body-sized, room-sized,
  huge: the catalog says a size in such words and not in metres), and the effects come kind after kind and by name
  in a kind, or by name, or the smallest first. A tile shows the catalog site's picture of its effect, and with the
  mouse resting on it for a quarter of a second, the effect playing: the catalog's few seconds of it (a VP9 webm),
  going round over the still, which stays where the browser plays none. Under Everything the effects come after the
  sets and say "Effects" where a piece says its set. The search finds them by "effect", "vfx", "fx" and "particles"
  too, its hint names fog among its examples, and the welcome says there are effects.
- **House kits.** The parts of the game's own town houses, a kit a house: the walls, roofs, floors, beams and insides
  of Bruma's houses, the town house, Anvil's coastal cottages and town house, 467 parts in 11 kits. They are bare
  meshes and no forms, so the asset catalog has no pictures of them: the game draws each as the page first shows it.
- **The precise tool** (P): the mouse's cursor in place of the crosshair, for the builder who wants a piece exactly
  so. A click picks a piece, Ctrl and a click picks more, a drag draws a box round several. A gizmo over what is
  picked moves it along an axis or turns it round, snapped to steps the panel sets, and everything picked changes
  together as one step of undo. The gizmo goes along with what a drag moves, and the tool starts on quarter tiles
  (0.46 m), not the crosshair's whole ones: a drag goes by the grid's step, and at a whole tile nothing moved until
  the mouse had gone 0.9 m along the arrow, which players took for a gizmo that does not work. Duplicate, drop to the floor, walk through, a list of the island's pieces by name. The
  right mouse button held, or Tab, gives the mouse back to the game to look and fly.
- **The view from above** (U, a key of its own and none of F5's views), as a city builder has it. A camera of the mode's own stands over the island, free of
  the character, which stays where it stood. The mouse's cursor is the aim in place of the crosshair: a click places
  what is in hand where the cursor is, the right button held still removes the piece under it, and the hand's other
  keys are the same. The camera is moved over the island with W A S D, turned and tilted with the arrows or with
  the middle button held and dragged (the right one too), and brought nearer and farther with the wheel. Tab opens the
  pieces over it and O the island's panel beside it, and U or Esc goes back down. From first person the game's view is held in third person meanwhile, so the character is drawn
  whole.
- **Photo mode** (F10), for a picture of an island, one's own or another's, building or not. A look goes over the
  game, for this player alone: nothing is sent, and nobody else sees it (the platform's `IScreenFilter`). Twelve
  looks (`PhotoLooks` in Common): Natural, Vivid, Warm, Cold, Soft, Golden hour, Sepia, Black and white, Noir, Old
  film, Moonlight and Portrait, which is sharp at 3 m and blurred behind. A panel at the left shows them as
  pictures, the one over the game framed, and under them four settings the arrows change: the vignette and the
  grain (left to the game at their first stop, then 10% to 100%), the focus (off, then sharp from 0.5 m to 64 m from
  the camera) and the aperture (f/1 to f/32). A look comes with its own of each, and Backspace brings those back. The
  panel is a picture: the game keeps the mouse and its keys, so the player still looks round, walks, flies and
  changes the view to frame the shot, with the look live behind. Meanwhile the building HUD is gone, and so is what
  the tool draws in the world (the piece in hand, the grid's lines, an outline); building is not ended. F1 takes the
  panel and the hints away too, for the shot itself, which is Steam's F12 or Print Screen: the mode saves no
  picture. As the mode is left (F10 or Esc) the picture is the game's again: a look never stays on while one builds.
  What was picked is kept until the game is closed, and a load ends the mode. A look's picture on the page is one
  still of the game's world (Lake Rumare, from the asset catalog site) drawn through the look's own numbers, which
  the game says to the page as it loads; the page cannot filter the game itself. The time of day is no part of it:
  that is the island's, its owner's to set.
- **Changes show at once.** A piece stands in the builder's game ahead of the server's answer, and is taken back if the
  server refuses it.
- **Two surfaces, a key each.** Tab opens the Pieces window, while building: the pieces alone, over the game, which
  is dimmed under it. O opens the island's panel, on any island, building or not. One is open at a time. A button in
  the window's header leads to the panel, and Tab or the panel's own "Pieces" leads from the panel to the window.
  Esc closes either, a layer a press: a question first, then what is over the panel, then the panel, never the game's
  menu. Tab closes the window, and O the panel, where no text field has the keyboard. Each close button shows its key.
- **The island's panel** (`IslandPanel.vue`) is docked at the right edge of the screen, under the island card whose
  key opens it: about a third of the screen wide (30 to 44 rem), no higher than what it holds, and solid. The game
  beside it is neither dimmed nor covered, so that a weather or a ground picked can be seen in the world as it comes. Which
  edge is one word, `PANEL_SIDE` in `ui/src/panel.js`: "left" stands the panel at the other edge, and the HUD
  makes room there by the same word. While it is open the page has the mouse and keys, as for the window. The HUD
  stays: the island card over the panel, as wide as it; who came and the first steps beside it; an invitation in the
  middle of what is left of the screen. The dock, the crosshair's ring and the card of all keys are away meanwhile,
  none of their keys doing anything then, and a line for the builder shows at the panel's foot.
- **The island's sections.** For its owner the panel has two tabs, Your island and Visit. Your island lists the
  sections as rows, each with how it stands now (the place, the weather, the time of day, the ground, what is removed, how many
  backups are saved, who may come): none is open the first time, a click opens one in place, one at a time, and the
  panel opens on the one it was last on. An open section starts with one line that says what it changes. What used
  to be written under it as rules is in the question that stands where an act takes something away, and in the
  numbers on the controls.
- **The island's weather.** In Weather the owner holds the island in a weather (clear, cloudy, overcast, fog, rain,
  thunderstorm, snow) for everyone on it, or gives it back to the game's own. Kept with the island. Each weather shows
  the catalog site's picture of it, and the panel leaves the game in sight beside it for the sky itself. A first design let the world
  show through a full-screen window instead, and the user had that taken out as a background that fell apart: the
  panel is solid, and the world stands beside it, not under it. The tile of the game's own weather says when that one
  is back (from the next visit).
- **The island's time of day** ([plan](docs/plans/08-time-of-day.md)). In Time of day the owner sets the island to
  dawn, morning, noon, afternoon, dusk or night, for everyone on it, or gives it the world's time again. It is that
  time on the island at once, and the island's day goes on from there at the world's pace: an island set to noon has
  its dusk seven game hours later. A tile shows the sun where it stands then, the time's name and its hour. The
  platform has one clock for the whole server (`GameTime` on its one `World` entity, advanced by `WorldClock`), and
  it is not touched: the server works out how many hours ahead of that clock the island's sky has to be
  (`IslandHours.ShiftTo`), keeps that shift with the island and says it to every game on it, and each game shows its
  own sky that far ahead (the platform's `ILocalSky`, `IslandModel.SetHourShift`), and gives the sky back with the
  island. Schedules, scripts and the date stay on the world's clock. A backup does not hold the time of day, and a
  co-builder does not set it.
- **The island's ground.** In Ground the owner lays the island's slab with one of twelve grounds of Cyrodiil's
  (grass, lawn, forest floor, dry grass, snow, sand, dirt, mud, cobblestone, ash, lava rock, scorched ground) or
  keeps it plain, for everyone on it, kept with the island and with its backups (`IslandGrounds` in Common). A new
  island starts on grass (`IslandGrounds.NewIsland`); one made before keeps its ground, the plain slab too. Each
  ground is the game's own textures of it, laid by the one parent material of the game's that tiles a texture by
  where it stands in the world (`MIC_anvil_white_wood`, `WA_Tiling`), with the game's physical material of that
  ground for the footsteps. The page shows each ground as the average colour of its texture. The server, the store,
  the backups and the page hold it, and each game lays it on its slab (`ILocalProps.SetSurface`, `IslandModel`).
- **Favourites and Recently used.** A tile's star keeps a piece in Favourites (200 at most), and Recently used lists
  the last 50 pieces placed. Both are the account's, kept on the server for every machine it plays on, over the sets
  in the catalogue, and searched and filtered as a set is.
- **Clearing the island.** Ctrl and Delete held together for 1.5 s while building take every piece off the island, with
  a ring and "Hold to remove all 1,420 pieces" at the crosshair meanwhile. The island's panel has the same under Clear
  island, as a button held until its rim fills. The owner's alone, and one change: Ctrl+Z brings every piece back, for
  as long as the owner stays on the island and restores no backup. Twice at once, then every five seconds: a change of
  more than 250 pieces is a long write, and others' joins wait behind it. Location, weather, time of day, ground and what is removed of the
  surroundings stay as they are.
- **Backups.** Three slots in the island's panel's Backups, one under another: a slot saves the island's pieces and its weather under a note
  (Enter saves it, Esc lets it go), says how it differs from the island now, is saved over or emptied after a question,
  and is brought back by holding its button. Bringing one back changes only what differs, for everyone on the island,
  who are put in flight first, and ends everyone's undo and redo. Two saves are five seconds apart at least, two
  bringings back ten. Never the island's other settings. An island with no pieces is not saved, but can be brought
  back to a slot. What the server refuses is said at the panel's foot while it is open.
- **Saved groups.** In the precise tool, 2 to 250 pieces picked are saved as a group under a name (Save as group, or
  Ctrl+G), with each piece's place round the group's bottom centre, turn, size and whether it is walked through. The
  account keeps 50, on the server, for every island; Saved groups in the catalogue's Yours shows them as cards (the
  picture of the largest piece, the size, the pieces), renamed and deleted there. A click puts a group in hand: it
  hangs at the crosshair whole, turns with Q and E round the upright line, raises with F and V, and a click stands all
  of it as one placing, one step of undo, or nothing when the island has no room or a piece would stand outside it. It
  stays in hand for the next one. P right after a stamp picks its pieces.
- **Who may come.** In the island's panel's Access the island is private (as a new one is), invite only (those asked,
  while the owner is there) or public. Anyone else on it is sent home with Kick in their row, or banned with Ban after a
  question, which keeps their account out until Unban in the list of the banned. A change that would send people home
  asks first, and the question goes once they have all gone. "Set arrival point here" has everyone who comes from
  elsewhere arrive where the owner stands over the slab, looking the way they look; Reset puts it back over the middle
  of the slab. The card says which of the two holds, not where the point is: the game knows only whether one is set. The island card shows a sealed letter or an open gate by its name while the island is not private. Kept with
  the island; a backup never changes it.
- **Visiting** ([plan](docs/plans/06-visiting-and-co-builders.md)). The panel's Visit tab lists the islands
  the player may go to: those they were invited to, those they build on (while their owner is connected, or at any time
  when the island lets its co-builders build alone), then those open to anyone (of an owner not connected only with 10 pieces or more, 50 at most, those with people on them first), each a row with
  the picture of the place it stands at (its weather's, for an island from scratch), who is on it (its owner here, away on another island, or offline, and how many others), where it stands, its pieces and Visit, and a box of its own narrows them by the owner's name. A private island is never listed. Visit loads the island,
  and the player arrives where its owner set, and walks once the island stands. Away from home the HUD says VISITING and the island card
  "Valen's island"; O (and B, and Tab) opens the same panel with no tabs: Go home first and largest, then who is on the island, then the islands to visit. 32 at most on an island (`VisitWire.MostOnIsland`, 8 until 2026-12-18): the
  owner's place is always kept. Under the island card, "Martin joined" as someone comes.
- **Travelling by the game's map.** The map works on an island, with building off (M, and a place on it one has
  found): the player goes there in the island's own world, walks and flies as they like, and nobody brings them back.
  The chip at the top left says "Off the island", as it does for one who flew 46 m past the slab's edge or farther.
  Building ends with the load and comes on again back on the island. The way back is the first thing in the island's
  panel (O) while one is off it: a gold button under the panel's head, "Back to your island", or "Back to Valen's
  island" for a guest, beside their way home. It brings one to where arrivals stand, through a load but for the few
  places within a cell of the game's (58 m) of there. A door into a house, and a city within its walls, are areas of the game's own: from those the
  player is still brought back to the island at once.
- **Inviting.** The owner invites a connected player from the access card, which lists the players connected with a
  button each, and says so in one line when nobody is. A button pressed says "Invited, 5 min". The invited player's line says so at the top
  of the screen for twenty seconds, and the invitation waits in their Visit tab for five minutes, letting them on
  an invite-only island while the owner is there. Never onto a private island. One still on the island as it ends
  stays until they leave; after that only a new invitation lets them on.
- **Co-builders.** The owner lets someone on the island build (Co-builder in their row), up to 16, kept with the island
  and listed on the access card. A co-builder builds with their own bar, favourites, saved groups and undo; the owner's
  undo never takes their change back, and nobody's undo takes away or moves a piece another builder moved since. They
  move or remove 20 pieces at most at once, have no Select all, and never change the weather, backups or access. They
  come and build while the owner is away too, also on an invite-only island (never on a private one), unless the
  owner turns "Co-builders build while you are away" off on the access card, a switch that says On or Off (`Island.CoBuildersAlone`, kept with the island, on for
  every island there was before it). Off, a co-builder builds only while the owner is on the island: as the owner
  leaves, their building ends, what they held is let go, and a line says why; another says when they may build again. Visit and Go home end building at once, and nothing is
  built until the other island has loaded: a piece is placed in an island's own measures, so a click before the load
  would be a piece on the other island.
- **First steps** ([plan](docs/plans/07-first-steps.md)). The first time an owner arrives on their own island, after a
  moment of open sky, black bands slide in, the game darkens, and a guide of four pages says what the island is, how
  to build on it (Tab opens the pieces, a click places, the right button held removes), how to get round it (on foot, Space twice
  flies) and what else there is (the island's own panel on O, visiting, the precise tool). Then, on an island with no pieces,
  a moment after the welcome is closed, the choice of where to build (the account's fourth guide, `location`), and
  once that is made or let go a
  small checklist under the island card ticks itself off: a piece placed, turned, the Catalogue opened; done, it glows
  and goes, once the HUD shows it. For a place chosen the checklist begins there, after the game's load, and not on
  the island it leaves. An owner who has built is asked for no place. The first time the precise tool opens, a card of its own. Each once an account, kept
  on the server, so never again on another machine; an owner who has built already sees the welcome once as well (whether it was seen is the account's, kept on the
  server, and no guess from the island's pieces), and is spared the checklist, which is a new island's. Space, Enter, the right arrow or a click turns to the next page and closes the guide after the last, the
  left arrow turns back, Esc closes it from any page, each only as the key comes up again, so nothing of it reaches the
  game; a key held as the card rose does nothing. A card never rises over a menu of the game's own, and a "?" in the
  Pieces window's header, at the foot of the island's panel and in the precise tool's panel shows it again.
- **Accounts and their numbers.** The store's `accounts` table has a row for every ReadyM account the server has seen,
  from its first connection on, by the account's id: its last nickname, when it was first and last seen, how many
  times it connected, for how long it was on its own island and for how long on the islands of others (the two
  together are all the time it was connected), how many pieces it stood and took away by its own hand (an undo or a
  redo counts for neither), and how many visits to other islands it made. A connected player's numbers are written
  once a minute and as they leave (`AccountStats`), not with every click. What an account has seen of the guides is
  `account_guides`, by the same id. Nothing in the game shows these numbers yet: they are read from the file.
- **A flight as fast as one likes** (`FlightPace`). Shift and the mouse wheel in flight set the pace, from 0.25x for a
  look along a shelf to 2x over a whole valley. A plate beside the bar says it ("Speed 1.5x"), and the page keeps it
  on the player's machine, as it does the bar. The view from above has a speed of its own, which this does not change.
- **A flight begins with a swirl.** As anyone on the island takes off, every game there plays the game's own effect
  of a Feather spell at their feet (`FlightEffects`): dust along the ground and feathers rising. Nothing is drawn on a
  flyer for as long as the flight lasts: the platform's effects play at a point and do not follow a character.
- **Sounds.** What the builder does is heard: a piece placed, removed, taken in hand or let go, a slot, a turn, a
  refusal, undo and redo, building and flying on and off, and on the page a tile under the mouse, a tab, a set, a chip
  and a button. Each is one of the game's own interface sounds (`BuildSounds`), so the mode sounds as the game's menus
  do and follows the player's volume settings.
- **A HUD of what a builder does every minute.** The default view shows the acts of every minute and whatever
  differs from plain, and every other key is one press away, on the card of all keys (H). While building at the
  crosshair:
  - under the bar, one short row that keeps its place: Place, hold Remove, Rotate, Undo, and H for all keys. Tab for
    the pieces stands on a plate of its own at the bar's left. With a saved group in hand or a piece being moved the
    row says what the same buttons do then, and with an empty hand placing and rotating are dimmed. Before the bar's nine slots
    stands the empty hand's, with a hand drawn in it and its key, 0, lit while the hand holds nothing: with an empty
    hand the aim picks out the piece it is on, and players asked for such a mode while its key was a note on the
    card of all keys;
  - over the bar, what the hand holds: its name on a line of its own, which does not move sideways, and under it a
    chip for each setting, the key or keys, the setting's name and its value: `G Grid 0.9 m`, `T Attach off`,
    `F V Height 0`, `X C Size 1x`. A setting that differs from plain is lit. `R Tilt` comes only while Q and E turn
    the piece round another line than the upright one or the piece leans, and while anything of the piece differs
    (height, size, tilt) the chips end with `R hold Reset piece`: R held sets the piece's turn, size and height plain
    again (`BuildTool.Straighten`). The grid's chip is never lit and has no frame: every size is as usual as
    another. A group has the grid and its height alone, an empty hand the grid;
  - at the crosshair, two small plates (`AimPlates.vue`): just above it the bare values of the piece in hand that
    differ from plain ("+91 cm · 0.5x · tilted"), and under it, with the aim on a piece that stands, its name and
    what the buttons do to it (Copy, Move, hold Remove). The game half says which piece that is (`BuildTool.AimedKey`,
    the Hud's `aimed`): the one the buttons would act on, and none while the hand carries a piece being moved or a
    group. In the view from above both stand at the cursor;
  - beside the bar's right end, `N Next in row` for six seconds after a piece is placed, and the flight's keys
    (Space, Ctrl, Shift) while flying;
  - at the top left, nothing in the usual state. One chip for a state that is not: FLYING, ARRIVING (with what the wait is for), PRECISE,
    OVERVIEW, and on another's island VISITING or CO-BUILDER;
  - at the top right, the island card in one row: O, the island's name and its pieces against its most, with a bar
    that is a thin quiet line until the island is 85% full. A guest, who cannot build, is shown the island's name and
    no count.

  Not building, one short row stands at the foot of the screen: Build, Island and All keys for one who may build,
  and for a guest "Go home or visit", Photo mode and All keys. While the island's panel is open the dock and the card
  of all keys are away (see the island's panel above). The card of all keys (`KeysCard.vue`, `keys.js`) comes
  up at the right under the island card and goes on H again, the game going on under it; it lists the keys of what
  the player does now (building at the crosshair, the view from above, not building, a guest), grouped by task, and
  is down as the page starts. A test holds its letter keys to the ones `BuildKeys.cs` and `Overview.vue` take. The
  precise tool and the photo mode show their own keys at the foot of the screen at all times, and H does nothing in
  them.
- **A dark and plain page.** The page's letters are built into it (Spectral SC for titles, Spectral for names and
  Alegreya Sans for what is small, under the SIL Open Font License). Its panels are flat dark brown in three
  values (a window's head and foot, its columns, and the tray its tiles lie in), a piece's picture stands on a warm
  light with a dark edge in a tile and in a slot, hairlines are the ink's, and gold says only what is picked, under
  the mouse or asked for. Each set of the pieces has an icon before
  its name, of one set drawn as lines (`PackIcon.vue`). Nothing of it is fetched.

What is not in yet: taking a whole house of the game's apart into its kit's parts, standing a kit's part upright by
itself (some kits are modelled lying down: tip the part with R or the precise tool), and turning many pieces together
round any axis but the upright one.

## Keys

| Key | What |
|---|---|
| B | Building off and on (it is on as the player arrives on an island they may build on). On an island the player may not build on: the island's panel, as O |
| Tab | The Pieces window, while building: Tab or Esc closes it. In the island's panel: on to the Pieces window. On an island the player may not build on: the island's panel, as O, and Tab closes it there |
| O | The island's panel, and away again: its sections (location, weather, time of day, ground, surroundings, backups, who may come) and the islands to visit for its owner; away from home the way home, who is on the island and the islands to visit. Esc closes it too. With the keyboard in a text field of the panel O is a letter |
| Space twice | Fly, or come down onto what is under the flyer and walk (walking waits until the island's ground stands, some seconds after a load). The first press is the game's jump. The page writes it "2x Space" |
| W A S D, Space, Ctrl, Shift | Fly: along the view, up, down, faster. Ctrl held down onto the ground lands there |
| Shift and the mouse wheel, in flight | How fast one flies: 0.25x to 2x in six steps, of 9 m/s and of 32 m/s with Shift alike. Wheel up is faster. Building or not, and in the photo mode. The wheel alone goes through the bar as ever |
| Left mouse | Place the piece in hand, or all of the saved group in hand |
| Right mouse, held 0.5 s | Remove the piece at the crosshair, with nothing carried. A ring closes round the crosshair; let go sooner, the piece stays. Held on, the next piece the crosshair comes onto goes after half a second of its own, and so on until the button comes up. Pressed with the crosshair on a thing of the game's own (a rock, a wall, a ruin of the island's location): that goes instead, its ring amber, and held on, the next such thing, never a piece |
| Right mouse | Cancel what the hand carries: a piece being moved goes back where it stood, a saved group away. It removes nothing |
| Middle mouse | Take the like of the piece at the crosshair into the hand, turned and sized as it stands. With Alt held and something in hand: take that piece's height instead, and keep what the hand holds |
| Mouse wheel | The next or the last slot of the bar, round. While G is held and the grid's sizes show: a size finer (down) or coarser (up), no farther than the ends, and the bar stays as it is |
| Ctrl and the mouse wheel | Turn what is in hand a step, as a tap of Q (up) or E (down). That press of Ctrl takes a flyer no way down |
| Alt and the mouse wheel | Raise (up) or lower what is in hand, as F and V: the level the piece is held at, since Alt holds it, and the height it keeps as Alt comes up |
| M | Take the piece at the crosshair into the hand as itself, to put it down somewhere else. Again, or right mouse: back where it stood |
| N | The next piece of a row: the like of the last one stood, edge to edge with it, the way the row goes (its second piece along the last one's longer side, toward where the builder looks). Held: the piece shows where it would stand, on the side of the last one nearest the way the builder looks, and stands there as the key comes up |
| 1 to 9, 0 | A slot of the bar into the hand, 0 for the empty hand, which has a slot of its own before the nine, lit while the hand holds nothing |
| Q, E | Turn (15 degrees on the grid, 5 off it), round the line R set. Tilt forward: E tips the top away from the builder, Q toward them. Tilt sideways: E tips the top to the builder's right, Q to their left. Both tilts go by where the builder looks, not by the piece's own front. Held: on and on, ten steps a second. With Ctrl: by 1 degree. A saved group turns round the upright line alone |
| R | What Q and E do next: turn round the upright line, tilt forward, tilt sideways (the HUD's Tilt chip says which). Held 0.5 s: the piece reset, with no turn, at its own size and at no height (the HUD's "Reset piece") |
| X, C | Smaller, bigger |
| F, V | Raise, lower. With Alt held: the level the piece is held at as well |
| Alt (held) | Keep the piece at the height it has: it slides over that level, past the edge of what stands there |
| G | Tapped: the grid off, and on again at the size it had (whole tiles the first time). It acts as the key comes up. Held 0.3 s: the five sizes show over the bar (two tiles, a tile, half, quarter, eighth, each with its step in metres), the one in force lit, and the mouse wheel goes through them. Letting go keeps the size. A hold never turns the grid off, and a size picked with the grid off turns it on |
| L | The grid round the piece in hand, its pad and its lines, shown or not |
| T | How the piece holds to the surface at the aim: not at all, standing on it, its back to it |
| Ctrl+Z; Ctrl+Y or Ctrl+Shift+Z | Undo, redo |
| Ctrl+Delete, held 1.5 s | Every piece off the island, the owner's alone. A ring closes round the crosshair, and a plate says how many go; let go of either key sooner, all of them stay. Ctrl+Z brings them back. Not in the view from above, nor in the precise tool, where Delete removes what is picked |
| F5 | The game's view: first person, third person, third person further back |
| F1 | Everything of the page away, and back ("hide UI"): for a look at the island alone. On any island, building or not, and a load brings it back too. The game's own F1, the character's statistics, is in its menu (Tab with building off) |
| F10 | The photo mode, and back (its keys are below). On any island, building or not |
| H | The card of all keys, up and away again: every key that does something now, grouped by task. On any island, building or not. The game goes on under it, and it is down as the page starts |
| P | The precise tool, and back. Right after a saved group was stamped: with its pieces picked |
| U | The view from above at once (its keys are below) |

While building, the mouse's buttons and wheel, F5 and the tool's keys are taken from the game, which otherwise
attacks and blocks on the buttons, switches the view on the middle one, and opens its menu on Tab. B, Space, H
and O are heard and still reach the game, which jumps on Space and has no use for the others. F1 is taken whether one
builds or not: the game opens the character's statistics on it. F10 is taken from the
game at all times: the game shows its frame counter on it (`DisplayPerformanceDebugInfo`), which came on with the photo
mode in a recording of 2026-12-10. Building off, every other key is the game's again.

In the photo mode the game has the mouse and its own keys, as with building off, but for these, which are taken
from it. F10 is heard with no modifier held (Alt+F10 and the like are other programs' own):

| Key | What |
|---|---|
| Up, Down | The row before, the next: the look, the vignette, the grain, the focus, and the aperture while the focus is on |
| Left, Right | The look before, the next, round at the ends; a setting a stop down, up, no farther than its ends. Held on a setting: on and on, ten stops a second |
| Backspace | The look's own vignette, grain and focus again |
| F5 | The game's next view, as while building |
| F1 | Everything of the page away, and back. While it is away an arrow or Backspace brings it back and changes nothing |
| F10, Esc | Out: the picture is the game's again |
| Space twice | Fly, or come down and walk, as ever |
| B, O, Tab, the mouse's buttons | Nothing, until the mode is left: no window opens over a filtered game, and a click does not swing the character's arm into the picture |

In the view from above the page has the mouse and the keys, and says to the game what the builder does with them:

| Key | What |
|---|---|
| Mouse | The aim: the piece in hand hangs where the cursor is |
| Left mouse | Place the piece in hand, or all of the saved group in hand |
| Middle mouse | Clicked: take the like of the piece under the cursor into the hand. Held and dragged: turn and tilt the view |
| Right mouse | Held 0.5 s on a piece, the mouse still: remove it, and held on, the next under the cursor. On a thing of the game's own: that, as at the crosshair. Held and dragged: turn and tilt the view. Clicked: let go of what the hand carries |
| Mouse wheel | Zoom: nearer, farther. While G is held and the grid's sizes show: a size finer or coarser, and the view stays. With Ctrl: turn what is in hand a step. With Alt: raise or lower it. Both as at the crosshair |
| W A S D; Shift | Move the view over the island; faster |
| Arrows | Turn the view to the left and right, tilt it up and down |
| M, Q, E, R, X, C, F, V, G, T, N, 1 to 9, 0, Ctrl+Z, Ctrl+Y | As at the crosshair, for the cursor. Q and E held turn on and on, with Ctrl by 1 degree, R held sets the piece straight, and G held shows the grid's sizes, as there. N stands the next piece the way the row goes: it is not aimed here |
| Alt (held) | Keep the piece at the height it has, as at the crosshair, and with the middle button clicked take the height of the piece under the cursor |
| Tab, O | The Pieces window, the island's panel |
| H | The card of all keys, with this view's own |
| U, Esc | Exit the overview, back to the game's own view |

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
| T, R | The gizmo: move or turn. Its axes: the world's or the piece's own |
| G | The grid off, and on again at the size it had, as at the crosshair. A click on a size in the panel picks that one |
| Space | Let the one picked piece fall onto what is under it |
| K | Walked through, or blocking the way |
| Ctrl+D, Ctrl+A, Delete | Duplicate, pick all, remove |
| Ctrl+G | Save what is picked as a group |
| Ctrl+Z; Ctrl+Y or Ctrl+Shift+Z | Undo, redo |
| Esc | Let go of what is picked, then leave. P leaves at once |

On a guide's card the page has the mouse and keys: Space, Enter, the right arrow or a click turns to its next page
and closes it after the last, the left arrow or Backspace turns back, and Esc closes it, each as the key comes up
again. From its second page on a Back button with the left arrow on it stands beside Next, and the last button of a
card shown again from a "?" says Close. A key held as the card rose does nothing until it comes up.

## Layout

| Path | What |
|---|---|
| `src/CyrodiilCreative.Common` | What both halves read: the RPC contract (`CreativeContracts`), an island's shape and frame, the locations it can stand at (`Islands/IslandLocations`), who may come to it (`Islands/AccessWire`), visiting and the islands listed (`Islands/VisitWire`), a piece's spot and its wire form, a saved group's (`Pieces/GroupWire`, `Building/GroupStamp`), what a thing of the game's own world is to both halves and when the aim is on one (`Building/WorldRefs`), what a location stands without of them (`Islands/without.tsv`, built in), the times of day an island can be set to and how far its sky is then ahead of the world's clock (`Islands/IslandHours`), the grid, the aim, the flight, the photo mode's looks and what the arrows do to them (`Players/PhotoLooks`, `Players/PhotoShot`), the catalogue of pieces (`Pieces/pieces.tsv`, built in) and the list of locations (`Islands/locations.tsv`, built in) |
| `src/CyrodiilCreative.Server` | The islands (`Islands/`), putting a player on one, a visit, the way home and sending one home (`Islands/IslandGate`), where an island stands and its move to another location (`IslandSettings.SiteOf`, `Islands/IslandMoves`), who is on each and what they may do there (`Islands/IslandPeople`), the islands to visit (`Visiting/IslandDirectory`), the world each island stands in and what of the game's own is hidden in it (`Islands/IslandWorlds`), the rules of building (`Building/BuildDesk`), the islands' backups (`Backups/IslandBackups`), who may come onto them, invitations and co-builders (`Access/IslandAccess`), the accounts' piece lists, saved groups, guides seen and nicknames (`Accounts/AccountLists`, `Accounts/AccountGroups`, `Accounts/AccountGuides`, `Accounts/Nicknames`, `Accounts/AccountStats`), the store (`Storage/IslandStore`), `config.json` |
| `src/CyrodiilCreative.Data` | The store's tables as EF Core rows (`IslandsDb`) and their migrations (`Migrations/`), which the store applies as it opens the file. A file made before the migrations (schema 1 to 3 in `user_version`) is refused: move it away |
| `src/CyrodiilCreative.Client` | The island in a game (`Islands/IslandModel`), the tool (`Building/BuildTool`), the view from above (`Building/Overview`, its camera's rules in Common's `Building/OverviewRig`), the grid's lines round the piece in hand (`Building/GridLines`, their rules in Common's `Building/GridPatch`), a saved group in its hand (`GroupHand`), its keys (`BuildKeys`) and its page (`BuildOverlay`), what is heard (`BuildSounds`), going to other islands (`OwnVisits`), the guides seen (`OwnGuides`), the flight, the photo mode (`Players/PhotoMode`) |
| `ui/` | The page: Vue 3 and Vite. The HUD, the Pieces window (`Catalogue.vue`), the island's panel (`IslandPanel.vue`, `panel.js`, and its sections `Island*.vue`), the precise tool's panel, the photo mode's (`Photo.vue`, `photo.js`) and the guides (`guides.js`), what of it is heard (`sounds.js`), its letters (`fonts.css`) and its look (`style.css`) |
| `tools/catalogue/` | Builds the catalogue's two files from the asset catalog's bundle, the fires (`fires.mjs`), the effects (`effects.mjs`), the house kits (`kits.mjs`) and the list of pieces the game's line cannot hit (`nohit.tsv`), and says of each piece its set (`packs.mjs`), its kind (`kinds.mjs`) and its name (`names.mjs`) |
| `tools/smoke/` | Starts the packed mod on a real server and reads its log |
| `tests/` | The C# tests |
| `.sdk/` | The SDK packages the code compiles against |

### How an island reaches a game

A piece is named by its catalogue key (the game form's editor id) and stands in the island's own measures: centimetres
from the island's origin, the middle of the top of its slab, or at a location the location's spot on the land. So an
island stands the same wherever the server puts it, and moves to another location with no piece changed.

Each island in use stands in a world of its own: a dimension of the platform's (SDK `1.2.0-rp.1ca78aca` brought them)
over every area, made as the island's first visitor comes and deleted by the platform once nobody is in it
(`IslandWorlds`). So the islands at one location stand in the same place, and nobody meets another island's players or what they
did to the game's world. A player is put in their island's world as they connect, before their game joins an area;
one found outside it later is put in it again, and the platform has their game reload. Each world is made without
some references of the game's own (a reference is one placed thing of the game's world, by an id that is the same in
every game): what the island's location stands without, and what its builders removed there. The platform hides them
in the world's dimension (`IHiddenReferences`) and keeps that list only while the dimension lives, so `IslandWorlds`
hides them as it makes each world, before the first player is put in it, and again as a builder removes one or
brings one back. Such a world is not saved:
the island is in the mode's own store. It is not seeded either (`DimensionOptions.Seed` off), so the server puts none
of the game's own actors and things in it: seeded, every island's world took a copy of all of them (2,242 actors the
one visitor's game then ran, 10,110 other refs, about two seconds of the server's one thread at each first visit).

People and creatures come into such a world all the same: a visitor's game reports those it finds in the cells it
loads, the server makes one of each, and it rolls the creatures of the spawn points that game reports. `IslandQuiet`
puts both away with the game's own disabled state (`Presence.IsDisabled`), the first as the server makes them
(`WorldRefs.OnActorDiscovered`), the second, which nothing announces, in a look over the worlds in use four times a
second. Quests are stopped by one rule of the platform's for the whole server (`ScriptPolicyDefault.Quests`), which
each game has before it loads its world.

Where an island stands is its location's to say (`IslandSettings.SiteOf`): the area, the island's frame there, where
arrivals stand, and whether it has a slab. A map marker's height is the marker's own and not the ground's: by the
2006 game's terrain the 293 marker spots lie from 0.6 m under the land to 7 m over it (over it where the marker
stands on a ruin's floor, a bridge or a dock). An arrival stands 1 m over the spot, held until its own game finds the
land (`IslandModel.GroundStands`): under the arrival as far as a flyer's landing looks, or over it up to 30 m, where
the spot lies beneath the land. Then the game brings the character down onto what is under it, the land or what
stands on it, and one held under the land is brought up onto it first (`IslandModel.TryFindLandOver`,
`Flight.RiseOntoLand`). Before a player is put in an island's world, the server sets the platform's
spawn point of their character to where the island's arrivals stand (`SpawnPoints.Set`, `IslandHost.StartAt`): the
platform's reload of the game for the new world reads that point in place of the saved place, so the load ends on the
island, in its area, wherever the character stood. The server still looks at the character after the load and puts it
on the island where it is not (`Arrival`): until it was seen there once (`Visitor.IsExpected`). A later load that ends
off the island, in the island's area, is the player's own travel by the map, which keeps them in the area and the
world they are in: found off the island by two looks in a row, they stay there (`LeftAway`), until they ask back
(`ReturnToIsland`). Before 2026-12-15 every load was taken for an arrival, and the map's travel ended with a second
load back onto the island. And one it finds in another area (inside a house a door of the game's let
it into) the platform moves there with a load (`PlayerTeleportEvent`), once. An island its owner moves gets a world
anew, and everyone on it is put in that one, so the move is a visit's load for each (`IslandGate.Travel`). A game
stands a slab only for an island from scratch; anywhere else the ground stands once the game finds the landscape under
the island's origin (`ILocalProps.TryFindGround`), or after twenty seconds in the world where it finds none.

The weather is an area's, and each island's world has its own area, so each island can be held in a weather of its
own (`IslandSkies`): put on the area as it comes into use and as the owner changes it. The platform keeps it in the
game's weather override and yields to an override the game sets itself. Kvatch's red sky was one: the gate's own
script holds a storm of Oblivion there while the gate is enabled and the player within 114 m of it, so an island at
Kvatch had the red sky whatever weather it was held in. With the gate hidden the script does nothing, and the game's
own weather there is the region's, a thunderstorm always. But the script no longer releases its storm either, and
it runs before the gate is hidden: a game learns what is hidden once it is in the island's world, and runs the
gate's script while it loads into it (seen in the game on 2026-12-09 and 2026-12-11: the gate gone, the red sky
over the island for the whole stay). The fix is the platform's and came with SDK `1.3.0-rp.fbd8b38a`,
not seen in the game yet: the server tells a
game what is hidden as its player connects and is put in a world, before the game loads it, and the game runs no
script of a hidden reference. A game applies the area's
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
cd ui; npm run dev      # http://127.0.0.1:5183, and #changed, #moved, #placed, #crowded, #keys, #overviewkeys, #guestkeys, #flying, #overview, #removing, #worldaim, #clearing, #surroundings, #nosurroundings, #clearisland, #clearingisland, #arriving, #catalogue, #setkind, #searching, #flatchips, #nothing, #sorted, #effects, #effectkind, #handpart, #island, #weather, #hour, #ground, #size, #location, #locations, #moving, #places, #elsewhere, #beside, #choose, #chooseall, #arrived, #backups, #saving, #replacing, #refused, #access, #makeprivate, #visit, #novisit, #invite, #visitor, #travelled, #return, #returnaway, #away, #awaybuilding, #cobuilder, #groups, #stamping, #savegroup, #welcome, #guideagain, #preciseguide, #checklist, #photo, #photofocus, #idle, #full, #empty for other scenarios
npm run shots           # pictures of every scenario into ui/test-results/shots, "npm run shots -- all" for every size, "npm run shots -- 1366x768" for the sizes named alone, "npm run shots -- photo photofocus" for the scenarios named alone
```

### The SDK

The code compiles against the six `ReadyM.SDK.*.nupkg` packages in `.sdk/`, one version of them, named by
`nuget.config`. The client half needs the SDK of oblivion-mod's `rp-framework` branch (`ILocalProps`, `ICamera` with
the game's views, `ILocalCharacter`, `ILocalSky`, key, mouse button and wheel binds that come before the game, the ref id of a
thing of the game's world in a line's answer), and the server half its hidden references (`IHiddenReferences`). A
server must be built with the same SDK: `pack.ps1` refuses another. The chat mod's client API comes from nuget.org
(`ReadyM.Oblivion.Chat.Client`). It asks for the released SDK 1.2.0, which NuGet counts as newer than a build of the
branch, so the client project silences that one warning (NU1605) and uses the SDK of `.sdk/`.

### The catalogue

`tools/catalogue/build.mjs <bundle>` reads the props and the effects of the [OB:MP asset catalog](https://catalog.obmp.readym.io)'s
bundle and writes `src/CyrodiilCreative.Common/Pieces/pieces.tsv` and `ui/src/data/catalogue.json`. It leaves out what
there is nothing to build with: collision helpers, quest triggers and markers, the developers' test pieces, and meshes
the game ships untextured. Both are in the repository, so a clone builds without the bundle. The catalogue page shows each piece's picture from the public catalog site. Without
a connection a piece shows its name.

A line of `pieces.tsv` is a key and an asset, and then what else holds of the piece: `walk` (walked through: a plant, a
fire), `light=red,green,blue,reach` (a fire's light), `effect` (an effect with no mesh) and `nohit`. The crosshair and the precise tool's cursor find a
piece by the game's line through the screen (`ILocalProps.TryTraceScreen`, on Visibility without complex collision),
which hits only a mesh's simple collision. A `nohit` piece is one whose mesh has none in the game itself: shrubs,
ferns, ivy, roots, cobwebs, the bodies of some doors, some parts of the house kits, 100 pieces in all. The mode finds
those by their boxes, as it does a fire, an effect and a piece walked through, and no other piece: the line through an arch would
find the arch's box. `tools/catalogue/nohit.tsv` lists them and says how they were found, from the game's cooked
packages; the tool reads it.

The page's file says three things of a piece that the tool works out, and the server's file none of them:

- **Its set** (`p`, `packs.mjs`): where it is from, by the folder of the game's model, the longest prefix winning. A
  set may have parts, each with folders of its own (Anvil among the towns, the Great Forest in the wilderness, Sancre
  Tor among the fort ruins), and a piece of one says so (`o`). A piece of the Shivering Isles in a folder of no place
  (the homes, General) is filed under the Isles by its key, which leads with "SE". The palace, the city, its bridges
  and the settlements of the Isles lie in folders named like Cyrodiil's (`architecture/palace`, `architecture/city`)
  and are the Isles' too. A set's key is kept nowhere: not on an island, not with an account, not by the page.
- **Its kind** (`g`, `kinds.mjs`): what it is. The game's record says it of a door, a light, a plant and a
  container. A plain static or an activator says nothing, so those are told by the folder (furniture, lights, rocks,
  clutter, traps) and by the name's own words: the last one for what a thing is ("Cave Root 02" is a root, "Root
  Hall 01" a hall), any one for a light or a trap. What no rule holds for is a structure, which the file leaves
  unsaid.

An effect is of no set and no kind of piece. The page's file names the effects' own place beside the sets
(`effects`: its id, its name and how many there are), and says of each effect that place as its `p` and, worked out
by `effects.mjs` from what the asset catalog says an effect looks like (its `look`, read from a recording of it):

- **What it shows** (`g`, one of `EFFECT_KINDS`): the first of the catalog's words for the effect that is a kind of
  ours ("smoke" and "steam" are smoke and fog, "insects" wildlife). A word that says a colour of other things
  ("frost", "shadow") is passed over, so a frost mist is a mist, and an effect none of whose words is a kind is a
  glow of magic.
- **How big it looks** (`z`): the catalog's "hand-sized", "body-sized", "room-sized" and "huge" as the four sizes of
  the pieces' chips, so one size picked narrows pieces and effects alike under Everything.
- **Where it plays** (`v`): the catalog site's film of it, beside its picture (`t`).
- **Its name** (`m`, `names.mjs`): the key, which is the game form's editor id, with the set's code gone from its
  front ("RF", "AR", "IC", "ID", "OB", "SE", a town's name or code), the narrow and the wide halls said ("RFN",
  "ARW", "CN"), a shortened or misspelt word written out ("Rm", "Colm", "Crtyrd", "Pedistal") and the editor's
  capitals set right ("BASE", "TOPCAP"). Nothing is guessed. A code is dropped only on the pieces of the folders its
  pieces live in, and a word is written out only where the catalog's data shows what it stands for: the tool says
  beside each what shows it. A code whose pieces are known and whose meaning is not goes to the name's end in
  brackets as it is: a quest's id ("MS12", "SE11b"), "CS" of the caves, "DO" of the prison, "PC", "XP". Two pieces
  of one set and one part never come out under one name: each then says in brackets what of its key the other has
  not, and the tool stops where that does not tell them apart. The catalogue's own pieces (the fires, the effects,
  the kits' parts) keep the names they were given.

A piece's key is kept by every island that holds it: never change what a key means. The tool holds to it: it reads
the `pieces.tsv` that is there first and writes nothing when a key of it would be gone or would stand as something
else, unless `--allow-drop` or `--allow-remap` says that is meant (`nohit` may change: it is how a piece is found, not
what it stands as). The catalogue itself refuses a key written twice.

### The locations

`tools/locations/build.mjs <bundle>` reads the places of the same bundle (`places.json`) and writes
`src/CyrodiilCreative.Common/Islands/locations.tsv` (a key, the area, the spot and the yaw of an arrival: built into
Common, what the server and the game know of a location) and `ui/src/data/locations.json` (what the page shows: the
name, the region, the kind and where the catalog site serves its still, and the
game's map of Cyrodiil). Both are in the repository. The first eight locations are written in the tool with their
spots, as they were before it. Every other is a map marker of Tamriel under the catalog's slug of it, at the marker's
own place. Left out: the gates to Oblivion (99, switched off until the main quest opens them), markers of no kind or
no name (4), markers the catalog has no still of (30), and the eight that are the place of one of the first eight
already (Kvatch, Anvil Lighthouse, Wawnet Inn and Weye for Lake Rumare, Weatherleah, Water's Edge, Shardrock, and A
Strange Door for Niben Bay, whose marker hangs 68 m over the bay's floor). A place is filed under the first of the
ten great regions over its cell, or where none is, under its nearest neighbour's.

A location's key is kept by every island that stands there: the tool reads the `locations.tsv` that is there first
and writes nothing when a key of it would be gone or would stand somewhere else, unless `--allow-drop` or
`--allow-remap` says that is meant. `--check-pictures` asks the catalog site for every picture the page's file names
(`/media/` and the bundle's own path of the file) and writes nothing where one does not answer: the site serves a
bundle's pictures once that bundle is deployed to it, and a still shot anew has a new name, so the tool is run again
after a new bundle. Which places stand on the first screen is the page's to say (`FIRST` in `ui/src/locations.js`).

What a location stands without of the game's own world is no part of the tool's files: it is written by hand in
`src/CyrodiilCreative.Common/Islands/without.tsv`, a line a reference (the location's key, the ref id as eight
hexadecimal digits, and what it is, for whoever reads the file), and built into Common too. A line that does not
read, a key that is no location's and a reference named twice stop the mod as it starts, and a test says so first.
Kvatch's 270 were read from the game's plugins: how is in the notes beside the repository
(`cyrodiil-creative-notes/remove-game-objects-2026-12-08.md` and `kvatch-whole-2026-12-11.md`, with the script that
writes the list beside the second).

## Configuration

`mods/CyrodiilCreative/server/config.json`:

| Key | What |
|---|---|
| `database.path` | The SQLite file. Not absolute: from the server's own folder. Outside the mod's folder, which a deploy replaces |
| `island.area` | The area an island from scratch stands in (`L_Tamriel`). The other locations are in the mod (`IslandLocations`), each with its area |
| `island.originX`, `originY`, `originZ` | The middle of the top of the slab of an island from scratch, in centimetres. Shipped: over the Abecean Sea south-west of Anvil |
| `island.side`, `height`, `depth` | The slab's side at the usual size (small is half of it, large one and a half), the building room over it and under its top |
| `island.mostPieces` | The most pieces an island holds |
| `island.arrivalHeight` | How high over the slab a player's feet arrive: 15 as shipped, a little over it. At a location with no slab: 1 m over its spot (`IslandLocations.ArrivalLift`) |
| `noHarm` | Nobody takes harm |
| `noNpcs` | The game's own people and creatures are put away on every island. On as shipped |
| `noQuests` | No quest of the game's runs its script, for anyone on the server. On as shipped |
| `hideFlyers` | A flying player's character is drawn by nobody. Off as shipped: the builder sees their character |

## Not checked in the game

Seen working in one session: the slab stands and is lit, the shipped origin is open water off the coast, the player
arrives on the island, the tool's keys and Tab are heard, and the catalogue's pictures load from
`https://catalog.obmp.readym.io` in the game's browser.

First, the controls as they are since 2026-12-03, after the creative modes players know. One session was played with them
on 2026-12-04: the game's log of it shows the arrival's hold ending by itself 6.5 s after the new pawn (14.6 s after
the server froze the character), and the catalogue showed with its pictures. What else of this list was seen then is
not written down, so all of it stays here. They need the platform's build they were written against: the SDK in `.sdk/` is `1.3.2-rp.36f2cc81`, built by
oblivion-mod's CI from `rp-framework-1.3.2` at `36f2cc81`, and the game needs that build's mod as
well as the server its SDK:

- **the island's time of day**, which the user saw work in the game on 2026-12-11 (on the platform's `ILocalSky`,
  whose own manual lists what of it is unseen). What of this list was seen then is not written down, so all of it
  stays here. To see: that the sky and the
  light go to the time picked at once, for the owner and for a guest; that the island's time shows from the first
  moment after a load onto it; that two games on one island show the same sky; that "World time" brings the
  world's sky back at once; what a weather that is changing does as a time is picked; and the light of each of the
  six times, whose hours are guesses (6:00 for dawn, 19:00 for dusk);

- the view is third person as the game comes up, and after a load the view the player had; F5 goes through the three;
- the game's own HUD (its bars, compass and reticle) is hidden while the mod runs and shown again as it stops
  (`GameHud`, through the platform's `IUserInterface.SetGameHudVisible`, new in this SDK). The game shows its HUD
  again by itself as it fades back in after a load, and the platform keeps it from doing so; it gives the HUD back
  as the connection ends, so the mod hides it for every pawn anew. Not seen: that the HUD stays away after a load
  without flashing in, that the game's menus show as ever, and what else goes with the HUD (the game's
  notifications and quick keys stand in the same layout);
- arriving, the player is held where they arrive until the island stands, then walks; after a backup is brought
  back, which puts everyone in flight, they come down once the island has risen again, and not before; Space twice
  flies, twice again comes down, and Ctrl held down onto the ground lands there, each time without the game's cry of a
  fall (a flyer is set down with its feet 15 cm over what is under them, `FlightRules.LandingGap`);
- Ctrl never crouches the character while building or flying, Ctrl+Z neither, and the Ctrl of an undo does not take
  a flyer down (Ctrl goes down only once held 0.2 s alone, `FlightRules.DownAfterSeconds`);
- a flyer faces where the camera looks, in third person and to the others, and nobody's character is hidden;
- building is on as the player arrives on an island they may build on, B turns it off there, and a visit asked does
  not have it come back before the load;
- a click while building places, lets go or copies and the game does nothing with it: no swing, no guard, no change
  of view, with Alt, Ctrl or Shift held too, and a double click alike; the wheel goes through the bar and does not
  zoom the game's camera; F1 hides the page and opens no menu; F5 saves nothing, and Ctrl+Shift+F5 reloads the pages
  without changing the view;
- in the precise tool, while looking round, a click does nothing at all.

Then what the round of 2026-12-04 changed after the first session with those controls, none of it run in the game:

- a player arrives standing on the slab and not 4 m over it, with the chip ARRIVING and no key moving them, and walks
  about six seconds later with no fall and no cry (the feet are taken to be 15 to 30 cm over the slab while held); one
  who arrives where the owner set, in the air, still comes down first; Space twice while arriving flies;
- the right mouse button held half a second on a piece removes it (a second until 2026-12-08) (`BuildTool.BeginRemove`, the button's state asked of
  `IInput.IsKeyDown` every frame, `RemoveHold`), the ring closes in step with it, and a shorter press removes
  nothing; held on, the piece behind or beside goes after half a second of its own with the ring starting anew, and over
  the bare slab nothing goes; a click of the button puts a moved piece back and lets a saved group go;
- Q or E held turns the piece on by itself after a third of a second, ten steps a second, and stops as the key comes
  up, at the crosshair and in the view from above (the key is read from the machine, `HeldTurn`); with Ctrl held a
  turn is one degree, and a flyer does not go down on that Ctrl;
- a piece aimed past the slab's edge at the sea hangs out there on the ground's height, and not before the face
  (`BuildAim.FindSurface`); aimed level or up it still hangs 6 m ahead;
- U goes up into the view from above and comes back down, and F5 there does nothing (and reloads no page);
- the grid's lines round the piece in hand (`GridLines`, the platform's `PlaceLine`): that they show at all and how
  thin a 2 cm line reads from afar, that they lie on the floor the piece stands on without flickering in it, that
  they follow the piece and the height of its foot, that L takes them away and brings them back, and that they wait
  out of sight, not drawn anew, while a window is open;
- the grid's sizes: that a piece stands on two tiles a step and on an eighth, and that the lines follow the size;
- G since 2026-12-10: that a tap turns the grid off and on at the size it had and does not feel late (it acts as the
  key comes up), that G held 0.3 s shows the sizes over the bar and the wheel then steps the size and not the bar,
  that the same holds in the view from above, where the page says the press and the game reads the key itself
  (`BuildTool.FollowGridKey`) and takes the wheel's notches from the view, and that the sizes go as the key comes up
  or a window opens;
- the HUD since 2026-12-10 (the acts under the bar, the chips over it, the plates at the crosshair, the card of all
  keys), seen in a browser alone:
  - that the chips, the name over them and the plates at the crosshair read over the game's own ground in daylight,
    the plate above the crosshair in the ink's colour most of all, and that the two plates leave enough of the
    middle of the screen to aim by, with a large piece in hand too;
  - that the piece named under the crosshair is the one the middle button copies, M moves and the right button
    removes (`BuildTool.AimedKey`), with a piece in hand as with the empty hand, that it comes and goes without a
    flicker as the aim crosses a piece's edge, and what the search for it costs a frame on a full island (it is the
    search the empty hand already made every frame, now made with a piece in hand too);
  - that the Tilt chip lights on one press of R and stays while the piece leans (`BuildTool.IsTipped`), also for a
    piece copied from one that stands tipped, and that R held clears the chips it says it clears;
  - that H brings the card up and puts it away while building, not building and as a guest (`ToggleKeys`), and in
    the view from above, where the page hears the key itself; that Esc with the card up opens the game's menu as
    ever and the card is there again after it; that the card's sound is heard;
  - that "Next in row" shows after a piece placed with the crosshair and with N, and that six seconds is long
    enough to read it and short enough not to nag;
  - that the flight's keys beside the bar and the one chip at the top left are enough for a builder who flew by
    accident to get down again;
- a tilt by where the builder looks, since 2026-12-10 (`BuildTilt`, checked by its tests alone): that with "Tilt
  forward" E tips the top of the piece away from the builder and Q toward them, and with "Tilt sideways" E tips it
  to their right and Q to their left, from each of a wall's four sides, in first and third person and in the view
  from above (up the screen); that the line through the crosshair is the way the builder looks closely enough,
  also looking steeply down at a piece at their feet; that the side the view counts as changes where a builder
  expects it, at 45 degrees off a wall's face; that a torch with its back to a wall (T) tips by the side it shows;
  and how a piece tipped round both lines feels to bring back;
- the grid round the piece (`GridPatch`, drawn since 2026-12-09 as a pad and lines in a circle): how the pad (the
  platform's `PlaceFill`, gold at 0.28) reads on a sunlit ground, in shadow and at night, whether the 1.2 cm lines of a
  finer step read apart from the 2.2 cm tile lines and do not shimmer, whether light and dark lines by the island's
  ground hold up on a floor built of wood or stone and in a wall's shadow, and that 54 lines and a pad cost the game
  nothing noticeable (the lines a size has no use for wait under the island);
- Tab on an island the player may not build on opens the island's panel and not the game's menu;
- a drag that turns the view from above needs the platform to say the held button on every mouse move (new in the
  platform beside this build: without it the page never saw a button on a move, and no drag turned the view);
- T and a piece aimed at a wall: standing on it, the piece sticks out from the wall with its foot on it, and with its
  back to it, it stays upright and turns as the wall turns; on a slope it lies on the slope. That rests on the
  normal the game's line gives (`ScreenTrace.Normal`), which nothing here has read before: whether it is the face
  of a piece's simple collision or of its mesh, and that it points out of the wall and not into it;
- a take-off shows the Feather effect at the flyer's feet, to the flyer and to everyone on the island, once, and an
  arrival shows none, one's own or another's (`FlightEffects`: who flies is read from every `Player` of the server,
  which is taken to reach every game with its `IsFrozen` and `IgnoresCollision`; only one seen on foot for a second
  counts as taking off, which is taken to be longer than an arriving character is on foot before the server holds
  it; the feet are taken to be 90 cm under a character's place);
- with T on, a piece copied from a wall or moved (the middle button, M) comes into the hand with the hold off and
  is not tipped a second time;
- Tab opens the pieces as they were left: the set, the search, the chips, the order and the place scrolled to, that last one
  in the game's browser too (in a browser it is seen to work);
- the Pieces window since 2026-12-10 (the sets on the left and the kinds on the chips, a chip's count, the order's
  control, a tile's name, where it is from and its size, the names the catalogue's tool makes), seen in a browser
  alone: that a tile's three lines and a chip's count read in the game's browser, that four rows of tiles are enough
  on a laptop's screen, and that a name with its part ("Rock 01, West Weald") reads in the hand's line and on the
  plate at the crosshair over the game's ground;
- N tapped stands the next piece of the row the way the row goes; N held a third of a second shows the piece on the
  side of the last one nearest the view, alone (the hand's own piece hides meanwhile), follows the view, and stands as
  the key comes up; a row turned so goes on that way;
- **the sounds**: that any of them is heard at all (the platform's `ISounds` has not run in the game either), that
  each fits what it is played for (they were chosen by their names in the asset catalog, none was listened to), and
  that a tile under the mouse and the wheel through the bar tick and do not rattle;
- **the page's look** in the game's browser. The flat look with Spectral was seen in the game on 2026-12-07 in grey (its
  fonts load, the HUD reads). Its brown and gold of the same day has not been
  seen there, nor that the window scrolls smoothly. Seen in the game on 2026-12-04 with the look before it: built-in fonts and a
  `border-image` of an SVG show as in Chrome;
- the welcome's four pages: Enter and Space turn a page and do not lift the flyer, the left arrow turns back, Esc
  closes it without opening the game's menu;
- Delete with the mouse over a slot of the catalogue's bar empties it, and does not when the mouse is elsewhere;
- **Removing finds what it is aimed at.** In the session of 2026-12-04, when Delete removed, the game heard it 56 times and removed
  almost nothing: the candelabras being removed are 36 cm wide, and the game's line through the crosshair has to hit
  a mesh's simple collision to the pixel. Since then a line that hit no piece finds the one it passes through the box
  of, or passes within 2 degrees of (`IslandModel.TryFindNear`). To see: that a candelabra and a chair are removed and
  outlined (with an empty hand) from a few metres with the crosshair near them, and that aiming at the bare slab
  beside a wall does not take the wall;
- **O** opens the island's panel while building and while not, typed in the chat's line or a search box it
  is a letter, and the game does nothing of its own on it; Tab opens the Pieces window whatever was open last;
  with building off there is no Pieces window, and what Tab's press opens is the panel.
- **the island's panel** (2026-12-10), seen in a browser alone, with a stand-in for the game beside it:
  - that the game's half of holding the mouse and keys still fits a panel that leaves the world in sight: the
    character stands still and the view cannot be turned while it is open, and whether a builder wants to look round
    with it open (the hold is the same as for the Pieces window, `BuildOverlay.ApplyHold`);
  - that a weather picked changes the sky beside the panel at once, and a ground the slab, and how the panel reads
    over a sunlit world at its edge;
  - that O closes the panel and the same press does not open it again (`PanelKey`, the game hearing the press
    after the page has given the keys back), that O held as it opens the panel does not close it (the page takes an
    O heard down in the panel's first 0.6 s for the one held from before, which holds for a keyboard that waits up
    to that long before it repeats), and that Esc on a question, on the places and on the panel never opens the
    game's menu;
  - that Tab in the panel brings the pieces and, held on, does not close them again;
  - whether the piece in hand still shows in the world beside an open panel, and that the wide view of the places
    scrolls smoothly.

Then the view from above (2026-12-04), of which nothing has run in the game. It stands on two parts of the platform
that have not run there either: `ICamera.Set`, called whenever the view moved, and `ILocalProps.TryTraceScreen` through
a point that is not the screen's middle while such a camera is set (read in the native code: the line is the player
controller's own deprojection, which goes through whatever the view is on). To see:

- U lifts the view over the character with a short glide, the cursor shows, and U or Esc glides back to the game's
  view; the same after a visit or a load, which ends it;
- the piece in hand hangs under the cursor and stands there on a click, where the cursor is at the click and not
  where it was a frame before; the right button held, the middle button and M find the piece under the cursor; with
  the cursor over the sea past the slab the piece hangs on the ground's height, not near the camera and not on the
  seabed, and with the cursor over the sky nothing hangs and a click stands nothing;
- from first person, the character is drawn whole under the view (the game's view is held in third person,
  `ICamera.LockView`), and first person is back once down again;
- Tab or O held on past the keyboard's repeat delay leaves the window or the panel open; Alt held keeps the piece's height and the
  other keys still work; R held sets the piece straight;
- as the pieces' window closes the piece hangs where the cursor is now;
- W A S D move the view and stop as the key comes up (the page hears the keys: one that the game's browser does not say
  up would keep the view moving until pressed again), the arrows turn and tilt the view while held, the middle button dragged does the same and clicked still copies,
  the right button dragged turns and tilts, the wheel zooms;
- what the game draws of the character meanwhile, and that it neither walks nor flies on those keys;
- Tab and O open the pieces over it and the island's panel beside it, and it is there again as they close; the catalogue's search takes letters without
  moving the view;
- how smooth the view moves: the camera is set once a frame while it moves.

Then the accounts' numbers (2026-12-04), run in the tests with a real store and in no game: that the `accounts` table
of the dev server's file has every owner after the migration, first seen as their island was made; that a connection
adds one to `joins`, and `seconds_at_home`, `seconds_away`, `pieces_placed`, `pieces_removed` and `visits` grow by
what was done, a minute late at most and whole after a disconnect, the time of a visit as time away; and that the server's log has no line saying they could not be
written.

Then what 2026-12-08 added, none of it run in the game:

- the right button's hold that removes takes half a second, and the ring closes in that time;
- **the effects as pieces**: that one plays where it stands and goes on playing (the catalog's "plays on" is its own
  reading of a recording, and nothing starts a system again that ends), that it is there again after a load, that the
  crosshair finds and outlines it by the small box at its foot (a fog as wide as a room is picked only there), that
  the catalog's pictures of effects load in the game's browser, that one with a long warm-up (a mist, 30 s) shows at
  all, and what a few dozen of them cost the frame;
- **the effects' own place in the Pieces window** (2026-12-11): that the game's browser plays an effect in its tile
  under the mouse (a VP9 webm from the catalog's site, seen playing in the Chromium the page's pictures are taken
  with and not in the game), and that the left column, with a label and a row more, still shows every set at the
  game's window sizes.

- **the ground**: that the slab shows the ground picked, lit as the game's ground is, from
  above and from its sides; how wide a repeat looks (`WA_Tiling` 250, a guess) and how much 128 m of one texture
  repeats from the air; that the footsteps sound of the ground; that a backup brings the ground back.

- **the island's location**, nothing of which has run in the game. It stands on three parts of the platform this mod
  had not used: the spawn point (`SpawnPoints.Set`, read by the game's load in place of the saved place), the move of
  a player to another area (`PlayerTeleportEvent`) and the terrain's height (`ILocalProps.TryFindGround`). To see:
  - a new owner is asked where to build a moment after closing the welcome (the order since 2026-12-11, seen in the
    page's tests and pictures only), the arrows and Enter pick a place, and Esc or Enter with
    from scratch picked leaves the island on its slab with no load; the keys of that card do not reach the game; the
    first steps begin only once that choice is made, and for a place chosen only there, after the load;
  - More places, over the game and in the wide view of the island's panel: that its 301 cards scroll smoothly in the game's browser
    with the pictures coming as they near the view, that the wheel scrolls them, that words typed reach the search
    box (over the game the page has to have the keyboard for it), that an arrow held goes on from card to card, and
    that Esc there goes back to the first screen and does nothing of the game's;
  - Build here, and Move the island in the island's panel, load the game and end at the place: on the ground a step
    from the door the spot was taken from, looking away from it, with ARRIVING until the land is found and then on
    foot; that the load itself ends there (the spawn point) and the character is not seen moved after it; that the
    place's name stands over the game for some seconds; and the same for a guest who was on the island;
  - each of the first eight places: that the spot is open ground and not inside something the Remaster added, how
    much of the 128 m room round it is land one can build on (Anvil Lighthouse and Niben Bay are mostly water, Kvatch
    and Bruma have a city wall in the room), and that the building room's 16 m down is enough on its slopes;
  - the 293 places that are map markers, none of which was stood at: that a marker's spot is where the Remaster's
    fast travel ends and is open; that the Remaster's land lies where the 2006 terrain does, against which the spots
    were measured (0.6 m under it to 7 m over it); that an arrival at a spot over the land comes down onto it or onto
    what stands there (the dock at the Imperial City Waterfront, the bridge at Castle Skingrad, the floors of
    Miscarcand, Ceyatatar and Fort Homestead), and at a spot under it (Cracked Wood Cave, 0.6 m by the old terrain)
    is on the land after ARRIVING and has not fallen through it; that the way a marker faces is a way worth looking;
    which places are too steep or too wet to build on (by the old terrain the land of half of them rises 33 m or
    more across the room, 17 are a third water or more, and Dzonot Cave and the Imperial Sewer's south east exit
    stand in the shallows);
  - Applewatch and Varus Camp, which are on the first screen for their ground, unseen: snow on a mountainside that
    rises 20 m across the room, and dry hills that rise 9 m;
  - a piece aimed at the land stands on it, the grid's lines lie on it, the view from above works over a hillside, a
    flyer lands on the land and on a piece, and past the room's edge a piece shows that it may not stand;
  - a player who walks through a door of the game's at a place (an inn, a city's gate, the strange door) is brought
    back to the island by the platform after the load, once, and is told the island is out of reach only where that
    failed;
  - a player whose character was saved inside a house, or in another world space, starts on their island after
    connecting (the spawn point is set as they connect, before their game's first load);
  - the island moved back to from scratch stands on its slab with every piece where it was, and the arrival point
    is over the middle of the slab again;
  - the Visit tab shows each island's place and its picture, and the catalog site's pictures of places, and its map
    of Cyrodiil on the More places tile, load in the game's browser as its pictures of pieces do;
  - the server's log has `Spawn point of ...` at every going, `Island #... stands at '...'` at a move, and no error.

- **the game's own world** (Kvatch without its gate and its wall, and the things a builder removes). Seen in the
  game on 2026-12-11, by the user: at Kvatch the gate to Oblivion is gone, and the red sky stays (see the weather,
  under "How an island reaches a game"). Nothing else of it was seen. It stands on a part of the platform
  (`IHiddenReferences`, and the ref id in `ILocalProps.TryTraceScreen`'s answer) whose own manual lists what of it
  is unseen: above all that a static the game has disabled leaves sight and the way at all, and that the line
  through the screen names the reference of a static it hits. To see:
  - at Kvatch: that the gate went with its fire, sound and glow, and does not show for a frame after a load;
    that the rounded rocks and the blades of Oblivion and the stump are gone; whether the 14 talon rocks stay (the
    asset catalog lists them as foliage of the Remaster's map, which no hidden reference takes); that no map
    marker of the gate is on the compass or the map;
  - **Kvatch's wall**, which stood whole and solid in the game on 2026-12-11, by the user, on SDK
    `1.3.0-rp.fbd8b38a`: the game's log said `the server hides 270 reference(s) here, 270 known` before the load and no
    failure, and the player stood on the city's wall. The cause read in the game's code is the platform's: the
    game hides a disabled reference's actor only if the actor is paired as the reference is disabled, and here
    the list comes before the load. A fix for it (oblivion-mod, "Tell the game again when a hidden reference's actor
    shows") is in the SDK this mod is built with since `1.3.0-rp.bc3c4ef9`, and has not run in the game. A review of it read further in the game's
    code: a cell that attaches skips a reference that is already disabled and pairs no actor with it, which that
    fix does not reach, so the wall may stand with it too. In the same session coarse rocks stood
    inside the wall ring that one walks through: the Remaster's merged meshes, most likely. To see with a
    platform that has the fix: that the city's wall, its
    towers, its gate and the door in it are gone from sight and from the way, with the road's wall and the
    barricade; that nothing unseen blocks the way where the barricade stood; whether the wall still shows from
    afar (the Remaster draws the city from a distance from merged meshes of its own, `BP_CVista_Kvatch` for the
    wall and `BP_CVista_Kvatch_Large` for the buildings inside it); how the buildings inside the wall look with
    no wall round them, which stay and are walked through; and what hangs in the air where the wall carried it;
  - **Kvatch's sky** with a platform that has the fix: that no red sky comes at all, at a first connection onto
    the island and at a visit or a move to it, held in a weather and left to the game's own, and that the game's
    log has `Skipped script 0x001778C5 on 0x0001E8A3, the server hides that reference here`;
  - with an empty hand at any location, the crosshair on a rock or a wall of the game's: that the plate
    "Surroundings" shows under it, and not over the terrain, a tree, a piece, a person or the sky; that the right
    button held half a second takes it, the ring amber, with the sound of a removal, and that it is gone a moment
    later with nothing left to walk into; that the same press, held on, takes the next thing behind it and never a
    piece, and that a press begun on a piece never takes the land;
  - that one thing on the screen is one reference more often than not (a ruin is many: each goes by itself, and
    nothing shows where one ends);
  - Ctrl+Z brings the last one back where it stood, with its collision, and Ctrl+Y takes it again, in order with
    the pieces placed between; a co-builder's undo brings back their own;
  - the Surroundings section: the count follows, the held button brings everything back and the panel closes on
    the place whole again, and Ctrl+Z takes it all away once more;
  - after a visit elsewhere and back, a reconnect and a server restart, the same things are gone, and a second
    player on the island sees it without them from the moment they arrive;
  - the island moved to another location finds that place whole, and moved back, the same things gone;
  - in the view from above the plate and the amber ring are at the cursor;
  - how a game takes it when the thing the builder stands on is removed under them, and how long a game takes over
    several hundred hidden references as a player arrives;
  - the server's log has `Island #... stands without ... reference(s) of the game's world at '...'` at each
    change, and no line saying references could not be hidden.

- **the photo mode**, played by the user on 2026-12-11 (on the platform's `IScreenFilter`, whose own manual lists
  what of it is unseen). On the SDK before `1.3.0-rp.bc3c4ef9` a look stayed over the picture for good. On that
  SDK the looks change the picture, Natural gives the game's picture back and the game's log no longer says a
  filter every frame, but Portrait looked the same as Natural, a focus at 0.75 m blurred nothing and one at 0.5 m
  blurred everything. Read in the game's code since: the engine's own lens is weak at the game's wide view, and at
  the user's graphics settings the engine draws a blur only in a narrow band of sizes. The SDK since
  `1.3.0-rp.101c400d` gives a focus a longer lens (the platform's manual has the numbers), not seen in
  the game: at low post-process quality a focus should blur what is far by about one amount or not at all.
  What else of this list was seen is not written down, so all of it stays here. To see:
  - F10 brings the panel and takes the HUD, the piece in hand and the grid's lines away, on one's own island and as
    a guest on another's, on foot and in flight; F10 or Esc brings all of it back and the game's picture with it,
    exactly as it was, and Esc opens no menu of the game's on the way;
  - that F10, taken from the game since 2026-12-10 (`KeySource.BeforeGame`), no longer brings the game's frame
    counter with the photo mode, and does nothing of Windows's own; that the arrows, Backspace and Esc can be taken from the game (`KeySource.BeforeGame`), and
    that an arrow held goes on by itself and stops as it comes up;
  - each look over the game: that Sepia is brown and not grey (the tint after the saturation), that Black and
    white, Noir and Moonlight read as their pictures on the page do, and how far the page's picture of a look is
    from the look itself (the page's arithmetic is its own, `photo.js`, and not the game's);
  - the vignette and the grain from 10% to 100%: that each shows at all, how strong the ends are, and what "Default"
    leaves (the game's own vignette and grain, which nothing here knows);
  - the focus: that anything blurs (the game's graphics options may switch its depth of field off), that 3 m is
    where the character stands in third person, how the stops from 0.5 m to 64 m and f/1 to f/32 feel, and that
    the look wins over the game's own grading at a place such as Kvatch;
  - that the panel and the hints are drawn over the filter, unfiltered, and that F1 leaves nothing of the page in
    a screenshot (Steam's F12, Print Screen) while the look stays;
  - that the looks' pictures load in the game's browser, that an SVG colour matrix, `mix-blend-mode` and
    `backdrop-filter` under a mask draw there as in Chrome, and that the panel reads at 3440x1440;
  - that the mouse's buttons and Tab do nothing in the mode, the wheel and the game's other keys are the game's,
    and Space twice still flies; that B and O do nothing until it is left;
  - that a load in the mode (sent home, the island moved) ends it, with the game's picture on arrival, and that
    going back in shows the look and the settings it was left with;
  - the sounds of the mode, which are the building's own (on, off, a step, a section, an undo).

Then what players asked for, added on 2026-12-15, none of it run in the game:

- **nobody of the game's own, and no quests**: that Kvatch's guards, the people of Water's Edge and the animals round
  a place are gone, also after a while there and after a second visitor came; whether one is seen for a moment
  before it goes, as the game finds it before the server's word is back; that a summoned creature stays; that the
  game's log has `Skipped quest` lines and `Session defaults from the server: quests 1`, and that no quest's message
  or journal entry comes up in a new player's first minutes (88 of the game's quests with stages start by
  themselves, ten of them of the DLCs and the Deluxe edition); whether a trigger or a door's script still moves one
  on, which that rule does not cover;
- **F1 with building off**: that it hides the page and brings it back on foot, in flight and as a guest, and opens
  nothing of the game's; that the page is there again after a load;
- **the pace of a flight**: that Shift and the wheel are heard together, building, not building and in the photo mode,
  in each of them after the others, and that the bar's slot stays meanwhile; that the game's own zoom does not move with them; how 0.25x and 2x feel,
  and at 64 m/s (2x with Shift) whether the land ahead loads in time; that the pace is there again after a restart
  of the game;
- **travelling by the map**: that a place clicked on it is where one stays, on foot and with the keys, after one
  load; that one who flew as they opened the map comes down to walk there; that Space twice flies and lands there at
  once; that the chip and the row at the foot say one is off the island, and no banner names the island's place;
  that building ended and comes on again only back on the island; that the panel's button brings one back through
  one load, and with none on a small island or with the arrival point near the edge one flew over, ends on foot where
  arrivals stand, and never leaves one hanging in the air; the same for a guest on another's island, with the owner on it and away; that a door of
  the game's still brings one back; what riding a horse does to any of it;
- **clearing the island**: that Ctrl+Delete is heard and taken from the game, that the ring closes in 1.5 s and a key
  let go stops it; how an island of 2,000 pieces goes, and comes back on Ctrl+Z, for everyone on it (the frame rate,
  and how long until all of it stands); that whoever stands on a piece falls with no harm;
- **the island's size**: that the slab grows and shrinks under one's feet with nobody falling or thrown up, and no
  flicker where the two slabs lie in one plane for a moment; that the ground picked covers the new one; that a large
  slab looks right from the air and its corner is clear of the lighthouse's rocks; that a guest sees the change too,
  and one who stands past the edge of a smaller slab falls into the sea with no harm; a larger room at a location,
  and whether the land under its edges has loaded; the same size after a load, a visit and a server restart.

What the players' feedback of 2026-12-18 changed, none of it run in the game. The rules of the level are in the
tests (`BuildAimTests`), the words in the page's tests and pictures:

- **the level** (`level-lock`): that with Alt held a floor in hand slides level past the edge of a raised floor, from
  above and from under it, and does not jump down to the ground; that Alt with the middle button on a raised piece
  brings what is in hand to that piece's height, and the plate under the crosshair says Match height then; that F, V
  and the wheel move the level while Alt is held, and the Height chip says "locked at" with the level; that a piece
  raised so stays at that height as Alt comes up, with the aim still on what it rested on, and the chip then says
  its height;
  that it holds in the view from above, where the page hears the button and the wheel;
- **Ctrl, Alt and the wheel** (`modified-wheel`): that the platform gives the wheel's bind the notch with Ctrl or Alt
  held (the bind has no modifier, and takes its key whatever is held), that with Ctrl the piece turns a step a notch,
  up as Q and down as E, that a flyer who holds Ctrl for it does not sink, that with Alt the piece goes up on a notch
  up, and that the game's browser does not zoom the page on Ctrl and the wheel in the view from above;
- **the empty hand's slot and the card's Back** (`empty-slot-and-back`): seen in the page's pictures and tests
  alone. In the game: that 0 lights the slot before the nine and a piece taken into the hand puts it out, and that a
  click on Back turns a guide's card a page back and does not turn it on;
- **the gizmo** (`gizmo-drag`): nobody has yet seen the gizmo work in the game, and players say it does not. Read
  through, every step from the mouse to the piece is there (the page's drag, the platform's held buttons on a move,
  `PreciseTool.BeginDrag`, `MoveDrag`, `EndDrag`), and the one thing found that reads as a broken gizmo is the step:
  at whole tiles nothing moved before the mouse had gone 0.9 m along the arrow. To see: that the gizmo stands over
  what is picked, that a short drag along an arrow moves the piece a quarter tile and the gizmo goes with it, and
  that the ring turns. If it still does nothing, the game's log of that session is what says where it stops.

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
7. **The mouse.** Before SDK 1.3.0 the platform could not take mouse buttons from the game: a click was heard by
   the mod and by the game both, and the game swung the character's arm (its log showed the swings), so `hideFlyers`
   hid a flyer. Now building takes them (see the first list above) and `hideFlyers` is off.
8. **The island's weather.** That a weather picked in the island's panel shows at once for everyone on the island and stays
   (the game's own weather does not take over), that it is there again at the next visit, and that the server's log
   has no stream of refused weather reports. Written against the platform's code (`WeatherSyncSystem`,
   `WeatherControl`), run in no game.
9. **The island rising after a load** ([plan](docs/plans/01-island-loading.md)). Needs the platform's build with
   oblivion-mod's `b1839d42`: that a big island rises over a few seconds with no frame over 33 ms (the game's log says
   `[PropControl] Stood <n> prop(s) in <ms> ms; the longest frame ...`), nearest first, plants and fires last; that the
   island card says RAISING ISLAND with the count; that building and walking wait for the whole island and then work;
   and that walls block after the 5-second re-stand. With the platform build the servers run now, the card shows
   RAISING for the 6 s the pawn takes to settle and the island still comes up in one frame.
10. **Ctrl**, down in flight, is taken from the game while flying (since SDK 1.3.0), so it no longer toggles the game's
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
    that the island card says RAISING and then "Island restored"; that a visitor walking on a floor the backup does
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
    meshes against a stand-in of the game's props, the cards, the save card and the hand's line in the page's tests and
    pictures.
16. **Who may come** ([plan](docs/plans/05-access.md)). With one player: that a new island's card says Private, that
    a mode picked shows once the server has it and is there again after a restart, that the island card shows the
    seal or the gate, that "Set arrival point here" over the slab is taken and past its edge refused with a line over the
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
    Visit loads the game into the other island's world and the player arrives at its spot, held there, with the island
    whole, and Go home the same at home; that the other players on it see each other and every change at
    once; that the island card says "Valen's island" and the chip VISITING or CO-BUILDER; that O, B and Tab open the island's panel
    for a visitor, the game's own menu staying shut on Tab, and the row at the foot of the screen says "Go home or visit" there; that an invitation's line shows for twenty seconds
    and the island waits in the Visit tab; that "Martin joined" shows as someone comes; that a co-builder builds while
    the owner is there, each one's Ctrl+Z takes back only their own; that with "Build while you are away" on (as it is
    for every island since 2026-12-08) a co-builder finds the island of an owner not connected in the Visit tab, comes
    and builds there, and goes on building as the owner leaves, and with it off building ends with a line as the owner
    leaves or drops, with nothing left in hand; that Visit and Go home end building at once and a click before the
    load places nothing on either island; that a co-builder's page never shows the owner's settings, not even for a
    moment after the load; that with 31 others on, one more is refused and the owner still gets on; and that the server's log has
    no error. The server's side runs in the tests (the list, invitations and their end, co-builders across a restart,
    the room of 32, visits refused or unread, the roles told, nothing built on the way), the game half's in a test of
    the tool and of what a co-builder hears, the page in its tests and pictures.
18. **First steps** ([plan](docs/plans/07-first-steps.md)). With a new account: that the welcome rises a moment after
    the island stands, with the game's sound of a new place found (and from the "?" with none), and not over the
    inventory, the map or the chat's line; that while it is up B, H, the tool's keys, the flight and the mouse do
    nothing; that closing it with Space does not lift the flyer, with Esc does not open the game's menu, and with a
    click places nothing (the card closes on the key's release, and the game lets go of the input a frame after); that
    the checklist ticks on a placing, a turn and Tab, glows and goes; that the precise tool's card rises at the first P
    and the "?" brings each back; that none of it shows again after the game is started anew, on another machine too,
    and that an account that had built before sees the welcome once at its next arrival, on its island as it stands,
    and no checklist (the migration that takes the mark back ran in the tests and on the smoke test's empty file
    only). That a card the page raised over a menu of the game's own is sent
    back (`CardAway`) rests on the game's cursor being reported a frame late, which nobody has watched.
    **Keys held as the welcome takes the input** (W to fly on, Shift to go faster, Space to rise): that the card does
    not close as one of them comes up (the game's browser says a held key down again and again, never as a repeat, and
    the card takes a key it hears down in its first 0.6 s for one held from before), and whether the game's own walking
    or flight is left stuck going on once the card is closed, since their releases went to the page and not the game.

## Conventions

Lines end with LF. No em-dash anywhere: a test checks both. Comments say why, in plain sentences.
