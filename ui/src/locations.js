// The locations an island can stand at, by the server's keys (IslandLocations.cs): from scratch, and every place of
// data/locations.json, which tools/locations/build.mjs writes from the asset catalog's bundle beside the server's own
// list. Of each place the file says its name (n), region (r), kind (t) and where the catalog site serves its still (p).
// The words written here for a place, and from scratch's, are in texts.js; a place with none says what it is and where.
import DATA from "./data/locations.json";
import { TEXTS } from "./texts.js";

export const SCRATCH = "";

// The ninth tile of the first screen, which opens every place. No location's key: no place's key holds an "@".
export const MORE = "@more";

export const PLACES = DATA.places.map((place) => ({
  key: place.k, name: place.n, region: place.r, kind: place.t, picture: place.p, line: TEXTS.locations.placeLine(place.t, place.r),
}));

const BY_KEY = new Map(PLACES.map((place) => [place.key, place]));

// The regions and the kinds of place the list holds, in the order their chips stand.
export const REGIONS = DATA.regions;
export const KINDS = DATA.kinds;

// The first screen, in the order its cards stand: from scratch, Kvatch, and six places picked for the ground they give
// a builder (lake shore, forest, snow, marsh, farmland, dry hills). The tile after them is MORE: every other place,
// these too, is listed behind it.
export const FIRST = [SCRATCH, "kvatch", "lake-rumare", "weatherleah", "applewatchmapmarker", "waters-edge", "shardrock", "varuscampmapmarker"];

// How many cards stand in a row, for the arrow keys: on the first screen, and among all the places.
export const COLUMNS = 3;
export const ALL_COLUMNS = 4;

// How long the banner of a place stays over the game after an arrival there, in milliseconds.
export const BANNER_MS = 6000;

// How long the page takes an island to be on its way after its owner moved it, in milliseconds: the game loads within
// it, or the server refused and said so.
export const MOVING_MS = 12000;

// A key the page does not know is from scratch's, as the server and the game read it.
function knownKey(key) {
  return BY_KEY.has(key) ? key : SCRATCH;
}

// A location's words: a place's name, region, kind and line from the list, with what texts.js says of it over them
// (a line of our own, its ground and what stands round it). From scratch's are all of texts.js, and so are the ninth
// tile's.
export function wordsOf(key) {
  if (key === MORE) return { name: TEXTS.locations.more.name, region: TEXTS.locations.more.count(PLACES.length), line: TEXTS.locations.more.line };
  const known = knownKey(key);
  return known === SCRATCH ? TEXTS.locations.places[SCRATCH] : { ...BY_KEY.get(known), ...TEXTS.locations.places[known] };
}

// A location's name as a line says it: "From scratch" where the card says "Start from scratch".
export function shortName(key) {
  const words = wordsOf(key);
  return words.short ?? words.name;
}

// The address of a location's picture on the catalog site, and for the ninth tile of the game's own map of Cyrodiil:
// "" for from scratch, which the page draws, and without a site.
export function pictureOf(key, site) {
  const path = key === MORE ? DATA.map : (BY_KEY.get(key)?.picture ?? "");
  return path && site ? new URL(`/${path}`, site).href : "";
}

// Whether a move asks first: with pieces on the island, which stand on other ground after it, or with others on it,
// who travel along. An empty island with nobody else on it moves at once.
export function asksFirst(pieces, others) {
  return pieces > 0 || others > 0;
}

// The tile of the first screen a location shows under: its own card, or the ninth for a place listed behind it.
export function tileOf(key) {
  const known = key === MORE ? MORE : knownKey(key);
  return FIRST.includes(known) ? known : MORE;
}

const BY_NAME = [...PLACES].sort((one, other) => one.name.localeCompare(other.name, "en"));

// Every place by its name, narrowed to a region and a kind ("" for any) and to the words typed: each word is looked
// for in the place's name, region and kind.
export function searchPlaces(words = "", region = "", kind = "") {
  const wanted = words.toLowerCase().split(/\s+/).filter(Boolean);
  return BY_NAME.filter((place) => {
    if ((region && place.region !== region) || (kind && place.kind !== kind)) return false;
    const text = `${place.name} ${place.region} ${TEXTS.locations.kinds[place.kind]?.one ?? place.kind}`.toLowerCase();
    return wanted.every((word) => text.includes(word));
  });
}

// The card an arrow key goes to from the one picked, in a grid of so many columns: the same one at an edge.
export function stepFrom(index, key, count, columns = COLUMNS) {
  const to = { ArrowLeft: index - 1, ArrowRight: index + 1, ArrowUp: index - columns, ArrowDown: index + columns }[key];
  if (to === undefined || to < 0 || to >= count) return index;
  // Left and right stay in their row
  if ((key === "ArrowLeft" || key === "ArrowRight") && Math.floor(to / columns) !== Math.floor(index / columns)) return index;
  return to;
}
