// The catalogue's pieces as the page shows and searches them. A piece of the data file is {k: key, m: its name, p: its
// set, o: the part of its set it is of (a town, a region, a kit) where it is of one, c: category, d: description, w:
// keywords, s: [x, y, z] size in cm, t: thumbnail file, r: the kind of record where it is no plain static, u: how
// many times the game's own world places it, g: its kind where it is no structure}. The name, the set, the part and
// the kind are made by tools/catalogue (names.mjs, packs.mjs, kinds.mjs): the page shows them as they come.
// An effect (r: "FX") is of no set: its p is EFFECTS, its g one of EFFECT_KINDS, and it says besides z: how big it
// looks, as one of SIZES, and v: where the catalog's site serves it playing (tools/catalogue/effects.mjs).
const CM_PER_METRE = 100;

// As many favourites as the server keeps for an account (PieceLists.cs).
export const MOST_FAVOURITES = 200;

// The piece a key names, or a stand-in that shows the key where the catalogue holds no such piece (it has not loaded
// yet, or the key is of a piece it no longer has).
export function findPiece(catalogue, key) {
  return catalogue.index.get(key.toLowerCase()) ?? { k: key, name: key, t: "", unknown: true };
}

// The game's own slips of the shift key in an editor id, which the split below would take for the end of a code:
// "ArenaINteriorWall01" read as "Arena I Nterior Wall 01".
const SLIPS = [[/INterior/g, "Interior"]];

// "StoneWallBend01LR" reads as "Stone Wall Bend 01 LR": a space where the case or the kind of character changes.
export function readableName(key) {
  return SLIPS.reduce((name, [slip, meant]) => name.replace(slip, meant), key)
    .replace(/([a-z])([A-Z])/g, "$1 $2")
    .replace(/([A-Z]+)([A-Z][a-z])/g, "$1 $2")
    .replace(/([A-Za-z])(\d)/g, "$1 $2")
    .replace(/(\d)([A-Za-z])/g, "$1 $2")
    .replace(/_/g, " ")
    .trim();
}

// Nothing for a piece with no size, such as a flame. tight: set close, for a tile's narrow line ("12.4×30.8×11.0 m").
export function formatSize(size, { tight = false } = {}) {
  if (size.every((cm) => cm === 0)) return "";
  return size.map((cm) => (cm / CM_PER_METRE).toFixed(cm < 95 ? 2 : 1)).join(tight ? "×" : " x ") + " m";
}

// What a piece is, in the order of the chips: the catalogue's file says each piece's kind (tools/catalogue/kinds.mjs),
// and leaves the commonest unsaid.
export const KINDS = ["structures", "doors", "furniture", "containers", "lights", "decoration", "traps", "plants", "rocks"];
const PLAIN_KIND = "structures";

// The effects stand beside the sets, in a place of their own under this id, which no set has. What an effect shows,
// in the order of the chips of that place: an effect's kind is one of these and none of KINDS.
export const EFFECTS = "effects";
export const EFFECT_KINDS = ["fire", "smoke", "water", "dust", "wildlife", "magic", "portals"];

export const isEffect = (piece) => piece.p === EFFECTS;

// The orders the pieces are shown in: the catalogue's own (set after set, and in a set folder after folder), the pieces
// the game's own world places most first, by name, and the smallest first.
export const SORTS = ["set", "used", "name", "small"];

// How big a piece is, by its longest side in centimetres: each size up to its limit.
export const SIZES = [
  { id: "small", upTo: 50 },
  { id: "medium", upTo: 200 },
  { id: "large", upTo: 500 },
  { id: "huge", upTo: Infinity },
];

export function kindOf(piece) {
  return piece.g ?? PLAIN_KIND;
}

// "" for a piece whose size the catalogue does not know: a flame or a part of a house kit. An effect has no measure:
// its size is how big the catalog says it looks.
export function sizeOf(piece) {
  if (piece.z) return piece.z;
  const longest = Math.max(...piece.s);
  return longest > 0 ? SIZES.find((size) => longest <= size.upTo).id : "";
}

// A piece's name with the part of its set it is of, where it is of one: "Rock 01, West Weald". For where a name
// stands alone (the hand's line, the plate at the crosshair, a list), since the rocks of two regions share a name.
export function nameWithPart(piece) {
  return piece.o ? `${piece.name}, ${piece.o}` : piece.name;
}

// Each piece with what search reads of it, lowered once: its key and the key split into words, so that the editor's
// own codes still find it ("rf", "ICBasement", "crtyrd"), its name, its set and its part, and what the catalog says
// of it. from: where the piece is from, in words, its part or else its set.
export function prepare(pieces, packs = []) {
  const setNames = new Map(packs.map((pack) => [pack.id, pack.name]));
  return pieces.map((piece) => {
    const name = piece.m ?? readableName(piece.k);
    const set = setNames.get(piece.p) ?? "";
    return {
      ...piece,
      kind: kindOf(piece),
      size: sizeOf(piece),
      name,
      from: piece.o ?? set,
      text: `${piece.k} ${readableName(piece.k)} ${name} ${set} ${piece.o ?? ""} ${piece.d} ${piece.w} ${piece.c}`.toLowerCase(),
    };
  });
}

// Whether a piece is of a set ("" for every set) and holds every word.
const matches = (piece, pack, words) => (!pack || piece.p === pack) && words.every((word) => piece.text.includes(word));
const wordsOf = (query) => query.toLowerCase().split(/\s+/).filter(Boolean);

// A piece's longest side, for the order by size: one of no known size comes last, and an effect stands at the far end
// of its size, after the pieces that were measured.
const longest = (piece) => Math.max(...piece.s) || SIZES.find((size) => size.id === piece.z)?.upTo || Infinity;

const ORDERS = {
  used: (one, other) => (other.u ?? 0) - (one.u ?? 0),
  name: (one, other) => one.name.localeCompare(other.name, "en", { numeric: true }),
  small: (one, other) => longest(one) - longest(other),
};

// The pieces of a set ("" for every set) that hold every word of the query, of a kind and a size ("" for any), in the
// catalogue's order or in another of SORTS.
export function search(prepared, pack, query, { kind = "", size = "", sort = "set" } = {}) {
  const words = wordsOf(query);
  const found = prepared.filter((piece) => matches(piece, pack, words) && (!kind || piece.kind === kind) && (!size || piece.size === size));
  // A stable sort: pieces that are alike in it keep the catalogue's order.
  return ORDERS[sort] ? found.sort(ORDERS[sort]) : found;
}

// How many pieces each chip would show, of a set and a query: by kind for the size picked, and by size for the kind
// picked ("" for any), so a chip that would show nothing can say so before it is clicked.
export function countChips(prepared, pack, query, { kind = "", size = "" } = {}) {
  const words = wordsOf(query);
  const kinds = {};
  const sizes = {};
  let anyKind = 0;
  let anySize = 0;
  for (const piece of prepared) {
    if (!matches(piece, pack, words)) continue;
    if (!size || piece.size === size) {
      kinds[piece.kind] = (kinds[piece.kind] ?? 0) + 1;
      anyKind += 1;
    }

    if (!kind || piece.kind === kind) {
      sizes[piece.size] = (sizes[piece.size] ?? 0) + 1;
      anySize += 1;
    }
  }

  return { kinds, sizes, anyKind, anySize };
}

export function indexByKey(prepared) {
  return new Map(prepared.map((piece) => [piece.k.toLowerCase(), piece]));
}
