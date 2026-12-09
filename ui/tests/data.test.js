// @vitest-environment node
import { readFileSync } from "node:fs";
import { transformWithEsbuild } from "vite";
import { describe, expect, it } from "vitest";
import * as access from "../src/access.js";
import * as backups from "../src/backups.js";
import * as groups from "../src/groups.js";
import * as guides from "../src/guides.js";
import { SLOTS, STARTER_BAR, findSlotFor, loadBar, saveBar, withSlot } from "../src/bar.js";
import { columnsThatFit, rowsInView } from "../src/grid.js";
import { GROUNDS } from "../src/grounds.js";
import * as locations from "../src/locations.js";
import * as photo from "../src/photo.js";
import { LOOKS } from "../src/dev/pretend.js";
import { MOST_FAVOURITES, formatSize, prepare, readableName, search } from "../src/pieces.js";
import { TEXTS } from "../src/texts.js";
import * as visits from "../src/visits.js";

const catalogue = JSON.parse(readFileSync(new URL("../src/data/catalogue.json", import.meta.url), "utf8"));
const tsv = readFileSync(new URL("../../src/CyrodiilCreative.Common/Pieces/pieces.tsv", import.meta.url), "utf8");
const refusals = readFileSync(new URL("../../src/CyrodiilCreative.Common/Building/BuildRefusal.cs", import.meta.url), "utf8");
const notices = readFileSync(new URL("../../src/CyrodiilCreative.Client/Building/BuildNotice.cs", import.meta.url), "utf8");
const weathers = readFileSync(new URL("../../src/CyrodiilCreative.Server/Islands/IslandWeathers.cs", import.meta.url), "utf8");
const grounds = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/IslandGrounds.cs", import.meta.url), "utf8");
const locationsTsv = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/locations.tsv", import.meta.url), "utf8");
const pieceLists = readFileSync(new URL("../../src/CyrodiilCreative.Common/Pieces/PieceLists.cs", import.meta.url), "utf8");
const backupWire = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/BackupWire.cs", import.meta.url), "utf8");
const groupWire = readFileSync(new URL("../../src/CyrodiilCreative.Common/Pieces/GroupWire.cs", import.meta.url), "utf8");
const pieceWire = readFileSync(new URL("../../src/CyrodiilCreative.Common/Pieces/PieceWire.cs", import.meta.url), "utf8");
const accessWire = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/AccessWire.cs", import.meta.url), "utf8");
const visitWire = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/VisitWire.cs", import.meta.url), "utf8");
const worldRefs = readFileSync(new URL("../../src/CyrodiilCreative.Common/Building/WorldRefs.cs", import.meta.url), "utf8");
const guideNames = readFileSync(new URL("../../src/CyrodiilCreative.Common/Players/Guides.cs", import.meta.url), "utf8");
const photoLooks = readFileSync(new URL("../../src/CyrodiilCreative.Common/Players/PhotoLooks.cs", import.meta.url), "utf8");
const photoShot = readFileSync(new URL("../../src/CyrodiilCreative.Common/Players/PhotoShot.cs", import.meta.url), "utf8");

function fakeStorage(initial = {}) {
  const kept = new Map(Object.entries(initial));
  return { getItem: (key) => kept.get(key) ?? null, setItem: (key, value) => kept.set(key, value) };
}

describe("the page's words", () => {
  // A key written twice in one object is the last one's alone: a word the page shows would become an object.
  // The bundler's parser warns of it.
  it("name each thing once in each object of texts.js", async () => {
    const source = readFileSync(new URL("../src/texts.js", import.meta.url), "utf8");

    const { warnings } = await transformWithEsbuild(source, "texts.js");

    expect(warnings.map((warning) => warning.text)).toEqual([]);
  });

  it("give the HUD's labels as words", () => {
    for (const label of ["building", "flying", "walking", "arriving", "visiting", "island", "emptyHand", "moving"]) expect(typeof TEXTS[label]).toBe("string");
  });

  // A rem is 11.4 px at 1366x768, a laptop's screen: a word under 0.875rem reads under 10 px there.
  it("stand no smaller than 0.875rem", () => {
    const style = readFileSync(new URL("../src/style.css", import.meta.url), "utf8");
    const sizes = [...style.matchAll(/font-size: *([0-9.]+)rem/g)].map((match) => Number(match[1]));

    expect(sizes.length).toBeGreaterThan(50);
    expect(sizes.filter((size) => size < 0.875)).toEqual([]);
  });
});

