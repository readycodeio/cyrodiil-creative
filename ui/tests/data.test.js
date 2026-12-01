// @vitest-environment node
import { readFileSync } from "node:fs";
import { describe, expect, it } from "vitest";
import { SLOTS, STARTER_BAR, findSlotFor, loadBar, saveBar, withSlot } from "../src/bar.js";
import { columnsThatFit, rowsInView } from "../src/grid.js";
import { formatSize, prepare, readableName, search } from "../src/pieces.js";
import { TEXTS } from "../src/texts.js";

const catalogue = JSON.parse(readFileSync(new URL("../src/data/catalogue.json", import.meta.url), "utf8"));
const tsv = readFileSync(new URL("../../src/CyrodiilCreative.Common/Pieces/pieces.tsv", import.meta.url), "utf8");
const refusals = readFileSync(new URL("../../src/CyrodiilCreative.Common/Building/BuildRefusal.cs", import.meta.url), "utf8");
const notices = readFileSync(new URL("../../src/CyrodiilCreative.Client/Building/BuildNotice.cs", import.meta.url), "utf8");

function fakeStorage(initial = {}) {
  const kept = new Map(Object.entries(initial));
  return { getItem: (key) => kept.get(key) ?? null, setItem: (key, value) => kept.set(key, value) };
}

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

  it("hold every piece of the starter bar", () => {
    const keys = new Set(catalogue.pieces.map((piece) => piece.k));

    expect(STARTER_BAR).toHaveLength(SLOTS);
    expect(STARTER_BAR.filter((key) => !keys.has(key))).toEqual([]);
  });
});

describe("the page's words", () => {
  it("have a line for every reason the game sends", () => {
    const codes = [...refusals.matchAll(/^\s+(\w+) = [1-9]\d*,$/gm), ...notices.matchAll(/public const string \w+ = "(\w+)";/g)].map((match) => match[1]);

    expect(codes.length).toBeGreaterThan(5);
    expect(codes.filter((code) => !TEXTS.toasts[code])).toEqual([]);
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
