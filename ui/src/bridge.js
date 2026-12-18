// What the page and the game say to each other (BuildOverlay.cs).
//
// From the game:
//   Hud        the tool and the island as JSON: {building, onIsland, mayBuild, role, owner, weather, flying, slot, held,
//              count, standing, rising, most, grid, gridPicker, axis, scale, lift, locked, level, fits, moving, hidden}: what the player is on
//              the island ("owner", "guest" or "coBuilder") and its owner's nickname, the weather the island is held in by
//              its key, and while it rises after a load how many of its pieces stand. Also the ground its slab is laid
//              with (ground) and the location it stands at (location), each by its key, "" for the plain slab and for
//              from scratch, and how many hours its sky is ahead of the world's clock (hourShift), 0 for the world's own time
//   Catalogue  true as one of the page's two surfaces opens (the page then has the mouse and keys), false as it closes,
//              and which opens: "pieces" for Tab, the Pieces window, "island" for O and for B where one may not build,
//              the island's panel. The page goes from one to the other itself, and says when it closes either
//   Toast      a short line for the builder, by its code (texts.js)
//   Precise    the precise tool as JSON: {on, looking, picked, primary, collides, gizmo, along, grid, turn, lift,
//              shape}, the shape being the gizmo's points on the screen
//   PrecisePieces  the island's pieces as JSON, [[id, key], ...], for the precise tool's list
//   Account    the account's piece lists as JSON, {ready, favourites, recent}: keys, the newest and the last first; ready
//              once the server has sent them, and no star is offered before
//   Picture    a piece's picture as the game drew it, by the piece's key: a PNG as a data URL
//   ToggleKeys H was pressed while the game has the keys: the card of all keys comes up, or goes
//   Backups    the island's backups as JSON, {ready, saved, pieces, slots: [{slot, saved, note, weather, age, pieces,
//              changes}]}: ready once the server has told its owner; saved the slot its last answer saved (0 for none),
//              pieces how many the island holds now, age the seconds since a slot was saved, changes how many pieces
//              bringing it back would change
//   BroughtBack  a backup was brought back on the island: its card says so once
//   Groups     the account's saved groups as JSON, {ready, groups: [{id, name, cover, pieces, size: [x, y, z]}]}, the
//              newest first: cover the key of the piece whose picture shows the group, size in centimetres; ready once
//              the server has sent them since the game last asked for its island
//   Access     who may come to the island, as JSON: {ready, access, arrival, barred: [{account, name}], coBuilders:
//              [{account, name, online}], peopleReady, people: [{id, name, role}]}: for its owner access "private",
//              "invited" or "public", arrival whether the owner set where arrivals stand, the accounts barred the newest
//              first and those who build there with them; for everyone on the island who else is on it, by their number
//   Islands    the islands the player may visit and the players connected, as JSON (visits.js)
//   Invited    the player was invited onto another's island, by the owner's nickname
//   Guides     the guides the account has seen, as JSON: {ready, seen: [names]} (guides.js), ready once the server has
//              said them since the game last asked for its island
//   CardAway   the guide's card the page just raised came over a menu of the game's own, which the page sees a moment
//              late: it goes, unseen
//   Photo      the photo mode as JSON: {on}, and while it is on {row, look, vignette, grain, focus, aperture, focusAt,
//              apertureAt, changed}: the row the arrows change ("look", "vignette", "grain", "focus" or "aperture"),
//              the look over the game by its key, the vignette and the grain as shares of 1 (0: left to the game), the
//              focus in centimetres (0: off), the aperture as an f-number, how far along its stops each of those two
//              is, and whether anything differs from the look's own. The page says nothing back: the game hears the
//              mode's keys itself
//   PhotoLooks the photo mode's looks as JSON, once as the page loads: [{key, saturation, contrast, tint: [red, green,
//              blue], vignette, grain, focus}], the numbers the game's filter is given, for the page's picture of each
//
// A Toast comes with a name too, "" for none: the player the line names, as the owner who sent the player home.
//
// The Hud also says, of a saved group in hand, its name (group, "" for none) and how many pieces it holds
// (groupPieces); for the guides, whether a menu of the game's own or the chat's line is up (menu), and how many times
// the builder placed and turned since the game started (placings, turns). The Precise
// state says, of two pieces picked or more, how big they are together (size, [x, y, z] in centimetres).
//
// To the game: the page loaded, the bar's nine keys joined by "|", a slot picked (-1 for the empty hand), the
// catalogue closed from the page, the game's own mouse cursor coming and going, and what the builder does in the
// precise tool: PreciseDo, an action by name and what it takes (numbers, or a setting's name and its number) with a
// comma between them. And a piece's key the page has no picture of, for the game to draw one (CreativePicture), and
// the weather the owner picked for the island, by its key, "" for the game's own (CreativeWeather), the time of day
// the owner picked for it, by its key, "" for the world's own time (CreativeHour), the ground the
// owner picked for its slab, by its key, "" for the plain slab (CreativeGround), the location the owner moves the
// island to, by its key, "" for from scratch (CreativeLocation: the game of everyone on the island then loads there),
// and a piece starred
// or not (CreativeFavourite, its key and true or false), and what the owner did with a backup (CreativeBackup: "save",
// "clear" or "bring-back", the slot, and the note of a save), and what the builder did with a saved group
// (CreativeGroup: "save" what the precise tool has picked under a name, "rename" or "delete" a group, or "take" one in
// hand: the action, the group's id, 0 for a save, and the name of a save or a renaming), and what the owner did on the
// access card (CreativeAccess: "access" with a mode's key, "send-home" or "bar" with a player's number, "unbar" with an
// account, "invite", "co-builder-on" or "co-builder-off" with a player's number, "co-builder-remove" with an account,
// "arrival" where the owner stands now, or "reset-arrival": the action and its value as text), and going to other
// islands (CreativeVisit: "ask" for the islands to visit, "visit" with the owner's account, "home", or "return" onto
// the island one is on), and a guide's
// card rising or going (CreativeCard: the guide's name, true or false, and whether it is shown again from a "?": the
// game holds the mouse and keys for the page while one is up), and a guide seen for good (CreativeGuide: its name),
// and something done on the page that is heard (CreativeSound: a sound's name, sounds.js), which the game plays.
//
// And what the builder does in the view from above (OverviewDo, as PreciseDo: an action by name and its numbers): "aim"
// where the cursor is in shares of the screen, "push" which way the move keys are held (right, ahead, and 1 in a hurry),
// "orbit" a drag that turns the view, "zoom" a notch of the wheel, and the tool's own: "place", "remove-begin" and
// "remove-end" as the right button goes down on a piece and comes up or is dragged, "copy", "grab", "let-go", "turn",
// "turn-once" (a way, for a notch of the wheel with Ctrl: one step), "axis", "size", "raise", "grid", "grid-lines", "surface",
// "row", "undo", "redo", "pieces", "island" and "leave", and "spin" which way the turning keys are held (to the
// right, and to look from higher up). "turn" is a way (-1, 1) and 1 for a fine turn: said once a press, the game goes on turning
// while the key is down. "grid" is G going down, said once a press too: the game reads the key from there, a tap (the
// grid on or off) from a hold (the grid's sizes shown), and while they show takes "zoom" for a size finer or coarser. The Hud says whether the view from above is on (overview), and for how many seconds the right
// button has to be held on a piece to take it away while it is held on one (removing, 0 for none): the page draws a
// ring that closes in that time, anew for each hold begun (holds counts them).
//
// The Hud says of the piece in hand whether it leans (tipped: turned round another line than the upright one), and of
// the aim the piece of the island it is on, by its key (aimed, "" for none, and for as long as the hand carries a piece
// being moved or a group): the one the middle button would copy, M move and the right button, held, remove.
//
// The Hud says how fast the player flies, in percent of the flight's own speeds (pace), which the game changes on
// Shift and the wheel. The page keeps it, and says what it kept as it loads (CreativePace).
//
// The Hud's flying is the player's own flight; arriving says they are held where they arrived until the island's
// ground stands in the game; off that they are off the island they are on, gone by the game's map or in flight.
//
// The surroundings are the game's own things at the island's place (a rock, a wall, a ruin), which the same hold of the
// right button takes away. The Hud says whether the aim is on one the hold would take, or the button is held on one
// (world: the page says so at the aim, the game outlining none of its own), whether the hold that runs is on one
// (clearing: its ring has another colour), and how many are removed at the island's place, of how many at most
// (cleared, mostCleared). To the game: CreativeSurroundings with "bring-back", once the owner held the button that
// brings all of them back.
//
// The Hud says how big the island is, by the server's key (size, "" for the usual one), and every size it can have
// (sizes: [{key, side, outside}], the side in metres and how many pieces would stand outside of it). To the game:
// CreativeSize, with the key the owner picked.
//
// Every piece off the island at once: the Hud says for how many seconds Ctrl and Delete have to be held while they are
// (clearingIsland, 0 for not), and the page draws the same ring and says how many pieces go. To the game:
// CreativeClearIsland, once the owner held the panel's button.
export const BAR_SEPARATOR = "|";