describe("the catalogue's two files", () => {
  it("name the same pieces", () => {
    const keys = tsv.split("\n").filter(Boolean).map((line) => line.split("\t")[0]);

    expect(catalogue.pieces.map((piece) => piece.k).sort()).toEqual([...keys].sort());
  });

  it("show the packs one after another in the page's file", () => {
    const order = catalogue.packs.map((pack) => pack.id);
    const seen = catalogue.pieces.map((piece) => order.indexOf(piece.p));

    expect(seen).toEqual([...seen].sort((one, other) => one - other));
  });

  it("give every piece a pack that exists, and every pack its count", () => {
    const ids = new Set(catalogue.packs.map((pack) => pack.id));

    expect(catalogue.pieces.every((piece) => ids.has(piece.p))).toBe(true);
    for (const pack of catalogue.packs)
      expect(catalogue.pieces.filter((piece) => piece.p === pack.id)).toHaveLength(pack.count);
  });

  it("hold the game's effects as pieces of their own, each with a picture from the catalog's site", () => {
    const effects = catalogue.pieces.filter((piece) => piece.r === "FX");
    expect(effects.length).toBeGreaterThan(100);
    for (const piece of effects) {
      expect(piece.k.startsWith("fx.")).toBe(true);
      expect(piece.p).toBe("effects");
      expect(piece.t).toMatch(/^\/media\/effects\/.+\.webp$/);
      expect(new URL(piece.t, catalogue.thumbBase).href.startsWith("https://catalog.obmp.readym.io/media/effects/")).toBe(true);
    }
    const lines = tsv.split("\n").filter((line) => line.startsWith("fx."));
    expect(lines.length).toBe(effects.length);
    for (const line of lines) expect(line.split("\t").slice(2)).toEqual(["walk", "effect"]);
  });

  it("hold every piece of the starter bar", () => {
    const keys = new Set(catalogue.pieces.map((piece) => piece.k));

    expect(STARTER_BAR).toHaveLength(SLOTS);
    expect(STARTER_BAR.filter((key) => !keys.has(key))).toEqual([]);
  });
});

