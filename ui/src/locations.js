// The locations an island can stand at, by the server's keys (IslandLocations.cs), in the order their cards stand:
// from scratch first, then Kvatch. picture: the asset catalog site's entry whose still shows the place, at the site's
// lasting address for it (/img/places/<picture>.webp), "" for from scratch, which the page draws itself. The words of
// each are in texts.js.
import { TEXTS } from "./texts.js";

export const SCRATCH = "";

export const LOCATIONS = [
  { key: SCRATCH, picture: "" },
  { key: "kvatch", picture: "a-gate-to-oblivion-kvatch-oblivion-gate-map-marker" },
  { key: "anvil-lighthouse", picture: "anvil-lighthouse-anvil-lighthouse-map-marker" },
  { key: "lake-rumare", picture: "wawnet-inn-wawnet-inn-map-marker" },
  { key: "weatherleah", picture: "weatherleah-weatherleah-map-marker" },
  { key: "bruma", picture: "bruma" },
  { key: "waters-edge", picture: "waters-edge-waters-edge-map-marker" },
  { key: "shardrock", picture: "shardrock-shardrock-map-marker" },
  { key: "niben-bay", picture: "a-strange-door" },
];

// How many cards stand in a row, for the arrow keys.
export const COLUMNS = 3;

// How long the banner of a place stays over the game after an arrival there, in milliseconds.
export const BANNER_MS = 6000;

// How long the page takes an island to be on its way after its owner moved it, in milliseconds: the game loads within
// it, or the server refused and said so.
export const MOVING_MS = 12000;

// A key the page does not know is from scratch's, as the server and the game read it.
export function findLocation(key) {
  return LOCATIONS.find((each) => each.key === key) ?? LOCATIONS[0];
}

// A location's words (texts.js).
export function wordsOf(key) {
  return TEXTS.locations.places[findLocation(key).key];
}

// A location's name as a line says it: "From scratch" where the card says "Start from scratch".
export function shortName(key) {
  const words = wordsOf(key);
  return words.short ?? words.name;
}

// The address of a location's picture on the catalog site, "" for from scratch and without a site.
export function pictureOf(key, site) {
  const picture = findLocation(key).picture;
  return picture && site ? new URL(`/img/places/${picture}.webp`, site).href : "";
}

// Whether a move asks first: with pieces on the island, which stand on other ground after it, or with others on it,
// who travel along. An empty island with nobody else on it moves at once.
export function asksFirst(pieces, others) {
  return pieces > 0 || others > 0;
}

// The card an arrow key goes to from the one picked, in a grid of COLUMNS: the same one at an edge.
export function stepFrom(index, key, count = LOCATIONS.length) {
  const to = { ArrowLeft: index - 1, ArrowRight: index + 1, ArrowUp: index - COLUMNS, ArrowDown: index + COLUMNS }[key];
  if (to === undefined || to < 0 || to >= count) return index;
  // Left and right stay in their row
  if ((key === "ArrowLeft" || key === "ArrowRight") && Math.floor(to / COLUMNS) !== Math.floor(index / COLUMNS)) return index;
  return to;
}
