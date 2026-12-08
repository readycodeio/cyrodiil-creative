// Builds the list of the locations an island can stand at from the OB:MP asset catalog's bundle (its places.json):
//
//   node tools/locations/build.mjs <path to the catalog's bundle folder> [--allow-drop] [--allow-remap] [--check-pictures]
//
// It writes two files, both committed, so a clone builds without the bundle:
//   src/CyrodiilCreative.Common/Islands/locations.tsv   key, area, the spot's x, y and z in the world's centimetres and
//                                                       the yaw an arrival looks, in degrees, a tab between each: what
//                                                       both halves know of a location (IslandLocations.cs)
//   ui/src/data/locations.json                          what the page shows of each: its name, region, kind and
//                                                       picture (locations.js). Not the catalog's sentence about the
//                                                       still: it says what the picture shows, in a model's words
//
// A location is one of the first eight (FIRST below, each a spot where a door of the game lets a character out), or a
// map marker of Tamriel the catalog has a still of: the spot the game's own fast travel stands a character at. Left
// out: a gate to Oblivion (it stays switched off until the main quest opens it), a marker of no kind, one with no
// still, and one that is the place of one of the first eight already.
//
// A location's key is kept by every island that stands there, so a key never changes meaning. A marker's key is the
// catalog's slug of it. The tool holds itself to that: it reads the locations.tsv that is there before it writes, and
// stops, writing nothing, when a key of it would be gone (--allow-drop lets it) or would stand somewhere else
// (--allow-remap lets it), naming the keys either way.
//
// --check-pictures asks the catalog site for every picture the page's file names, and writes nothing where one does
// not answer.
import { existsSync, mkdirSync, readFileSync, renameSync, writeFileSync } from "node:fs";
import { dirname, join, resolve } from "node:path";
import { fileURLToPath } from "node:url";

const repo = resolve(dirname(fileURLToPath(import.meta.url)), "..", "..");
const TSV_PATH = join(repo, "src", "CyrodiilCreative.Common", "Islands", "locations.tsv");
const JSON_PATH = join(repo, "ui", "src", "data", "locations.json");

// The catalog site, and where it serves a file the bundle names.
const SITE = "https://catalog.obmp.readym.io/";
const MEDIA = "media/";

const TAMRIEL = "0000003C";
const TAMRIEL_AREA = "L_Tamriel";

// The regions the game's map names in large letters. A cell lists smaller ones over them (Weye, Waterfront, a farm's
// own), and the sea's: a place is filed under the first of these over its cell.
const REGIONS = [
  "Blackwood", "The Colovian Highlands", "The Gold Coast", "The Great Forest", "The Heartlands", "The Jerall Mountains",
  "The Nibenay Basin", "The Nibenay Valley", "The Valus Mountains", "The West Weald",
];

// The kinds of place, by the catalog's type of a map marker, in the order the page lists them.
const KINDS = ["settlement", "camp", "tavern", "landmark", "fort ruin", "elven ruin", "cave", "mine", "daedric shrine", "city"];

// The first eight locations, as they were before the map markers came: each a spot where a door of the game lets a
// character out (the door's form id, in the catalog's places.json: a city's gates[].outside, a door's destination).
// Their keys and spots are written here and not read from the bundle: islands stand at them. picture: the catalog's
// entry whose still shows the place. markers: the map markers that are this place, which are no location of their own.
const FIRST = [
  // The hilltop before Kvatch's gate (door 0007214F). Its picture is the hill below, without the gate to Oblivion.
  { k: "kvatch", n: "Kvatch", r: "The Gold Coast", t: "city", spot: [-206963.1, 22739.68, 16374.35], yaw: 86.65, picture: "kvatchmapmarker", markers: ["kvatchmapmarker"] },
  // The headland of Anvil's lighthouse, at the keeper's door (000308E8).
  { k: "anvil-lighthouse", n: "Anvil Lighthouse", r: "The Gold Coast", t: "landmark", spot: [-280792.46, 53750.88, 1281.9], yaw: 220.54, picture: "anvillighthousemapmarker", markers: ["anvillighthousemapmarker"] },
  // Weye, on the shore of Lake Rumare across from the Imperial City, before the Wawnet Inn (00031383).
  { k: "lake-rumare", n: "Lake Rumare", r: "The Heartlands", t: "settlement", spot: [-655.12, -91326.06, 1607.53], yaw: 89.4, picture: "wawnetinnmapmarker", markers: ["wawnetinnmapmarker", "weyemapmarker"] },
  // Weatherleah, a clearing of the Great Forest south of Chorrol, at the farmhouse's door (0002B755).
  { k: "weatherleah", n: "Weatherleah", r: "The Great Forest", t: "settlement", spot: [-107545.7, -74750.16, 13723.2], yaw: 278.11, picture: "weatherleahmapmarker", markers: ["weatherleahmapmarker"] },
  // The snow under Bruma's east gate, in the Jerall Mountains (0000360C).
  { k: "bruma", n: "Bruma", r: "The Jerall Mountains", t: "city", spot: [40054.99, -209588.1, 36608.04], yaw: 355.94, picture: "bruma", markers: [] },
  // Water's Edge, a hamlet in the marsh of Blackwood north of Leyawiin, at a house's door (0004D6A5).
  { k: "waters-edge", n: "Water's Edge", r: "Blackwood", t: "settlement", spot: [116678.65, 161761.09, 149.87], yaw: 338.76, picture: "watersedgemapmarker", markers: ["watersedgemapmarker"] },
  // Shardrock, a farm of the West Weald on the Gold Road, at the farmhouse's door (000315CF).
  { k: "shardrock", n: "Shardrock", r: "The West Weald", t: "settlement", spot: [-155223.43, -14575.24, 9676.15], yaw: 0.71, picture: "shardrockmapmarker", markers: ["shardrockmapmarker"] },
  // The rock in Niben Bay with the strange door on it, where that door lets one out (0008D313). Its marker hangs 68 m
  // over the bay's floor.
  { k: "niben-bay", n: "Niben Bay", r: "The Heartlands", t: "landmark", spot: [127443.5, 48887.22, 915.71], yaw: 173.56, picture: "segatemapmarker", markers: ["segatemapmarker"] },
];

