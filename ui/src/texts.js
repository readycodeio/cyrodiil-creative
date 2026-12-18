// Every word the page shows, in one place.
export const TEXTS = {
  // The one chip at the top left, there only for a state that is not the usual one (building or not, on foot, on
  // one's own island): in flight, held where one arrived until the island's ground stands in the game, and on
  // another's island, as a guest or as one who builds there. The precise tool and the view from above say their own
  // titles there. Arriving says what the wait is for: players took the held seconds for a fault.
  flying: "Flying",
  arriving: "Arriving: you can walk in a moment",
  visiting: "Visiting",
  // Gone off the island one is on, by the game's map or in flight: one's own or another's.
  offIsland: "Off the island",
  coBuilding: "Co-builder",
  // The island card's name on one's own island: another's is named for its owner (visits.islandOf).
  island: "Your island",
  // The line over the game for an invited player, for twenty seconds, and the key that opens the island's panel,
  // where the islands to visit are.
  invitation: (name) => `${owner(name)} invites you to their island`,
  invitationHow: "then Visit",
  // The island's own key, O: its panel, opened and closed.
  islandKey: "O",
  // Under the island card for a moment, as someone comes onto the island.
  came: (name) => `${name || "A player"} joined`,
  rising: "Raising island",
  // The island card's word, once, after a backup was restored.
  broughtBack: "Island restored",
  emptyHand: "Empty hand",
  moving: "Moving",
  // A saved group in hand, over the bar, and why it may not stand where it hangs when the island has no room for it.
  groupInHand: (name, pieces) => `${name}, ${pieces.toLocaleString("en")} pieces`,
  needsRoom: (needs, room) => `Needs ${needs.toLocaleString("en")}, room for ${Math.max(0, room).toLocaleString("en")}`,
  gridOff: "Grid off",
  // The grid's sizes side by side over the bar, while G is held: each by the length of its step and its word, then
  // how to pick one, said between the wheel's glyph and the key's. With the grid off the plate's title is gridOff.
  gridPicker: {
    title: "Grid",
    metres: (metres) => `${metres.toLocaleString("en")} m`,
    sizes: { 0.5: "two tiles", 1: "tile", 2: "half", 4: "quarter", 8: "eighth" },
    how: "scroll, release",
  },
  cannotStand: "Can't place here",
  // The settings of what the hand holds, under its name and over the bar: a chip for each, with the key or keys that
  // change it, its name and its value. One that differs from plain is lit. Size is always there for a piece, so a new
  // builder learns it exists; Tilt comes only while the piece leans or Q and E turn it round another line than the
  // upright one (R). The grid's chip is never lit: every size is as usual as another.
  chips: {
    grid: { keys: ["G"], name: "Grid", off: "off", linesHidden: ", lines hidden" },
    // How the piece attaches to the surface the aim is on (T), by the game's names for it (SurfaceHold): standing on
    // it, or with its back to it. Not "back to surface", which reads as going back. And not "Snap", which it was:
    // in a game that builds, a snap is a piece clicking onto the grid or onto its neighbour's edge, and players
    // looked for that under this key.
    snap: { keys: ["T"], name: "Attach", values: { Off: "off", StandOn: "on its base", BackTo: "on its back" } },
    // Over where the piece rests, in centimetres. While Alt keeps the piece at a height: that height, over the
    // island's ground, which is what another piece has to match.
    height: {
      keys: ["F", "V"],
      name: "Height",
      value: (cm) => (cm === 0 ? "0" : `${cm > 0 ? "+" : "-"}${Math.abs(cm)} cm`),
      locked: (level) => `locked at ${level}`,
    },
    size: { keys: ["X", "C"], name: "Size", value: (scale) => `${scale}x` },
    // The line Q and E turn the piece round now, where it is not the upright one. Back at the upright one with the
    // piece still leaning, the chip says that alone.
    tilt: { keys: ["R"], name: "Tilt", values: { Pitch: "forward", Roll: "sideways" }, tilted: "Tilted" },
  },
  // Just above the crosshair, on a small plate with no keys: what differs from plain of the piece in hand, its
  // height, its size and its tilt, with a dot between them. Nothing while nothing differs.
  differs: {
    tilted: "tilted",
    tilts: { Pitch: "tilt forward", Roll: "tilt sideways" },
    join: (values) => values.join(" · "),
  },
  // What the keys do, each as KeyGlyph draws its keys (lmb, rmb and mmb are the mouse's buttons, scroll its wheel
  // turned, "+" stands between keys held together, "2x" before a key pressed twice, "to" between the first and the
  // last of a run), a word for how where a press is not enough ("hold"), and what it does.
  //
  // Under the bar, the few a builder uses every minute, in a row that never changes its place, and H for the rest.
  // With a saved group in hand and with a piece being moved the same row says what the buttons do then. Beside the
  // bar: Tab at its left, and at its right the row's key for a few seconds after a piece is placed, and the flight's
  // keys while flying. Under the crosshair, with the aim on a piece that stands: what the buttons do to it. At the
  // end of the chips, while anything of the piece differs: R held, which sets all of it plain again. Not building,
  // one short row: for an owner the way into building and the island's panel, for a guest the panel, where the
  // way home is, and the photo mode.
  acts: {
    place: { keys: ["lmb"], does: "Place" },
    remove: { keys: ["rmb"], how: "hold", does: "Remove" },
    rotate: { keys: ["Q", "E"], does: "Rotate" },
    undo: { keys: ["Ctrl", "+", "Z"], does: "Undo" },
    allKeys: { keys: ["H"], does: "All keys" },
    pieces: { keys: ["Tab"], does: "Pieces" },
    placeGroup: { keys: ["lmb"], does: "Place all" },
    letGo: { keys: ["rmb"], does: "Cancel" },
    pickPlaced: { keys: ["P"], does: "Select placed pieces" },
    putDown: { keys: ["lmb"], does: "Place" },
    putBack: { keys: ["rmb"], does: "Cancel" },
    backDown: { keys: ["U"], does: "Exit overview" },
    nextInRow: { keys: ["N"], does: "Next in row" },
    copy: { keys: ["mmb"], does: "Copy" },
    // Under the crosshair in Copy's place while Alt holds the height: the middle button then takes the height of the
    // piece the aim is on, and the hand keeps what it holds.
    matchHeight: { keys: ["mmb"], does: "Match height" },
    move: { keys: ["M"], does: "Move" },
    reset: { keys: ["R"], how: "hold", does: "Reset piece" },
    build: { keys: ["B"], does: "Build" },
    island: { keys: ["O"], does: "Island" },
    // Away from home O opens the panel whose first button is the way home, over the islands to visit. Not "Island,
    // go home", which read as an order to the island.
    islandAway: { keys: ["O"], does: "Go home or visit" },
    // Off the island: the panel's first button brings one back.
    islandBack: { keys: ["O"], does: "Back to island" },
    photo: { keys: ["F10"], does: "Photo mode" },
  },
  // The card of all keys (H), at the right of the screen while the game goes on under it: every key that does
  // something now, grouped by what one is doing (keys.js puts the rows together for building at the crosshair, the
  // view from above, an island one is not building on, and a guest). A row is a hint with a note after it.
  keyCard: {
    title: "All keys",
    close: { keys: ["H"], does: "Close" },
    titles: { placing: "Placing", piece: "The piece in hand", grid: "Grid and surfaces", views: "Views and tools", view: "The view", windows: "Windows" },
    rows: {
      place: { keys: ["lmb"], does: "Place" },
      remove: { keys: ["rmb"], does: "Remove", note: "hold" },
      letGo: { keys: ["rmb"], does: "Cancel", note: "a move, or a group in hand" },
      copy: { keys: ["mmb"], does: "Copy", note: "the piece you look at" },
      move: { keys: ["M"], does: "Move", note: "the piece you look at" },
      nextInRow: { keys: ["N"], does: "Next in row", note: "hold to aim it" },
      slots: { keys: ["1", "to", "9"], does: "Slot", note: "or the wheel. 0: empty hand" },
      undo: { keys: ["Ctrl", "+", "Z"], does: "Undo", note: "Ctrl+Y redoes" },
      clearIsland: { keys: ["Ctrl", "+", "Del"], does: "Remove all pieces", note: "hold" },
      rotate: { keys: ["Q", "E"], does: "Rotate", note: "Ctrl: by 1°, or the wheel" },
      tilt: { keys: ["R"], does: "Tilt axis", note: "hold to reset the piece" },
      size: { keys: ["X", "C"], does: "Size" },
      height: { keys: ["F", "V"], does: "Height", note: "or Alt and the wheel" },
      lockHeight: { keys: ["Alt"], does: "Lock height", note: "while held" },
      matchHeight: { keys: ["Alt", "+", "mmb"], does: "Match height", note: "the piece you look at" },
      grid: { keys: ["G"], does: "Grid on, off", note: "hold to pick a size" },
      gridLines: { keys: ["L"], does: "Grid lines" },
      snap: { keys: ["T"], does: "Attach to surface" },
      fly: { keys: ["2x", "Space"], does: "Fly, walk" },
      flight: { keys: ["Space", "Ctrl", "Shift"], does: "Up, down, faster", note: "in flight" },
      flightPace: { keys: ["Shift", "+", "scroll"], does: "Flight speed", note: "in flight" },
      precise: { keys: ["P"], does: "Precise tool" },
      above: { keys: ["U"], does: "Overview" },
      changeView: { keys: ["F5"], does: "Change view" },
      photo: { keys: ["F10"], does: "Photo mode" },
      hide: { keys: ["F1"], does: "Hide UI" },
      stop: { keys: ["B"], does: "Stop building" },
      build: { keys: ["B"], does: "Build" },
      pieces: { keys: ["Tab"], does: "Pieces" },
      island: { keys: ["O"], does: "Your island" },
      islandAway: { keys: ["O"], does: "Go home or visit" },
      islandGuest: { keys: ["O"], does: "Go home or visit", note: "or B, or Tab" },
      // In the view from above the mouse's cursor is the aim, and the wheel and the drags are the camera's.
      removeAbove: { keys: ["rmb"], does: "Remove", note: "hold, with the mouse still" },
      copyAbove: { keys: ["mmb"], does: "Copy", note: "click the piece" },
      moveAbove: { keys: ["M"], does: "Move", note: "the piece under the cursor" },
      nextAbove: { keys: ["N"], does: "Next in row" },
      slotsAbove: { keys: ["1", "to", "9"], does: "Slot", note: "0: empty hand" },
      moveView: { keys: ["W", "A", "S", "D"], does: "Move the view", note: "faster with Shift" },
      turnView: { keys: ["Arrows"], does: "Turn and tilt the view" },
      dragView: { keys: ["mmb"], does: "Turn the view", note: "drag" },
      zoom: { keys: ["scroll"], does: "Zoom" },
      backDown: { keys: ["U"], does: "Exit overview", note: "or Esc" },
    },
  },
  // Space twice, in the photo mode's own hints: flying, or back on foot.
  switchToWalk: "walk",
  switchToFly: "fly",
  // The view from above (U): its name on the chip at the top left.
  overview: { title: "Overview" },
  // The two surfaces and their names: the Pieces window (Tab), and the island's panel (O) with its two tabs, the
  // island one owns and the islands to visit. Away from home the panel has no tabs, and the Pieces window's way to it
  // says "This island". And the account's own lists over the packs.
  tabs: { pieces: "Pieces", island: "Your island", here: "This island", visit: "Visit" },
  yours: "Yours",
  favourites: "Favourites",
  recent: "Recently used",
  star: "Add to Favourites",
  unstar: "Remove from Favourites",
  favouritesEmpty: "Click a piece's star to add it here.",
  recentEmpty: "Pieces you place show up here, most recent first.",
  // The account's saved groups, in YOURS: pieces kept together under a name, stamped again anywhere.
  groups: {
    title: "Saved groups",
    count: (count) => `${count} ${count === 1 ? "group" : "groups"}`,
    pieces: (count) => `${count.toLocaleString("en")} pieces`,
    empty: "Select 2 to 250 pieces in the precise tool (P) and save them as a group.",
    nothingFound: "No groups match.",
    take: "Take in hand",
    rename: "Rename",
    delete: "Delete",
    deleteQuestion: (name) => `Delete "${name}"? The pieces on your island stay.`,
    save: "Save",
    cancel: "Cancel",
  },
  groupCatalogueHints: [
    [
      { keys: ["lmb"], does: "take in hand" },
      { keys: ["Tab"], does: "back to the island" },
    ],
  ],
  listNothing: "Nothing here matches.",
  searchAll: (count) => `Search all ${count.toLocaleString("en")} pieces`,
  favouritesFull: (most) => `Favourites are full (${most}). Remove one to make room.`,
  searchPlaceholder: "Search: wall, stairs, ayleid, candle, fog...",
  // The Pieces window's left column says where a piece is from: the label over its sets, and the entry for all of
  // them. A set's own name comes with the catalogue's file (tools/catalogue/packs.mjs).
  sets: "Sets",
  everyPack: "Everything",
  // Over the sets, what is from no place and fills one with air and life: the effects, whose own name comes with the
  // catalogue's file too (tools/catalogue/effects.mjs). The label over them, how many are found, and their own chips:
  // what an effect shows (EFFECT_KINDS in pieces.js) and how big it looks, since an effect has no measure.
  atmosphere: "Atmosphere",
  effectsFound: (count) => `${count.toLocaleString("en")} ${count === 1 ? "effect" : "effects"}`,
  effectKinds: {
    fire: "Fire",
    smoke: "Smoke and fog",
    water: "Water",
    dust: "Dust and sparks",
    wildlife: "Wildlife",
    magic: "Magic",
    portals: "Portals",
  },
  effectSizes: { small: "Hand-sized", medium: "Body-sized", large: "Room-sized", huge: "Huge" },
  // The chips say what a piece is, by the catalogue's kinds (pieces.js), and how big. No kind shares a word with a set.
  anyKind: "Any kind",
  kinds: {
    structures: "Structures",
    doors: "Doors",
    furniture: "Furniture",
    containers: "Containers",
    lights: "Lights",
    decoration: "Decoration",
    traps: "Traps and switches",
    plants: "Plants",
    rocks: "Rocks and rubble",
  },
  anySize: "Any size",
  sizes: { small: "Under 0.5 m", medium: "Up to 2 m", large: "2 to 5 m", huge: "Over 5 m" },
  // The order the pieces come in, beside the chips: one of these at a time (SORTS in pieces.js). The effects are of no
  // set: the catalogue's own order of them is kind after kind.
  sort: { label: "Sort", byKind: "By kind", options: { set: "By set", used: "Most used in the game", name: "By name", small: "Smallest first" } },
  everyKit: "Every kit",
  nothingFound: "Nothing matches. Try fewer words.",
  pieces: (count) => `${count.toLocaleString("en")} pieces`,
  // What the mouse does in the catalogue: one group of hints.
  catalogueHints: [
    [
      { keys: ["lmb"], does: "put in the selected slot" },
      { keys: ["Shift", "+", "lmb"], does: "put in slot, keep window open" },
      { keys: ["Del"], does: "over a slot: clear it" },
    ],
  ],
  close: "Close",
  // Going to other islands, in the panel's Visit tab: the islands one may visit. Away from home they stand under who
  // is on the island, with a title of their own, and the way home is the panel's first button.
  visits: {
    title: "Visit islands",
    count: (count) => `${count} ${count === 1 ? "island" : "islands"}`,
    unread: "Loading islands...",
    empty: "No islands are open right now. Invite someone to yours from Your island, under Access.",
    nothingFound: "No island's owner goes by that name.",
    searchPlaceholder: "Search by owner's name...",
    islandOf: (name) => `${owner(name)}'s island`,
    someIsland: "An island",
    theOwner: "The owner",
    here: (name) => `${name} is here`,
    hereWith: (name, count) => `${name} is here, ${count} on the island`,
    // Away: connected, on another island. Offline: not on the server.
    away: (name) => `${name} is away`,
    awayWith: (name, count) => `${name} is away, ${count} on the island`,
    offline: (name) => `${name} is offline`,
    offlineWith: (name, count) => `${name} is offline, ${count} on the island`,
    pieces: (count) => `${count.toLocaleString("en")} ${count === 1 ? "piece" : "pieces"}`,
    // Where the island stands (a location's name) and how many pieces stand on it, on one line.
    where: (place, pieces) => `${place}, ${pieces}`,
    invited: "Invited",
    coBuilder: "You build here",
    visit: "Visit",
    full: "Full",
    refresh: "Refresh",
    home: "Go home",
    // Off the island one is on, at the top of the panel: where one is, and the button back. Whose: the owner's
    // nickname, null for one's own.
    off: (whose) => `You are off ${whose === null ? "your" : `${owner(whose)}'s`} island.`,
    back: (whose) => `Back to ${whose === null ? "your" : `${owner(whose)}'s`} island`,
  },
  // The island one is on, away from home: whose it is, who else is on it and what one may do there.
  here: {
    guest: "You are a guest here.",
    building: (name) => `${owner(name)} lets you build here (B).`,
    waiting: (name) => `${owner(name)} is away. You can build again when they return.`,
    // Over who is on it: whose island it is, as the island card says it.
    people: (name) => (name ? `On ${owner(name)}'s island` : "On this island"),
    nobody: "Nobody else is here.",
    roles: { owner: "Owner", coBuilder: "Co-builder", guest: "" },
  },
  // The island's own sections in its panel, for its owner: a row each with how it stands now, one open at a time, and
  // under an open one's row one line that says what it changes. A weather's key is the server's (IslandWeathers.cs),
  // and so is a ground's (IslandGrounds.cs).
  islandSettings: {
    weather: "Weather",
    weatherLine: "Changes the sky over your island for everyone on it.",
    // Under the name of the first tile: given back to the game's own, the weather held stays until the next visit.
    gamesOwnFrom: "from your next visit",
    // short: what the weather's row says of it now.
    weathers: [
      { key: "", name: "The game's own", short: "Changing" },
      { key: "clear", name: "Clear", short: "Clear" },
      { key: "cloudy", name: "Cloudy", short: "Cloudy" },
      { key: "overcast", name: "Overcast", short: "Overcast" },
      { key: "fog", name: "Fog", short: "Fog" },
      { key: "rain", name: "Rain", short: "Rain" },
      { key: "thunderstorm", name: "Thunderstorm", short: "Storm" },
      { key: "snow", name: "Snow", short: "Snow" },
    ],
    // The island's time of day: the section, its line, and each time's name. A time picked is the island's now, and
    // its day goes on from there, so the section's row says only whose time the island goes by.
    hour: "Time of day",
    hourLine: "Sets the time of day on your island for everyone on it. The day goes on from there.",
    hourStates: { worlds: "World time", own: "Custom" },
    // Beside the name of the first tile: what the world's time is.
    worldsHours: "as everywhere else",
    hours: {
      "": "World time",
      dawn: "Dawn",
      morning: "Morning",
      noon: "Noon",
      afternoon: "Afternoon",
      dusk: "Dusk",
      night: "Night",
    },
    // The ground the island's slab is laid with: the section, its line, and each ground's name.
    ground: "Ground",
    groundLine: "Changes what covers your island's slab for everyone on the island.",
    // At a location with no slab the land there is the ground, and a pick shows nothing until the slab is back.
    landLine: (name) => `${name} has its own land. The ground you pick here shows when your island is back on its slab.`,
    grounds: {
      "": "Plain",
      grass: "Grass",
      lawn: "Lawn",
      forest: "Forest floor",
      drygrass: "Dry grass",
      snow: "Snow",
      sand: "Sand",
      dirt: "Dirt",
      mud: "Mud",
      cobble: "Cobblestone",
      ash: "Ash",
      lavarock: "Lava rock",
      scorched: "Scorched ground",
    },
  },
  // Where an island stands: a section of the island's panel for its owner, the choice a new owner makes after the
  // welcome, and the banner over the game as anyone arrives at a place. A location's key is the server's
  // (IslandLocations.cs), "" for from scratch. A place's name, region and kind are the list's (locations.js), and so
  // is the asset catalog's sentence about it. Here are from scratch's words, and for the places of the first screen
  // and the first eight a line of our own, what the island's ground is and what stands round it.
  locations: {
    title: "Location",
    places: {
      "": {
        name: "Start from scratch",
        short: "From scratch",
        region: "The Abecean Sea",
        line: "A flat island of your own over open water. Nothing stands on it but what you build.",
        ground: "A flat slab, covered with the ground you pick.",
        around: "Open sea and sky.",
      },
      kvatch: {
        line: "The burnt hilltop where the ruined city's gate stood: ash and dead trees.",
        ground: "The burnt hilltop, as it lies.",
        around: "The ruins of Kvatch behind you. Its wall and the gate to Oblivion are gone here.",
      },
      "anvil-lighthouse": {
        line: "A rocky headland at the mouth of Anvil's harbour, with the sea on three sides.",
        ground: "Rock and dry grass, and water to build over.",
        around: "The lighthouse, Anvil's walls and its ships.",
      },
      "lake-rumare": {
        line: "The green shore at Weye, across the water from the Imperial City.",
        ground: "Grass sloping down to the lake.",
        around: "The Wawnet Inn, the great bridge and the White-Gold Tower.",
      },
      weatherleah: {
        line: "A clearing in the old woods south of Chorrol, round a lone farmhouse.",
        ground: "Forest floor and grass on a gentle slope.",
        around: "Tall trees on every side.",
      },
      bruma: {
        line: "Snow and pines under the city's east gate, high in the north.",
        ground: "Snow over rock.",
        around: "Bruma's wall and stables, and the peaks above them.",
      },
      "waters-edge": {
        line: "Low, wet land by a pond, with willows and a hamlet's few houses.",
        ground: "Flat marsh grass and mud.",
        around: "Thatched cottages, reeds and still water.",
      },
      shardrock: {
        line: "Rolling farmland on the Gold Road, west of Skingrad.",
        ground: "Grassy hills with rock showing through.",
        around: "A farmhouse, its field and fences.",
      },
      "niben-bay": {
        line: "A small rock island in the bay, with a strange door in a stone head.",
        ground: "A little rock, and a bay of water to build over.",
        around: "Wooded shores far off, and the door.",
      },
      applewatchmapmarker: {
        line: "A lone farmhouse high in the snow, among frosted pines.",
        ground: "Snow on a mountainside, steep in places.",
        around: "The farmhouse, pines and the peaks of the Jerall Mountains.",
      },
      varuscampmapmarker: {
        line: "Open hills of dry grass, with boulders and scattered pines.",
        ground: "Dry grass and rock on gentle slopes.",
        around: "A camp's tent, pines and far hills.",
      },
    },
    facts: { ground: "Ground", around: "Around you", kind: "Kind" },
    // The ground of a place with no words of its own here.
    land: "The land as it is, with everything the game put there.",
    // The line of a place with no words of its own here: what it is and where. "A cave in the Great Forest."
    placeLine: (kind, region) => `${TEXTS.locations.kinds[kind].a} ${region === "The Gold Coast" ? "on" : "in"} ${region.replace(/^The /, "the ")}.`,
    // The kinds of place, by the asset catalog's type of a map marker: one of them, and the chip that narrows to them.
    kinds: {
      settlement: { one: "Settlement", many: "Settlements", a: "A settlement" },
      camp: { one: "Camp", many: "Camps", a: "A camp" },
      tavern: { one: "Inn or stables", many: "Inns", a: "A stop on the road" },
      landmark: { one: "Landmark", many: "Landmarks", a: "A landmark" },
      "fort ruin": { one: "Fort ruin", many: "Forts", a: "A fort ruin" },
      "elven ruin": { one: "Ayleid ruin", many: "Ayleid ruins", a: "An Ayleid ruin" },
      cave: { one: "Cave", many: "Caves", a: "A cave" },
      mine: { one: "Mine", many: "Mines", a: "A mine" },
      "daedric shrine": { one: "Daedric shrine", many: "Shrines", a: "A Daedric shrine" },
      city: { one: "City", many: "Cities", a: "A city" },
    },
    // The ninth tile of the first screen, with the game's map of Cyrodiil on it, and what it opens: every place, to
    // scroll through, to search and to narrow to a region and a kind.
    more: {
      name: "More places",
      count: (count) => `${count} places across Cyrodiil`,
      line: "Every place the map of Cyrodiil names: settlements, camps, inns, forts, Ayleid ruins, caves, mines and shrines, each as the game made it.",
      open: "See all places",
    },
    all: {
      title: "All places",
      back: "Back",
      search: "Search places: a name, a region, a kind...",
      found: (count) => `${count.toLocaleString("en")} ${count === 1 ? "place" : "places"}`,
      anyRegion: "All of Cyrodiil",
      anyKind: "Any kind",
      nothing: "No places match. Try other words or another region.",
    },
    // In the island's panel: the section's line, and the button that opens the places in a wide view, where the
    // pictures are large enough to choose by. There: the card's mark of where the island stands, and the way to another.
    line: "Move your island and everything on it to another place in Cyrodiil.",
    change: "Change location",
    here: "Your island",
    isHere: "Your island stands here",
    move: "Move island here",
    // Before a move that carries pieces or people along: what goes with the island, and the two answers.
    question: (name) => `Move your island to ${name}?`,
    questionScratch: "Move your island back to its slab over the sea?",
    carries: (pieces) =>
      `Your ${pieces.toLocaleString("en")} ${pieces === 1 ? "piece moves" : "pieces move"} with it and ${pieces === 1 ? "keeps its place" : "keep their places"}. On other ground ${pieces === 1 ? "it" : "some"} may hang in the air or sit inside a hill.`,
    back: "Move back and everything will be where it is now.",
    others: (count) => `${count === 1 ? "1 other person" : `${count} other people`} on your island ${count === 1 ? "travels" : "travel"} with it.`,
    // The server puts the arrival point back with every move: said where the owner had set one.
    arrivalResets: "Your arrival point goes back to the middle of the island.",
    confirm: "Move the island",
    stay: "Stay here",
    // The chooser over the game, the first time on an island with no pieces, after the welcome.
    eyebrow: "Your island",
    ask: "Where will you build?",
    build: "Build here",
    later: ["You can move your island later:", { key: "O" }, "then Location."],
    // Over the game as the island sets out, and as anyone arrives at a place.
    movingTo: "Moving to",
    islandOf: (name) => (name ? `${owner(name)}'s island` : "An island"),
    yours: "Your island",
  },
  // Who may come to the island, a section of the island's panel for its owner. A mode's key is the server's
  // (AccessWire.cs). The line under the three modes says what the one picked lets in.
  access: {
    title: "Access",
    unread: "Loading access...",
    modes: {
      private: { name: "Private", line: "Only you." },
      invited: { name: "Invite only", line: "Your co-builders, and those you invite while you are here." },
      public: { name: "Public", line: "Anyone can come and look around, even while you are away." },
    },
    // Before a mode that sends people home: how many are here, and the button that goes ahead.
    modeQuestion: {
      private: (count) => `${people(count)} on your island. Making it private sends them home.`,
      invited: (count) => `${people(count)} on your island. Invite only sends home everyone you did not invite.`,
    },
    modeConfirm: { private: "Make private", invited: "Make invite only" },
    cancel: "Cancel",
    here: "On your island",
    nobody: "Nobody else is here.",
    // A player whose nickname the server does not know yet.
    someone: "A player",
    // Kick sends a guest home; Ban does and keeps their account out until it is unbanned.
    sendHome: "Kick",
    bar: "Ban",
    barQuestion: (name) => `Ban ${name} from your island? They go home and cannot come back until you unban them.`,
    barsFull: (most) => `The ban list is full (${most}). Unban someone first.`,
    barred: (count, most) => `Banned (${count} of ${most})`,
    unbar: "Unban",
    // Who builds on the island: a toggle in their row, and the list of them.
    coBuilder: "Co-builder",
    coBuilderNote: "Can build here with their own undo, even while you are away unless you turn that off. Cannot change the weather, backups or access.",
    // Whether co-builders come and build while the owner is away, a switch that says On or Off: on for a new island.
    alone: "Co-builders build while you are away",
    on: "On",
    off: "Off",
    coBuilders: (count, most) => `Co-builders (${count} of ${most})`,
    coBuildersFull: (most) => `Co-builders are full (${most}). Remove one first.`,
    offline: "offline",
    remove: "Remove",
    // Inviting a connected player onto the island: a button a player, which then says for how long the invitation
    // waits for them (VisitWire.InvitationSeconds).
    invite: "Invite",
    invited: (minutes) => `Invited, ${minutes} min`,
    invitePrivate: "Your island is private. Pick Invite only or Public to invite someone.",
    nobodyOnline: "Nobody else is online.",
    playersUnread: "Loading players...",
    // Where everyone who comes from elsewhere arrives: the page knows whether the owner set it, not where.
    arrival: "Arrival point",
    arrivalMiddle: "The middle of the island",
    arrivalSet: "Where you set it",
    arriveHere: "Set arrival point here",
    reset: "Reset",
  },
  // The island's surroundings: what the game itself stands at the place, a rock, a wall, a ruin, each of which a
  // builder takes away with the hold that takes a piece away. Over the game, the word at the aim while it is on such
  // a thing (the game outlines none of its own). In the island's panel, a section for the owner: its line, how it is
  // done, how many are removed here, of how many at most, and the button, held, that restores all of them.
  surroundings: {
    title: "Surroundings",
    // What the section's row says of it now.
    none: "Untouched",
    state: (count) => `${count.toLocaleString("en")} removed`,
    count: (count, most) => `${count.toLocaleString("en")} of ${most.toLocaleString("en")} removed`,
    line: "Remove the place's rocks, walls and ruins for everyone on your island.",
    // How, as a row of keys: the hold over the game, then the way back.
    how: [
      { keys: ["rmb"], how: "hold", does: "Remove, while building" },
      { keys: ["Ctrl", "+", "Z"], does: "Undo" },
    ],
    bringBack: "Hold to restore all",
    // At the aim, over the game, before the hold that removes it (acts.remove).
    aimed: "Surroundings",
  },
  // How big the island is, a section of the island's panel for its owner: its line, each size's name by the server's key
  // (IslandSizes.cs), its side, and why a smaller one cannot be picked.
  islandSize: {
    title: "Size",
    line: (most) => `Changes how wide your island is. Every size holds ${most.toLocaleString("en")} pieces.`,
    names: { small: "Small", "": "Medium", large: "Large" },
    state: (side) => `${side} m`,
    side: (side) => `${side} x ${side} m`,
    outside: (count) => `${count.toLocaleString("en")} ${count === 1 ? "piece" : "pieces"} outside`,
  },
  // Every piece off the island at once, the last section of the island's panel for its owner: its line, the same by two
  // keys held over the game and the way back, how many pieces stand (its row), and the button, held. Over the game while
  // the two keys are held, what goes.
  clearIsland: {
    title: "Clear island",
    line: "Removes every piece from your island. You can undo it until you leave.",
    how: [
      { keys: ["Ctrl", "+", "Del"], how: "hold", does: "Remove all, while building" },
      { keys: ["Ctrl", "+", "Z"], does: "Undo" },
    ],
    pieces: (count) => `${count.toLocaleString("en")} ${count === 1 ? "piece" : "pieces"}`,
    button: "Hold to remove all",
    holding: (count) => `Hold to remove ${count === 1 ? "the only piece" : `all ${count.toLocaleString("en")} pieces`}`,
  },
  // The island's backups, a section of the island's panel for its owner: three slots, I, II and III.
  backups: {
    title: "Backups",
    unread: "Loading backups...",
    count: (saved, slots) => `${saved} of ${slots} saved`,
    line: "Save your island's pieces, weather and ground, and restore them later.",
    nothing: "Nothing saved here",
    saveHere: "Save here",
    save: "Save",
    cancel: "Cancel",
    saveOver: "Overwrite",
    // Held until its rim fills. What a restore costs beside the pieces it changes, said once under the slots.
    bringBack: "Hold to restore",
    undoNote: "Restoring clears everyone's undo.",
    placeFirst: "Place a piece first",
    delete: "Delete this backup",
    deleteButton: "Delete",
    noNote: "No note",
    // A slot's note in a question: its own words, or its numeral where it has none.
    named: (note, numeral) => (note ? `"${note}"` : `slot ${numeral}`),
    replace: (named, pieces, ago, piecesNow) => `Overwrite ${named} (${pieces}, ${ago.toLowerCase()}) with the island as it is now (${piecesNow})?`,
    replaceButton: "Overwrite",
    deleteQuestion: (named, pieces) => `Delete ${named} (${pieces})? It will be gone for good.`,
    pieces: (count) => `${count.toLocaleString("en")} ${count === 1 ? "piece" : "pieces"}`,
    gamesWeather: "Changing weather",
    // How it differs from the island now.
    same: "The same as now",
    samePieces: "The same pieces as now, different weather",
    fewer: (count) => `${count.toLocaleString("en")} fewer ${count === 1 ? "piece" : "pieces"} than now`,
    more: (count) => `${count.toLocaleString("en")} more ${count === 1 ? "piece" : "pieces"} than now`,
    differ: (count) => `${count.toLocaleString("en")} ${count === 1 ? "piece differs" : "pieces differ"} from now`,
    justNow: "Just now",
    minutesAgo: (count) => `${count} ${count === 1 ? "minute" : "minutes"} ago`,
    hoursAgo: (count) => `${count} ${count === 1 ? "hour" : "hours"} ago`,
    yesterday: "Yesterday",
    daysAgo: (count) => `${count} days ago`,
  },
  // Space twice: flying, or back on foot.
  flightKeys: ["2x", "Space"],
  // F1, in the photo mode's own hints.
  hidePage: { keys: ["F1"], does: "hide UI" },
  // The flight's own keys, beside the bar while flying, and in the row of one who flies and does not build.
  flightHints: [
    { keys: ["Space"], does: "Up" },
    { keys: ["Ctrl"], does: "Down" },
    { keys: ["Shift"], does: "Faster" },
  ],
  // After them, how fast one flies, as the piece's size is said ("1.5x"), with the keys that change it.
  flightPace: { keys: ["Shift", "+", "scroll"], does: (pace) => `Speed ${pace}x` },
  // The photo mode (F10): its panel, the looks by the game's keys (PhotoLooks.cs), the settings under them, and its
  // own keys at the foot of the screen, which the HUD says. A vignette or a grain at its first stop is left to the
  // game, whose own nothing says: "Default".
  photo: {
    title: "Photo mode",
    note: "Only you see the look. It is gone when you leave.",
    look: "Look",
    looks: {
      natural: "Natural",
      vivid: "Vivid",
      warm: "Warm",
      cold: "Cold",
      soft: "Soft",
      golden: "Golden hour",
      sepia: "Sepia",
      mono: "Black and white",
      noir: "Noir",
      oldfilm: "Old film",
      moonlight: "Moonlight",
      portrait: "Portrait",
    },
    settings: { vignette: "Vignette", grain: "Grain", focus: "Focus", aperture: "Aperture" },
    gamesOwn: "Default",
    off: "Off",
    share: (percent) => `${percent}%`,
    metres: (metres) => `${metres} m`,
    aperture: (number) => `f/${number}`,
    // At the foot of the screen while the mode is on.
    leave: { keys: ["F10"], does: "leave" },
    pickHints: [
      { keys: ["up", "down"], does: "setting" },
      { keys: ["left", "right"], does: "change" },
    ],
    reset: { keys: ["Backspace"], does: "reset" },
    camera: { keys: ["F5"], does: "change view" },
  },
  // The precise tool: the mouse's cursor in place of the crosshair.
  precise: {
    title: "Precise",
    leave: "Back to building",
    nothingPicked: "Nothing selected. Click a piece, or drag a box around several.",
    manyPicked: (count) => `${count} pieces selected`,
    gizmo: "Gizmo",
    move: "Move",
    turn: "Rotate",
    axes: "Axes",
    world: "World",
    piece: "The piece's own",
    grid: "Grid",
    gridSteps: { 0.5: "Two tiles", 1: "Tile", 2: "Half", 4: "Quarter", 8: "Eighth", 0: "Off" },
    turnStep: "Rotate by",
    liftStep: "Raise by, cm",
    duplicate: "Duplicate",
    toFloor: "To the floor",
    walkThrough: "Walk through",
    tip: "Tilt forward",
    lean: "Tilt sideways",
    straighten: "Straighten",
    remove: "Remove",
    pickAll: "Select all",
    // What is selected, kept as a saved group.
    saveGroup: "Save as group",
    saveGroupKey: "Ctrl+G",
    groupName: "Name",
    defaultGroupName: (number) => `Group ${number}`,
    groupMeta: (pieces, size) => (size ? `${pieces.toLocaleString("en")} pieces, ${size}` : `${pieces.toLocaleString("en")} pieces`),
    pickToSave: (least, most) => `Select ${least} to ${most} pieces`,
    tooManyToSave: (count, most) => `${count.toLocaleString("en")} selected, a group holds ${most}`,
    groupsFull: (most) => `${most} groups saved: delete one first`,
    groupsUnread: "Loading saved groups...",
    save: "Save",
    cancel: "Cancel",
    listPlaceholder: (count) => `Search the island's ${count.toLocaleString("en")} pieces`,
    more: (count) => `${count.toLocaleString("en")} more: search to narrow them`,
    hints: [
      [
        { keys: ["lmb"], does: "select" },
        { keys: ["Ctrl", "+", "lmb"], does: "add to selection" },
        { keys: ["rmb"], does: "hold to look and fly" },
      ],
      [
        { keys: ["Tab"], does: "fly freely" },
        { keys: ["Ctrl", "+", "Z", "Y"], does: "undo" },
        { keys: ["P"], does: "back to building" },
      ],
    ],
    pickedHints: [
      [
        { keys: ["W", "A", "S", "D"], does: "move" },
        { keys: ["F", "V"], does: "raise" },
        { keys: ["Q", "E"], does: "rotate" },
        { keys: ["X", "C"], does: "size" },
      ],
      [
        { keys: ["T"], does: "gizmo" },
        { keys: ["R"], does: "axes" },
        { keys: ["G"], does: "grid" },
        { keys: ["Space"], does: "to the floor" },
      ],
      [
        { keys: ["Ctrl", "+", "D"], does: "duplicate" },
        { keys: ["Del"], does: "remove" },
        { keys: ["Esc"], does: "deselect" },
        { keys: ["rmb"], does: "look" },
      ],
    ],
    lookHints: [
      [
        { keys: ["Tab"], does: "back to the cursor" },
        { keys: ["P"], does: "back to building" },
      ],
    ],
  },
  // The guides a new builder meets once (guides.js): the two cards and the checklist under the island card. A step of a
  // card is its words and keys in turn, a key as KeyGlyph draws it.
  guides: {
    begin: "Begin",
    // The page before, from the second page on.
    back: "Back",
    next: "Next",
    // The last button of a card shown again from a "?".
    close: "Close",
    skip: "skip",
    page: (at, of) => `${at} of ${of}`,
    // The "?" in the catalogue's header and the precise tool's panel, which shows a card again.
    again: "Show the guide again",
    // The welcome is four pages, each a title and three short lines in plain words: what the island is, how to build
    // on it, how to get round it, and what else there is. No measures and no names of the mode's parts: a player reads
    // it once, before they have seen any of it.
    welcome: {
      eyebrow: "Welcome",
      title: "Your island",
      pages: () => [
        {
          title: "Your island",
          steps: [
            ["This island is yours. Build whatever you like on it."],
            ["You have thousands of pieces from the game to build with: walls, towers, furniture, lights, trees, and effects like fire and fog."],
            ["Nothing can hurt you here, and everything you build is saved automatically."],
          ],
        },
        {
          title: "Building",
          steps: [
            ["Press ", { key: "Tab" }, " to see your pieces, and click one to pick it up."],
            ["Look where you want it and click ", { key: "lmb" }, " to put it down. ", { key: "Q" }, { key: "E" }, " rotate it."],
            ["Changed your mind? Look at a piece and hold ", { key: "rmb" }, " to remove it, or press ", { key: "Ctrl" }, { key: "+" }, { key: "Z" }, " to undo."],
          ],
        },
        {
          title: "Getting around",
          steps: [
            ["You start on foot. Press ", { key: "2x" }, { key: "Space" }, " to fly, and the same again to land."],
            ["While you fly, ", { key: "Space" }, " takes you up, ", { key: "Ctrl" }, " down, and ", { key: "Shift" }, " makes you faster."],
            ["Want to just walk around and look? ", { key: "B" }, " puts your tools away, and brings them back."],
          ],
        },
        {
          title: "Friends and more",
          steps: [
            ["Press ", { key: "O" }, " to change your island's weather, save a copy of it, or choose who may visit."],
            ["Invite friends to build with you, or go and see what others have built."],
            ["The keys you use most are at the bottom of the screen. ", { key: "H" }, " shows all of them."],
          ],
        },
      ],
      footer: "To read this again, press Tab and click the ? at the top.",
    },
    precise: {
      eyebrow: "P, while building",
      title: "The precise tool",
      pages: () => [
        {
          title: "The precise tool",
          steps: [
            ["Click ", { key: "lmb" }, " on a piece to select it, or drag a box around several. Hold ", { key: "Ctrl" }, " to add another."],
            ["Drag an arrow to move what you selected, or press ", { key: "W" }, { key: "A" }, { key: "S" }, { key: "D" }, "."],
            [{ key: "Ctrl" }, { key: "+" }, { key: "D" }, " makes a copy. Save as group keeps what you selected, to build it again anywhere."],
          ],
        },
      ],
      footer: "To read this again, click the ? at the top of the panel.",
    },
    checklist: {
      title: "First steps",
      steps: {
        place: { text: "Place a piece", keys: ["lmb"] },
        turn: { text: "Rotate it", keys: ["Q", "E"] },
        catalogue: { text: "Browse the pieces", keys: ["Tab"] },
      },
    },
  },
  toasts: {
    NotYours: "You may not change that here.",
    UnknownPiece: "The server does not know this piece.",
    Malformed: "The server could not read that change.",
    OutsideIsland: "That is outside the island.",
    IslandFull: "The island is full. Remove something first.",
    NoSuchPiece: "That piece is gone already.",
    TooMany: "Too many pieces at once.",
    NothingToUndo: "Nothing to undo.",
    NoGroundYet: "The ground is still rising. You can land in a moment.",
    TooFast: "Too fast. Wait a moment.",
    FavouritesFull: "Favourites are full. Remove one to make room.",
    NothingToSave: "Place a piece first. An empty island can't be saved.",
    NoSuchBackup: "Nothing is saved in that slot.",
    BackupsUnread: "The island's backups are still loading. Try again in a moment.",
    TooSoon: "Too soon. Wait a few seconds.",
    GroupsFull: "Saved groups are full (50). Delete one to make room.",
    NoSuchGroup: "That saved group is gone.",
    GroupsUnread: "Your saved groups are still loading. Try again in a moment.",
    GroupSaved: "Saved. Find it among the pieces (Tab), under Yours: Saved groups.",
    GroupEmpty: "None of this group's pieces are in the catalogue any more: there is nothing to place.",
    NothingUnder: "Nothing under it to land on.",
    InTheWay: "It is inside something. Move it clear first.",
    NotYet: "Wait a moment. The piece is still being placed.",
    OutOfReach: "Your island is out in the open world. Leave this place to reach it.",
    IslandRising: "Wait a moment. Your island is still rising.",
    ArrivalOutside: "Stand on your island's ground, or over it, to set where guests arrive.",
    BarsFull: "The ban list is full. Unban someone first.",
    NotOnIsland: "They are not on your island any more.",
    IslandClosed: "You can't visit that island right now.",
    IslandCrowded: "That island is full. Try again later.",
    NoSuchIsland: "That island is gone.",
    IslandUnread: "The island could not be loaded. Try again in a moment.",
    IslandsUnread: "The islands could not be loaded. Try again in a moment.",
    IslandPrivate: "Your island is private. Pick Invite only or Public to invite someone.",
    NotOnline: "They are offline now.",
    CoBuildersFull: "Co-builders are full (16). Remove one first.",
    OnTheWay: "Wait a moment. You are on your way to another island.",
    NotOfTheWorld: "That cannot be removed.",
    ClearedFull: "You can't remove more of the surroundings here (1,000 at most). Restore some first.",
    IslandCleared: "All pieces removed. Press Ctrl+Z while building to undo.",
    PiecesOutside: "Some pieces stand outside that size. Move or remove them first.",
    BackupOutside: "That backup needs a larger island. Change Size first.",
    NoRoomForUndo: "Your island is too small to undo that. Change Size first.",
    WorldCleared: "Removed from the surroundings. Ctrl+Z restores it.",
    // As a co-builder: whether one may build now, by the owner's name.
    MayBuildHere: (name) => `${owner(name)} lets you build here: press B.`,
    OwnerLeft: (name) => `${owner(name)} left. You can build again when they return.`,
    OwnerAway: (name) => `${owner(name)} is away. You can build here once they are back.`,
    NoLongerBuilding: (name) => `${owner(name)} no longer lets you build here.`,
    // Why the player is home: by the name of the owner of the island they were on (a HomeReason).
    SentHome: (name) => `${owner(name)} sent you home.`,
    MadePrivate: (name) => `${owner(name)} made their island private, so you are home.`,
    MadeInvited: (name) => `${owner(name)} made their island invite only, so you are home.`,
  },
};

function people(count) {
  return count === 1 ? "1 person is" : `${count} people are`;
}

// As many letters of a nickname as a line for the player shows: the line stands on one line over the game, so a longer
// name is cut with an ellipsis, as a row of the access card cuts one that does not fit.
const LONGEST_NAME_SHOWN = 24;

// The owner who sent a player home, by their nickname, or as the owner while the server did not know it.
function owner(name) {
  if (!name) return "The island's owner";
  // By its letters, so a letter written as two halves is never cut between them
  const letters = Array.from(name);
  return letters.length > LONGEST_NAME_SHOWN ? `${letters.slice(0, LONGEST_NAME_SHOWN - 1).join("").trimEnd()}…` : name;
}