describe("the page beside the server", () => {
  // A guide the page names and the server does not know would never be kept, and would show at every join.
  it("names the guides as the server knows them", () => {
    const names = [...guideNames.matchAll(/public const string \w+ = "(\w+)";/g)].map((match) => match[1]);

    expect(Object.values(guides.GUIDES)).toEqual(names);
  });

  it("has a line for every reason the game sends", () => {
    const codes = [
      ...refusals.matchAll(/^\s+(\w+) = [1-9]\d*,$/gm),
      ...notices.matchAll(/public const string \w+ = "(\w+)";/g),
      ...accessWire.matchAll(/^\s+(\w+) = [1-9]\d*,$/gm),
    ].map((match) => match[1]);

    expect(codes).toEqual(expect.arrayContaining(["NotOnIsland", "SentHome", "MadePrivate", "MadeInvited"]));
    expect(codes.filter((code) => !TEXTS.toasts[code])).toEqual([]);
  });

  // A mode the page offers and the server does not know would be refused at every pick, and a bar it offers past the
  // most would be lost with no word but a toast.
  it("offers the modes of access the server knows and as many bars", () => {
    const keys = [...accessWire.matchAll(/public const string \w+ = "(\w+)";/g)].map((match) => match[1]);

    expect(access.MODES).toEqual(keys);
    expect(access.MOST_BARS).toBe(Number(/MostBars = (\d+);/.exec(accessWire)?.[1]));
    expect(Object.keys(TEXTS.access.modes)).toEqual(keys);
  });

  // A visit the page offers to a full island, a co-builder it offers past the most, or a pick it lets a co-builder
  // make, would be refused with no word but a toast.
  it("counts as many on an island, co-builders and pieces a co-builder picks as the server, and as long an invitation", () => {
    const number = (name) => Number(new RegExp(`const int ${name} = ([0-9]+);`).exec(visitWire)?.[1]);

    expect(visits.MOST_ON_ISLAND).toBe(number("MostOnIsland"));
    expect(visits.MOST_CO_BUILDERS).toBe(number("MostCoBuilders"));
    expect(visits.MOST_PICKED_BY_CO_BUILDER).toBe(number("MostPickedByCoBuilder"));
    expect(visits.INVITATION_LINE_SECONDS).toBe(number("InvitationLineSeconds"));
  });

  // The page refuses a star past them itself, so it holds as many as the server keeps.
  it("counts the most favourites as the server does", () => {
    expect(MOST_FAVOURITES).toBe(Number(/MostFavourites = (\d+);/.exec(pieceLists)?.[1]));
  });

  // A note the page lets through and the server refuses would be lost with no word but a toast.
  it("has as many backup slots and as long a note as the server", () => {
    expect(backups.SLOTS).toBe(Number(/Slots = (\d+);/.exec(backupWire)?.[1]));
    expect(backups.LONGEST_NOTE).toBe(Number(/LongestNote = (\d+);/.exec(backupWire)?.[1]));
  });

  // A save the page offers and the server refuses would be lost with no word but a toast.
  it("holds a group to as few and as many pieces, as many groups and as long a name as the server", () => {
    expect(groupWire).toMatch(/MostPieces = PieceWire\.MostPerMessage;/);
    expect(groups.MOST_PIECES).toBe(Number(/MostPerMessage = (\d+);/.exec(pieceWire)?.[1]));
    expect(groups.LEAST_PIECES).toBe(Number(/LeastPieces = (\d+);/.exec(groupWire)?.[1]));
    expect(groups.MOST_GROUPS).toBe(Number(/MostGroups = (\d+);/.exec(groupWire)?.[1]));
    expect(groups.LONGEST_NAME).toBe(Number(/LongestName = (\d+);/.exec(groupWire)?.[1]));
  });

  // A limit written into a line as a number tells the player wrong once the server's changes.
  it("writes the limits in its lines as the server keeps them", () => {
    const most = (source, name) => Number(new RegExp(`const int ${name} = ([0-9_]+);`).exec(source)?.[1].replaceAll("_", ""));

    expect(TEXTS.toasts.GroupsFull).toContain(`(${most(groupWire, "MostGroups")})`);
    expect(TEXTS.toasts.CoBuildersFull).toContain(`(${most(visitWire, "MostCoBuilders")})`);
    expect(TEXTS.toasts.ClearedFull).toContain(`(${most(worldRefs, "MostCleared").toLocaleString("en")})`);
    expect(TEXTS.groups.empty).toContain(`Pick ${most(groupWire, "LeastPieces")} to ${most(pieceWire, "MostPerMessage")} pieces`);
  });

  // By the server's keys, the game's own first: one the server does not know would be refused at every pick.
  it("offers the grounds the server knows and no other, each with a name and a colour", () => {
    const keys = [...grounds.matchAll(/^\s+(?:Of|new)\("(\w+)"/gm)].map((match) => match[1]);
    expect(keys.length).toBeGreaterThan(5);
    expect(GROUNDS.map((each) => each.key)).toEqual(["", ...keys]);
    for (const each of GROUNDS) {
      expect(TEXTS.islandSettings.grounds[each.key]).toBeTruthy();
      expect(each.colour).toMatch(/^#[0-9a-f]{6}$/);
    }
  });

  // By the server's keys, the list built into the server and the game (locations.tsv), which tools/locations/build.mjs
  // writes together with the page's: a key the server does not know would be refused at every move, and one the page
  // does not list could never be picked.
  it("offers the locations the server knows and no other, each with a name, a region, a kind, a line and a picture's address", () => {
    const keys = locationsTsv.split("\n").filter(Boolean).map((line) => line.split("\t")[0]);
    expect(keys.length).toBeGreaterThan(300);
    expect(locations.PLACES.map((each) => each.key)).toEqual(keys);
    expect(keys[0]).toBe("kvatch");
    for (const each of locations.PLACES) {
      expect(each.key).toMatch(/^[a-z0-9]+(-[a-z0-9]+)*$/);
      expect(each.name).toBeTruthy();
      expect(each.line).toBeTruthy();
      expect(locations.REGIONS).toContain(each.region);
      expect(locations.KINDS).toContain(each.kind);
      expect(each.picture).toMatch(/^media[/]places[/]stills[/][a-z0-9-]+[.]webp$/);
    }
    // A card is told from another by its name
    expect(new Set(locations.PLACES.map((each) => each.name)).size).toBe(locations.PLACES.length);
    for (const kind of locations.KINDS) {
      expect(TEXTS.locations.kinds[kind].one).toBeTruthy();
      expect(TEXTS.locations.kinds[kind].many).toBeTruthy();
    }
  });

  // The first screen: from scratch, Kvatch, six places and then the tile that opens every place. Each of its places
  // has words of our own, and so have the first eight locations there were.
  it("puts from scratch first and Kvatch second on the first screen, each of its places with its words", () => {
    const keys = locations.PLACES.map((each) => each.key);
    expect(locations.FIRST).toHaveLength(8);
    expect(locations.FIRST.slice(0, 2)).toEqual(["", "kvatch"]);
    expect(new Set(locations.FIRST).size).toBe(8);
    for (const key of locations.FIRST) {
      if (key) expect(keys).toContain(key);
      const words = locations.wordsOf(key);
      for (const part of ["name", "region", "line", "ground", "around"]) expect(words[part]).toBeTruthy();
      expect(TEXTS.locations.places[key].line).toBe(words.line);
    }
    for (const key of ["anvil-lighthouse", "bruma", "niben-bay"]) expect(TEXTS.locations.places[key].ground).toBeTruthy();
    // Words written for a place the list does not hold would never show
    for (const key of Object.keys(TEXTS.locations.places)) expect(["", ...keys]).toContain(key);
    expect(locations.FIRST).not.toContain("anvil-lighthouse");
    expect(locations.FIRST).not.toContain("niben-bay");
  });

  it("says a location's words and its picture's address on the catalog site, and from scratch's for a key it does not know", () => {
    const site = "https://catalog.obmp.readym.io/thumbs/";
    // Kvatch by the still of the hill below it, without the gate to Oblivion
    expect(locations.pictureOf("kvatch", site)).toBe("https://catalog.obmp.readym.io/media/places/stills/kvatchmapmarker-1a82a6226a.webp");
    expect(locations.pictureOf(locations.MORE, site)).toBe("https://catalog.obmp.readym.io/media/places/maps/cyrodiil-resized-b528e77f04.webp");
    expect(locations.pictureOf("", site)).toBe("");
    expect(locations.pictureOf("atlantis", site)).toBe("");
    expect(locations.pictureOf("kvatch", "")).toBe("");
    expect(locations.wordsOf("atlantis")).toBe(TEXTS.locations.places[""]);
    expect(locations.shortName("")).toBe("From scratch");
    expect(locations.shortName("bruma")).toBe("Bruma");
    expect(locations.wordsOf("bruma").region).toBe("The Jerall Mountains");
    // A place with no words of our own says what it is and where, and not the catalog's words about its still
    const mine = locations.wordsOf("abandonedminemapmarker");
    expect(mine).toMatchObject({ name: "Abandoned Mine", region: "The Nibenay Basin", kind: "mine", line: "A mine in the Nibenay Basin." });
    expect(locations.wordsOf("shardrock").line).toBe(TEXTS.locations.places.shardrock.line);
    expect(mine.ground).toBeUndefined();
    expect(locations.wordsOf(locations.MORE)).toEqual({
      name: TEXTS.locations.more.name,
      region: TEXTS.locations.more.count(locations.PLACES.length),
      line: TEXTS.locations.more.line,
    });
  });

  it("offers the weathers the server knows and no other", () => {
    const keys = [...weathers.matchAll(/^\s+\["(\w+)"\] = 0x[0-9A-F]+,$/gm)].map((match) => match[1]);

    expect(keys.length).toBeGreaterThan(5);
    expect(TEXTS.islandSettings.weathers.map((each) => each.key)).toEqual(["", ...keys]);
  });
});

describe("the photo mode's looks", () => {
  // The looks as the game's source defines them: a key, and what it sets. Vignette and grain are tenths there.
  const defined = [...photoLooks.matchAll(/^\s+new\("(\w+)"\)(?: \{ (.*) \})?,$/gm)].map(([, key, parts = ""]) => {
    const number = (name, otherwise) => Number(new RegExp(`${name} = ([0-9.]+)`).exec(parts)?.[1] ?? otherwise);
    const tint = /Tint = new Vector3\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)/.exec(parts);
    return {
      key,
      saturation: number("Saturation", 1),
      contrast: number("Contrast", 1),
      tint: tint ? tint.slice(1).map(Number) : [1, 1, 1],
      vignette: number("Vignette", 0) / 10,
      grain: number("Grain", 0) / 10,
      focus: Number(/FocusAt\(([0-9.]+)f\)/.exec(parts)?.[1] ?? 0),
    };
  });

  // A look the page has no name for would show its key, and a row it does not know would light nothing.
  it("have a name each on the page, and the rows the game names", () => {
    expect(defined.length).toBeGreaterThan(8);
    expect(Object.keys(TEXTS.photo.looks)).toEqual(defined.map((look) => look.key));

    const rows = /enum PhotoRow\s*\{([^}]*)\}/.exec(photoShot)[1].match(/\w+/g).map((row) => row.toLowerCase());
    expect(rows).toEqual(["look", ...photo.SETTINGS]);
    expect(Object.keys(TEXTS.photo.settings)).toEqual(photo.SETTINGS);
  });

  // The pictures of the page's scenarios show the looks the game has, not ones of the stand-in's own.
  it("are the stand-in's looks, number for number", () => {
    expect(LOOKS).toEqual(defined);
  });

  it("leave a picture as it is with nothing set, and take the colour out of one with no saturation", () => {
    expect(photo.lookMatrix({})).toBe("1 0 0 0 0 0 1 0 0 0 0 0 1 0 0 0 0 0 1 0");

    const grey = photo.lookMatrix({ saturation: 0 }).split(" ").map(Number);
    expect(grey.slice(0, 5)).toEqual([0.2126, 0.7152, 0.0722, 0, 0]);
    expect(grey.slice(5, 10)).toEqual(grey.slice(0, 5));
    expect(grey.slice(10, 15)).toEqual(grey.slice(0, 5));
  });

  it("tint a picture after its colour went, and set its contrast round the middle grey", () => {
    const sepia = photo.lookMatrix({ saturation: 0, tint: [1.2, 1, 0.8] }).split(" ").map(Number);
    // Red is the grey and a fifth more, blue a fifth less: brown where the picture was grey
    expect(sepia[0]).toBeCloseTo(0.2126 * 1.2, 3);
    expect(sepia[10]).toBeCloseTo(0.2126 * 0.8, 3);

    const hard = photo.lookMatrix({ contrast: 1.5 }).split(" ").map(Number);
    expect([hard[0], hard[4]]).toEqual([1.5, -0.25]);
    // The middle grey stays where it was
    expect(hard[0] * 0.5 + hard[4]).toBe(0.5);
    expect(hard.slice(15)).toEqual([0, 0, 0, 1, 0]);
  });

  it("say a setting in words: left to the game, a share, metres, an f-number", () => {
    const state = { vignette: 0.4, grain: 0, focus: 300, aperture: 1.4, focusAt: 0.4, apertureAt: 0.1 };

    expect(photo.SETTINGS.map((key) => photo.settingText(key, state))).toEqual(["40%", TEXTS.photo.gamesOwn, "3 m", "f/1.4"]);
    expect(photo.SETTINGS.map((key) => photo.settingShare(key, state))).toEqual([0.4, 0, 0.4, 0.1]);
    expect(photo.settingText("focus", { ...state, focus: 0 })).toBe(TEXTS.photo.off);
    expect(photo.settingText("focus", { ...state, focus: 75 })).toBe("0.75 m");
    expect(photo.settingText("vignette", { ...state, vignette: 0.7 })).toBe("70%");
    expect(photo.settingShare("grain", {})).toBe(0);
  });
});

