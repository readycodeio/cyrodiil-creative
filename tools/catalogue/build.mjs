// Builds the mode's catalogue of pieces from the OB:MP asset catalog's bundle (its catalog.json, the props, and its
// effects.json, the effects):
//
//   node tools/catalogue/build.mjs <path to the catalog's bundle folder> [--allow-drop] [--allow-remap]
//
// It writes two files, both committed, so a clone builds without the bundle:
//   src/CyrodiilCreative.Common/Pieces/pieces.tsv   key, a tab, the asset: what both halves name a piece by. Then,
//                                                   each after a tab: "walk" for a piece walked through,
//                                                   "light=red,green,blue,reach" for one that brings a light,
//                                                   "effect" for an effect with no mesh (effects.mjs), and "nohit"
//                                                   for one whose mesh the game's line through the screen cannot hit
//                                                   (the pieces tools/catalogue/nohit.tsv lists)
//   ui/src/data/catalogue.json                      what the catalogue page shows of each piece
//
// A piece is a prop the game can stand as a mesh. Its key is the form's editor id, which a saved island keeps, so a key
// never changes meaning. The tool holds itself to that: it reads the pieces.tsv that is there before it writes, and
// stops, writing nothing, when a key of it would be gone (--allow-drop lets it) or would stand as something else
// (--allow-remap lets it), naming the keys either way.
import { existsSync, mkdirSync, readFileSync, renameSync, writeFileSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { EFFECTS_PACK, EFFECT_KINDS, readEffects } from "./effects.mjs";
import { FIRES } from "./fires.mjs";
import { PLAIN_KIND, findKind } from "./kinds.mjs";
import { KITS, KITS_PACK } from "./kits.mjs";
import { pieceName, tellApart } from "./names.mjs";
import { GENERAL_PACK, PACKS, findPack, findPart } from "./packs.mjs";

const repo = resolve(dirname(fileURLToPath(import.meta.url)), "..", "..");
const TSV_PATH = join(repo, "src", "CyrodiilCreative.Common", "Pieces", "pieces.tsv");
const JSON_PATH = join(repo, "ui", "src", "data", "catalogue.json");
const NO_HIT_PATH = join(repo, "tools", "catalogue", "nohit.tsv");

// A piece whose mesh has no collision the game's line through the screen finds: the mode finds it by its box.
const NO_HIT = "nohit";

// Where the public catalog serves a thumbnail the bundle names (its "thumbnail", less this folder).
const THUMB_BASE = "https://catalog.obmp.readym.io/images/thumbs/";
const THUMB_FOLDER = "images/thumbs/";

// PieceWire.LongestKey: the server refuses a longer key.
const LONGEST_KEY = 96;

const FLAGS = ["--allow-drop", "--allow-remap"];
const given = process.argv.slice(2);
const bundle = given.find((word) => !word.startsWith("--"));
const unknown = given.filter((word) => word.startsWith("--") && !FLAGS.includes(word));
if (!bundle || unknown.length > 0) {
  console.error(`Usage: node tools/catalogue/build.mjs <path to the catalog's bundle folder> [${FLAGS.join("] [")}]`);
  process.exit(2);
}

const catalogPath = join(resolve(bundle), "catalog.json");
if (!existsSync(catalogPath)) {
  console.error(`No catalog.json in ${resolve(bundle)}: that is not the asset catalog's bundle folder.`);
  process.exit(2);
}

const catalog = JSON.parse(readFileSync(catalogPath, "utf8"));
const props = catalog.props;
if (!Array.isArray(props))
  throw new Error('catalog.json holds no list of props under "props".');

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

// Why a prop is left out, null for one that is a piece.
const findWhyNot = (prop) => {
  if (!prop.editorId || !prop.asset) return "no key or no asset";
  if (!prop.mesh || prop.noVisibleMesh) return "no mesh to stand";
  if (!prop.mesh.bounds) return "a mesh of no size";
  if (COLLISION_HELPER.test(prop.editorId)) return "a collision helper, a trigger, a marker or a test piece";
  if (UNFINISHED.test(prop.description ?? "")) return "shipped untextured";
  return null;
};

const pieces = [];
const seen = new Set();
const leftOut = new Map();
for (const prop of props) {
  const whyNot = findWhyNot(prop);
  if (whyNot) {
    leftOut.set(whyNot, (leftOut.get(whyNot) ?? 0) + 1);
    continue;
  }

  const bounds = prop.mesh.bounds;

  const key = prop.editorId;
  if (key.length > LONGEST_KEY || /[\t\r\n.]/.test(key) || /[\t\r\n]/.test(prop.asset))
    throw new Error(`The prop ${key} has a key or an asset the catalogue cannot hold.`);
  if (seen.has(key.toLowerCase()))
    throw new Error(`Two props share the key ${key}.`);
  seen.add(key.toLowerCase());

  const category = (prop.category ?? []).join("/");
  const size = [0, 1, 2].map((axis) => Math.round(bounds.max[axis] - bounds.min[axis]));
  const pack = findPack(category, key);
  pieces.push({
    k: key,
    m: pieceName(key, category, pack),
    a: assetOf(prop),
    walk: WALKED_THROUGH.has(prop.recordType),
    p: pack,
    o: findPart(category, key),
    c: category,
    d: prop.description ?? "",
    w: (prop.keywords ?? []).join(" "),
    s: size,
    t: prop.thumbnail?.startsWith(THUMB_FOLDER) ? prop.thumbnail.slice(THUMB_FOLDER.length) : "",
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
  pieces.push({ k: fire.k, m: fire.m, a: fire.a, walk: true, light: fire.light, p: GENERAL_PACK.id, c: "fire", d: fire.d, w: "fire flame light burn", s: [0, 0, 0], t: "", r: "FIRE" });
}

// The game's effects that keep playing (effects.mjs): walked through, found by a box of their own, with no size in
// metres. They are of no set: the page shows them in a place of their own.
for (const effect of readEffects(bundle, FIRES.map((fire) => fire.a))) {
  if (effect.k.length > LONGEST_KEY || /[\t\r\n]/.test(effect.k) || /[\t\r\n]/.test(effect.a))
    throw new Error(`The effect ${effect.k} has a key or an asset the catalogue cannot hold.`);
  if (seen.has(effect.k.toLowerCase()))
    throw new Error(`Two pieces share the key ${effect.k}.`);
  seen.add(effect.k.toLowerCase());
  pieces.push({ ...effect, walk: true, effect: true, p: EFFECTS_PACK.id, s: [0, 0, 0], r: "FX" });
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

const kitParts = new Map();
for (const kit of KITS) {
  for (const path of kit.meshes) {
    const mesh = path.slice(path.lastIndexOf("/") + 1);
    const bare = mesh.replace(MESH_PREFIX, "");
    const key = `kit.${bare.toLowerCase()}`;
    const asset = `${ARCHITECTURE}${path}.${mesh}`;
    if (key.length > LONGEST_KEY)
      throw new Error(`The kit part ${key} has a key the catalogue cannot hold.`);
    // A mesh two kits share is one piece, of the first. Two meshes of one name are two pieces that would share a key.
    if (kitParts.has(key)) {
      if (kitParts.get(key) !== asset)
        throw new Error(`Two meshes share the key ${key}: ${kitParts.get(key)} and ${asset}.`);
      continue;
    }
    if (seen.has(key))
      throw new Error(`Two pieces share the key ${key}.`);
    seen.add(key);
    kitParts.set(key, asset);
    pieces.push({
      k: key, m: partName(bare), a: asset, p: KITS_PACK, c: `kits/${kit.name}`,
      d: `A part of the kit "${kit.name}": made for that house, not a block that fits any other.`,
      w: `kit house part ${kit.name.toLowerCase()}`, s: [0, 0, 0], t: "",
    });
  }
}

// The pieces the game's line cannot hit, which nohit.tsv lists and says how they were found. A key of the list that is
// no piece is the list gone stale: nothing is written until it is taken out.
const noHit = new Map(readFileSync(NO_HIT_PATH, "utf8").split("\n")
  .filter((line) => line.trim() && !line.startsWith("#"))
  .map((line) => line.split("\t")[0].trim())
  .map((key) => [key.toLowerCase(), key]));
for (const piece of pieces) {
  if (noHit.delete(piece.k.toLowerCase()))
    piece.nohit = true;
}
if (noHit.size > 0)
  throw new Error(`${NO_HIT_PATH} names ${noHit.size} key(s) that are no piece: ${[...noHit.values()].join(", ")}. Take them out of it.`);

pieces.sort((one, other) => (one.k < other.k ? -1 : one.k > other.k ? 1 : 0));

// Two pieces of one set and one part never show one name, unless both are the catalogue's own (the same part of two
// houses of a kit, an effect in two forms). An effect is told apart from the pieces of no one place, which are named
// as it may be (a lantern and a lantern's glow): its name stands beside theirs in the hand and in a list.
tellApart(pieces, (piece) => (piece.effect ? GENERAL_PACK.id : piece.p));
const named = new Map();
for (const piece of pieces) {
  const id = `${piece.p}\n${piece.o ?? ""}\n${piece.m.toLowerCase()}`;
  named.set(id, [...(named.get(id) ?? []), piece.k]);
}
const alike = [...named.values()].filter((keys) => keys.length > 1 && keys.some((key) => !key.includes(".")));
if (alike.length > 0)
  throw new Error(`${alike.length} name(s) stand for more than one piece of a set: ${alike.slice(0, 20).map((keys) => keys.join(" = ")).join("; ")}. Tell them apart in names.mjs.`);

const counts = new Map();
for (const piece of pieces)
  counts.set(piece.p, (counts.get(piece.p) ?? 0) + 1);

const packs = [...PACKS, GENERAL_PACK]
  .map((pack) => ({ id: pack.id, name: pack.name, count: counts.get(pack.id) ?? 0 }))
  .filter((pack) => pack.count > 0);

const tsv = pieces.map((piece) =>
  `${piece.k}\t${piece.a}${piece.walk ? "\twalk" : ""}${piece.light ? `\tlight=${piece.light.join(",")}` : ""}${piece.effect ? "\teffect" : ""}${piece.nohit ? `\t${NO_HIT}` : ""}\n`).join("");

// A key is forever: what the catalogue that is there says of a key, the new one says too, unless a flag lets it differ.
// Whether the game's line can hit a piece's mesh is how the mode finds it, not what it stands as: it may change.
const meaningOf = (text) => new Map(text.split("\n").filter(Boolean).map((line) => {
  const cells = line.split("\t").filter((cell) => cell !== NO_HIT);
  return [cells[0].toLowerCase(), cells.join("\t")];
}));
if (existsSync(TSV_PATH)) {
  const before = meaningOf(readFileSync(TSV_PATH, "utf8"));
  const after = meaningOf(tsv);
  const dropped = [...before.keys()].filter((key) => !after.has(key));
  const remapped = [...before.keys()].filter((key) => after.has(key) && after.get(key).toLowerCase() !== before.get(key).toLowerCase());
  const say = (what, keys, describe) => {
    if (keys.length === 0) return;
    console.error(`${keys.length} key(s) ${what}:`);
    for (const key of keys.slice(0, 40)) console.error(`  ${describe(key)}`);
    if (keys.length > 40) console.error(`  and ${keys.length - 40} more`);
  };
  say("would leave the catalogue", dropped, (key) => before.get(key).split("\t")[0]);
  say("would stand as something else", remapped, (key) => `${before.get(key).replace(/\t/g, " | ")}  ->  ${after.get(key).replace(/\t/g, " | ")}`);
  const refused = (dropped.length > 0 && !given.includes("--allow-drop")) || (remapped.length > 0 && !given.includes("--allow-remap"));
  if (refused) {
    console.error("Nothing was written. An island that holds such a key would lose the piece or show another: pass --allow-drop or --allow-remap only when that is meant.");
    process.exit(1);
  }
}

// The page shows the packs one after another, and within a pack the pieces of one folder together (a kit's halls, its
// rooms, its rubble), each folder in the order of its keys. The effects come after every set, kind after kind as their
// chips stand, and in a kind by name.
const packOrder = new Map(packs.map((pack, index) => [pack.id, index]));
const byName = (one, other) => one.m.localeCompare(other.m, "en", { numeric: true });
const shownOrder = [
  ...pieces.filter((piece) => !piece.effect).sort((one, other) =>
    packOrder.get(one.p) - packOrder.get(other.p) || (one.c < other.c ? -1 : one.c > other.c ? 1 : 0)),
  ...pieces.filter((piece) => piece.effect).sort((one, other) =>
    EFFECT_KINDS.indexOf(one.g) - EFFECT_KINDS.indexOf(other.g) || byName(one, other)),
];
const page = {
  version: 1,
  source: { steamBuild: catalog.game?.steamBuild ?? null, generatedAt: catalog.generatedAt ?? null },
  thumbBase: THUMB_BASE,
  packs,
  effects: { ...EFFECTS_PACK, count: counts.get(EFFECTS_PACK.id) ?? 0 },
  // The asset stays out of the page's file: the page names a piece by its key alone.
  // A piece of no part of its set says none, and the commonest kind goes unsaid. An effect says its own kind
  // (effects.mjs), which is none of the pieces'.
  pieces: shownOrder.map(({ a, walk, light, effect, nohit, o, ...shown }) => {
    if (effect) return shown;
    const kind = findKind({ record: shown.r ?? PLAIN, category: shown.c, name: shown.m });
    return { ...shown, ...(o ? { o } : {}), ...(kind === PLAIN_KIND ? {} : { g: kind }) };
  }),
};
// Both files or neither: each is written beside its place first, and both are put in place at the end.
const written = [[TSV_PATH, tsv], [JSON_PATH, `${JSON.stringify(page)}\n`]];
for (const [path, text] of written) {
  mkdirSync(dirname(path), { recursive: true });
  writeFileSync(`${path}.new`, text);
}
for (const [path] of written)
  renameSync(`${path}.new`, path);

console.log(`${pieces.length} pieces, in ${packs.length} sets and the effects.`);
for (const pack of packs)
  console.log(`  ${pack.name}: ${pack.count}`);
console.log(`  ${EFFECTS_PACK.name}: ${counts.get(EFFECTS_PACK.id) ?? 0} (${EFFECT_KINDS.map((kind) => `${kind} ${pieces.filter((piece) => piece.effect && piece.g === kind).length}`).join(", ")})`);
console.log(`${pieces.filter((piece) => piece.nohit).length} pieces the game's line cannot hit, found by their boxes.`);
console.log(`${[...leftOut.values()].reduce((sum, count) => sum + count, 0)} props left out:`);
for (const [why, count] of leftOut)
  console.log(`  ${why}: ${count}`);