export function createBridge(readym) {
  return {
    onHud: (handler) => readym.on("Hud", (json) => handler(JSON.parse(json))),
    onCatalogue: (handler) => readym.on("Catalogue", handler),
    onToast: (handler) => readym.on("Toast", handler),
    onPrecise: (handler) => readym.on("Precise", (json) => handler(JSON.parse(json))),
    onPrecisePieces: (handler) => readym.on("PrecisePieces", (json) => handler(JSON.parse(json))),
    onAccount: (handler) => readym.on("Account", (json) => handler(JSON.parse(json))),
    precise: (action, numbers = []) => readym.sendPreciseDo(action, numbers.join(",")),
    onPicture: (handler) => readym.on("Picture", handler),
    onToggleKeys: (handler) => readym.on("ToggleKeys", handler),
    onBackups: (handler) => readym.on("Backups", (json) => handler(JSON.parse(json))),
    onBroughtBack: (handler) => readym.on("BroughtBack", handler),
    onGroups: (handler) => readym.on("Groups", (json) => handler(JSON.parse(json))),
    onAccess: (handler) => readym.on("Access", (json) => handler(JSON.parse(json))),
    onIslands: (handler) => readym.on("Islands", (json) => handler(JSON.parse(json))),
    onInvited: (handler) => readym.on("Invited", handler),
    onGuides: (handler) => readym.on("Guides", (json) => handler(JSON.parse(json))),
    onCardAway: (handler) => readym.on("CardAway", handler),
    onPhoto: (handler) => readym.on("Photo", (json) => handler(JSON.parse(json))),
    onPhotoLooks: (handler) => readym.on("PhotoLooks", (json) => handler(JSON.parse(json))),
    askPicture: (key) => readym.sendCreativePicture(key),
    signalReady: () => readym.sendCreativeReady(),
    setBar: (keys) => readym.sendCreativeBar(keys.join(BAR_SEPARATOR)),
    selectSlot: (slot) => readym.sendCreativeSlot(slot),
    setPace: (pace) => readym.sendCreativePace(pace),
    closeCatalogue: () => readym.sendCreativeCloseCatalogue(),
    reportCursor: (shown) => readym.sendCreativeCursor(shown),
    setWeather: (weather) => readym.sendCreativeWeather(weather),
    setHour: (hour) => readym.sendCreativeHour(hour),
    setGround: (ground) => readym.sendCreativeGround(ground),
    setSize: (size) => readym.sendCreativeSize(size),
    setLocation: (location) => readym.sendCreativeLocation(location),
    clearIsland: () => readym.sendCreativeClearIsland(),
    surroundings: (action) => readym.sendCreativeSurroundings(action),
    setFavourite: (key, on) => readym.sendCreativeFavourite(key, on),
    backup: (action, slot, note) => readym.sendCreativeBackup(action, slot, note),
    group: (action, id, name = "") => readym.sendCreativeGroup(action, id, name),
    access: (action, value = "") => readym.sendCreativeAccess(action, String(value)),
    visit: (action, value = "") => readym.sendCreativeVisit(action, String(value)),
    card: (guide, open, again) => readym.sendCreativeCard(guide, open, again),
    seeGuide: (guide) => readym.sendCreativeGuide(guide),
    sound: (name) => readym.sendCreativeSound(name),
    overview: (action, numbers = []) => readym.sendOverviewDo(action, numbers.join(",")),
  };
}
