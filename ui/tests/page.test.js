import { flushPromises, mount } from "@vue/test-utils";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import App from "../src/App.vue";
import { STARTER_BAR } from "../src/bar.js";
import { BAR_SEPARATOR, createBridge } from "../src/bridge.js";
import { TEXTS } from "../src/texts.js";
import { HUD, createGame } from "./readym.js";

let game;
let page;

// The catalogue's data arrives a moment after the page mounts, as a chunk of its own.
async function open(hud = HUD) {
  game = createGame();
  page = mount(App, { props: { bridge: createBridge(game.readym) }, attachTo: document.body });
  await flushPromises();
  await vi.dynamicImportSettled();
  await flushPromises();
  game.emit("Hud", JSON.stringify(hud));
  await flushPromises();
}

async function openCatalogue() {
  game.emit("Catalogue", true);
  await flushPromises();
}

beforeEach(() => localStorage.clear());

afterEach(() => page?.unmount());

describe("the page as it loads", () => {
  it("says it is ready and hands the game the starter bar", async () => {
    await open();

    expect(game.readSent("CreativeReady")).toHaveLength(1);
    expect(game.readSent("CreativeBar")).toEqual([[STARTER_BAR.join(BAR_SEPARATOR)]]);
  });

  it("tells the game when the game's own cursor comes and goes", async () => {
    await open();

    window.__readym_cursor(120, 80);
    window.__readym_cursor(130, 80);
    window.__readym_cursor(-1, -1);

    expect(game.readSent("CreativeCursor")).toEqual([[true], [false]]);
  });
});

describe("the bar over the game", () => {
  it("shows nine slots, the picked one marked, and what is in hand by a readable name", async () => {
    await open();

    const slots = page.findAll('[data-test="bar"] .slot');
    expect(slots).toHaveLength(9);
    expect(slots.map((slot) => slot.classes("picked"))).toEqual([false, true, false, false, false, false, false, false, false]);
    expect(page.get('[data-test="readout"]').text()).toContain("Stone Wall 01");
  });

  it("says when the piece may not stand where it hangs", async () => {
    await open({ ...HUD, fits: false });

    expect(page.get('[data-test="readout"]').text()).toContain(TEXTS.cannotStand);
    expect(page.get(".reticle").classes()).toContain("unfit");
  });

  it("shows how the tool is set only where it differs from plain", async () => {
    await open({ ...HUD, scale: 2.5, lift: -46, locked: true, grid: 0, axis: "Roll" });

    const readout = page.get('[data-test="readout"]').text();
    expect(readout).toContain(TEXTS.size(2.5));
    expect(readout).toContain(TEXTS.lift(-46));
    expect(readout).toContain(TEXTS.heightHeld);
    expect(readout).toContain(TEXTS.gridOff);
    expect(readout).toContain(TEXTS.axis.Roll);
  });

  it("warns as the island fills", async () => {
    await open({ ...HUD, count: 1700 });
    expect(page.get('[data-test="meter"]').classes()).toContain("warn");

    game.emit("Hud", JSON.stringify({ ...HUD, count: 1990 }));
    await flushPromises();
    expect(page.get('[data-test="meter"]').classes()).toContain("alarm");
    expect(page.get('[data-test="meter"]').text()).toContain("1,990 / 2,000");
  });

  it("shows no bar while the player is not building, only the keys that start it", async () => {
    await open({ ...HUD, building: false });

    expect(page.find('[data-test="bar"]').exists()).toBe(false);
    expect(page.text()).toContain(TEXTS.startBuilding);
  });

  it("draws the mouse's buttons as a mouse and the other keys as keycaps", async () => {
    await open();

    const hints = page.find("[data-test=hints]");
    expect(hints.findAll("svg.mouse").map((mouse) => mouse.attributes("data-key"))).toEqual(["lmb", "rmb", "mmb"]);
    expect(hints.findAll("svg.mouse .mouse-lit, svg.mouse .mouse-wheel.lit")).toHaveLength(3);
    expect(hints.findAll("kbd").map((cap) => cap.text())).toEqual(TEXTS.hints.flat().flatMap((hint) => hint.keys).filter((key) => !/^.mb$/.test(key)));
    expect(hints.text()).not.toMatch(/LMB|RMB|MMB/i);
  });

  it("shows nothing before the player is on an island", async () => {
    await open({ ...HUD, building: false, onIsland: false });

    expect(page.find(".chip").exists()).toBe(false);
    expect(page.find('[data-test="meter"]').exists()).toBe(false);
  });

  it("shows a line for the builder by its code", async () => {
    await open();

    game.emit("Toast", "IslandFull");
    await flushPromises();

    expect(page.get('[data-test="toast"]').text()).toBe(TEXTS.toasts.IslandFull);
  });
});