const FLAGS = ["--allow-drop", "--allow-remap", "--check-pictures"];
const given = process.argv.slice(2);
const bundle = given.find((word) => !word.startsWith("--"));
const unknown = given.filter((word) => word.startsWith("--") && !FLAGS.includes(word));
if (!bundle || unknown.length > 0) {
  console.error(`Usage: node tools/locations/build.mjs <path to the catalog's bundle folder> [${FLAGS.join("] [")}]`);
  process.exit(2);
}

const placesPath = join(resolve(bundle), "places.json");
if (!existsSync(placesPath)) {
  console.error(`No places.json in ${resolve(bundle)}: that is not the asset catalog's bundle folder.`);
  process.exit(2);
}

const catalog = JSON.parse(readFileSync(placesPath, "utf8"));
const entries = catalog.places;
if (!Array.isArray(entries))
  throw new Error('places.json holds no list of places under "places".');

const bySlug = new Map(entries.map((entry) => [entry.slug, entry]));
const byForm = new Map(entries.map((entry) => [entry.formId, entry]));

// A key goes to the server and into its store as it is: lower letters, digits and dashes, as the catalog's slugs are.
const KEY = /^[a-z0-9]+(-[a-z0-9]+)*$/;
const LONGEST_KEY = 64;

const pictureOf = (slug) => {
  const poster = bySlug.get(slug)?.poster;
  if (!poster)
    throw new Error(`The catalog has no still of ${slug}.`);
  return MEDIA + poster;
};

// A yaw from 0 up to 360, as the first eight are written.
const yawOf = (degrees) => Math.round((((degrees % 360) + 360) % 360) * 100) / 100 % 360;

const greatRegionOf = (marker) =>
  (byForm.get(marker.location.cell)?.regions ?? []).map((form) => byForm.get(form)?.name).find((name) => REGIONS.includes(name)) ?? null;

const places = FIRST.map(({ k, n, r, t, spot, yaw, picture }) => ({ k, n, r, t, spot, yaw, p: pictureOf(picture) }));
const taken = new Set(FIRST.flatMap((first) => first.markers));
for (const slug of taken) {
  if (bySlug.get(slug)?.kind !== "marker")
    throw new Error(`${slug}, which one of the first eight names as its marker, is no map marker of the bundle.`);
}

// Why a map marker of Tamriel is left out, null for one that is a location.
const findWhyNot = (marker) => {
  if (marker.type === "oblivion gate") return "a gate to Oblivion";
  if (marker.type === "none" || !marker.name) return "a marker of no kind or no name";
  if (!marker.poster) return "no still in the catalog";
  if (taken.has(marker.slug)) return "the place of one of the first eight";
  return null;
};

const leftOut = new Map();
const fromMarkers = [];
for (const marker of entries) {
  if (marker.kind !== "marker" || marker.location?.worldspace !== TAMRIEL) continue;
  const whyNot = findWhyNot(marker);
  if (whyNot) {
    leftOut.set(whyNot, [...(leftOut.get(whyNot) ?? []), marker.name ?? marker.slug]);
    continue;
  }

  if (!KINDS.includes(marker.type))
    throw new Error(`The marker ${marker.slug} is of the kind "${marker.type}", which the page has no name for: add it to KINDS and to texts.js.`);
  const spot = marker.location.ue?.position;
  if (!Array.isArray(spot) || spot.length !== 3 || !spot.every(Number.isFinite) || !Number.isFinite(marker.location.ue.yaw))
    throw new Error(`The marker ${marker.slug} has no spot in the world's centimetres.`);
  fromMarkers.push({
    k: marker.slug, n: marker.name, r: greatRegionOf(marker), t: marker.type, spot, yaw: yawOf(marker.location.ue.yaw),
    p: MEDIA + marker.poster,
  });
}

