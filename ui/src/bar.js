// The bar of nine pieces under the keys 1 to 9. The page keeps it, in the browser's own storage, and tells the game.
export const SLOTS = 9;

export const NO_SLOT = -1;

const STORAGE_KEY = "creative.bar.v1";

// What a new builder starts with: enough to stand a courtyard without opening the catalogue. A floor to build on, two
// walls, an arch, stairs up, a column, a fire, a tree and ivy.
export const STARTER_BAR = [
  "CastleInt4wayRoom",
  "StoneWall01",
  "ANCastleWallFlat01",
  "CastleInt4way",
  "KvatchIntStairs01",
  "ARColumn01",
  "Brazier02",
  "TreeDogwoodSU",
  "LandscapeIvy01",
];

function tidy(keys) {
  return Array.from({ length: SLOTS }, (_, slot) => (typeof keys?.[slot] === "string" ? keys[slot] : ""));
}

// The bar as it was last left, or the starter one. Storage that cannot be read is no bar kept.
export function loadBar(storage = globalThis.localStorage) {
  try {
    const kept = JSON.parse(storage?.getItem(STORAGE_KEY) ?? "null");
    if (Array.isArray(kept)) return tidy(kept);
  } catch {
    // Unreadable, or storage is off: the starter bar.
  }

  return tidy(STARTER_BAR);
}

export function saveBar(keys, storage = globalThis.localStorage) {
  try {
    storage?.setItem(STORAGE_KEY, JSON.stringify(tidy(keys)));
  } catch {
    // The bar then lasts for this session only.
  }
}

// The slot a piece out of the catalogue goes to: the one picked, else the first empty one, else the first.
export function findSlotFor(keys, picked) {
  if (picked >= 0 && picked < SLOTS) return picked;
  const empty = keys.findIndex((key) => !key);
  return empty >= 0 ? empty : 0;
}

export function withSlot(keys, slot, key) {
  const next = tidy(keys);
  next[slot] = key;
  return next;
}