describe("the island's locations", () => {
  it("ask before a move only where pieces or people go along", () => {
    expect(locations.asksFirst(0, 0)).toBe(false);
    expect(locations.asksFirst(1, 0)).toBe(true);
    expect(locations.asksFirst(0, 2)).toBe(true);
  });

  it("show a place under its own tile of the first screen, or under the ninth", () => {
    expect(locations.tileOf("")).toBe("");
    expect(locations.tileOf("kvatch")).toBe("kvatch");
    expect(locations.tileOf("bruma")).toBe(locations.MORE);
    expect(locations.tileOf("fortsutchmapmarker")).toBe(locations.MORE);
    expect(locations.tileOf(locations.MORE)).toBe(locations.MORE);
    // A key the page does not know is from scratch's
    expect(locations.tileOf("atlantis")).toBe("");
  });

  it("list every place by name, narrowed to a region, a kind and the words typed", () => {
    const every = locations.searchPlaces();
    expect(every).toHaveLength(locations.PLACES.length);
    expect(every.map((place) => place.name)).toEqual(every.map((place) => place.name).sort((one, other) => one.localeCompare(other, "en")));
    expect(every.map((place) => place.key)).toContain("kvatch");

    const coast = locations.searchPlaces("", "The Gold Coast");
    expect(coast.length).toBeGreaterThan(10);
    expect(coast.every((place) => place.region === "The Gold Coast")).toBe(true);
    const camps = locations.searchPlaces("", "The Gold Coast", "camp");
    expect(camps.length).toBeGreaterThan(0);
    expect(camps.length).toBeLessThan(coast.length);
    expect(camps.map((place) => place.key)).toContain("varuscampmapmarker");

    // Each word typed, in any case and order, in the name, the region or the kind as the page says it
    expect(locations.searchPlaces("  SUTCH fort ").map((place) => place.key)).toEqual(["fortsutchmapmarker"]);
    expect(locations.searchPlaces("ayleid").every((place) => place.kind === "elven ruin")).toBe(true);
    expect(locations.searchPlaces("ayleid").length).toBeGreaterThan(40);
    expect(locations.searchPlaces("jerall cave").every((place) => place.region === "The Jerall Mountains")).toBe(true);
    expect(locations.searchPlaces("sutch", "Blackwood")).toEqual([]);
    expect(locations.searchPlaces("no such place")).toEqual([]);
  });

  it("move the pick with the arrows in rows of three, or of four among all the places, and not past an edge", () => {
    const count = locations.FIRST.length + 1;
    expect(locations.stepFrom(1, "ArrowDown", 10, locations.ALL_COLUMNS)).toBe(5);
    expect(locations.stepFrom(3, "ArrowRight", 10, locations.ALL_COLUMNS)).toBe(3);
    expect(locations.stepFrom(4, "ArrowLeft", 10, locations.ALL_COLUMNS)).toBe(4);
    expect(locations.stepFrom(6, "ArrowDown", 10, locations.ALL_COLUMNS)).toBe(6);
    expect(locations.stepFrom(8, "ArrowRight", 10, locations.ALL_COLUMNS)).toBe(9);
    expect(locations.COLUMNS).toBe(3);
    expect(locations.stepFrom(0, "ArrowRight", count)).toBe(1);
    expect(locations.stepFrom(0, "ArrowLeft", count)).toBe(0);
    expect(locations.stepFrom(2, "ArrowRight", count)).toBe(2);
    expect(locations.stepFrom(3, "ArrowLeft", count)).toBe(3);
    expect(locations.stepFrom(1, "ArrowDown", count)).toBe(4);
    expect(locations.stepFrom(4, "ArrowUp", count)).toBe(1);
    expect(locations.stepFrom(1, "ArrowUp", count)).toBe(1);
    expect(locations.stepFrom(count - 1, "ArrowDown", count)).toBe(count - 1);
    expect(locations.stepFrom(4, "Enter", count)).toBe(4);
  });
});