describe("the house kits", () => {
  it("show a kit at a time by its chip", async () => {
    await open();
    await openCatalogue();
    await page.findAll('[data-test="pack"]').find((pack) => pack.text().startsWith("House kits")).trigger("click");

    const chips = page.findAll('[data-test="kit"]');
    expect(chips.map((chip) => chip.text()).slice(0, 3)).toEqual(["Every kit", "Bruma house, lower", "Bruma house, middle"]);
    const every = page.get('[data-test="found"]').text();

    await chips[1].trigger("click");

    expect(page.get('[data-test="found"]').text()).not.toBe(every);
    expect(page.get('[data-test="tile"]').text()).toContain("Porch A 01");
  });
});

describe("a piece the catalog has no picture of", () => {
  it("is not asked of the game for a key the catalogue does not hold", async () => {
    localStorage.setItem("creative.bar.v1", JSON.stringify(["NoSuchPieceAnywhere"]));
    await open();

    expect(game.readSent("CreativePicture")).toEqual([]);
  });

  it("is asked of the game once, and shows the picture the game drew", async () => {
    await open();
    await openCatalogue();
    await page.get('[data-test="search"]').setValue("brumahouselower01 wall a");
    await flushPromises();

    // Each once, whatever tiles showed it since: the part searched for, and any piece of the first screen without one
    const asked = game.readSent("CreativePicture").map((args) => args[0]);
    expect(asked.filter((key) => key === "kit.brumahouselower01_wall_a")).toHaveLength(1);
    expect(new Set(asked).size).toBe(asked.length);
    expect(page.get('[data-test="tile"]').find("img").exists()).toBe(false);

    game.emit("Picture", "kit.brumahouselower01_wall_a", "data:image/png;base64,AAAA");
    await flushPromises();
    expect(page.get('[data-test="tile"]').get("img").attributes("src")).toBe("data:image/png;base64,AAAA");
    expect(page.get('[data-test="tile"]').text()).toContain("Wall A 01");
  });
});

