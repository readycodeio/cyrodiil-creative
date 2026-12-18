// The card of all keys (H): the rows it shows, grouped by what one is doing, true to what the player does now. The
// keys are the game half's (BuildKeys.cs, and Overview.vue for the view from above), the words are texts.js's.
import { TEXTS } from "./texts.js";

// What the player does now, as the card tells its keys apart: building at the crosshair, building in the view from
// above, on an island they may build on with building off, or on one they may not build on (a guest, and a
// co-builder while the owner is away).
export function keyCardMode(hud) {
  if (hud.mayBuild && hud.building) return hud.overview ? "overview" : "building";
  return hud.mayBuild ? "idle" : "guest";
}

// The card's sections for a mode, each a title and its rows. Own: on one's own island, where O opens the island's
// sections, and where two keys remove every piece; away from home O opens the panel the way home is in.
export function keyCard(mode, own) {
  const { titles, rows } = TEXTS.keyCard;
  const island = own ? rows.island : rows.islandAway;
  const piece = { title: titles.piece, rows: [rows.rotate, rows.tilt, rows.size, rows.height, rows.lockHeight, rows.matchHeight] };
  const grid = { title: titles.grid, rows: [rows.grid, rows.gridLines, rows.snap] };

  if (mode === "building") {
    return [
      { title: titles.placing, rows: [rows.place, rows.remove, rows.letGo, rows.copy, rows.move, rows.nextInRow, rows.slots, rows.undo, ...(own ? [rows.clearIsland] : [])] },
      piece,
      grid,
      { title: titles.views, rows: [rows.fly, rows.flight, rows.flightPace, rows.precise, rows.above, rows.changeView, rows.photo, rows.hide, rows.stop] },
      { title: titles.windows, rows: [rows.pieces, island] },
    ];
  }

  // From above the page has the keys: the wheel and the drags are the camera's, the row is not aimed, and the
  // precise tool, the photo mode, F1, F5, B and Space twice wait until the builder is down again.
  if (mode === "overview") {
    return [
      { title: titles.placing, rows: [rows.place, rows.removeAbove, rows.letGo, rows.copyAbove, rows.moveAbove, rows.nextAbove, rows.slotsAbove, rows.undo] },
      piece,
      grid,
      { title: titles.view, rows: [rows.moveView, rows.turnView, rows.dragView, rows.zoom, rows.backDown] },
      { title: titles.windows, rows: [rows.pieces, island] },
    ];
  }

  // Not building, every other key is the game's own again, but F1. A guest has no use for B but the island's panel,
  // which Tab opens there too.
  const around = [rows.fly, rows.flight, rows.flightPace, rows.photo, rows.hide];
  if (mode === "idle") return [{ title: titles.views, rows: [rows.build, ...around] }, { title: titles.windows, rows: [island] }];
  return [{ title: titles.views, rows: around }, { title: titles.windows, rows: [rows.islandGuest] }];
}