describe("a backup in words", () => {
  it.each([
    [0, "Just now"],
    [59, "Just now"],
    [60, "1 minute ago"],
    [59 * 60, "59 minutes ago"],
    [3_600, "1 hour ago"],
    [23 * 3_600, "23 hours ago"],
    [24 * 3_600, "Yesterday"],
    [2 * 24 * 3_600 + 60, "2 days ago"],
  ])("saved %i seconds ago reads as %s", (seconds, words) => {
    expect(backups.ago(seconds)).toBe(words);
  });

  it("offers a note of the island now, which never runs past the longest", () => {
    expect(backups.defaultNote(1420, "clear")).toBe("1,420 pieces, Clear");
    expect(backups.defaultNote(1, "")).toBe("1 piece, Changing weather");
    expect(backups.defaultNote(2000, "thunderstorm").length).toBeLessThanOrEqual(backups.LONGEST_NOTE);
  });

  it("says how a slot differs from the island now: by its count, else by its changes, else by its weather", () => {
    const slot = { pieces: 940, weather: "clear", changes: 612 };

    expect(backups.difference(slot, 1420, "clear")).toBe("480 pieces fewer than now");
    expect(backups.difference(slot, 939, "clear")).toBe("1 piece more than now");
    expect(backups.difference({ ...slot, changes: 3 }, 940, "clear")).toBe("3 pieces differ from now");
    expect(backups.difference({ ...slot, changes: 0 }, 940, "clear")).toBe(TEXTS.backups.same);
    expect(backups.difference({ ...slot, changes: 0 }, 940, "fog")).toBe(TEXTS.backups.samePieces);
  });
});

describe("who may come, in words", () => {
  it("asks first before a mode that would send someone home, and not before Public or with nobody there", () => {
    const people = [{ id: 4, name: "Martin" }];

    expect(access.asksFirst("private", "public", people)).toBe(true);
    expect(access.asksFirst("invited", "public", people)).toBe(true);
    expect(access.asksFirst("public", "private", people)).toBe(false);
    expect(access.asksFirst("private", "private", people)).toBe(false);
    expect(access.asksFirst("private", "public", [])).toBe(false);
  });

  it("names a player the server has no nickname for, and the owner who sent one home", () => {
    expect(access.nameOf("")).toBe(TEXTS.access.someone);
    expect(access.nameOf("Martin")).toBe("Martin");
    expect(TEXTS.toasts.SentHome("Valen")).toBe("Valen sent you home.");
    expect(TEXTS.toasts.MadePrivate("")).toBe("The island's owner made their island private, so you are home.");
    expect(TEXTS.access.modeQuestion.private(1)).toBe("1 person is on your island. Making it private sends them home.");
    expect(TEXTS.access.modeQuestion.private(3)).toBe("3 people are on your island. Making it private sends them home.");
  });

  // The line stands on one line over the game: a long name is cut with an ellipsis, as a row of the access card cuts it.
  it("cuts a long name of the owner who sent one home to 24 letters with an ellipsis, never between a letter's halves", () => {
    expect(TEXTS.toasts.SentHome("A".repeat(24))).toBe(`${"A".repeat(24)} sent you home.`);
    expect(TEXTS.toasts.SentHome("A".repeat(32))).toBe(`${"A".repeat(23)}… sent you home.`);
    expect(TEXTS.toasts.MadeInvited("Jauffre of Cloud Ruler Grandmaster")).toBe("Jauffre of Cloud Ruler… made their island by invitation, so you are home.");
    expect(TEXTS.toasts.MadePrivate(`${"B".repeat(22)}😀😀😀`)).toBe(`${"B".repeat(22)}😀… made their island private, so you are home.`);
  });
});

