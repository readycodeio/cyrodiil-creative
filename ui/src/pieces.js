// The catalogue's pieces as the page shows and searches them. A piece of the data file is {k: key, p: pack, c: category,
// d: description, w: keywords, s: [x, y, z] size in cm, t: thumbnail file, m: its name where the key does not read as
// one, r: the kind of record where it is no plain static, u: how many times the game's own world places it}.
const CM_PER_METRE = 100;

// As many favourites as the server keeps for an account (PieceLists.cs).
export const MOST_FAVOURITES = 200;

// The piece a key names, or a stand-in that shows the key where the catalogue holds no such piece (it has not loaded
// yet, or the key is of a piece it no longer has).
export function findPiece(catalogue, key) {
  return catalogue.index.get(key.toLowerCase()) ?? { k: key, name: key, t: "", unknown: true };
}

// "StoneWallBend01LR" reads as "Stone Wall Bend 01 LR": a space where the case or the kind of character changes.
export function readableName(key) {
  return key
    .replace(/([a-z])([A-Z])/g, "$1 $2")
    .replace(/([A-Z]+)([A-Z][a-z])/g, "$1 $2")
    .replace(/([A-Za-z])(\d)/g, "$1 $2")
    .replace(/(\d)([A-Za-z])/g, "$1 $2")
    .replace(/_/g, " ")
    .trim();
}

// Nothing for a piece with no size, such as a flame.
export function formatSize(size) {
  if (size.every((cm) => cm === 0)) return "";
  return size.map((cm) => (cm / CM_PER_METRE).toFixed(cm < 95 ? 2 : 1)).join(" x ") + " m";
}

// What a piece is, by the kind of the game's record it comes from. Most are plain statics: walls, floors, rocks.
const KIND_OF_RECORD = { FURN: "furniture", CONT: "containers", DOOR: "doors", LIGH: "lights", FIRE: "lights", FLOR: "plants", TREE: "plants", FX: "effects" };
export const KINDS = ["structures", "furniture", "containers", "doors", "lights", "plants", "effects"];

// How big a piece is, by its longest side in centimetres: each size up to its limit.
export const SIZES = [
  { id: "small", upTo: 50 },
  { id: "medium", upTo: 200 },
  { id: "large", upTo: 500 },
  { id: "huge", upTo: Infinity },
];

export function kindOf(piece) {
  return KIND_OF_RECORD[piece.r] ?? "structures";
}

// "" for a piece whose size the catalogue does not know: a flame, an effect, or a part of a house kit.
export function sizeOf(piece) {
  const longest = Math.max(...piece.s);
  return longest > 0 ? SIZES.find((size) => longest <= size.upTo).id : "";
}

// Each piece with what search reads of it, lowered once.
export function prepare(pieces) {
  return pieces.map((piece) => ({
    ...piece,
    kind: kindOf(piece),
    size: sizeOf(piece),
    name: piece.m ?? readableName(piece.k),
    text: `${piece.k} ${piece.m ?? readableName(piece.k)} ${piece.d} ${piece.w} ${piece.c}`.toLowerCase(),
  }));
}

// The pieces of a pack ("" for every pack) that hold every word of the query, of a kind and a size ("" for any), in the
// catalogue's order, or with the pieces the game's own world places most first.
export function search(prepared, pack, query, { kind = "", size = "", mostUsedFirst = false } = {}) {
  const words = query.toLowerCase().split(/\s+/).filter(Boolean);
  const found = prepared.filter(
    (piece) =>
      (!pack || piece.p === pack) && (!kind || piece.kind === kind) && (!size || piece.size === size) && words.every((word) => piece.text.includes(word)),
  );
  // A stable sort: pieces placed as often keep the catalogue's order.
  return mostUsedFirst ? found.sort((one, other) => (other.u ?? 0) - (one.u ?? 0)) : found;
}

export function indexByKey(prepared) {
  return new Map(prepared.map((piece) => [piece.k.toLowerCase(), piece]));
}
