// What the page and the game say to each other (BuildOverlay.cs).
//
// From the game:
//   Hud        the tool and the island as JSON: {building, onIsland, mayBuild, flying, groundStands, slot, held, count,
//              most, waiting, grid, axis, scale, lift, locked, fits}
//   Catalogue  true as the catalogue opens (the page then has the mouse and keys), false as it closes
//   Toast      a short line for the builder, by its code (texts.js)
//   Precise    the precise tool as JSON: {on, looking, dragging, picked, primary, collides, gizmo, along, grid, turn,
//              lift, shape}, the shape being the gizmo's points on the screen
//   PrecisePieces  the island's pieces as JSON, [[id, key], ...], for the precise tool's list
//   Picture    a piece's picture as the game drew it, by the piece's key: a PNG as a data URL
//
// To the game: the page loaded, the bar's nine keys joined by "|", a piece into the hand, a slot picked (-1 for the
// empty hand), the catalogue closed from the page, the game's own mouse cursor coming and going, and what the builder
// does in the precise tool: PreciseDo, an action by name and its numbers with a comma between them. And a piece's key
// the page has no picture of, for the game to draw one (CreativePicture).
export const BAR_SEPARATOR = "|";

export function createBridge(readym) {
  return {
    onHud: (handler) => readym.on("Hud", (json) => handler(JSON.parse(json))),
    onCatalogue: (handler) => readym.on("Catalogue", handler),
    onToast: (handler) => readym.on("Toast", handler),
    onPrecise: (handler) => readym.on("Precise", (json) => handler(JSON.parse(json))),
    onPrecisePieces: (handler) => readym.on("PrecisePieces", (json) => handler(JSON.parse(json))),
    precise: (action, numbers = []) => readym.sendPreciseDo(action, numbers.join(",")),
    onPicture: (handler) => readym.on("Picture", handler),
    askPicture: (key) => readym.sendCreativePicture(key),
    signalReady: () => readym.sendCreativeReady(),
    setBar: (keys) => readym.sendCreativeBar(keys.join(BAR_SEPARATOR)),
    hold: (key) => readym.sendCreativeHold(key),
    selectSlot: (slot) => readym.sendCreativeSlot(slot),
    closeCatalogue: () => readym.sendCreativeCloseCatalogue(),
    reportCursor: (shown) => readym.sendCreativeCursor(shown),
  };
}