describe("a saved group in words", () => {
  const group = (name) => ({ id: 1, name, cover: "", pieces: 2, size: [0, 0, 0] });

  it("offers the next number no group has as a new one's name", () => {
    expect(groups.defaultName([])).toBe("Group 1");
    expect(groups.defaultName([group("Gate"), group("Group 3")])).toBe("Group 4");
    expect(groups.defaultName([group("Group 2"), group("Group 3")])).toBe("Group 4");
  });

  it("says why what is picked is no group: too few, too many, groups not here yet, or full", () => {
    const ready = { ready: true, groups: [] };

    expect(groups.whyNotSave(2, ready)).toBe("");
    expect(groups.whyNotSave(250, ready)).toBe("");
    expect(groups.whyNotSave(1, ready)).toBe("Pick 2 to 250 pieces");
    expect(groups.whyNotSave(312, ready)).toBe("312 picked, a group holds 250");
    expect(groups.whyNotSave(14, { ready: false, groups: [] })).toBe(TEXTS.precise.groupsUnread);
    expect(groups.whyNotSave(14, { ready: true, groups: Array.from({ length: 50 }, () => group("A")) })).toBe(TEXTS.precise.groupsFull(50));
  });

  it("finds a group by every word of its name, in any case", () => {
    const list = [group("Gatehouse bay"), group("Street lamp"), group("Gate tower")];

    expect(groups.searchGroups(list, "GATE").map((each) => each.name)).toEqual(["Gatehouse bay", "Gate tower"]);
    expect(groups.searchGroups(list, "gate tow").map((each) => each.name)).toEqual(["Gate tower"]);
    expect(groups.searchGroups(list, "")).toHaveLength(3);
  });
});

describe("a piece's name and size", () => {
  it.each([
    ["StoneWallBend01LR", "Stone Wall Bend 01 LR"],
    ["ARColumn01", "AR Column 01"],
    ["2WayFence", "2 Way Fence"],
    ["IronOutdoorLampPostYellow256", "Iron Outdoor Lamp Post Yellow 256"],
  ])("%s reads as %s", (key, name) => {
    expect(readableName(key)).toBe(name);
  });

  it("is in metres, finer for what is under a metre", () => {
    expect(formatSize([183, 50, 178])).toBe("1.8 x 0.50 x 1.8 m");
  });
});

describe("search", () => {
  const prepared = prepare(catalogue.pieces);

  it("takes every word, in any case, from the key, the description and the keywords", () => {
    const found = search(prepared, "", "BRAZIER metal");

    expect(found.length).toBeGreaterThan(0);
    expect(found.every((piece) => piece.text.includes("brazier") && piece.text.includes("metal"))).toBe(true);
  });

  it("stays within a pack", () => {
    expect(search(prepared, "ships", "").every((piece) => piece.p === "ships")).toBe(true);
    expect(search(prepared, "", "")).toHaveLength(prepared.length);
  });
});

describe("the bar", () => {
  it("starts as the starter bar and comes back as it was left", () => {
    const storage = fakeStorage();
    expect(loadBar(storage)).toEqual(STARTER_BAR);

    saveBar(withSlot(STARTER_BAR, 3, "Chair01"), storage);

    expect(loadBar(storage)[3]).toBe("Chair01");
  });

  it("is the starter bar when what was kept cannot be read", () => {
    expect(loadBar(fakeStorage({ "creative.bar.v1": "{not json" }))).toEqual(STARTER_BAR);
    expect(loadBar(null)).toEqual(STARTER_BAR);
  });

  it("always has nine slots", () => {
    expect(loadBar(fakeStorage({ "creative.bar.v1": JSON.stringify(["A", 5, null]) }))).toEqual(["A", "", "", "", "", "", "", "", ""]);
  });

  it("puts a piece in the picked slot, else the first empty one, else the first", () => {
    expect(findSlotFor(STARTER_BAR, 4)).toBe(4);
    expect(findSlotFor(withSlot(STARTER_BAR, 6, ""), -1)).toBe(6);
    expect(findSlotFor(STARTER_BAR, -1)).toBe(0);
  });
});