describe("the precise tool", () => {
  const PRECISE = {
    on: true, looking: false, picked: [3], primary: "StoneWall01", collides: true, gizmo: "move", along: false,
    grid: 1, turn: 15, lift: 25, shape: { c: [0.5, 0.5], x: [0.6, 0.5], y: [0.5, 0.6], z: [0.5, 0.4], ring: [] },
  };
  const did = () => game.readSent("PreciseDo");

  async function openPrecise(state = PRECISE) {
    await open();
    game.emit("Precise", JSON.stringify(state));
    game.emit("PrecisePieces", JSON.stringify([[3, "StoneWall01"], [4, "ARColumn01"], [9, "fire.campfire"]]));
    await flushPromises();
  }

  it("shows also while the rest of the page is hidden, so the builder is never left without its keys", async () => {
    await open({ ...HUD, hidden: true });
    game.emit("Precise", JSON.stringify(PRECISE));
    await flushPromises();

    expect(page.find('[data-test="precise-panel"]').exists()).toBe(true);
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "p" }));
    expect(did()).toContainEqual(["leave", ""]);
  });

  it("shows its panel in place of the bar, with what is picked by name", async () => {
    await openPrecise();

    expect(page.find('[data-test="bar"]').exists()).toBe(false);
    expect(page.get('[data-test="precise-picked"]').text()).toBe("Stone Wall 01");
    expect(page.findAll('[data-test="precise-piece"]').map((row) => row.text())).toEqual(["Stone Wall 01", "AR Column 01", "Campfire Flames"]);
    expect(page.findAll('[data-test="precise-piece"]')[0].classes()).toContain("picked");
  });

  it("says a click on the world as a point of the screen, and with Ctrl as one more", async () => {
    await openPrecise();
    const world = page.get('[data-test="precise-world"]');

    await world.trigger("mousedown", { button: 0, clientX: 512, clientY: 192 });
    await world.trigger("mouseup", { button: 0, clientX: 512, clientY: 192, ctrlKey: true });

    expect(did()).toEqual([["point", "0.50000,0.25000,1"]]);
  });

  it("takes a press on the world let go over the panel for no click, so what is picked stays picked", async () => {
    await openPrecise();

    await page.get('[data-test="precise-world"]').trigger("mousedown", { button: 0, clientX: 512, clientY: 192 });
    await page.get('[data-test="precise-duplicate"]').trigger("mouseup", { button: 0, clientX: 60, clientY: 400 });
    await page.get('[data-test="precise-duplicate"]').trigger("click");

    expect(did()).toEqual([["duplicate", ""]]);
  });

  it("ends a drag, and forgets a press, when the mouse moves with no button down", async () => {
    await openPrecise();

    await page.get('[data-test="gizmo-x"]').trigger("mousedown", { button: 0, clientX: 512, clientY: 384 });
    window.dispatchEvent(new MouseEvent("mousemove", { buttons: 0, clientX: 768, clientY: 384 }));
    await page.get('[data-test="precise-world"]').trigger("mousedown", { button: 0, clientX: 100, clientY: 100 });
    window.dispatchEvent(new MouseEvent("mousemove", { buttons: 0, clientX: 300, clientY: 300 }));
    await page.get('[data-test="precise-world"]').trigger("mouseup", { button: 0, clientX: 300, clientY: 300 });

    expect(did().map(([action]) => action)).toEqual(["drag-begin", "drag-end"]);
    expect(did()[1][1]).toBe("0.75000,0.50000,0");
  });

  it("says a drag over the world as a box", async () => {
    await openPrecise();

    await page.get('[data-test="precise-world"]').trigger("mousedown", { button: 0, clientX: 512, clientY: 384 });
    window.dispatchEvent(new MouseEvent("mousemove", { buttons: 1, clientX: 256, clientY: 192 }));
    window.dispatchEvent(new MouseEvent("mouseup", { button: 0, clientX: 256, clientY: 192 }));

    expect(did()).toEqual([["box", "0.25000,0.25000,0.50000,0.50000,0"]]);
  });

  it("says a drag on an arrow of the gizmo from its grab to its end, and Ctrl as a copy", async () => {
    await openPrecise();

    await page.get('[data-test="gizmo-z"]').trigger("mousedown", { button: 0, clientX: 512, clientY: 384 });
    window.dispatchEvent(new MouseEvent("mouseup", { button: 0, clientX: 512, clientY: 192, ctrlKey: true }));

    expect(did()[0][0]).toBe("drag-begin");
    expect(did()[0][1].startsWith("2,0.50000,0.50000,")).toBe(true);
    expect(did()[1]).toEqual(["drag-end", "0.50000,0.25000,1"]);
  });

  it("gives the game the mouse for a look on the right button, and shows only the way back meanwhile", async () => {
    await openPrecise();

    await page.get('[data-test="precise-world"]').trigger("mousedown", { button: 2, clientX: 10, clientY: 10 });
    expect(did()).toEqual([["look", "1"]]);

    game.emit("Precise", JSON.stringify({ ...PRECISE, looking: true }));
    await flushPromises();
    expect(page.find('[data-test="precise-panel"]').exists()).toBe(false);
    expect(page.find('[data-test="gizmo"]').exists()).toBe(false);
    expect(page.get('[data-test="precise-looking"]').text()).toContain("back to the cursor");
  });

  it("ends what the mouse was doing when the game takes the keyboard from the page", async () => {
    await openPrecise();
    await page.get('[data-test="gizmo-x"]').trigger("mousedown", { button: 0, clientX: 600, clientY: 384 });

    window.dispatchEvent(new Event("blur"));
    window.dispatchEvent(new MouseEvent("mouseup", { button: 0, clientX: 700, clientY: 384 }));

    expect(did().map(([action]) => action)).toEqual(["drag-begin", "drag-cancel"]);
  });

  it("switches a setting once for a key held down, and steps a piece for as long as its key is held", async () => {
    await openPrecise();

    window.dispatchEvent(new KeyboardEvent("keydown", { key: "k" }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "k", repeat: true }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "w" }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "w", repeat: true }));

    expect(did().map(([action]) => action)).toEqual(["collide", "nudge", "nudge"]);
  });

  it("hears its keys, and not while a word is typed into the list's search", async () => {
    await openPrecise();

    window.dispatchEvent(new KeyboardEvent("keydown", { key: "w" }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "e" }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "d", ctrlKey: true }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "g" }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "Delete" }));
    page.get('[data-test="precise-search"]').element.dispatchEvent(new KeyboardEvent("keydown", { key: "w", bubbles: true }));

    expect(did()).toEqual([["nudge", "1,0"], ["turn", "1"], ["duplicate", ""], ["set", "grid,2"], ["delete", ""]]);
  });

  it("lets go of what is picked on Esc, and leaves with nothing picked", async () => {
    await openPrecise();
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "Escape" }));

    game.emit("Precise", JSON.stringify({ ...PRECISE, picked: [], primary: "", shape: undefined }));
    await flushPromises();
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "Escape" }));

    expect(did()).toEqual([["none", ""], ["leave", ""]]);
  });

  it("picks a piece of the list by its id and narrows the list by words", async () => {
    await openPrecise();

    await page.findAll('[data-test="precise-piece"]')[1].trigger("click");
    await page.get('[data-test="precise-search"]').setValue("camp");

    expect(did()).toEqual([["pick", "4,0"]]);
    expect(page.findAll('[data-test="precise-piece"]').map((row) => row.text())).toEqual(["Campfire Flames"]);
  });
});

