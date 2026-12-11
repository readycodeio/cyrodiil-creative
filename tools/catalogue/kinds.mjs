// What a piece is: its kind, which the catalogue page's chips narrow the pieces to. Where a piece is from is its set
// (packs.mjs), and no kind is named after one.
// The game's record says the kind of a door, a light, a plant or a container. Most pieces are plain statics and
// activators, which say nothing: a table that nobody sits at is a static like a wall. Those are told by the folder of
// the game's model (furniture, lights, rocks, clutter) and by the piece's own words ("Chair", "Brazier", "Rubble").
// The first rule that holds is taken, and what none holds for is a structure: a wall, a floor, a hall, a whole house.
export const KINDS = ["structures", "doors", "furniture", "containers", "lights", "decoration", "traps", "plants", "rocks"];

// The most common kind, which the page's file leaves unsaid.
export const PLAIN_KIND = "structures";

const under = (category, ...folders) => folders.some((folder) => category === folder || category.startsWith(`${folder}/`));
const inFolder = (category, ...names) => category.split("/").some((folder) => names.includes(folder));
const set = (text) => new Set(text.split(" "));

const FURNITURE = set("Chair Chairs Table Bed Bench Stool Throne Shelf Shelves Bookshelf Bookcase Cupboard Drawer Drawers Desk Dresser Counter Cabinet Wardrobe Lectern Pew Podium");
const LIGHTS = set("Candle Candles Candlestick Candelabra Candelabrum Chandelier Lamp Lantern Torch Brazier Sconce");
const TRAPS = set("Trap Traps Switch Lever Button Tripwire Trigger");
const DECORATION = set("Statue Painting Rug Tapestry Banner Sign Signs Tombstone Gravestone Flag Curtain Picture");
const PLANTS = set("Tree Shrub Bush Mushroom Ivy Vine Vines Fern Root Roots Sapling");
const ROCKS = set("Rock Rocks Boulder Rubble");

// Words that say how a thing is and not what it is: "Rune Stone Exterior Rock Large 01" is a rock.
const HOW = set("Static Cluster Group Pile Small Large Medium High Broken Fake Off");

// The word a name ends on, past its numbers, its variant's letters, a code in brackets and the words of HOW: what the
// piece is, where "Root Hall 01" is a hall and "Cave Root 02" a root.
function lastWord(name) {
  const words = name.replace(/\s*\(.*\)$/, "").split(" ").filter((word) => /^[A-Za-z]{2,}$/.test(word) && !HOW.has(word));
  return words[words.length - 1] ?? "";
}

// record: the game's kind of record ("STAT" for a static, "FIRE" for the catalogue's own fires). An effect is no kind of
// piece and is not asked about here: it says what it shows itself (effects.mjs).
// name: the piece's name, as names.mjs made it.
export function findKind({ record, category, name }) {
  const words = name.split(" ");
  const has = (list) => words.some((word) => list.has(word));
  const last = lastWord(name);
  if (record === "LIGH" || record === "FIRE") return "lights";
  if (record === "DOOR") return "doors";
  if (record === "FLOR" || record === "TREE") return "plants";
  if (inFolder(category, "traps", "triggers", "switches", "switchesandtraps") || has(TRAPS)) return "traps";
  if (under(category, "trees", "plants", "landscape") || inFolder(category, "rootplants", "assortedroots")) return "plants";
  if (under(category, "rocks") || inFolder(category, "stonerubble", "decorubble", "blocksandrubble", "madnessrocks")) return "rocks";
  if (under(category, "lights") || inFolder(category, "decolighting") || has(LIGHTS)) return "lights";
  if (has(DECORATION) && !under(category, "furniture")) return "decoration";
  // A container is furniture where any of its words says so: "Cupboard Clutter Lower" is a cupboard.
  if (record === "FURN" || under(category, "furniture", "clutter/sefurniture") || FURNITURE.has(last) || (record === "CONT" && has(FURNITURE))) return "furniture";
  if (record === "CONT") return "containers";
  if (under(category, "clutter", "armor", "weapons", "creatures", "sky") || inFolder(category, "clutter", "godstatues", "daedricstatues", "statue", "sestatues", "cemetery", "decostatuesetc", "decorationsandstatues", "customdecos"))
    return "decoration";
  if (PLANTS.has(last)) return "plants";
  if (ROCKS.has(last)) return "rocks";
  return "structures";
}