describe("the catalogue's chips", () => {
  const pieces = prepare([
    { k: "StoneWall01", p: "castle", c: "architecture/castle", d: "", w: "", s: [400, 30, 300], z: 0, t: "", n: 1, u: 3 },
    { k: "Chair01", p: "furniture", c: "furniture", d: "", w: "", s: [45, 45, 90], z: 0, t: "", n: 1, r: "FURN", u: 900 },
    { k: "CandleFat01", p: "lights", c: "lights", d: "", w: "", s: [8, 8, 20], z: 0, t: "", n: 1, r: "LIGH" },
    { k: "fire.campfire", m: "Campfire Flames", p: "lights", c: "fire", d: "", w: "fire", s: [0, 0, 0], z: 0, t: "", n: 0, r: "FIRE" },
    { k: "TreeOak", p: "nature", c: "trees", d: "", w: "", s: [600, 600, 1400], z: 0, t: "", n: 1, r: "TREE", u: 40 },
  ]);
  const keys = (found) => found.map((piece) => piece.k);

  it("narrow the pieces to a kind and to a size", () => {
    expect(keys(search(pieces, "", "", { kind: "lights" }))).toEqual(["CandleFat01", "fire.campfire"]);
    expect(keys(search(pieces, "", "", { kind: "structures" }))).toEqual(["StoneWall01"]);
    // A flame has no size: it is of no size's chip
    expect(keys(search(pieces, "", "", { size: "small" }))).toEqual(["CandleFat01"]);
    expect(keys(search(pieces, "", "", { size: "huge" }))).toEqual(["TreeOak"]);
    expect(keys(search(pieces, "", "", { kind: "furniture", size: "huge" }))).toEqual([]);
  });

  it("put the pieces the game places most first when asked", () => {
    expect(keys(search(pieces, "", "", { mostUsedFirst: true }))).toEqual(["Chair01", "TreeOak", "StoneWall01", "CandleFat01", "fire.campfire"]);
    expect(keys(search(pieces, "", ""))).toEqual(["StoneWall01", "Chair01", "CandleFat01", "fire.campfire", "TreeOak"]);
  });

  it("name a piece of the catalogue's own by its name and give a flame no size", () => {
    expect(pieces[3].name).toBe("Campfire Flames");
    expect(formatSize(pieces[3].s)).toBe("");
  });
});