describe("the catalogue", () => {
  it("opens when the game says so, with every piece counted and only a screenful of tiles in the page", async () => {
    await open();
    expect(page.find('[data-test="catalogue"]').exists()).toBe(false);

    await openCatalogue();

    expect(page.get('[data-test="found"]').text()).toMatch(/^\d,\d{3} pieces$/);
    const tiles = page.findAll('[data-test="tile"]');
    expect(tiles.length).toBeGreaterThan(0);
    expect(tiles.length).toBeLessThan(100);
  });

  it("finds pieces by every word of the search, in a pack or in all of them", async () => {
    await open();
    await openCatalogue();
    const all = Number(page.get('[data-test="found"]').text().replace(/\D/g, ""));

    await page.get('[data-test="search"]').setValue("stone wall gate");
    const words = Number(page.get('[data-test="found"]').text().replace(/\D/g, ""));
    expect(words).toBeGreaterThan(0);
    expect(words).toBeLessThan(all);
    expect(page.findAll('[data-test="tile"]').map((tile) => tile.text())).toContain("Stone Wall Gate 01");

    await page.get('[data-test="search"]').setValue("");
    const fort = page.findAll('[data-test="pack"]').find((pack) => pack.text().startsWith("Fort ruins"));
    await fort.trigger("click");
    expect(page.get('[data-test="found"]').text()).toBe(`${fort.text().replace(/\D/g, "")} pieces`.replace(/^(\d)(\d{3})/, "$1,$2"));
  });

  it("says so when nothing matches", async () => {
    await open();
    await openCatalogue();

    await page.get('[data-test="search"]').setValue("zzzznothing");

    expect(page.text()).toContain(TEXTS.nothingFound);
    expect(page.findAll('[data-test="tile"]')).toHaveLength(0);
  });

  it("a click takes the piece into the picked slot, hands the game the new bar, and closes", async () => {
    await open();
    await openCatalogue();
    await page.get('[data-test="search"]').setValue("StoneWallGate01");

    await page.get('[data-test="tile"]').trigger("click");

    const bars = game.readSent("CreativeBar");
    const bar = bars[bars.length - 1][0].split(BAR_SEPARATOR);
    expect(bar[HUD.slot]).toBe("StoneWallGate01");
    expect(bar[0]).toBe(STARTER_BAR[0]);
    expect(game.readSent("CreativeSlot")).toEqual([[HUD.slot]]);
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(1);
  });

  it("with Shift the catalogue stays open and the next slot is picked", async () => {
    await open();
    await openCatalogue();
    await page.get('[data-test="search"]').setValue("StoneWallGate01");

    await page.get('[data-test="tile"]').trigger("click", { shiftKey: true });

    expect(game.readSent("CreativeSlot")).toEqual([[HUD.slot + 1]]);
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(0);
  });

  it("with an empty hand a piece goes to the first empty slot", async () => {
    localStorage.setItem("creative.bar.v1", JSON.stringify(["StoneWall01", "", "", "", "", "", "", "", ""]));
    await open({ ...HUD, slot: -1, held: "" });
    await openCatalogue();
    await page.get('[data-test="search"]').setValue("StoneWallGate01");

    await page.get('[data-test="tile"]').trigger("click");

    expect(game.readSent("CreativeSlot")).toEqual([[1]]);
  });

  it("keeps the bar for the next visit", async () => {
    await open();
    await openCatalogue();
    await page.get('[data-test="search"]').setValue("StoneWallGate01");
    await page.get('[data-test="tile"]').trigger("click");
    page.unmount();

    await open();

    expect(game.readSent("CreativeBar")[0][0].split(BAR_SEPARATOR)[HUD.slot]).toBe("StoneWallGate01");
  });

  it("a click on a slot picks it and a right-click empties it", async () => {
    await open();
    await openCatalogue();
    const slots = page.findAll('[data-test="slot"]');

    await slots[4].trigger("click");
    await slots[0].trigger("contextmenu");

    expect(game.readSent("CreativeSlot")).toEqual([[4]]);
    const bars = game.readSent("CreativeBar");
    expect(bars[bars.length - 1][0].split(BAR_SEPARATOR)[0]).toBe("");
  });

  it("shows the size and the description of the piece under the mouse", async () => {
    await open();
    await openCatalogue();
    await page.get('[data-test="search"]').setValue("StoneWall01");

    await page.get('[data-test="tile"]').trigger("mouseenter");

    const detail = page.get('[data-test="detail"]').text();
    expect(detail).toContain("Stone Wall 01");
    expect(detail).toContain("1.8 x 0.50 x 1.8 m");
  });

  it("forgets the piece under the mouse when the mouse leaves the tiles, and at a new search", async () => {
    await open();
    await openCatalogue();
    await page.get('[data-test="search"]').setValue("StoneWall01");
    const detail = () => page.get('[data-test="detail"]').text();

    await page.get('[data-test="tile"]').trigger("mouseenter");
    await page.get(".grid-scroller").trigger("mouseleave");
    expect(detail()).not.toContain("Stone Wall 01");

    await page.get('[data-test="tile"]').trigger("mouseenter");
    await page.get('[data-test="search"]').setValue("column");
    expect(detail()).not.toContain("Stone Wall 01");
  });

  it("keeps the keyboard in the search box: a press on a button does not take it, and it comes back with the window", async () => {
    await open();
    await openCatalogue();
    const box = page.get('[data-test="search"]').element;
    expect(document.activeElement).toBe(box);

    const press = new MouseEvent("mousedown", { bubbles: true, cancelable: true });
    page.get('[data-test="kind"]').element.dispatchEvent(press);
    expect(press.defaultPrevented).toBe(true);

    const pressOnBox = new MouseEvent("mousedown", { bubbles: true, cancelable: true });
    box.dispatchEvent(pressOnBox);
    expect(pressOnBox.defaultPrevented).toBe(false);

    box.blur();
    window.dispatchEvent(new Event("focus"));
    expect(document.activeElement).toBe(box);
  });

  it("closes on Tab and on Esc, and not while it is shut", async () => {
    await open();
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "Tab" }));
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(0);

    await openCatalogue();
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "Tab" }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "Escape" }));

    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(2);
  });
});
