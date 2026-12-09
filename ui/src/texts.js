// Every word the page shows, in one place.
export const TEXTS = {
  building: "Building",
  flying: "Flying",
  walking: "Walking",
  // Held where one arrived until the island's ground stands in the game: a moment after a load.
  arriving: "Arriving",
  visiting: "Visiting",
  coBuilding: "Co-builder",
  island: "Island",
  // The line over the game for an invited player, for twenty seconds, and the key that opens the window where the
  // Visit tab is.
  invitation: (name) => `${owner(name)} invites you to their island`,
  invitationHow: "then the Visit tab",
  // The island's own key, O: its window at the island's tab.
  islandKey: "O",
  openIsland: "island",
  // The same key away from home, where the window's header has the way back.
  openIslandAway: "island, way home",
  // Under the island card for a moment, as someone comes onto the island.
  came: (name) => `${name || "A player"} came`,
  rising: "Raising island",
  // The island card's word, once, after a backup was brought back.
  broughtBack: "Island brought back",
  emptyHand: "Empty hand",
  moving: "Moving",
  // A saved group in hand, over the bar, and why it may not stand where it hangs when the island has no room for it.
  groupInHand: (name, pieces) => `${name}, ${pieces.toLocaleString("en")} pieces`,
  needsRoom: (needs, room) => `Needs ${needs.toLocaleString("en")}, room for ${Math.max(0, room).toLocaleString("en")}`,
  gridOff: "Grid off",
  // After the grid's step, when its lines round the piece in hand are switched off (L).
  gridLinesHidden: ", lines hidden",
  grid: { 0.5: "Grid: two tiles", 1: "Grid: whole tile", 2: "Grid: half tile", 4: "Grid: quarter tile", 8: "Grid: eighth tile" },
  axis: { Yaw: "Turn: around", Pitch: "Turn: tip forward", Roll: "Turn: tip sideways" },
  // How the piece in hand holds to the surface the aim is on (J), said only while it does.
  surface: { StandOn: "Surface: stands on it", BackTo: "Surface: back to it" },
  size: (scale) => `Size ${scale}x`,
  lift: (cm) => `${cm > 0 ? "Raised" : "Lowered"} ${Math.abs(cm)} cm`,
  heightHeld: "Height held",
  cannotStand: "Cannot stand here",
  startBuilding: "build",
  stopBuilding: "stop building",
  switchToWalk: "walk",
  switchToFly: "fly",
  // The view from above (U): its name on the chip, the hand's keys under the bar, which are the crosshair's but for
  // the wheel, and the camera's own in the column at the right.
  overview: {
    title: "Overview",
    leave: "back down",
    hints: [
      [
        { keys: ["lmb"], does: "place" },
        { keys: ["rmb"], does: "hold: remove" },
        { keys: ["mmb"], does: "copy" },
        { keys: ["M"], does: "move" },
      ],
      [
        { keys: ["Q", "E"], does: "turn (Ctrl: by 1°)" },
        { keys: ["R"], does: "axis" },
        { keys: ["X", "C"], does: "size" },
        { keys: ["F", "V"], does: "raise" },
        { keys: ["Alt"], does: "hold height" },
      ],
      [
        { keys: ["N"], does: "next in row" },
        { keys: ["T"], does: "last" },
        { keys: ["G"], does: "grid (hold: default)" },
        { keys: ["[", "]"], does: "grid finer, coarser" },
        { keys: ["L"], does: "grid lines" },
        { keys: ["J"], does: "hold to surface" },
        { keys: ["Ctrl", "+", "Z", "Y"], does: "undo, redo" },
      ],
    ],
    cameraHints: [
      { keys: ["W", "A", "S", "D"], does: "move the view" },
      { keys: ["Shift"], does: "faster" },
      { keys: ["Arrows"], does: "turn and tilt the view" },
      { keys: ["mmb"], does: "drag: turn the view" },
      { keys: ["scroll"], does: "nearer, farther" },
    ],
  },
  // The window's three tabs: the pieces, the island one is on (one's own, or another's), and the islands to visit.
  // And the account's own lists over the packs.
  tabs: { pieces: "Pieces", island: "Your island", here: "This island", visit: "Visit" },
  yours: "Yours",
  favourites: "Favourites",
  recent: "Recently used",
  star: "Keep in Favourites",
  unstar: "Take out of Favourites",
  favouritesEmpty: "Click a piece's star to keep it here.",
  recentEmpty: "Pieces you place show up here, the last first.",
  // The account's saved groups, in YOURS: pieces kept together under a name, stamped again anywhere.
  groups: {
    title: "Saved groups",
    count: (count) => `${count} ${count === 1 ? "group" : "groups"}`,
    pieces: (count) => `${count.toLocaleString("en")} pieces`,
    empty: "Pick 2 to 250 pieces in the precise tool (P) and save them as a group.",
    nothingFound: "No group's name matches.",
    take: "Take in hand",
    rename: "Rename",
    delete: "Delete",
    deleteQuestion: (name) => `Delete "${name}"? The pieces on your island stay.`,
    save: "Save",
    keep: "Keep",
  },
  groupCatalogueHints: [
    [
      { keys: ["lmb"], does: "take into the hand" },
      { keys: ["Tab"], does: "back to the island" },
    ],
  ],
  listNothing: "Nothing here matches.",
  searchAll: (count) => `Search all ${count.toLocaleString("en")} pieces`,
  favouritesFull: (most) => `Favourites are full (${most}). Take one away to make room.`,
  searchPlaceholder: "Search: wall, stairs, ayleid, candle...",
  everyPack: "Everything",
  anyKind: "Any kind",
  kinds: { structures: "Structures", furniture: "Furniture", containers: "Containers", doors: "Doors", lights: "Lights", plants: "Plants", effects: "Effects" },
  anySize: "Any size",
  sizes: { small: "Under 0.5 m", medium: "Up to 2 m", large: "2 to 5 m", huge: "Over 5 m" },
  mostUsedFirst: "Most used in the game first",
  everyKit: "Every kit",
  nothingFound: "Nothing matches. Try fewer words.",
  pieces: (count) => `${count.toLocaleString("en")} pieces`,
  // What the mouse does in the catalogue: one group of hints.
  catalogueHints: [
    [
      { keys: ["lmb"], does: "take into the picked slot" },
      { keys: ["Shift", "+", "lmb"], does: "take and keep the window open" },
      { keys: ["Del"], does: "over a slot: empty it" },
    ],
  ],
  close: "Close",
  // Going to other islands, in the Visit tab: the islands one may visit, and the way home in the window's header while away.
  visits: {
    nav: "Other islands",
    title: "Visit islands",
    note: "Islands you were invited to first, then those you build on, then those open to anyone.",
    count: (count) => `${count} ${count === 1 ? "island" : "islands"}`,
    unread: "The islands are still on their way from the server.",
    empty: "No islands are open right now. Invite someone to yours from Your island, under Access.",
    nothingFound: "No island's owner goes by that name.",
    searchPlaceholder: "Search islands by their owner's name...",
    islandOf: (name) => `${owner(name)}'s island`,
    someIsland: "An island",
    theOwner: "The owner",
    here: (name) => `${name} is here`,
    hereWith: (name, count) => `${name} is here, ${count} on it`,
    away: (name) => `${name} is away`,
    awayWith: (name, count) => `${name} is away, ${count} on it`,
    pieces: (count) => `${count.toLocaleString("en")} ${count === 1 ? "piece" : "pieces"}`,
    // Where the island stands (a location's name) and how many pieces stand on it, on one line.
    where: (place, pieces) => `${place}, ${pieces}`,
    invited: "Invited",
    coBuilder: "You build here",
    visit: "Visit",
    full: "Full",
    refresh: "Look again",
    home: "Back to your island",
  },
  // The island one is on, away from home: whose it is, who else is on it and what one may do there.
  here: {
    note: { guest: "You look around here." },
    building: (name) => `${owner(name)} lets you build here (B).`,
    waiting: (name) => `${owner(name)} is away: building waits until they return.`,
    people: "On this island",
    nobody: "Nobody else is here.",
    roles: { owner: "Owner", coBuilder: "Co-builder", guest: "" },
  },
  // The island's own settings in the Your island tab, for its owner: its sections in the left column, as the packs are
  // in the Pieces tab, and the one picked beside them. A weather's key is the server's (IslandWeathers.cs), and so is a
  // ground's (IslandGrounds.cs).
  islandSettings: {
    nav: "Settings",
    packs: "Packs",
    weather: "Weather",
    heldNote: (name) => `${name} over your island for everyone on it, now and at every visit.`,
    gamesNote: "The weather comes and goes as anywhere in Cyrodiil. After one held here, it does so again from your next visit.",
    // What the section picked does, in the footer.
    footers: {
      location: "A move loads the game for everyone on your island. Its pieces, weather, backups and who may come stay as they are, and what is removed of a place's surroundings stays that place's.",
      weather: "A weather picked changes your island at once for everyone on it.",
      ground: "A ground picked lays your island's slab at once for everyone on it. A backup keeps it with the pieces.",
      backups: "A backup brought back changes the island's pieces, weather and ground at once for everyone on it, and never who may come.",
      surroundings: "What is removed is gone at once for everyone on your island, and kept for this place. A backup never changes it.",
      access: "Who may come changes at once, and anyone it sends home is told by whom. Kept with the island: a backup never changes it.",
      visit: "A visit loads the island, and you arrive where its owner set. Your island stays as you left it.",
      here: "Only the owner changes the island's weather, ground, backups and who may come, and brings its surroundings back.",
    },
    // short: what the weather's entry in the left column says of it now.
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
    // The ground the island's slab is laid with: the section, what it says of the one picked, and each ground's name.
    ground: "Ground",
    groundNote: (name) => `${name} under everyone on your island, now and at every visit.`,
    plainNote: "The plain slab, with no ground laid on it, under everyone on your island.",
    // At a location with no slab: the land there is the ground, and the one picked waits for the slab.
    landNote: (name) => `At ${name} the land is your island's ground. The ground picked here is laid on its slab, when it stands from scratch again.`,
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
  // Where an island stands: a section of the Your island tab for its owner, the choice an owner makes as they first
  // arrive, and the banner over the game as anyone arrives at a place. A location's key is the server's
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
        ground: "A flat slab, 128 m a side, laid with a ground you pick.",
        around: "Open sea and sky.",
      },
      kvatch: {
        line: "The hilltop before the ruined city's gate: ash, dead trees and a broken wall.",
        ground: "The burnt hilltop, as it lies.",
        around: "Kvatch's wall behind you. The gate to Oblivion is gone here.",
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
    land: "The land there, as it lies, with what the game stands on it.",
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
      anyKind: "Every kind",
      nothing: "No place like that. Try other words, or another region.",
    },
    // In the island's window: where the island stands now, the card's mark of it, and the way to another.
    note: (name) => `Your island stands at ${name}.`,
    scratchNote: "Your island stands on a slab of its own, over the sea.",
    here: "Your island",
    isHere: "Your island stands here",
    move: "Move island here",
    // Before a move that carries pieces or people along: what goes with the island, and the two answers.
    question: (name) => `Move your island to ${name}?`,
    questionScratch: "Move your island back to its slab over the sea?",
    carries: (pieces) =>
      `Its ${pieces.toLocaleString("en")} ${pieces === 1 ? "piece comes" : "pieces come"} along, each where it stands from the island's middle: on other ground some may hang in the air or stand in a hill.`,
    back: "Move back, and everything stands as it does now.",
    others: (count) => `${count === 1 ? "1 other person" : `${count} other people`} on your island ${count === 1 ? "travels" : "travel"} with it.`,
    confirm: "Move the island",
    stay: "Stay here",
    // The chooser over the game, the first time on an island with no pieces.
    eyebrow: "Your island",
    ask: "Where will you build?",
    build: "Build here",
    later: ["You can move your island later:", { key: "O" }, "then Location."],
    // Over the game as the island sets out, and as anyone arrives at a place.
    movingTo: "Moving to",
    islandOf: (name) => (name ? `${owner(name)}'s island` : "An island"),
    yours: "Your island",
  },
  // Who may come to the island, a section of the Your island tab for its owner. A mode's key is the server's (AccessWire.cs).
  access: {
    title: "Access",
    unread: "Who may come is still on its way from the server.",
    modes: {
      private: { name: "Private", line: "Only you." },
      invited: { name: "By invitation", line: "Your co-builders, and those you invite while you are here." },
      public: { name: "Public", line: "Anyone may come and look around, also while you are away." },
    },
    // Before a mode that sends people home: how many are here, and the button that goes ahead.
    modeQuestion: {
      private: (count) => `${people(count)} on your island. Making it private sends them home.`,
      invited: (count) => `${people(count)} on your island. By invitation sends home everyone you did not invite.`,
    },
    modeConfirm: { private: "Make private", invited: "By invitation" },
    cancel: "Cancel",
    here: "On your island",
    nobody: "Nobody else is here.",
    // A player whose nickname the server does not know yet.
    someone: "A player",
    // Kick sends a guest home; Ban does and keeps their account out until it is unbanned.
    sendHome: "Kick",
    bar: "Ban",
    barQuestion: (name) => `Ban ${name} from your island? They go home and cannot come back until you unban them.`,
    barsFull: (most) => `${most} banned, as many as an island keeps: unban someone first.`,
    barred: (count) => `Banned (${count})`,
    unbar: "Unban",
    // Who builds on the island: a toggle in their row, and the list of them.
    coBuilder: "Co-builder",
    coBuilderNote: "Builds here with their own undo, also while you are away unless you turn that off. Never the weather, backups or access.",
    // Whether co-builders come and build while the owner is away: on for a new island.
    aloneTitle: "Co-builders",
    alone: "Build while you are away",
    aloneOn: "Your co-builders may come and build also while you are away.",
    aloneOff: "Your co-builders build only while you are on the island.",
    coBuilders: (count) => `Co-builders (${count})`,
    coBuildersFull: (most) => `${most} co-builders, as many as an island keeps: take one off first.`,
    offline: "not connected",
    takeOff: "Take off",
    // Inviting a connected player onto the island.
    invite: "Invite",
    invited: "Invited",
    inviteNote: "Asks them onto your island while you are here, for five minutes. They find it in the Visit tab.",
    invitePrivate: "Private lets nobody come: pick By invitation or Public to invite anyone.",
    nobodyOnline: "Nobody else is connected.",
    playersUnread: "Who is connected is still on its way from the server.",
    arrival: "Arrival",
    arrivalMiddle: "Guests arrive over the middle of the island.",
    arrivalSet: "Guests arrive where you stood, looking the way you looked. So do you, coming from elsewhere.",
    arriveHere: "Guests arrive here",
    reset: "Reset",
  },
  // The island's surroundings: what the game itself stands at the place, a rock, a wall, a ruin, each of which a
  // builder takes away with the hold that takes a piece away. Over the game, the word at the aim while it is on such
  // a thing (the game outlines none of its own). In the Your island tab, a section for the owner: how many are
  // removed here, of how many at most, and the button, held, that brings all of them back.
  surroundings: {
    title: "Surroundings",
    // What the section's entry in the left column says of it now.
    none: "Untouched",
    state: (count) => `${count.toLocaleString("en")} removed`,
    count: (count, most) => `${count.toLocaleString("en")} of ${most.toLocaleString("en")} removed`,
    about: (place) => `What the game itself stands ${place}, a rock, a wall, a ruin, can be taken away for everyone on your island.`,
    here: "here",
    at: (name) => `at ${name}`,
    // How, as a row of keys: the hold, then the way back.
    how: [
      { keys: ["rmb"], does: "hold on it while building: it goes" },
      { keys: ["Ctrl", "+", "Z"], does: "brings the last one back" },
    ],
    bringBack: "Bring everything back",
    holdNote: (count) => `Hold to bring back ${count === 1 ? "the one thing" : `all ${count.toLocaleString("en")}`} removed here. Ctrl+Z takes ${count === 1 ? "it" : "them"} away again.`,
    nothing: "Nothing is removed here.",
    // What else holds of it, one line each.
    notes: [
      "The button takes what it went down on: on a piece, pieces alone, and on the surroundings, those alone.",
      "Kept for this place. Move your island and the next place is whole; move back, and the same things are gone again.",
      "A backup holds your pieces, not this. Co-builders remove too, and undo their own.",
      "Trees, bushes, some rocks and the land itself cannot be removed.",
    ],
    // At the aim, over the game.
    aimed: "Surroundings",
    aimedHow: "hold to remove",
  },
  // The island's backups, a section of the Your island tab for its owner: three slots, I, II and III.
  backups: {
    title: "Backups",
    unread: "The island's backups are still on their way from the server.",
    count: (saved, slots) => `${saved} of ${slots} saved`,
    about: "Save the island before a risky change, and bring it back if it goes wrong. Only what differs changes.",
    nothing: "Nothing saved here",
    saveHere: "Save here",
    save: "Save",
    keep: "Keep",
    saveOver: "Save over",
    bringBack: "Bring back",
    holdNote: "Hold to bring back. Changes the island for everyone on it and clears everyone's undo.",
    placeFirst: "Place a piece first",
    empty: "Empty this slot",
    emptyButton: "Empty",
    noNote: "No note",
    // A slot's note in a question: its own words, or its numeral where it has none.
    named: (note, numeral) => (note ? `"${note}"` : `slot ${numeral}`),
    replace: (named, pieces, ago, piecesNow) => `Replace ${named} (${pieces}, ${ago.toLowerCase()}) with the island now (${piecesNow})?`,
    replaceButton: "Replace",
    emptyQuestion: (named, pieces) => `Empty this slot? ${named} (${pieces}) is gone for good.`,
    pieces: (count) => `${count.toLocaleString("en")} ${count === 1 ? "piece" : "pieces"}`,
    gamesWeather: "Changing weather",
    // How it differs from the island now.
    same: "The same as now",
    samePieces: "The same pieces as now, another weather",
    fewer: (count) => `${count.toLocaleString("en")} ${count === 1 ? "piece" : "pieces"} fewer than now`,
    more: (count) => `${count.toLocaleString("en")} ${count === 1 ? "piece" : "pieces"} more than now`,
    differ: (count) => `${count.toLocaleString("en")} ${count === 1 ? "piece differs" : "pieces differ"} from now`,
    justNow: "Just now",
    minutesAgo: (count) => `${count} ${count === 1 ? "minute" : "minutes"} ago`,
    hoursAgo: (count) => `${count} ${count === 1 ? "hour" : "hours"} ago`,
    yesterday: "Yesterday",
    daysAgo: (count) => `${count} days ago`,
  },
  // What the keys do while building, in groups: the mouse, the piece in hand, the tool, the catalogue. A key is named
  // as KeyGlyph draws it: lmb, rmb and mmb are the mouse's buttons, scroll its wheel turned, and "2x" says the key after
  // it is pressed twice.
  hints: [
    [
      { keys: ["lmb"], does: "place" },
      { keys: ["rmb"], does: "hold: remove" },
      { keys: ["mmb"], does: "copy" },
      { keys: ["scroll"], does: "slot" },
      { keys: ["M"], does: "move" },
    ],
    [
      { keys: ["Q", "E"], does: "turn (Ctrl: by 1°)" },
      { keys: ["R"], does: "axis" },
      { keys: ["X", "C"], does: "size" },
      { keys: ["F", "V"], does: "raise" },
      { keys: ["Alt"], does: "hold height" },
    ],
    [
      { keys: ["N"], does: "next in row (hold: aim)" },
      { keys: ["T"], does: "last" },
      { keys: ["G"], does: "grid (hold: default)" },
      { keys: ["[", "]"], does: "grid finer, coarser" },
      { keys: ["L"], does: "grid lines" },
      { keys: ["J"], does: "hold to surface" },
      { keys: ["Ctrl", "+", "Z", "Y"], does: "undo, redo" },
    ],
  ],
  // Space twice: flying, or back on foot.
  flightKeys: ["2x", "Space"],
  // The keys of the whole mode, at the right of the screen, in groups: the mode and flight, the windows and tools
  // while building (the island's key is put with them), then what one sees.
  toolHints: [
    { keys: ["Tab"], does: "pieces" },
    { keys: ["P"], does: "precise" },
  ],
  viewHints: [
    { keys: ["U"], does: "view from above" },
    { keys: ["F5"], does: "camera" },
  ],
  hidePage: { keys: ["F1"], does: "hide UI" },
  hideHints: { keys: ["H"], does: "hide hints" },
  flightHints: [
    { keys: ["Space"], does: "up" },
    { keys: ["Ctrl"], does: "down" },
    { keys: ["Shift"], does: "faster" },
  ],
  // The photo mode (F10): its panel, the looks by the game's keys (PhotoLooks.cs), the settings under them, and its
  // own keys at the foot of the screen, which the HUD says. A vignette or a grain at its first stop is left to the
  // game, whose own nothing says: "Default".
  photo: {
    title: "Photo mode",
    note: "Only you see the look. It goes as you leave.",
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
    // In the column of the mode's keys, and at the foot of the screen while the mode is on.
    enter: { keys: ["F10"], does: "photo mode" },
    leave: { keys: ["F10"], does: "leave" },
    pickHints: [
      { keys: ["up", "down"], does: "setting" },
      { keys: ["left", "right"], does: "change" },
    ],
    reset: { keys: ["Backspace"], does: "the look's own" },
    camera: { keys: ["F5"], does: "camera" },
  },
  // The precise tool: the mouse's cursor in place of the crosshair.
  precise: {
    title: "Precise",
    leave: "Back to building",
    nothingPicked: "Nothing picked. Click a piece, or drag a box round several.",
    manyPicked: (count) => `${count} pieces picked`,
    gizmo: "Gizmo",
    move: "Move",
    turn: "Turn",
    axes: "Axes",
    world: "World",
    piece: "The piece's own",
    grid: "Grid",
    gridSteps: { 0.5: "Two tiles", 1: "Whole", 2: "Half", 4: "Quarter", 8: "Eighth", 0: "Off" },
    turnStep: "Turn by",
    liftStep: "Raise by, cm",
    duplicate: "Duplicate",
    toFloor: "To the floor",
    walkThrough: "Walk through",
    tip: "Tip",
    lean: "Lean",
    straighten: "Straighten",
    remove: "Remove",
    pickAll: "Pick all",
    // What is picked, kept as a saved group.
    saveGroup: "Save as group",
    saveGroupKey: "Ctrl+G",
    groupName: "Name",
    defaultGroupName: (number) => `Group ${number}`,
    groupMeta: (pieces, size) => (size ? `${pieces.toLocaleString("en")} pieces, ${size}` : `${pieces.toLocaleString("en")} pieces`),
    pickToSave: (least, most) => `Pick ${least} to ${most} pieces`,
    tooManyToSave: (count, most) => `${count.toLocaleString("en")} picked, a group holds ${most}`,
    groupsFull: (most) => `${most} groups saved: delete one first`,
    groupsUnread: "Your saved groups are still on their way",
    save: "Save",
    cancel: "Cancel",
    listPlaceholder: (count) => `Search the island's ${count.toLocaleString("en")} pieces`,
    more: (count) => `${count.toLocaleString("en")} more: search to narrow them`,
    hints: [
      [
        { keys: ["lmb"], does: "pick" },
        { keys: ["Ctrl", "+", "lmb"], does: "pick more" },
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
        { keys: ["Q", "E"], does: "turn" },
        { keys: ["X", "C"], does: "size" },
      ],
      [
        { keys: ["T"], does: "gizmo" },
        { keys: ["R"], does: "axes" },
        { keys: ["G", "[", "]"], does: "grid" },
        { keys: ["Space"], does: "to the floor" },
      ],
      [
        { keys: ["Ctrl", "+", "D"], does: "duplicate" },
        { keys: ["Del"], does: "remove" },
        { keys: ["Esc"], does: "let go" },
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
    back: "Back",
    next: "Next",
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
            ["You have thousands of pieces from the game to build with: walls, towers, furniture, lights, trees."],
            ["Nothing can hurt you here, and everything you build is saved by itself."],
          ],
        },
        {
          title: "Building",
          steps: [
            ["Press ", { key: "Tab" }, " to see your pieces, and click one to pick it up."],
            ["Look where you want it and click ", { key: "lmb" }, " to put it down. ", { key: "Q" }, { key: "E" }, " turn it round."],
            ["Changed your mind? Look at a piece and hold ", { key: "rmb" }, " to take it away, or press ", { key: "Ctrl" }, { key: "+" }, { key: "Z" }, " to undo."],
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
            ["The keys are always shown on the screen while you play. ", { key: "H" }, " hides them."],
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
            ["Click ", { key: "lmb" }, " a piece to pick it, or drag a box round several. Hold ", { key: "Ctrl" }, " to pick one more."],
            ["Drag an arrow to move what you picked, or press ", { key: "W" }, { key: "A" }, { key: "S" }, { key: "D" }, "."],
            [{ key: "Ctrl" }, { key: "+" }, { key: "D" }, " makes a copy. Save as group keeps what you picked, to build it again anywhere."],
          ],
        },
      ],
      footer: "To read this again, click the ? at the top of the panel.",
    },
    checklist: {
      title: "First steps",
      steps: {
        place: { text: "Place a piece", keys: ["lmb"] },
        turn: { text: "Turn it", keys: ["Q", "E"] },
        catalogue: { text: "Browse the pieces", keys: ["Tab"] },
      },
    },
  },
  // With a saved group in hand: it turns round the upright line alone, keeps its pieces' sizes and has no row.
  groupHints: [
    [
      { keys: ["lmb"], does: "place all of it" },
      { keys: ["rmb"], does: "let go" },
      { keys: ["P"], does: "pick what was placed" },
    ],
    [
      { keys: ["Q", "E"], does: "turn" },
      { keys: ["F", "V"], does: "raise" },
      { keys: ["Alt"], does: "hold height" },
      { keys: ["G"], does: "grid" },
    ],
    [
      { keys: ["X", "C"], does: "size", dim: true },
      { keys: ["R"], does: "axis", dim: true },
      { keys: ["N"], does: "next in row", dim: true },
    ],
  ],
  // With a piece of the island in hand: where it goes, or back where it stood.
  movingHints: [
    [
      { keys: ["lmb"], does: "put down here" },
      { keys: ["rmb"], does: "put back" },
    ],
    [
      { keys: ["Q", "E"], does: "turn" },
      { keys: ["R"], does: "axis" },
      { keys: ["F", "V"], does: "raise" },
      { keys: ["Alt"], does: "hold height" },
      { keys: ["G"], does: "grid" },
    ],
  ],
  toasts: {
    NotYours: "You may not change that here.",
    UnknownPiece: "The server does not know this piece.",
    Malformed: "The server could not read that change.",
    OutsideIsland: "That is outside the island.",
    IslandFull: "The island is full. Remove something first.",
    NoSuchPiece: "That piece is gone already.",
    TooMany: "Too many pieces at once.",
    NothingToUndo: "Nothing to undo.",
    NoGroundYet: "The ground is still rising. Walk in a moment.",
    TooFast: "Too fast. Wait a moment.",
    FavouritesFull: "Favourites are full. Take one away to make room.",
    NothingToSave: "Place a piece first: an empty island is not saved.",
    NoSuchBackup: "Nothing is saved in that slot.",
    BackupsUnread: "The island's backups are not read yet. Try again in a moment.",
    TooSoon: "Too soon after the last one. Wait a few seconds.",
    GroupsFull: "Saved groups are full (50). Delete one to make room.",
    NoSuchGroup: "That saved group is gone.",
    GroupsUnread: "Your saved groups are not read yet. Try again in a moment.",
    GroupSaved: "Saved. Find it among the pieces (Tab), under Yours: Saved groups.",
    GroupEmpty: "None of this group's pieces are in the catalogue any more: there is nothing to place.",
    NothingUnder: "Nothing under it to land on.",
    InTheWay: "It stands in something: move it clear first.",
    NotYet: "A moment: the piece is still being placed.",
    OutOfReach: "Your island is out in the open world. Leave this place to reach it.",
    IslandRising: "A moment: your island is still rising.",
    ArrivalOutside: "Stand on your island's ground, or over it, to set where guests arrive.",
    BarsFull: "As many are banned as an island keeps. Unban someone first.",
    NotOnIsland: "They are not on your island any more.",
    IslandClosed: "That island does not let you on now.",
    IslandCrowded: "That island has as many on it as it takes. Try again later.",
    NoSuchIsland: "That island is gone.",
    IslandUnread: "The island could not be read. Try again in a moment.",
    IslandsUnread: "The islands could not be read. Try again in a moment.",
    IslandPrivate: "Your island is private: pick By invitation or Public to invite anyone.",
    NotOnline: "They are not connected any more.",
    CoBuildersFull: "As many co-builders as an island keeps (16). Take one off first.",
    OnTheWay: "A moment: you are on your way to another island.",
    NotOfTheWorld: "That cannot be removed.",
    ClearedFull: "As much of the surroundings is removed here as an island may (1,000). Bring some back first.",
    WorldCleared: "Removed from the surroundings. Ctrl+Z brings it back.",
    // As a co-builder: whether one may build now, by the owner's name.
    MayBuildHere: (name) => `${owner(name)} lets you build here: press B.`,
    OwnerLeft: (name) => `${owner(name)} left: building waits until they return.`,
    OwnerAway: (name) => `${owner(name)} is away: you build here once they are back.`,
    NoLongerBuilding: (name) => `${owner(name)} no longer lets you build here.`,
    // Why the player is home: by the name of the owner of the island they were on (a HomeReason).
    SentHome: (name) => `${owner(name)} sent you home.`,
    MadePrivate: (name) => `${owner(name)} made their island private, so you are home.`,
    MadeInvited: (name) => `${owner(name)} made their island by invitation, so you are home.`,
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