describe("the page's size", () => {
  it("follows the window: one rule alone sets the root's font size", () => {
    const css = readFileSync(new URL("../src/style.css", import.meta.url), "utf8").replace(/\/\*[^]*?\*\//g, "");
    const rules = [...css.matchAll(/([^{}]+)\{([^{}]*)\}/g)].map(([, selectors, body]) => ({ selectors: selectors.split(",").map((one) => one.trim()), body }));
    const onRoot = rules.filter((rule) => rule.selectors.some((one) => one === "html" || one === ":root") && /font(-size)?\s*:/.test(rule.body));

    expect(onRoot.map((rule) => rule.body.match(/font(-size)?\s*:\s*([^;]+)/)[2].trim())).toEqual(["calc(1.26vmin + 0.125vmax)"]);
  });
});

describe("a long grid", () => {
  it("has as many columns as fit, and one when none does", () => {
    expect(columnsThatFit(1000, 140)).toBe(7);
    expect(columnsThatFit(979, 140)).toBe(6);
    expect(columnsThatFit(50, 140)).toBe(1);
    expect(columnsThatFit(1000, 0)).toBe(1);
  });

  it("keeps the rows in view and some spare either side, and none past its ends", () => {
    const grid = { rowPx: 152, viewRows: 5, rowCount: 100, spare: 2 };

    expect(rowsInView({ ...grid, scrollTop: 0 })).toEqual({ from: 0, to: 7 });
    expect(rowsInView({ ...grid, scrollTop: 151 })).toEqual({ from: 0, to: 7 });
    expect(rowsInView({ ...grid, scrollTop: 152 * 10 })).toEqual({ from: 8, to: 17 });
    expect(rowsInView({ ...grid, scrollTop: 152 * 98 })).toEqual({ from: 96, to: 100 });
  });

  it("shows its first rows where nothing was measured", () => {
    expect(rowsInView({ scrollTop: 500, rowPx: 0, viewRows: 6, rowCount: 40, spare: 2 })).toEqual({ from: 0, to: 8 });
  });
});

describe("the islands to visit, in words", () => {
  const card = (state) => ({ name: "Valen", people: 0, ownerHere: false, ...state });

  it("say who is on an island: the owner here or away, and how many with them", () => {
    expect(visits.whoIsThere(card({ ownerHere: true, people: 1 }))).toBe("Valen is here");
    expect(visits.whoIsThere(card({ ownerHere: true, people: 3 }))).toBe("Valen is here, 3 on it");
    expect(visits.whoIsThere(card({}))).toBe("Valen is away");
    expect(visits.whoIsThere(card({ people: 2 }))).toBe("Valen is away, 2 on it");
    expect(visits.whoIsThere(card({ name: "" }))).toBe("The owner is away");
  });

  it("name an island for its owner, and an island while the server has no name", () => {
    expect(visits.islandName("Valen")).toBe("Valen's island");
    expect(visits.islandName("")).toBe(TEXTS.visits.someIsland);
  });

  // The owner's place is always kept.
  it("count an island full with seven others on it, whether its owner is there or not", () => {
    expect(visits.isFull(card({ people: 7 }))).toBe(true);
    expect(visits.isFull(card({ people: 7, ownerHere: true }))).toBe(false);
    expect(visits.isFull(card({ people: 8, ownerHere: true }))).toBe(true);
  });

  it("find an island by every word of its owner's name", () => {
    const islands = [card({ name: "Valen" }), card({ name: "Jauffre of the Blades" })];

    expect(visits.searchIslands(islands, "  ").map((each) => each.name)).toEqual(["Valen", "Jauffre of the Blades"]);
    expect(visits.searchIslands(islands, "blades JAUF").map((each) => each.name)).toEqual(["Jauffre of the Blades"]);
  });

  it("say who came since the list before, and nobody for the first list of an island", () => {
    const before = [{ id: 4, name: "Martin" }];

    expect(visits.cameSince(null, before)).toEqual([]);
    expect(visits.cameSince(before, [...before, { id: 7, name: "Jauffre" }])).toEqual([{ id: 7, name: "Jauffre" }]);
    expect(visits.cameSince(before, [])).toEqual([]);
  });
});

describe("the guides' moments", () => {
  // A new owner on their own island as it stands, empty, with nothing else up.
  const HUD = { onIsland: true, rising: false, role: "owner", mayBuild: true, count: 0, menu: false, hidden: false, placings: 3, turns: 1 };
  // Where to build was chosen before: on an island with no pieces that comes first.
  const welcome = (change = {}) => guides.welcomeNow({ ready: true, seen: ["location"], hud: HUD, ...change });

  it("bring the welcome to an owner on their own island who has not seen it, built on or not", () => {
    expect(welcome()).toBe("show");
    expect(welcome({ hud: { ...HUD, count: 1 } })).toBe("show");
    expect(welcome({ hud: { ...HUD, count: 1842 } })).toBe("show");
    expect(welcome({ seen: ["welcome"] })).toBe("");
    expect(welcome({ ready: false })).toBe("");
  });

  it("ask where to build first, on the owner's own island with no pieces that stands from scratch, and never over what was built", () => {
    const location = (change = {}) => guides.locationNow({ ready: true, seen: [], hud: HUD, ...change });

    expect(location()).toBe("show");
    expect(guides.welcomeNow({ ready: true, seen: [], hud: HUD })).toBe("wait");
    expect(location({ seen: ["location"] })).toBe("");
    expect(location({ ready: false })).toBe("");
    expect(location({ hud: { ...HUD, count: 1 } })).toBe("");
    expect(location({ hud: { ...HUD, location: "kvatch" } })).toBe("");
    // One who built before the choice was is welcomed without it
    expect(guides.welcomeNow({ ready: true, seen: [], hud: { ...HUD, count: 1 } })).toBe("show");
    for (const hud of [{ onIsland: false }, { rising: true }, { role: "guest", mayBuild: false }, { menu: true }, { hidden: true }]) {
      expect(location({ hud: { ...HUD, ...hud } })).toBe("wait");
    }
    for (const up of ["catalogueOpen", "preciseOn", "cardUp", "moving", "photoOn"]) expect(location({ [up]: true })).toBe("wait");
    // The welcome waits too while the island is on its way to the place chosen
    expect(guides.welcomeNow({ ready: true, seen: ["location"], hud: HUD, moving: true })).toBe("wait");
  });

  it("hold the welcome while the island is not there, not theirs, or something else is up", () => {
    for (const hud of [{ onIsland: false }, { rising: true }, { role: "guest", mayBuild: false }, { role: "coBuilder" }, { menu: true }, { hidden: true }]) {
      expect(welcome({ hud: { ...HUD, ...hud } })).toBe("wait");
    }
    expect(welcome({ catalogueOpen: true })).toBe("wait");
    expect(welcome({ preciseOn: true })).toBe("wait");
    expect(welcome({ cardUp: true })).toBe("wait");
    expect(welcome({ photoOn: true })).toBe("wait");
    // An island with pieces that is not theirs says nothing of what they built
    expect(welcome({ hud: { ...HUD, role: "guest", mayBuild: false, count: 400 } })).toBe("wait");
  });

  it("begin the checklist after the welcome, on the owner's own empty island, once", () => {
    const begins = (change = {}) => guides.checklistBegins({ ready: true, seen: ["welcome"], hud: HUD, ...change });

    expect(begins()).toBe(true);
    expect(begins({ seen: [] })).toBe(false);
    expect(begins({ seen: ["welcome", "checklist"] })).toBe(false);
    expect(begins({ hud: { ...HUD, count: 2 } })).toBe(false);
    expect(begins({ hud: { ...HUD, role: "guest" } })).toBe(false);
    expect(begins({ cardUp: true })).toBe(false);
    expect(begins({ ready: false })).toBe(false);
  });

  it("tick a step on what was done since the checklist began", () => {
    const begun = { placings: 3, turns: 1 };

    expect(guides.checklistSteps(begun, HUD, false)).toEqual([
      { id: "place", done: false },
      { id: "turn", done: false },
      { id: "catalogue", done: false },
    ]);
    expect(guides.checklistSteps(begun, { ...HUD, placings: 4, turns: 2 }, true).map((step) => step.done)).toEqual([true, true, true]);
    expect(guides.CHECKLIST_STEPS.filter((step) => !TEXTS.guides.checklist.steps[step])).toEqual([]);
  });

  it("say the welcome in plain words", () => {
    // In plain words: no measures, no counts, none of the mode's own names for its parts
    const words = TEXTS.guides.welcome.pages().flatMap((page) => page.steps.flat()).filter((part) => typeof part === "string").join(" ");
    expect(words).not.toMatch(/\d|metres|slab|catalogue|precise|gizmo/i);
  });

  it("give every page of a guide a title and three steps", () => {
    for (const pages of [TEXTS.guides.welcome.pages(), TEXTS.guides.precise.pages()]) {
      expect(pages.length).toBeGreaterThan(0);
      for (const page of pages) {
        expect(page.title).toBeTruthy();
        expect(page.steps).toHaveLength(3);
      }
    }
  });
});