// A place whose cell lies under none of the great regions (a rock off the coast) is filed with the nearest that has one.
const filed = fromMarkers.filter((place) => place.r);
for (const place of fromMarkers) {
  if (place.r) continue;
  const far = (other) => Math.hypot(other.spot[0] - place.spot[0], other.spot[1] - place.spot[1]);
  place.r = filed.reduce((nearest, other) => (far(other) < far(nearest) ? other : nearest)).r;
}

fromMarkers.sort((one, other) => (one.k < other.k ? -1 : one.k > other.k ? 1 : 0));
places.push(...fromMarkers);

const seen = new Set();
for (const place of places) {
  if (!KEY.test(place.k) || place.k.length > LONGEST_KEY)
    throw new Error(`The key ${place.k} is not one the list can hold.`);
  if (seen.has(place.k))
    throw new Error(`Two locations share the key ${place.k}.`);
  seen.add(place.k);
}

const tsv = places.map((place) => `${place.k}\t${TAMRIEL_AREA}\t${place.spot.join("\t")}\t${place.yaw}\n`).join("");

// A key is forever: where the list that is there says a key stands, the new one says too, unless a flag lets it differ.
const meaningOf = (text) => new Map(text.split("\n").filter(Boolean).map((line) => [line.split("\t")[0], line]));
if (existsSync(TSV_PATH)) {
  const before = meaningOf(readFileSync(TSV_PATH, "utf8"));
  const after = meaningOf(tsv);
  const dropped = [...before.keys()].filter((key) => !after.has(key));
  const remapped = [...before.keys()].filter((key) => after.has(key) && after.get(key) !== before.get(key));
  const say = (what, keys, describe) => {
    if (keys.length === 0) return;
    console.error(`${keys.length} key(s) ${what}:`);
    for (const key of keys.slice(0, 40)) console.error(`  ${describe(key)}`);
    if (keys.length > 40) console.error(`  and ${keys.length - 40} more`);
  };
  say("would leave the list", dropped, (key) => key);
  say("would stand somewhere else", remapped, (key) => `${before.get(key).replace(/\t/g, " | ")}  ->  ${after.get(key).replace(/\t/g, " | ")}`);
  const refused = (dropped.length > 0 && !given.includes("--allow-drop")) || (remapped.length > 0 && !given.includes("--allow-remap"));
  if (refused) {
    console.error("Nothing was written. An island that stands at such a key would be back on its slab, or its pieces would stand on other ground: pass --allow-drop or --allow-remap only when that is meant.");
    process.exit(1);
  }
}

// The game's own map of Cyrodiil, which the page shows on the tile that opens every place.
const map = entries.find((entry) => entry.kind === "worldspace" && entry.formId === TAMRIEL)?.map?.image;
if (!map)
  throw new Error("The bundle names no map of Tamriel.");

const page = {
  version: 1,
  source: { steamBuild: catalog.game?.steamBuild ?? null, generatedAt: catalog.generatedAt ?? null },
  site: SITE,
  map: MEDIA + map,
  regions: REGIONS.filter((region) => places.some((place) => place.r === region)),
  kinds: KINDS.filter((kind) => places.some((place) => place.t === kind)),
  // The spot stays out of the page's file: the page names a location by its key alone.
  places: places.map(({ spot, yaw, ...shown }) => shown),
};

if (given.includes("--check-pictures")) {
  const missing = [];
  const paths = [page.map, ...page.places.map((place) => place.p)];
  for (let index = 0; index < paths.length; index += 16) {
    await Promise.all(paths.slice(index, index + 16).map(async (path) => {
      const answer = await fetch(new URL(path, SITE), { method: "HEAD" }).catch(() => null);
      if (!answer?.ok || !(answer.headers.get("content-type") ?? "").startsWith("image/"))
        missing.push(`${path} (${answer?.status ?? "no answer"})`);
    }));
  }
  if (missing.length > 0) {
    console.error(`${missing.length} of ${paths.length} picture(s) do not answer on ${SITE}:`);
    for (const each of missing) console.error(`  ${each}`);
    console.error("Nothing was written. The site serves a bundle's pictures once that bundle is deployed to it.");
    process.exit(1);
  }
  console.log(`${paths.length} pictures answer on ${SITE}.`);
}

// Both files or neither: each is written beside its place first, and both are put in place at the end.
const written = [[TSV_PATH, tsv], [JSON_PATH, `${JSON.stringify(page)}\n`]];
for (const [path, text] of written) {
  mkdirSync(dirname(path), { recursive: true });
  writeFileSync(`${path}.new`, text);
}
for (const [path] of written)
  renameSync(`${path}.new`, path);

console.log(`${places.length} locations: the first ${FIRST.length} and ${fromMarkers.length} map markers.`);
for (const kind of page.kinds)
  console.log(`  ${kind}: ${places.filter((place) => place.t === kind).length}`);
for (const region of page.regions)
  console.log(`  ${region}: ${places.filter((place) => place.r === region).length}`);
console.log(`${[...leftOut.values()].reduce((sum, names) => sum + names.length, 0)} map markers of Tamriel left out:`);
for (const [why, names] of leftOut)
  console.log(`  ${why}: ${names.length}${names.length <= 12 ? ` (${names.join(", ")})` : ""}`);
