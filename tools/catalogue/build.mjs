// Builds the mode's catalogue of pieces from the OB:MP asset catalog's bundle (its catalog.json, the props):
//
//   node tools/catalogue/build.mjs <path to the catalog's bundle folder>
//
// It writes two files, both committed, so a clone builds without the bundle:
//   src/CyrodiilCreative.Common/Pieces/pieces.tsv   key, a tab, the asset: what both halves name a piece by. Then,
//                                                   each after a tab: "walk" for a piece walked through, and
//                                                   "light=red,green,blue,reach" for one that brings a light
//   ui/src/data/catalogue.json                      what the catalogue page shows of each piece
//
// A piece is a prop the game can stand as a mesh. Its key is the form's editor id, which a saved island keeps, so a key
// never changes meaning: a prop that leaves the bundle leaves the catalogue, and the islands that hold it say so.
import { mkdirSync, readFileSync, writeFileSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { FIRES, LIGHTS_PACK } from "./fires.mjs";
import { KITS, KITS_PACK } from "./kits.mjs";
import { OTHER_PACK, PACKS, findPack } from "./packs.mjs";

const repo = resolve(dirname(fileURLToPath(import.meta.url)), "..", "..");
const TSV_PATH = join(repo, "src", "CyrodiilCreative.Common", "Pieces", "pieces.tsv");
const JSON_PATH = join(repo, "ui", "src", "data", "catalogue.json");

// Where the public catalog serves a thumbnail the bundle names (its "thumbnail", less this folder).
const THUMB_BASE = "https://catalog.obmp.readym.io/images/thumbs/";
const THUMB_FOLDER = "images/thumbs/";

// PieceWire.LongestKey: the server refuses a longer key.
const LONGEST_KEY = 96;

const bundle = process.argv[2];
if (!bundle) {
  console.error("Usage: node tools/catalogue/build.mjs <path to the catalog's bundle folder>");
  process.exit(2);
}

const catalog = JSON.parse(readFileSync(join(resolve(bundle), "catalog.json"), "utf8"));
const props = Array.isArray(catalog) ? catalog : catalog.props ?? Object.values(catalog).find(Array.isArray);
if (!Array.isArray(props))
  throw new Error("catalog.json holds no list of props.");

// Nothing to build with: a mesh the game uses for collision alone, a trigger or a marker of a quest, a developer's
// test piece, and a mesh the game ships without its texture (the catalog's description says so).
const COLLISION_HELPER = /collid|collision|trigger|marker|blackbox|^test/i;
const UNFINISHED = /untextured|placeholder/i;

// A light is stood as its form, whose blueprint draws its mesh, its light and its flame, and whose record gives the
// light its colour. The catalog names the bare mesh where the form's blueprint takes it from a parent's variable.
const LIGHT_FORMS = "/Game/Forms/worldobjects/light/";
const LIGHT = "LIGH";
const assetOf = (prop) =>
  prop.recordType === LIGHT && !prop.asset.startsWith("/Game/Forms/") ? `${LIGHT_FORMS}${prop.editorId}.${prop.editorId}` : prop.asset;

// A plant is walked through: a field of wheat is no wall.
const WALKED_THROUGH = new Set(["FLOR"]);

// The most common kind of record needs no saying in the page's file.
const PLAIN = "STAT";

const pieces = [];
const seen = new Set();
let skipped = 0;
for (const prop of props) {
  const bounds = prop.mesh?.bounds;
  if (!prop.mesh || prop.noVisibleMesh || !bounds || !prop.asset || !prop.editorId || COLLISION_HELPER.test(prop.editorId) || UNFINISHED.test(prop.description ?? "")) {
    skipped++;
    continue;
  }

  const key = prop.editorId;
  if (key.length > LONGEST_KEY || /[\t\r\n.]/.test(key) || /[\t\r\n]/.test(prop.asset))
    throw new Error(`The prop ${key} has a key or an asset the catalogue cannot hold.`);
  if (seen.has(key.toLowerCase()))
    throw new Error(`Two props share the key ${key}.`);
  seen.add(key.toLowerCase());

  const category = (prop.category ?? []).join("/");
  const size = [0, 1, 2].map((axis) => Math.round(bounds.max[axis] - bounds.min[axis]));
  pieces.push({
    k: key,
    a: assetOf(prop),
    walk: WALKED_THROUGH.has(prop.recordType),
    p: prop.recordType === LIGHT ? LIGHTS_PACK : findPack(category),
    c: category,
    d: prop.description ?? "",
    w: (prop.keywords ?? []).join(" "),
    s: size,
    // Whether the mesh's origin is at its foot: 0 when its lowest point is the origin, otherwise how far below it.
    z: Math.round(bounds.min[2]),
    t: prop.thumbnail?.startsWith(THUMB_FOLDER) ? prop.thumbnail.slice(THUMB_FOLDER.length) : "",
    n: prop.mesh.naniteTriangles ?? prop.mesh.triangles ?? 0,
    // The kind of record, where it is not a plain static, and how many times the game's own world places the piece.
    ...(prop.recordType && prop.recordType !== PLAIN ? { r: prop.recordType } : {}),
    ...(prop.placements?.count > 0 ? { u: prop.placements.count } : {}),
  });
}

// The catalogue's own pieces, which are no form of the game's: their keys hold a dot, which no editor id does.
for (const fire of FIRES) {
  if (seen.has(fire.k.toLowerCase()))
    throw new Error(`Two pieces share the key ${fire.k}.`);
  seen.add(fire.k.toLowerCase());
  pieces.push({ k: fire.k, m: fire.m, a: fire.a, walk: true, light: fire.light, p: LIGHTS_PACK, c: "fire", d: fire.d, w: "fire flame light burn", s: [0, 0, 0], z: 0, t: "", n: 0, r: "FIRE" });
}

// The parts of the game's town houses, a kit a house. A part's key is "kit." and its mesh's name without the "SM_" every
// mesh starts with, lowered. Its name is its words after the house's own name, then the house's number:
// SM_brumahouselower01_RoofSupports_A reads "Roof Supports A 01". The catalog has no picture and no size of a mesh that
// is no form: the game draws the picture (PiecePictures), and the size stays unsaid.
const ARCHITECTURE = "/Game/Art/Environment/Architecture/";
const MESH_PREFIX = /^SM_/i;
const partName = (bare) => {
  const [house, ...words] = bare.split("_").filter(Boolean);
  if (words.length === 0) return bare;
  const number = house.match(/\d+$/)?.[0] ?? "";
  return `${words.map((word) => word.replace(/([a-z])([A-Z])/g, "$1 $2")).join(" ")}${number ? ` ${number}` : ""}`;
};

for (const kit of KITS) {
  for (const path of kit.meshes) {
    const mesh = path.slice(path.lastIndexOf("/") + 1);
    const bare = mesh.replace(MESH_PREFIX, "");
    const key = `kit.${bare.toLowerCase()}`;
    if (key.length > LONGEST_KEY)
      throw new Error(`The kit part ${key} has a key the catalogue cannot hold.`);
    // A mesh two kits share is one piece, of the first.
    if (seen.has(key))
      continue;
    seen.add(key);
    pieces.push({
      k: key, m: partName(bare), a: `${ARCHITECTURE}${path}.${mesh}`, p: KITS_PACK, c: `kits/${kit.name}`,
      d: `A part of the kit "${kit.name}": made for that house, not a block that fits any other.`,
      w: `kit house part ${kit.name.toLowerCase()}`, s: [0, 0, 0], z: 0, t: "", n: 0, r: "KIT",
    });
  }
}

pieces.sort((one, other) => (one.k < other.k ? -1 : one.k > other.k ? 1 : 0));

const counts = new Map();
for (const piece of pieces)
  counts.set(piece.p, (counts.get(piece.p) ?? 0) + 1);

const packs = [...PACKS, OTHER_PACK]
  .map((pack) => ({ id: pack.id, name: pack.name, count: counts.get(pack.id) ?? 0 }))
  .filter((pack) => pack.count > 0);

mkdirSync(dirname(TSV_PATH), { recursive: true });
writeFileSync(TSV_PATH, pieces.map((piece) => `${piece.k}\t${piece.a}${piece.walk ? "\twalk" : ""}${piece.light ? `\tlight=${piece.light.join(",")}` : ""}\n`).join(""));

mkdirSync(dirname(JSON_PATH), { recursive: true });
// The page shows the packs one after another, and within a pack the pieces of one folder together (a kit's halls, its
// rooms, its rubble), each folder in the order of its keys.
const packOrder = new Map(packs.map((pack, index) => [pack.id, index]));
const shownOrder = [...pieces].sort((one, other) =>
  packOrder.get(one.p) - packOrder.get(other.p) || (one.c < other.c ? -1 : one.c > other.c ? 1 : 0));
const page = {
  version: 1,
  source: { steamBuild: catalog.game?.steamBuild ?? null, generatedAt: catalog.generatedAt ?? null },
  thumbBase: THUMB_BASE,
  packs,
  // The asset stays out of the page's file: the page names a piece by its key alone.
  pieces: shownOrder.map(({ a, walk, light, ...shown }) => shown),
};
writeFileSync(JSON_PATH, `${JSON.stringify(page)}\n`);

console.log(`${pieces.length} pieces in ${packs.length} packs, ${skipped} props left out (no mesh to stand, or nothing to build with).`);
for (const pack of packs)
  console.log(`  ${pack.name}: ${pack.count}`);
