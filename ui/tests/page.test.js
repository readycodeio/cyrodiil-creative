import { flushPromises, mount } from "@vue/test-utils";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import App from "../src/App.vue";
import { HOLD_MS } from "../src/backups.js";
import { SLOTS as BAR_SLOTS, STARTER_BAR } from "../src/bar.js";
import { BAR_SEPARATOR, createBridge } from "../src/bridge.js";
import { GROUNDS } from "../src/grounds.js";
import { HOURS } from "../src/hours.js";
import { keyCard } from "../src/keys.js";
import { FIRST, MOVING_MS, PLACES } from "../src/locations.js";
import { HELD_FROM_BEFORE_MS, PANEL_SIDE, SECTIONS } from "../src/panel.js";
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

// Tab: the Pieces window, for one who builds. With nothing said of which, the surface that was open last.
async function openCatalogue() {
  game.emit("Catalogue", true);
  await flushPromises();
}

// Tab, said outright: the Pieces window whatever was open last.
async function openPieces() {
  game.emit("Catalogue", true, "pieces");
  await flushPromises();
}

// O: the island's panel, and one of its owner's sections opened in it by a click on its row.
async function openIsland() {
  game.emit("Catalogue", true, "island");
  await flushPromises();
}

async function openSection(section) {
  await page.get(`[data-section="${section}"]`).trigger("click");
}

async function closeSurface() {
  game.emit("Catalogue", false, "");
  await flushPromises();
}

// A key as the game's browser says it: to what has the keyboard, from where it comes up to the window.
function pressKey(type, name, init = {}) {
  const event = new KeyboardEvent(type, { key: name, bubbles: true, cancelable: true, ...init });
  (document.activeElement ?? document.body).dispatchEvent(event);
  return event;
}

beforeEach(() => localStorage.clear());

afterEach(() => {
  page?.unmount();
  vi.useRealTimers();
});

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
  // A chip of the hand's settings, by the setting, and the parts of it a test reads.
  const chip = (id) => page.find(`[data-test="chips"] [data-chip="${id}"]`);
  const chipKeys = (id) => chip(id).findAll("kbd").map((cap) => cap.text());
  const chipValue = (id) => chip(id).get(".hand-chip-value").text();
  const chipIds = () => page.findAll('[data-test="chips"] .hand-chip').map((each) => each.attributes("data-chip"));

  it("shows the empty hand's slot and nine slots, the picked one marked, and what is in hand by a readable name", async () => {
    await open();

    const slots = page.findAll('[data-test="bar"] .slot');
    expect(slots).toHaveLength(10);
    expect(slots.map((slot) => slot.get(".slot-key").text())).toEqual(["0", "1", "2", "3", "4", "5", "6", "7", "8", "9"]);
    expect(slots.map((slot) => slot.classes("picked"))).toEqual([false, false, true, false, false, false, false, false, false, false]);
    expect(page.get('[data-test="hand-name"]').text()).toBe("Stone Wall 01");
  });

  it("lights the empty hand's slot while the hand holds nothing, and not for a piece or a group that is of no slot", async () => {
    await open({ ...HUD, slot: -1, held: "" });
    expect(page.get('[data-test="empty-slot"]').classes("picked")).toBe(true);
    expect(page.findAll('[data-test="bar"] .slot.picked')).toHaveLength(1);

    // A piece taken off the island to move, and a saved group: in hand, and of no slot of the bar
    game.emit("Hud", JSON.stringify({ ...HUD, slot: -1, held: "StoneWall01", moving: true }));
    await flushPromises();
    expect(page.findAll('[data-test="bar"] .slot.picked')).toHaveLength(0);
    game.emit("Hud", JSON.stringify({ ...HUD, slot: -1, held: "", group: "Gatehouse bay", groupPieces: 14 }));
    await flushPromises();
    expect(page.findAll('[data-test="bar"] .slot.picked')).toHaveLength(0);
  });

  it("says beside the name when the piece may not stand where it hangs, and the name stays in the middle", async () => {
    await open({ ...HUD, fits: false });

    expect(page.get('[data-test="unfit"]').text()).toBe(TEXTS.cannotStand);
    expect(page.get(".reticle").classes()).toContain("unfit");
    // The name is the middle of three columns: what comes beside it widens the line at both ends alike
    const line = page.get('[data-test="hand"] .hand-name').element;
    expect([...line.children].map((each) => each.className)).toEqual(["hand-before", "hand-title", "hand-after"]);

    game.emit("Hud", JSON.stringify({ ...HUD, fits: true }));
    await flushPromises();
    expect(page.find('[data-test="unfit"]').exists()).toBe(false);
    expect([...page.get('[data-test="hand"] .hand-name').element.children]).toHaveLength(3);
  });

  it("shows a chip for each setting of the piece, the keys that change it, its name and its value, and none lit while all is plain", async () => {
    await open();

    expect(chipIds()).toEqual(["grid", "snap", "height", "size"]);
    expect([chipKeys("grid"), chipKeys("snap"), chipKeys("height"), chipKeys("size")]).toEqual([["G"], ["T"], ["F", "V"], ["X", "C"]]);
    expect(page.findAll('[data-test="chips"] .hand-chip-name').map((each) => each.text())).toEqual(["Grid", "Attach", "Height", "Size"]);
    expect([chipValue("grid"), chipValue("snap"), chipValue("height"), chipValue("size")]).toEqual(["1.8 m", "off", "0", "1x"]);
    expect(page.findAll('[data-test="chips"] .hand-chip.lit')).toHaveLength(0);
    expect(page.find('[data-test="reset-piece"]').exists()).toBe(false);
    // Nothing differs: nothing stands above the crosshair either
    expect(page.find('[data-test="aim-differs"]').exists()).toBe(false);
  });

  it("says how the piece snaps to a surface on its chip, lit while it does", async () => {
    await open();
    expect(chip("snap").classes()).not.toContain("lit");

    for (const hold of ["StandOn", "BackTo"]) {
      game.emit("Hud", JSON.stringify({ ...HUD, surface: hold }));
      await flushPromises();
      expect(chipValue("snap")).toBe(TEXTS.chips.snap.values[hold]);
      expect(chip("snap").classes()).toContain("lit");
    }

    game.emit("Hud", JSON.stringify({ ...HUD, surface: "Off" }));
    await flushPromises();
    expect(chipValue("snap")).toBe("off");
    expect(chip("snap").classes()).not.toContain("lit");
  });

  it("shows the Tilt chip only while Q and E turn the piece round another line or the piece leans, with the hold that resets it", async () => {
    await open();
    expect(chip("tilt").exists()).toBe(false);

    // One press of R: Q and E now tip the piece, and the chip says so before anything leans
    for (const axis of ["Pitch", "Roll"]) {
      game.emit("Hud", JSON.stringify({ ...HUD, axis }));
      await flushPromises();
      expect(chip("tilt").classes()).toContain("lit");
      expect(chipKeys("tilt")).toEqual(["R"]);
      expect(chipValue("tilt")).toBe(TEXTS.chips.tilt.values[axis]);
      expect(page.get('[data-test="aim-differs"]').text()).toBe(TEXTS.differs.tilts[axis]);
    }

    // Back at the upright line with the piece still leaning: the chip stays, and says that alone
    game.emit("Hud", JSON.stringify({ ...HUD, axis: "Yaw", tipped: true }));
    await flushPromises();
    expect(chip("tilt").text()).toBe(`R${TEXTS.chips.tilt.tilted}`);
    expect(chip("tilt").classes()).toContain("lit");
    expect(page.get('[data-test="aim-differs"]').text()).toBe(TEXTS.differs.tilted);
    const reset = page.get('[data-test="reset-piece"]');
    expect(reset.get("kbd").text()).toBe("R");
    expect(reset.text()).toContain("hold");
    expect(reset.text()).toContain(TEXTS.acts.reset.does);

    game.emit("Hud", JSON.stringify({ ...HUD, axis: "Yaw", tipped: false }));
    await flushPromises();
    expect(chip("tilt").exists()).toBe(false);
    expect(page.find('[data-test="reset-piece"]').exists()).toBe(false);
  });

  // T was the last piece placed until 2026-12-10, and J the snap until the day after: J on its plate read as a bracket.
  it("offers T for the snap to a surface alone, on its chip and on the card, and J for nothing", async () => {
    await open();
    const keys = () => page.findAll('[data-test="hints"] kbd, [data-test="chips"] kbd, [data-test="keys-card"] kbd').map((each) => each.text());
    game.emit("ToggleKeys");
    await flushPromises();
    expect(keys()).not.toContain("J");
    expect(keys().filter((key) => key === "T")).toHaveLength(2);
    expect(page.get('[data-test="chips"] [data-chip="snap"]').findAll("kbd").map((each) => each.text())).toEqual(["T"]);
    expect(page.get('[data-test="keys-card"]').text()).toContain(TEXTS.keyCard.rows.snap.does);
    expect(page.get('[data-test="keys-card"]').text()).toContain(TEXTS.keyCard.rows.grid.note);

    game.emit("Hud", JSON.stringify({ ...HUD, overview: true, flying: false }));
    await flushPromises();
    expect(keys()).not.toContain("J");
    expect(page.get('[data-test="keys-card"]').text()).toContain(TEXTS.keyCard.rows.grid.note);
  });

  it("shows the grid's five sizes over the bar while G is held, the one in force lit, each by its step in metres and its word", async () => {
    await open();
    expect(page.find('[data-test="grid-picker"]').exists()).toBe(false);

    game.emit("Hud", JSON.stringify({ ...HUD, gridPicker: true, grid: 2 }));
    await flushPromises();
    const picker = page.get('[data-test="grid-picker"]');
    const cells = () => picker.findAll(".grid-size");
    expect(cells().map((cell) => cell.find(".grid-size-step").text())).toEqual(["3.7 m", "1.8 m", "0.9 m", "0.46 m", "0.23 m"]);
    expect(cells().map((cell) => cell.find(".grid-size-name").text())).toEqual(["two tiles", "tile", "half", "quarter", "eighth"]);
    expect(cells().map((cell) => cell.classes("picked"))).toEqual([false, false, true, false, false]);
    expect(picker.get(".grid-picker-title").text()).toBe(TEXTS.gridPicker.title);
    // How to pick: the wheel, the words, the key to let go
    const how = picker.get(".grid-picker-how");
    expect(how.get("svg.mouse").attributes("data-key")).toBe("scroll");
    expect(how.text()).toContain(TEXTS.gridPicker.how);
    expect(how.get("kbd").text()).toBe("G");
    // Over the hand's line and the bar, under a line for the builder
    game.emit("Toast", "IslandFull");
    await flushPromises();
    const dock = page.get(".dock").element;
    expect([...dock.children].map((each) => each.dataset.test)).toEqual(["toast", "grid-picker", "hand", "bar-row", "hints"]);

    // The wheel went a size finer: the game says the grid anew
    game.emit("Hud", JSON.stringify({ ...HUD, gridPicker: true, grid: 4 }));
    await flushPromises();
    expect(cells().map((cell) => cell.classes("picked"))).toEqual([false, false, false, true, false]);

    // With the grid off no size is in force, and the plate says so
    game.emit("Hud", JSON.stringify({ ...HUD, gridPicker: true, grid: 0 }));
    await flushPromises();
    expect(cells().some((cell) => cell.classes("picked"))).toBe(false);
    expect(picker.get(".grid-picker-title").text()).toBe(TEXTS.gridOff);

    game.emit("Hud", JSON.stringify({ ...HUD, gridPicker: false }));
    await flushPromises();
    expect(page.find('[data-test="grid-picker"]').exists()).toBe(false);
  });

  it("shows the grid's sizes with an empty hand and in the view from above too, and not in the precise tool", async () => {
    await open({ ...HUD, slot: -1, held: "", gridPicker: true });
    expect(page.find('[data-test="grid-picker"]').exists()).toBe(true);

    game.emit("Hud", JSON.stringify({ ...HUD, overview: true, flying: false, gridPicker: true }));
    await flushPromises();
    expect(page.find('[data-test="grid-picker"]').exists()).toBe(true);

    game.emit("Precise", JSON.stringify({ on: true, looking: false, picked: [], primary: "", gizmo: "move", grid: 1, turn: 15, lift: 25 }));
    await flushPromises();
    expect(page.find('[data-test="grid-picker"]').exists()).toBe(false);
  });

  it("lights the chips that differ from plain, never the grid's, and says the bare values just above the crosshair", async () => {
    await open({ ...HUD, scale: 2.5, lift: -46, locked: true, level: 183, grid: 0, axis: "Roll" });

    expect(chipIds()).toEqual(["grid", "snap", "height", "size", "tilt"]);
    expect([chipValue("grid"), chipValue("height"), chipValue("size"), chipValue("tilt")]).toEqual(["off", "locked at +183 cm", "2.5x", "sideways"]);
    expect(chipIds().filter((id) => chip(id).classes("lit"))).toEqual(["height", "size", "tilt"]);
    // The grid's chip has no frame to light, and a rule parts it from the chips that have one
    expect(chip("grid").classes()).toContain("plain");
    expect(page.get('[data-test="chips"]').element.children[1].className).toBe("hand-rule");
    expect(page.find('[data-test="reset-piece"]').exists()).toBe(true);

    const above = page.get('[data-test="aim-differs"]');
    expect(above.classes()).toEqual(expect.arrayContaining(["above", "at-reticle"]));
    expect(above.text()).toBe("-46 cm · 2.5x · tilt sideways");
    expect(above.findAll("kbd, svg")).toHaveLength(0);

    // Raised alone, and Alt let go
    game.emit("Hud", JSON.stringify({ ...HUD, lift: 91 }));
    await flushPromises();
    expect(chipValue("height")).toBe("+91 cm");
    expect(chipIds().filter((id) => chip(id).classes("lit"))).toEqual(["height"]);
    expect(page.get('[data-test="aim-differs"]').text()).toBe("+91 cm");
  });

  it("says the part of its set after a piece's name, in the hand and at the crosshair, where two parts share a name", async () => {
    await open({ ...HUD, held: "JMRock01", aimed: "RockWestWeald01" });

    expect(page.get('[data-test="hand-name"]').text()).toBe("Rock 01Jerall Mountains");
    expect(page.get('[data-test="hand-from"]').text()).toBe("Jerall Mountains");
    expect(page.get('[data-test="aimed-piece"] .aim-name').text()).toBe("Rock 01, West Weald");

    // A piece of no part says its name alone.
    game.emit("Hud", JSON.stringify({ ...HUD, held: "RF1xCrtyrdWall", aimed: "RFxRuinsWallAendcap" }));
    await flushPromises();
    expect(page.get('[data-test="hand-name"]').text()).toBe("Courtyard Wall");
    expect(page.find('[data-test="hand-from"]').exists()).toBe(false);
    expect(page.get('[data-test="aimed-piece"] .aim-name').text()).toBe("Ruins Wall A End Cap");
  });

  it("names the piece the aim is on under the crosshair, with the keys that copy, move and remove it", async () => {
    await open();
    expect(page.find('[data-test="aimed-piece"]').exists()).toBe(false);

    game.emit("Hud", JSON.stringify({ ...HUD, aimed: "IronOutdoorLampPostYellow256" }));
    await flushPromises();
    const plate = page.get('[data-test="aimed-piece"]');
    expect(plate.classes()).toEqual(expect.arrayContaining(["below", "at-reticle"]));
    expect(plate.get(".aim-name").text()).toBe("Iron Outdoor Lamp Post Yellow 256");
    expect(plate.findAll(".hint-does").map((each) => each.text())).toEqual([TEXTS.acts.copy.does, TEXTS.acts.move.does, TEXTS.acts.remove.does]);
    expect(plate.findAll("svg.mouse").map((each) => each.attributes("data-key"))).toEqual(["mmb", "rmb"]);
    expect(plate.findAll("kbd").map((each) => each.text())).toEqual(["M"]);
    expect(plate.get(".hint-how").text()).toBe("hold");

    // With an empty hand too, where the game outlines the piece
    game.emit("Hud", JSON.stringify({ ...HUD, slot: -1, held: "", aimed: "StoneWall01" }));
    await flushPromises();
    expect(page.get('[data-test="aimed-piece"] .aim-name').text()).toBe("Stone Wall 01");

    game.emit("Hud", JSON.stringify({ ...HUD, slot: -1, held: "", aimed: "" }));
    await flushPromises();
    expect(page.find('[data-test="aimed-piece"]').exists()).toBe(false);
  });

  it("says the grid's step in metres on its chip, that its lines are hidden, and off when it is", async () => {
    await open({ ...HUD, grid: 2, gridLines: false });
    expect(chipValue("grid")).toBe(`0.9 m${TEXTS.chips.grid.linesHidden}`);

    game.emit("Hud", JSON.stringify({ ...HUD, grid: 2, gridLines: true }));
    await flushPromises();
    expect(chipValue("grid")).toBe("0.9 m");

    game.emit("Hud", JSON.stringify({ ...HUD, grid: 0 }));
    await flushPromises();
    expect(chipValue("grid")).toBe(TEXTS.chips.grid.off);
    expect(chip("grid").classes()).not.toContain("lit");
  });

  it("keeps the grid's chip alone for an empty hand, with placing and rotating waiting under the bar", async () => {
    await open({ ...HUD, slot: -1, held: "" });

    expect(page.get('[data-test="hand-name"]').text()).toBe(TEXTS.emptyHand);
    expect(chipIds()).toEqual(["grid"]);
    expect(page.find('[data-test="chips"] .hand-rule').exists()).toBe(false);
    expect(page.findAll('[data-test="hints"] .hint.dim .hint-does').map((each) => each.text())).toEqual([TEXTS.acts.place.does, TEXTS.acts.rotate.does]);
  });

  it("keeps the island card to one row with a quiet line under it, and warns as the island fills", async () => {
    await open({ ...HUD, count: 1699 });
    const meter = () => page.get('[data-test="meter"]');
    expect(meter().classes()).toContain("fine");
    expect(meter().get(".meter-label").text()).toBe(`${TEXTS.islandKey}${TEXTS.island}1,699 / 2,000`);
    expect(meter().get(".meter-fill").attributes("style")).toContain(`width: ${(1699 / 2000) * 100}%`);

    game.emit("Hud", JSON.stringify({ ...HUD, count: 1700 }));
    await flushPromises();
    expect(meter().classes()).toContain("warn");
    expect(meter().classes()).not.toContain("fine");

    game.emit("Hud", JSON.stringify({ ...HUD, count: 1990 }));
    await flushPromises();
    expect(meter().classes()).toContain("alarm");
    expect(meter().text()).toContain("1,990 / 2,000");
  });

  it("shows no bar while the player is not building, only a short row: the way into building, the island's window and H", async () => {
    await open({ ...HUD, building: false, flying: false });

    expect(page.find('[data-test="bar"]').exists()).toBe(false);
    expect(page.find('[data-test="hand"]').exists()).toBe(false);
    const row = page.get('[data-test="hints"]');
    expect(row.findAll(".hint-does").map((each) => each.text())).toEqual([TEXTS.acts.build.does, TEXTS.acts.island.does, TEXTS.acts.allKeys.does]);
    expect(row.findAll("kbd").map((each) => each.text())).toEqual(["B", "O", "H"]);

    // In flight, the flight's keys stand in the row too
    game.emit("Hud", JSON.stringify({ ...HUD, building: false, flying: true }));
    await flushPromises();
    expect(page.get('[data-test="hints"]').findAll("kbd").map((each) => each.text())).toEqual(["B", "O", "Space", "Ctrl", "Shift", "Shift", "H"]);
  });

  it("draws the mouse's buttons as a mouse and the other keys as keycaps", async () => {
    await open();

    const hints = page.find("[data-test=hints]");
    // Removing is the right button's, held: said with the button, how, and the word for it
    expect(hints.findAll("svg.mouse").map((mouse) => mouse.attributes("data-key"))).toEqual(["lmb", "rmb"]);
    expect(hints.findAll("svg.mouse .mouse-lit")).toHaveLength(2);
    const remove = hints.findAll(".hint")[1];
    expect([remove.get(".hint-how").text(), remove.get(".hint-does").text()]).toEqual(["hold", "Remove"]);
    expect(hints.findAll("kbd").map((cap) => cap.text())).toEqual(["Q", "E", "Ctrl", "Z", "H"]);
    expect(hints.findAll(".key-plus").map((each) => each.text())).toEqual(["+"]);
    expect(hints.text()).not.toMatch(/LMB|RMB|MMB/i);

    // The wheel turned is ridged, and told from the wheel pressed by it: both are on the card of the view from above
    game.emit("Hud", JSON.stringify({ ...HUD, overview: true, flying: false }));
    game.emit("ToggleKeys");
    await flushPromises();
    const card = page.get('[data-test="keys-card"]');
    expect(card.find('svg.mouse[data-key="scroll"]').findAll(".mouse-ridges")).toHaveLength(1);
    expect(card.find('svg.mouse[data-key="mmb"]').findAll(".mouse-ridges")).toHaveLength(0);
  });

  it("says the island is rising, after a moment, with how much of it stands, and goes back to how full it is", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open({ ...HUD, count: 1842, standing: 1140, rising: true });
    vi.advanceTimersByTime(299);
    await flushPromises();

    expect(page.get('[data-test="meter"]').text()).toContain(TEXTS.island);

    vi.advanceTimersByTime(1);
    await flushPromises();
    const meter = page.get('[data-test="meter"]');
    expect(meter.text()).toContain(TEXTS.rising);
    expect(meter.text()).toContain("1,140 / 1,842");
    expect(meter.get(".meter-fill").attributes("style")).toContain(`width: ${(1140 / 1842) * 100}%`);

    game.emit("Hud", JSON.stringify({ ...HUD, count: 1842, standing: 1842, rising: false }));
    await flushPromises();

    expect(page.get('[data-test="meter"]').text()).toContain("1,842 / 2,000");
    expect(page.get('[data-test="meter"]').classes()).toContain("risen");

    page.get('[data-test="meter"]').element.dispatchEvent(new Event("animationend"));
    await flushPromises();

    expect(page.get('[data-test="meter"]').classes()).not.toContain("risen");
  });

  it("keeps the default view to what a builder does every minute: one row under the bar, Tab beside the bar, and no column of keys", async () => {
    await open({ ...HUD, flying: false });

    const groups = page.findAll('[data-test="hints"] .hint-group').map((group) => group.findAll(".hint-does").map((each) => each.text()));
    expect(groups).toEqual([[TEXTS.acts.place.does, TEXTS.acts.remove.does, TEXTS.acts.rotate.does, TEXTS.acts.undo.does], [TEXTS.acts.allKeys.does]]);
    const tab = page.get('[data-test="bar-row"] [data-test="pieces-key"]');
    expect([tab.get("kbd").text(), tab.get(".hint-does").text()]).toEqual(["Tab", TEXTS.acts.pieces.does]);
    expect(page.find('[data-test="side-hints"]').exists()).toBe(false);
    expect(page.find('[data-test="keys-card"]').exists()).toBe(false);
    expect(page.find('[data-test="flight-keys"]').exists()).toBe(false);
    // Every key said on the default view, the bar's nine numbers aside: ten, where there were 27
    expect(page.findAll(".hud .hint").length + page.findAll(".hud .hand-chip").length).toBe(10);
  });

  it("shows the flight's keys beside the bar only while flying", async () => {
    await open({ ...HUD, flying: true });

    const flight = page.get('[data-test="bar-row"] [data-test="flight-keys"]');
    expect(flight.findAll("kbd").map((each) => each.text())).toEqual(["Space", "Ctrl", "Shift"]);
    expect(flight.findAll(".hint-does").map((each) => each.text())).toEqual(TEXTS.flightHints.map((hint) => hint.does));

    game.emit("Hud", JSON.stringify({ ...HUD, flying: false }));
    await flushPromises();
    expect(page.find('[data-test="flight-keys"]').exists()).toBe(false);
  });

  it("says the row's key beside the bar for a few seconds after a piece is placed, and not for the count it meets as it loads", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open({ ...HUD, placings: 37 });
    const row = () => page.find('[data-test="next-in-row"]');
    expect(row().exists()).toBe(false);

    game.emit("Hud", JSON.stringify({ ...HUD, placings: 38 }));
    await flushPromises();
    expect([row().get("kbd").text(), row().get(".hint-does").text()]).toEqual(["N", TEXTS.acts.nextInRow.does]);

    vi.advanceTimersByTime(5999);
    await flushPromises();
    expect(row().exists()).toBe(true);
    vi.advanceTimersByTime(1);
    await flushPromises();
    expect(row().exists()).toBe(false);

    // A group stood begins no row
    game.emit("Hud", JSON.stringify({ ...HUD, held: "", slot: -1, group: "Gatehouse bay", groupPieces: 14, placings: 39 }));
    await flushPromises();
    expect(row().exists()).toBe(false);
  });

  it("writes Space twice as 2x and one key on the card, names B for what it does, and says F1 hides the page", async () => {
    await open();
    game.emit("ToggleKeys");
    await flushPromises();

    const rows = page.findAll('[data-test="keys-card"] .keys-row');
    const fly = rows.find((row) => row.text().includes(TEXTS.keyCard.rows.fly.does));
    expect(fly.findAll(".key-times").map((times) => times.text())).toEqual(["2x"]);
    expect(fly.findAll("kbd").map((cap) => cap.text())).toEqual(["Space"]);
    const card = page.get('[data-test="keys-card"]').text();
    expect(card).toContain("Stop building");
    expect(card).toContain("Hide UI");
    // A run of keys is its first and its last with the word between them
    const slots = rows.find((row) => row.text().includes(TEXTS.keyCard.rows.slots.does));
    expect([slots.findAll("kbd").map((cap) => cap.text()), slots.get(".key-plus").text()]).toEqual([["1", "9"], "to"]);
  });

  it("closes a ring round the crosshair while the right button is held on a piece to take it away", async () => {
    await open();
    expect(page.find('[data-test="hold-ring"]').exists()).toBe(false);

    game.emit("Hud", JSON.stringify({ ...HUD, removing: 1, holds: 1 }));
    await flushPromises();
    const first = page.get('[data-test="hold-ring"]');
    expect(first.classes()).toContain("at-reticle");
    expect(first.attributes("style")).toContain("--hold: 1s");

    // Held on, the aim comes onto the next piece: the ring is another one, which closes from its start
    game.emit("Hud", JSON.stringify({ ...HUD, removing: 1, holds: 2 }));
    await flushPromises();
    expect(page.get('[data-test="hold-ring"]').element).not.toBe(first.element);

    game.emit("Hud", JSON.stringify({ ...HUD, removing: 0, holds: 2 }));
    await flushPromises();
    expect(page.find('[data-test="hold-ring"]').exists()).toBe(false);
  });

  it("shows no chip at the top left in the usual state, and one alone for a state that is not", async () => {
    await open({ ...HUD, flying: false });
    const chips = () => page.findAll(".corner-left .chip").map((each) => each.text());
    expect(page.find(".corner-left").exists()).toBe(false);

    // Building or not, on foot, on one's own island: nothing
    game.emit("Hud", JSON.stringify({ ...HUD, building: false, flying: false }));
    await flushPromises();
    expect(chips()).toEqual([]);

    game.emit("Hud", JSON.stringify({ ...HUD, flying: true }));
    await flushPromises();
    expect(chips()).toEqual([TEXTS.flying]);

    // Held where they arrived until the ground stands: that, whatever else is so
    game.emit("Hud", JSON.stringify({ ...HUD, flying: true, arriving: true }));
    await flushPromises();
    expect(chips()).toEqual([TEXTS.arriving]);

    game.emit("Hud", JSON.stringify({ ...HUD, flying: true, arriving: false, overview: true }));
    await flushPromises();
    expect(chips()).toEqual([TEXTS.overview.title]);

    // On another's island and in flight: one chip still, and the flight's keys say the flight
    game.emit("Hud", JSON.stringify({ ...HUD, building: false, mayBuild: false, role: "guest", owner: "Valen", flying: true, overview: false }));
    await flushPromises();
    expect(chips()).toEqual([TEXTS.visiting]);
    expect(page.get('[data-test="hints"]').text()).toContain(TEXTS.flightHints[0].does);
  });

  it("brings up the card of all keys on H and puts it away on H again, with the hints staying, and starts with it down", async () => {
    localStorage.setItem("creative.hintsHidden", "1");
    await open();
    const card = () => page.find('[data-test="keys-card"]');
    expect(card().exists()).toBe(false);
    // What the page once kept of hidden hints is cleared, and hides nothing
    expect(localStorage.getItem("creative.hintsHidden")).toBeNull();
    expect(page.find('[data-test="hints"]').exists()).toBe(true);

    game.emit("ToggleKeys");
    await flushPromises();
    expect(card().get("h2").text()).toBe(TEXTS.keyCard.title);
    expect(card().findAll("h3").map((each) => each.text())).toEqual(["placing", "piece", "grid", "views", "windows"].map((title) => TEXTS.keyCard.titles[title]));
    expect([card().get(".keys-head kbd").text(), card().get(".keys-head .hint-does").text()]).toEqual(["H", TEXTS.keyCard.close.does]);
    expect(card().classes()).toContain("wide");
    // The game goes on under it: the bar and the acts stay, and it is heard coming and going
    expect(page.find('[data-test="hints"]').exists()).toBe(true);
    expect(page.find('[data-test="bar"]').exists()).toBe(true);
    expect(game.readSent("CreativeSound")).toEqual([["chip-on"]]);

    game.emit("ToggleKeys");
    await flushPromises();
    expect(card().exists()).toBe(false);
    expect(game.readSent("CreativeSound")).toEqual([["chip-on"], ["chip-off"]]);

    game.emit("ToggleKeys");
    await flushPromises();
    page.unmount();
    await open();
    expect(card().exists()).toBe(false);
  });

  it("says one is off the island, in flight and building or not, and that O leads back", async () => {
    await open({ ...HUD, building: false, off: true });
    expect(page.get('[data-test="chip"]').text()).toBe(TEXTS.offIsland);
    expect(page.get('[data-test="hints"]').text()).toContain(TEXTS.acts.islandBack.does);

    game.emit("Hud", JSON.stringify({ ...HUD, building: false, off: false }));
    await flushPromises();
    expect(page.get('[data-test="chip"]').text()).toBe(TEXTS.flying);
    expect(page.get('[data-test="hints"]').text()).not.toContain(TEXTS.acts.islandBack.does);
  });

  it("says how fast one flies beside the flight's keys, building or not, and nothing of it on foot", async () => {
    await open({ ...HUD, pace: 150 });
    expect(page.get('[data-test="flight-pace"]').text()).toContain("Speed 1.5x");

    game.emit("Hud", JSON.stringify({ ...HUD, building: false, pace: 25 }));
    await flushPromises();
    expect(page.get('[data-test="hints"]').text()).toContain("Speed 0.25x");

    game.emit("Hud", JSON.stringify({ ...HUD, flying: false, pace: 25 }));
    await flushPromises();
    expect(page.find('[data-test="flight-pace"]').exists()).toBe(false);
  });

  it("keeps the pace the player picks, and says it to the game as the page loads again", async () => {
    await open();
    expect(game.readSent("CreativePace")).toEqual([[100]]);
    // What the game had before it heard is no pick
    expect(localStorage.getItem("creative.flightPace.v1")).toBeNull();

    game.emit("Hud", JSON.stringify({ ...HUD, pace: 200 }));
    await flushPromises();
    page.unmount();
    await open();

    expect(game.readSent("CreativePace")).toEqual([[200]]);
  });

  it("lists on the card the keys of what the player does now: building, not building, and as a guest", async () => {
    await open();
    game.emit("ToggleKeys");
    await flushPromises();
    const does = () => page.findAll('[data-test="keys-card"] .keys-row-does').map((each) => each.text());
    const rows = TEXTS.keyCard.rows;
    expect(does()).toEqual(keyCard("building", true).flatMap((section) => section.rows.map((row) => row.does)));
    expect(does()).toEqual(expect.arrayContaining([rows.stop.does, rows.precise.does, rows.gridLines.does, rows.lockHeight.does, rows.island.does]));

    // Not building, the tool's keys are the game's again: the card is short, in one column
    game.emit("Hud", JSON.stringify({ ...HUD, building: false }));
    await flushPromises();
    expect(does()).toEqual([rows.build.does, rows.fly.does, rows.flight.does, rows.flightPace.does, rows.photo.does, rows.hide.does, rows.island.does]);
    expect(page.get('[data-test="keys-card"]').classes()).not.toContain("wide");

    // A guest has no use for B but the island's window, where the way home is
    game.emit("Hud", JSON.stringify({ ...HUD, building: false, mayBuild: false, role: "guest", owner: "Valen" }));
    await flushPromises();
    expect(does()).toEqual([rows.fly.does, rows.flight.does, rows.flightPace.does, rows.photo.does, rows.hide.does, rows.islandGuest.does]);
    expect(page.get('[data-test="keys-card"]').text()).toContain(rows.islandGuest.note);

    // A co-builder who builds is away from home too: O says so
    game.emit("Hud", JSON.stringify({ ...HUD, role: "coBuilder", owner: "Valen" }));
    await flushPromises();
    expect(does()).toContain(rows.islandAway.does);
    expect(does()).not.toContain(rows.island.does);
  });

  it("puts the hand, the bar and every key hint away while the player arrives, and all of it under a menu of the game's own", async () => {
    await open({ ...HUD, flying: false, arriving: true });
    game.emit("ToggleKeys");
    await flushPromises();
    expect(page.find('[data-test="bar"]').exists()).toBe(false);
    expect(page.find('[data-test="hand"]').exists()).toBe(false);
    expect(page.find('[data-test="hints"]').exists()).toBe(false);
    expect(page.find('[data-test="keys-card"]').exists()).toBe(false);
    expect(page.find(".reticle").exists()).toBe(false);
    // Where they are and what they wait for still stands
    expect(page.get('[data-test="chip"]').text()).toBe(TEXTS.arriving);
    expect(page.find('[data-test="meter"]').exists()).toBe(true);

    game.emit("Hud", JSON.stringify({ ...HUD, flying: false, arriving: false }));
    await flushPromises();
    expect(page.find('[data-test="bar"]').exists()).toBe(true);
    expect(page.find('[data-test="hints"]').exists()).toBe(true);
    expect(page.find('[data-test="keys-card"]').exists()).toBe(true);

    game.emit("Hud", JSON.stringify({ ...HUD, menu: true, gameMenu: true }));
    game.emit("Toast", "full");
    await flushPromises();
    for (const part of ["bar", "hand", "hints", "keys-card", "chip", "meter"]) expect(page.find(`[data-test="${part}"]`).exists()).toBe(false);
    expect(page.find(".reticle").exists()).toBe(false);
    expect(page.find('[data-test="toast"]').exists()).toBe(true);

    // The chat's line is a menu to the guides, and leaves the HUD where it was
    game.emit("Hud", JSON.stringify({ ...HUD, menu: true, gameMenu: false }));
    await flushPromises();
    expect(page.find('[data-test="bar"]').exists()).toBe(true);
  });

  it("waits with the rising count for the first piece: the game holds the rise at nought until the character has arrived", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open({ ...HUD, count: 394, standing: 0, rising: true, arriving: true });
    vi.advanceTimersByTime(6000);
    await flushPromises();
    const meter = page.get('[data-test="meter"]');
    expect(meter.text()).not.toContain(TEXTS.rising);
    expect(meter.text()).toContain("394 / 2,000");

    game.emit("Hud", JSON.stringify({ ...HUD, count: 394, standing: 12, rising: true }));
    await flushPromises();
    vi.advanceTimersByTime(400);
    await flushPromises();
    expect(meter.text()).toContain(TEXTS.rising);
    expect(meter.text()).toContain("12 / 394");
  });

  it("never says rising for an island that stands within a moment", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open({ ...HUD, rising: true });
    game.emit("Hud", JSON.stringify({ ...HUD, rising: false }));
    await flushPromises();
    vi.advanceTimersByTime(1000);
    await flushPromises();

    expect(page.get('[data-test="meter"]').text()).not.toContain(TEXTS.rising);
    expect(page.get('[data-test="meter"]').classes()).not.toContain("risen");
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
    expect(page.findAll('[data-test="precise-piece"]').map((row) => row.text())).toEqual(["Stone Wall 01", "Column 01", "Campfire Flames"]);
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

    expect(did()).toEqual([["nudge", "1,0"], ["turn", "1"], ["duplicate", ""], ["set", "grid,0"], ["delete", ""]]);
  });

  // One key does one act in every view: G at the crosshair turns the grid off and on too.
  it("turns the grid off on G and on again at the size it had, and leaves the brackets alone", async () => {
    await openPrecise({ ...PRECISE, grid: 4 });
    const key = (name) => {
      window.dispatchEvent(new KeyboardEvent("keydown", { key: name }));
      window.dispatchEvent(new KeyboardEvent("keyup", { key: name }));
    };

    key("g");
    expect(did()).toEqual([["set", "grid,0"]]);

    game.emit("Precise", JSON.stringify({ ...PRECISE, grid: 0 }));
    await flushPromises();
    key("g");
    key("[");
    key("]");
    expect(did().slice(1)).toEqual([["set", "grid,4"]]);
  });

  // A tool opened with the grid off has had no size yet: whole tiles, as at the crosshair.
  it("turns a grid on at whole tiles when the tool came up with none", async () => {
    await openPrecise({ ...PRECISE, grid: 0 });

    window.dispatchEvent(new KeyboardEvent("keydown", { key: "g" }));
    expect(did()).toEqual([["set", "grid,1"]]);
  });

  it("shows every size of the grid as a chip, and picks the one clicked", async () => {
    await openPrecise();

    const chips = page.findAll(".chip-button").map((chip) => chip.text());
    for (const size of Object.values(TEXTS.precise.gridSteps)) expect(chips).toContain(size);

    await page.findAll(".chip-button").find((chip) => chip.text() === TEXTS.precise.gridSteps[4]).trigger("click");
    expect(did()).toEqual([["set", "grid,4"]]);
  });

  it("keeps its own key hints up: H does nothing there, and the card of all keys goes as the tool comes on", async () => {
    await openPrecise();
    expect(page.find('[data-test="precise-hints"]').exists()).toBe(true);

    window.dispatchEvent(new KeyboardEvent("keydown", { key: "h" }));
    game.emit("ToggleKeys");
    await flushPromises();
    expect(page.find('[data-test="precise-hints"]').exists()).toBe(true);
    expect(page.find('[data-test="keys-card"]').exists()).toBe(false);
    expect(did()).toEqual([]);

    // Up before the tool came on, the card goes with it, and stays down once the tool is left
    game.emit("Precise", JSON.stringify({ on: false }));
    game.emit("ToggleKeys");
    await flushPromises();
    expect(page.find('[data-test="keys-card"]').exists()).toBe(true);
    game.emit("Precise", JSON.stringify({ on: true, looking: false, picked: [], primary: "", gizmo: "move", grid: 1, turn: 15, lift: 25 }));
    await flushPromises();
    expect(page.find('[data-test="keys-card"]').exists()).toBe(false);
    game.emit("Precise", JSON.stringify({ on: false }));
    await flushPromises();
    expect(page.find('[data-test="keys-card"]').exists()).toBe(false);
  });

  it("undoes on Ctrl+Z, and redoes on Ctrl+Y and Ctrl+Shift+Z", async () => {
    await openPrecise();

    window.dispatchEvent(new KeyboardEvent("keydown", { key: "z" }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "y" }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "z", ctrlKey: true }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "y", ctrlKey: true }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "Z", ctrlKey: true, shiftKey: true }));

    expect(did()).toEqual([["undo", ""], ["redo", ""], ["redo", ""]]);
  });

  it("takes no key held with another modifier for its own", async () => {
    await openPrecise();

    window.dispatchEvent(new KeyboardEvent("keydown", { key: "D", ctrlKey: true, shiftKey: true }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "z", ctrlKey: true, altKey: true }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "w", altKey: true }));
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "d", metaKey: true }));

    expect(did()).toEqual([]);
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

describe("the Pieces window and the island's panel", () => {
  const pieces = () => page.find('[data-test="catalogue"]');
  const panel = () => page.find('[data-test="island-panel"]');
  const closed = () => game.readSent("CreativeCloseCatalogue").length;
  const tabs = () => page.findAll(".tabs .tab").map((each) => [each.attributes("data-test"), each.classes("picked")]);

  it("open as the game says, one at a time: the pieces for Tab, the island's panel for its own key", async () => {
    await open();

    await openIsland();
    expect(panel().exists()).toBe(true);
    expect(pieces().exists()).toBe(false);
    expect(tabs()).toEqual([["tab-island", true], ["tab-visit", false]]);
    // The first time every section is a row, and none is open
    expect(page.findAll('[data-test="island-section"]').map((each) => each.attributes("aria-expanded"))).toEqual(SECTIONS.map(() => "false"));

    await closeSurface();
    await openPieces();
    expect(pieces().exists()).toBe(true);
    expect(panel().exists()).toBe(false);
    expect(page.get('[data-test="window-title"]').text()).toBe(TEXTS.tabs.pieces);
    expect(page.find('[data-test="tile"]').exists()).toBe(true);
    // The Pieces window holds the pieces alone: no tab of the island's in it
    expect(page.find(".tabs").exists()).toBe(false);
    expect(page.get('[data-test="catalogue-close"] kbd').text()).toBe("Tab");
  });

  it("lead from one to the other by a click, and from the panel to the pieces by Tab, with no word to the game", async () => {
    await open();
    await openCatalogue();

    expect(page.get('[data-test="to-island"]').text()).toBe(TEXTS.tabs.island);
    await page.get('[data-test="to-island"]').trigger("click");
    expect(panel().exists()).toBe(true);
    expect(pieces().exists()).toBe(false);

    expect(page.get('[data-test="to-pieces"]').text()).toContain(TEXTS.acts.pieces.does);
    expect(page.get('[data-test="to-pieces"] kbd').text()).toBe("Tab");
    await page.get('[data-test="to-pieces"]').trigger("click");
    expect(pieces().exists()).toBe(true);

    await page.get('[data-test="to-island"]').trigger("click");
    pressKey("keydown", "Tab");
    await flushPromises();
    expect(pieces().exists()).toBe(true);
    // Held on, the Tab that brought the pieces does not close them: a key acts once a press
    pressKey("keydown", "Tab");
    await flushPromises();
    expect(pieces().exists()).toBe(true);
    expect(closed()).toBe(0);

    pressKey("keyup", "Tab");
    pressKey("keydown", "Tab");
    expect(closed()).toBe(1);
  });

  it("keep the panel's open section while it is closed, whichever surface opens after", async () => {
    await open();
    await openIsland();
    await openSection("access");

    await closeSurface();
    game.emit("Catalogue", true, "pieces");
    await closeSurface();
    await openIsland();

    expect(page.get('[data-section="access"]').classes()).toContain("picked");
  });

  it("offer no pieces to an owner who is not building: what the game opens is the panel, and Tab closes it", async () => {
    await open({ ...HUD, building: false, slot: -1, held: "" });

    game.emit("Catalogue", true, "pieces");
    await flushPromises();

    expect(panel().exists()).toBe(true);
    expect(pieces().exists()).toBe(false);
    expect(page.find(".bar.in-catalogue").exists()).toBe(false);
    expect(page.find('[data-test="to-pieces"]').exists()).toBe(false);
    pressKey("keydown", "Tab");
    expect(closed()).toBe(1);
  });

  it("say the island's key on the island card, and in the row of one who is not building", async () => {
    await open();

    expect(page.get('[data-test="meter"] kbd').text()).toBe(TEXTS.islandKey);

    game.emit("Hud", JSON.stringify({ ...HUD, building: false }));
    await flushPromises();
    const island = page.findAll('[data-test="hints"] .hint').find((hint) => hint.text().includes(TEXTS.acts.island.does));
    expect(island.get("kbd").text()).toBe(TEXTS.islandKey);
  });

  it("leave the game in sight beside the panel: the HUD is not dimmed, keeps the island card and puts the dock and the card of all keys away", async () => {
    await open();
    game.emit("ToggleKeys");
    await flushPromises();
    expect(page.find('[data-test="keys-card"]').exists()).toBe(true);

    await openIsland();

    const hud = page.get(".hud");
    expect(hud.classes()).not.toContain("dimmed");
    expect(hud.classes()).toEqual(expect.arrayContaining(["with-panel", `panel-${PANEL_SIDE}`]));
    expect(panel().classes()).toContain(`at-${PANEL_SIDE}`);
    // The island card is the head the panel hangs from
    expect(page.get('[data-test="meter"]').text()).toContain("312 / 2,000");
    // None of the dock's keys does anything while the page has them
    expect(page.find('[data-test="hints"]').exists()).toBe(false);
    expect(page.find('[data-test="bar"]').exists()).toBe(false);
    expect(page.find(".reticle").exists()).toBe(false);
    expect(page.find('[data-test="keys-card"]').exists()).toBe(false);

    await closeSurface();
    expect(page.get(".hud").classes()).not.toContain("with-panel");
    expect(page.find('[data-test="keys-card"]').exists()).toBe(true);
    expect(page.find('[data-test="bar"]').exists()).toBe(true);

    // Under the Pieces window only the game shows, as before
    await openPieces();
    expect(page.get(".hud").classes()).toContain("dimmed");
    expect(page.get(".hud").classes()).not.toContain("with-panel");
  });

  it("say who came beside the open panel, and a line for the builder at the panel's foot", async () => {
    await open();
    const people = (list) => game.emit("Access", JSON.stringify({ ready: true, access: "public", arrival: false, barred: [], peopleReady: true, people: list }));
    people([]);
    await openIsland();

    people([{ id: 4, name: "Martin", role: "guest" }]);
    game.emit("Toast", "TooSoon");
    await flushPromises();

    expect(page.get('[data-test="came"]').text()).toBe(TEXTS.came("Martin"));
    expect(page.get('[data-test="island-toast"]').text()).toBe(TEXTS.toasts.TooSoon);
    expect(page.find('[data-test="toast"]').exists()).toBe(false);
  });

  it("close the panel on O, once the key that opened it has come up, and say that key on the close button", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open();
    await openIsland();
    expect(page.get('[data-test="panel-close"] kbd').text()).toBe(TEXTS.islandKey);

    // The O that opened the panel was the game's to hear. Held on, the page hears it said down again and again
    pressKey("keydown", "o");
    pressKey("keydown", "o");
    expect(closed()).toBe(0);

    pressKey("keyup", "o");
    const press = pressKey("keydown", "o");
    expect(press.defaultPrevented).toBe(true);
    expect(closed()).toBe(1);
    // Held on after it closed the panel, it does nothing more
    pressKey("keydown", "o");
    expect(closed()).toBe(1);
    pressKey("keyup", "o");

    // Opened some other way (B away from home, the island's key let go at once): the first press closes
    await closeSurface();
    await openIsland();
    vi.advanceTimersByTime(HELD_FROM_BEFORE_MS);
    pressKey("keydown", "O");
    expect(closed()).toBe(2);
    pressKey("keyup", "O");

    // With Ctrl it is another key, and over the pieces it is a letter of their search
    pressKey("keydown", "o", { ctrlKey: true });
    pressKey("keyup", "o");
    expect(closed()).toBe(2);
    await closeSurface();
    await openPieces();
    vi.advanceTimersByTime(HELD_FROM_BEFORE_MS);
    expect(pressKey("keydown", "o").defaultPrevented).toBe(false);
    expect(closed()).toBe(2);
  });

  it("take O for a letter where a text field has the keyboard, and say Esc on the close button meanwhile", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open();
    game.emit("Islands", JSON.stringify({ ready: true, players: [], islands: [{ owner: "a1", name: "Olaf", weather: "", pieces: 12, people: 1, ownerHere: true, invited: false, coBuilder: false }] }));
    await openIsland();
    vi.advanceTimersByTime(HELD_FROM_BEFORE_MS);
    await page.get('[data-test="tab-visit"]').trigger("click");

    const box = page.get('[data-test="visit-search"]');
    box.element.focus();
    await flushPromises();
    expect(page.get('[data-test="panel-close"] kbd').text()).toBe("Esc");
    expect(pressKey("keydown", "o").defaultPrevented).toBe(false);
    pressKey("keyup", "o");
    expect(closed()).toBe(0);

    box.element.blur();
    await flushPromises();
    expect(page.get('[data-test="panel-close"] kbd').text()).toBe(TEXTS.islandKey);
    pressKey("keydown", "o");
    expect(closed()).toBe(1);
  });

  it("close the top layer on Esc, one a press: a question first, then the panel", async () => {
    await open();
    game.emit("Access", JSON.stringify({ ready: true, access: "public", arrival: false, barred: [], peopleReady: true, people: [{ id: 4, name: "Martin", role: "guest" }] }));
    await openIsland();
    await openSection("access");
    await page.get('[data-access="private"]').trigger("click");
    expect(page.find('[data-test="access-question"]').exists()).toBe(true);

    expect(pressKey("keydown", "Escape").defaultPrevented).toBe(true);
    await flushPromises();
    expect(page.find('[data-test="access-question"]').exists()).toBe(false);
    // Held on, Esc does not go on to close the panel
    pressKey("keydown", "Escape");
    expect(closed()).toBe(0);
    expect(game.readSent("CreativeAccess")).toEqual([]);

    pressKey("keyup", "Escape");
    pressKey("keydown", "Escape");
    expect(closed()).toBe(1);
  });

  it("close on the close button of either", async () => {
    await open();
    await openIsland();
    await page.get('[data-test="panel-close"]').trigger("click");
    await closeSurface();
    await openPieces();
    await page.get('[data-test="catalogue-close"]').trigger("click");

    expect(closed()).toBe(2);
  });
});

describe("the pieces as the window was left", () => {
  const close = async () => {
    game.emit("Catalogue", false, "pieces");
    await flushPromises();
  };

  it("show again on Tab: the set, the words searched, the chips, the order, and the words picked whole for a new search", async () => {
    await open();
    await openCatalogue();

    await page.findAll('[data-test="pack"]')[1].trigger("click");
    await page.findAll('[data-test="kind"]')[1].trigger("click");
    await page.findAll('[data-test="size"]')[2].trigger("click");
    await page.get('[data-sort="used"]').trigger("click");
    await page.get('[data-test="search"]').setValue("wall");
    const found = page.get('[data-test="found"]').text();
    const tiles = page.findAll('[data-test="tile"]').map((tile) => tile.text());

    await close();
    expect(page.find('[data-test="catalogue"]').exists()).toBe(false);
    await openCatalogue();

    expect(page.findAll('[data-test="pack"]').map((each) => each.classes("picked")).indexOf(true)).toBe(1);
    expect(page.findAll('[data-test="kind"]')[1].classes()).toContain("picked");
    expect(page.findAll('[data-test="size"]')[2].classes()).toContain("picked");
    expect(page.get('[data-sort="used"]').classes()).toContain("picked");
    expect(page.get('[data-sort="set"]').classes()).not.toContain("picked");
    const search = page.get('[data-test="search"]').element;
    expect(search.value).toBe("wall");
    expect([search.selectionStart, search.selectionEnd]).toEqual([0, 4]);
    expect(page.get('[data-test="found"]').text()).toBe(found);
    expect(page.findAll('[data-test="tile"]').map((tile) => tile.text())).toEqual(tiles);
  });

  it("keep their words to themselves: the islands to visit are narrowed in a box of the panel's own", async () => {
    await open();
    await openCatalogue();
    await page.get('[data-test="search"]').setValue("wall");
    await close();

    // O: the island's panel, where Visit is a click away, with no words to narrow the islands by
    game.emit("Islands", JSON.stringify({ ready: true, players: [], islands: [{ owner: "a1", name: "Valen", weather: "", pieces: 12, people: 1, ownerHere: true, invited: false, coBuilder: false }] }));
    await openIsland();
    await page.get('[data-test="tab-visit"]').trigger("click");
    expect(page.get('[data-test="visit-search"]').element.value).toBe("");
    await page.get('[data-test="visit-search"]').setValue("valen");
    await close();

    // Tab: the pieces with their own words still
    game.emit("Catalogue", true, "pieces");
    await flushPromises();
    expect(page.get('[data-test="search"]').element.value).toBe("wall");
  });

  it("scroll the grid back to where it was, once it is laid out, and to its top for a new search", async () => {
    // A page with a layout: a scroller 1,000 wide and 600 high, tiles 10rem apart and rows 12rem
    const width = vi.spyOn(HTMLElement.prototype, "clientWidth", "get").mockReturnValue(1000);
    const height = vi.spyOn(HTMLElement.prototype, "clientHeight", "get").mockReturnValue(600);
    const computed = window.getComputedStyle.bind(window);
    const style = vi.spyOn(window, "getComputedStyle").mockImplementation((element) => {
      const real = computed(element);
      return { fontSize: "16px", paddingLeft: "0px", paddingRight: "0px", getPropertyValue: (name) => (name === "--tile-pitch" ? "10" : name === "--row-pitch" ? "12" : real.getPropertyValue(name)) };
    });

    try {
      await open();
      await openCatalogue();
      const first = page.get('[data-test="tile"]').text();

      const scroller = page.get(".grid-scroller");
      scroller.element.scrollTop = 4000;
      await scroller.trigger("scroll");
      const scrolled = page.get('[data-test="tile"]').text();
      expect(scrolled).not.toBe(first);

      await close();
      await openCatalogue();
      await flushPromises();

      expect(page.get(".grid-scroller").element.scrollTop).toBe(4000);
      expect(page.get('[data-test="tile"]').text()).toBe(scrolled);

      // Left for the island's panel and closed there, the place in the pieces is still kept for the next Tab
      await page.get('[data-test="to-island"]').trigger("click");
      await close();
      game.emit("Catalogue", true, "pieces");
      await flushPromises();
      expect(page.get(".grid-scroller").element.scrollTop).toBe(4000);

      // Another pack starts at its top, and that is what is kept then
      await page.findAll('[data-test="pack"]')[1].trigger("click");
      expect(page.get(".grid-scroller").element.scrollTop).toBe(0);
      await close();
      await openCatalogue();
      await flushPromises();
      expect(page.get(".grid-scroller").element.scrollTop).toBe(0);
    } finally {
      width.mockRestore();
      height.mockRestore();
      style.mockRestore();
    }
  });
});

describe("the island's sections", () => {
  const sections = () => page.findAll('[data-test="island-section"]');
  const opened = () => sections().filter((each) => each.classes("picked")).map((each) => each.attributes("data-section"));
  const shown = () =>
    ["location-now", "weather-section", "hour-section", "ground-section", "surroundings", "backups", "access", "section-unread"].filter((each) => page.find(`[data-test="${each}"]`).exists());

  it("are rows of the panel, each with how it stands now, and open in place one at a time", async () => {
    await open({ ...HUD, weather: "fog" });
    game.emit("Backups", JSON.stringify({ ready: true, saved: 0, pieces: 312, slots: [{ slot: 1, saved: true, note: "", weather: "", age: 0, pieces: 312, changes: 0 }] }));
    game.emit("Access", JSON.stringify({ ready: true, access: "invited", arrival: false, barred: [], people: [] }));
    await openIsland();

    // Two tabs: the island and the islands to visit
    expect(page.findAll(".tabs .tab").map((each) => each.text())).toEqual([TEXTS.tabs.island, TEXTS.tabs.visit]);
    expect(sections().map((each) => each.attributes("data-section"))).toEqual(["location", "size", "weather", "hour", "ground", "surroundings", "backups", "access", "clear"]);
    expect(sections().map((each) => each.find(".panel-row-name").text())).toEqual([
      TEXTS.locations.title,
      TEXTS.islandSize.title,
      TEXTS.islandSettings.weather,
      TEXTS.islandSettings.hour,
      TEXTS.islandSettings.ground,
      TEXTS.surroundings.title,
      TEXTS.backups.title,
      TEXTS.access.title,
      TEXTS.clearIsland.title,
    ]);
    expect(sections().map((each) => each.find(".panel-row-state").text())).toEqual([
      TEXTS.locations.places[""].short,
      "128 m",
      "Fog",
      TEXTS.islandSettings.hourStates.worlds,
      TEXTS.islandSettings.grounds[""],
      TEXTS.surroundings.none,
      TEXTS.backups.count(1, 3),
      "Invite only",
      TEXTS.clearIsland.pieces(312),
    ]);
    expect(page.find('[data-test="go-home"]').exists()).toBe(false);
    expect(page.get('[data-section="access"] .access-icon').attributes("data-icon")).toBe("invited");
    expect(page.find('[data-test="pack"]').exists()).toBe(false);
    // The first time, the rows alone: how the island stands, at a glance
    expect(opened()).toEqual([]);
    expect(shown()).toEqual([]);

    await openSection("weather");
    expect(opened()).toEqual(["weather"]);
    expect(shown()).toEqual(["weather-section"]);
    expect(page.get('[data-section="weather"]').attributes("aria-expanded")).toBe("true");

    await openSection("backups");
    expect(opened()).toEqual(["backups"]);
    expect(shown()).toEqual(["backups"]);

    await openSection("access");
    expect(shown()).toEqual(["access"]);

    // A click on the open row closes it
    await openSection("access");
    expect(opened()).toEqual([]);
    expect(shown()).toEqual([]);
  });

  it("say one line under each open section's name, and nothing in italics at the panel's foot", async () => {
    await open({ ...HUD, weather: "fog" });
    game.emit("Backups", JSON.stringify({ ready: true, saved: 0, pieces: 312, slots: [] }));
    game.emit("Access", JSON.stringify({ ready: true, access: "invited", arrival: false, barred: [], people: [] }));
    await openIsland();

    const lines = {
      location: TEXTS.locations.line,
      size: TEXTS.islandSize.line(2000),
      weather: TEXTS.islandSettings.weatherLine,
      hour: TEXTS.islandSettings.hourLine,
      ground: TEXTS.islandSettings.groundLine,
      surroundings: TEXTS.surroundings.line,
      backups: TEXTS.backups.line,
      access: TEXTS.access.modes.invited.line,
      clear: TEXTS.clearIsland.line,
    };
    for (const section of SECTIONS) {
      await openSection(section);
      expect(page.findAll(".panel-section-body .section-line").map((each) => each.text())).toEqual([lines[section]]);
      // One sentence, or two short ones
      expect(lines[section].split(". ").length).toBeLessThanOrEqual(2);
    }

    expect(page.find('[data-test="detail"]').exists()).toBe(false);
  });

  it("say a section the game has not sent yet is on its way, with nothing beside its name, until it comes", async () => {
    await open();
    await openIsland();

    expect(page.get('[data-test="island-backups"]').text()).toBe("");
    expect(page.get('[data-test="island-access"]').text()).toBe("");
    await openSection("backups");
    expect(page.get('[data-test="section-unread"]').text()).toBe(TEXTS.backups.unread);
    await openSection("access");
    expect(page.get('[data-test="section-unread"]').text()).toBe(TEXTS.access.unread);

    game.emit("Access", JSON.stringify({ ready: true, access: "public", arrival: false, barred: [], people: [] }));
    await flushPromises();

    expect(shown()).toEqual(["access"]);
    expect(page.get('[data-test="island-access"]').text()).toBe("Public");
  });

  it("open on the section last open, after the panel was closed and after a look at the pieces", async () => {
    await open();
    await openIsland();
    await openSection("backups");

    await closeSurface();
    await openIsland();
    expect(opened()).toEqual(["backups"]);
    expect(shown()).toEqual(["section-unread"]);

    await page.get('[data-test="to-pieces"]').trigger("click");
    await page.get('[data-test="to-island"]').trigger("click");
    expect(opened()).toEqual(["backups"]);
  });

  it("hold the island in the weather picked", async () => {
    await open({ ...HUD, weather: "fog" });
    await openIsland();
    await openSection("weather");

    const weathers = page.findAll('[data-test="weather"]');
    expect(weathers.map((each) => each.get(".weather-name").text())).toEqual(TEXTS.islandSettings.weathers.map((each) => each.name));
    expect(weathers.filter((each) => each.classes("picked")).map((each) => each.attributes("data-weather"))).toEqual(["fog"]);
    expect(page.find('[data-test="tile"]').exists()).toBe(false);

    await page.get('[data-weather="clear"]').trigger("click");
    await page.get('[data-weather=""]').trigger("click");

    expect(game.readSent("CreativeWeather")).toEqual([["clear"], [""]]);
    // A pick leaves the panel open: the sky is beside it
    expect(game.readSent("CreativeCloseCatalogue")).toEqual([]);
  });

  it("set the island's time of day to the one picked, and say whose time it goes by beside the section's name", async () => {
    await open({ ...HUD, hourShift: 0 });
    await openIsland();

    expect(page.get('[data-section="hour"] .panel-row-state').text()).toBe("World time");
    await openSection("hour");

    expect(shown()).toEqual(["hour-section"]);
    const hours = () => page.findAll('[data-test="hour"]');
    const picked = () => hours().filter((each) => each.classes("picked")).map((each) => each.attributes("data-hour"));
    expect(hours().map((each) => each.attributes("data-hour"))).toEqual(HOURS.map((each) => each.key));
    expect(hours().map((each) => each.get(".weather-name").text())).toEqual(HOURS.map((each) => TEXTS.islandSettings.hours[each.key]));
    expect(page.get('[data-test="hour-line"]').text()).toBe(TEXTS.islandSettings.hourLine);
    // Each time says the hour it sets, and the world's own time says what it is
    expect(page.findAll('[data-test="hour-clock"]').map((each) => each.text())).toEqual(["6:00", "9:00", "12:00", "15:00", "19:00", "0:00"]);
    expect(page.get('[data-hour=""] [data-test="hour-worlds"]').text()).toBe(TEXTS.islandSettings.worldsHours);
    // An island that goes by the world's time shows it picked
    expect(picked()).toEqual([""]);

    await page.get('[data-hour="noon"]').trigger("click");

    expect(game.readSent("CreativeHour")).toEqual([["noon"]]);
    // A pick leaves the panel open: the light is beside it
    expect(game.readSent("CreativeCloseCatalogue")).toEqual([]);

    // The server says the island's sky is two hours ahead now: the day goes on from the time picked, so no time
    // stays picked, and the row says the island has a time of its own
    game.emit("Hud", JSON.stringify({ ...HUD, hourShift: 2 }));
    await flushPromises();

    expect(picked()).toEqual([]);
    expect(page.get('[data-section="hour"] .panel-row-state').text()).toBe("Custom");

    await page.get('[data-hour=""]').trigger("click");
    expect(game.readSent("CreativeHour")).toEqual([["noon"], [""]]);
  });

  it("lay the island's slab with the ground picked, and say the one it is laid with beside the section's name", async () => {
    await open({ ...HUD, ground: "snow" });
    await openIsland();

    expect(page.get('[data-section="ground"] .panel-row-state').text()).toBe(TEXTS.islandSettings.grounds.snow);
    await openSection("ground");

    expect(shown()).toEqual(["ground-section"]);
    const grounds = page.findAll('[data-test="ground"]');
    expect(grounds.map((each) => each.attributes("data-ground"))).toEqual(GROUNDS.map((each) => each.key));
    expect(grounds.map((each) => each.text())).toEqual(GROUNDS.map((each) => TEXTS.islandSettings.grounds[each.key]));
    expect(grounds.filter((each) => each.classes("picked")).map((each) => each.attributes("data-ground"))).toEqual(["snow"]);
    expect(page.get('[data-test="ground-line"]').text()).toBe(TEXTS.islandSettings.groundLine);

    await page.get('[data-ground="grass"]').trigger("click");
    await page.get('[data-ground=""]').trigger("click");

    expect(game.readSent("CreativeGround")).toEqual([["grass"], [""]]);
    expect(game.readSent("CreativeCloseCatalogue")).toEqual([]);
  });

  it("say the weather now beside the section's name, and on the tile of the game's own when that one is back", async () => {
    await open({ ...HUD, weather: "thunderstorm" });
    await openIsland();
    await openSection("weather");

    expect(page.get('[data-test="island-weather"]').text()).toBe("Storm");
    expect(page.get('[data-section="weather"] .weather-icon').attributes("data-icon")).toBe("thunderstorm");
    expect(page.get('[data-weather=""] [data-test="weather-when"]').text()).toBe(TEXTS.islandSettings.gamesOwnFrom);
    expect(page.findAll('[data-test="weather-when"]')).toHaveLength(1);

    game.emit("Hud", JSON.stringify({ ...HUD, weather: "" }));
    await flushPromises();

    expect(page.get('[data-test="island-weather"]').text()).toBe("Changing");
  });

  it("show each held weather by the catalog site's lasting picture of it, and the game's own by its sign alone", async () => {
    await open();
    await openIsland();
    await openSection("weather");

    expect(page.get('[data-weather="fog"]').attributes("style")).toContain('url("https://catalog.obmp.readym.io/img/weather/fog.webp")');
    expect(page.get('[data-weather=""]').attributes("style")).toBeUndefined();
  });

  it("show the weather the server says, not the one picked", async () => {
    await open();
    await openIsland();
    await openSection("weather");

    await page.get('[data-weather="snow"]').trigger("click");
    expect(page.get('[data-weather=""]').classes()).toContain("picked");

    game.emit("Hud", JSON.stringify({ ...HUD, weather: "snow" }));
    await flushPromises();
    expect(page.get('[data-weather="snow"]').classes()).toContain("picked");
  });

  it("has the way back onto the island at its top while one is off it, for its owner and a guest alike", async () => {
    await open({ ...HUD, building: false, off: true });
    await openIsland();
    expect(page.get('[data-test="off-island"]').text()).toContain(TEXTS.visits.off(null));
    expect(page.get('[data-test="return"]').text()).toBe(TEXTS.visits.back(null));

    await page.get('[data-test="return"]').trigger("click");
    expect(game.readSent("CreativeVisit").filter(([action]) => action !== "ask")).toEqual([["return", ""]]);
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(1);

    // A guest has both: the way home to their own island, and the way back to the one they are off
    game.emit("Hud", JSON.stringify({ ...HUD, building: false, mayBuild: false, role: "guest", owner: "Valen", off: true }));
    await flushPromises();
    expect(page.find('[data-test="go-home"]').exists()).toBe(true);
    expect(page.get('[data-test="return"]').text()).toBe("Back to Valen's island");

    game.emit("Hud", JSON.stringify({ ...HUD, building: false, off: false }));
    await flushPromises();
    expect(page.find('[data-test="off-island"]').exists()).toBe(false);
  });

  it("are not there away from home: the panel is the way home, who is on the island and the islands to visit, with no tabs", async () => {
    await open({ ...HUD, mayBuild: false, building: false, role: "guest", owner: "Valen" });
    await openCatalogue();

    expect(page.find('[data-test="catalogue"]').exists()).toBe(false);
    expect(page.get('[data-test="island-panel"]').classes()).toContain("away");
    expect(page.find(".tabs").exists()).toBe(false);
    expect(sections()).toHaveLength(0);
    expect(page.find('[data-test="weather-section"]').exists()).toBe(false);
    // The way home is the panel's first button
    expect(page.get('[data-test="island-panel"]').findAll("button")[0].attributes("data-test")).toBe("go-home");
    expect(page.get('[data-test="go-home"]').text()).toBe(TEXTS.visits.home);
    expect(page.find('[data-test="here"]').exists()).toBe(true);
    expect(page.find('[data-test="visit"]').exists()).toBe(true);
    expect(page.find('[data-test="to-pieces"]').exists()).toBe(false);
    expect(page.find('[data-test="island-guide"]').exists()).toBe(false);
  });
});

describe("the island's backups", () => {
  const DAY = 86_400;
  const SLOTS = [
    { slot: 1, saved: true, note: "Walls finished", weather: "clear", age: 2 * DAY + 60, pieces: 940, changes: 612 },
    { slot: 2, saved: true, note: "", weather: "", age: 30, pieces: 1420, changes: 0 },
    { slot: 3, saved: false, note: "", weather: "", age: 0, pieces: 0, changes: 0 },
  ];

  async function openBackups({ pieces = 1420, slots = SLOTS, hud = HUD } = {}) {
    await open(hud);
    game.emit("Backups", JSON.stringify({ ready: true, saved: 0, pieces, slots }));
    await openIsland();
    await openSection("backups");
  }

  const slot = (number) => page.get(`[data-slot="${number}"]`);
  const sent = () => game.readSent("CreativeBackup");

  it("show three slots, how many are saved beside the section's name, and what each holds and how it differs from now", async () => {
    await openBackups();

    expect(page.get('[data-test="island-backups"]').text()).toBe(TEXTS.backups.count(2, 3));
    expect(page.get('[data-test="backups-line"]').text()).toBe(TEXTS.backups.line);
    // What a restore costs beside the pieces, once under the slots
    expect(page.findAll('[data-test="backups-undo"]').map((each) => each.text())).toEqual([TEXTS.backups.undoNote]);
    expect(slot(1).get('[data-test="backup-bring-back"]').text()).toBe(TEXTS.backups.bringBack);
    expect(page.findAll('[data-test="backup-slot"]').map((each) => each.find(".backup-numeral").text())).toEqual(["I", "II", "III"]);
    expect(slot(1).get('[data-test="backup-note"]').text()).toBe("Walls finished");
    expect(slot(1).get('[data-test="backup-meta"]').text()).toBe("940 pieces, Clear, 2 days ago");
    expect(slot(1).get('[data-test="backup-difference"]').text()).toBe("480 fewer pieces than now");
    expect(slot(2).get('[data-test="backup-meta"]').text()).toBe(`1,420 pieces, ${TEXTS.backups.gamesWeather}, ${TEXTS.backups.justNow}`);
    expect(slot(2).get('[data-test="backup-difference"]').text()).toBe(TEXTS.backups.same);
    expect(slot(3).text()).toContain(TEXTS.backups.nothing);
  });

  it("are not there before the game has them", async () => {
    await open();
    await openIsland();
    await openSection("backups");

    expect(page.find('[data-test="island-settings"]').exists()).toBe(true);
    expect(page.find('[data-test="backups"]').exists()).toBe(false);
    expect(page.get('[data-test="section-unread"]').text()).toContain(TEXTS.backups.unread);
  });

  it("say nothing of what a restore costs while no slot is saved", async () => {
    await openBackups({ slots: [] });

    expect(page.find('[data-test="backups-undo"]').exists()).toBe(false);
  });

  it("save an empty slot under a note of the island now, which the builder may change, on Enter", async () => {
    await openBackups({ hud: { ...HUD, weather: "clear" } });

    await slot(3).get('[data-test="backup-save"]').trigger("click");
    const box = slot(3).get('[data-test="backup-note-box"]');
    expect(box.element.value).toBe("1,420 pieces, Clear");
    expect(box.attributes("maxlength")).toBe("32");
    expect(document.activeElement).toBe(box.element);

    await box.setValue("  Before the towers ");
    await box.trigger("keydown", { key: "Enter" });

    expect(sent()).toEqual([["save", 3, "Before the towers"]]);
    expect(slot(3).find('[data-test="backup-note-box"]').exists()).toBe(false);
  });

  it("let go of a note on Esc without closing the panel", async () => {
    await openBackups();
    await slot(3).get('[data-test="backup-save"]').trigger("click");

    await slot(3).get('[data-test="backup-note-box"]').trigger("keydown", { key: "Escape" });

    expect(slot(3).find('[data-test="backup-note-box"]').exists()).toBe(false);
    expect(game.readSent("CreativeCloseCatalogue")).toEqual([]);
    expect(sent()).toEqual([]);
  });

  it("let go of a slot's question on Esc, and close the panel on the next", async () => {
    await openBackups();
    await slot(2).get('[data-test="backup-clear"]').trigger("click");
    expect(slot(2).find('[data-test="backup-question"]').exists()).toBe(true);

    pressKey("keydown", "Escape");
    await flushPromises();
    pressKey("keyup", "Escape");
    expect(slot(2).find('[data-test="backup-question"]').exists()).toBe(false);
    expect(game.readSent("CreativeCloseCatalogue")).toEqual([]);
    expect(sent()).toEqual([]);

    pressKey("keydown", "Escape");
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(1);
  });

  it("ask in the slot before saving over it, and before deleting its backup, with Cancel to leave it", async () => {
    await openBackups();

    await slot(1).get('[data-test="backup-save-over"]').trigger("click");
    expect(slot(1).get('[data-test="backup-question"]').text()).toBe(
      'Overwrite "Walls finished" (940 pieces, 2 days ago) with the island as it is now (1,420 pieces)?',
    );
    expect(slot(1).get('[data-test="backup-confirm"]').text()).toBe("Overwrite");
    expect(slot(1).get('[data-test="backup-keep"]').text()).toBe("Cancel");
    await slot(1).get('[data-test="backup-keep"]').trigger("click");
    expect(sent()).toEqual([]);

    await slot(1).get('[data-test="backup-save-over"]').trigger("click");
    await slot(1).get('[data-test="backup-confirm"]').trigger("click");
    expect(slot(2).get('[data-test="backup-clear"]').attributes("title")).toBe("Delete this backup");
    await slot(2).get('[data-test="backup-clear"]').trigger("click");
    // A slot with no note is named by its numeral
    expect(slot(2).get('[data-test="backup-question"]').text()).toBe("Delete slot II (1,420 pieces)? It will be gone for good.");
    expect(slot(2).get('[data-test="backup-confirm"]').text()).toBe("Delete");
    expect(slot(2).get('[data-test="backup-keep"]').text()).toBe("Cancel");
    await slot(2).get('[data-test="backup-keep"]').trigger("click");
    expect(sent()).toEqual([["save", 1, "1,420 pieces, Changing weather"]]);

    await slot(2).get('[data-test="backup-clear"]').trigger("click");
    await slot(2).get('[data-test="backup-confirm"]').trigger("click");

    expect(sent()).toEqual([
      ["save", 1, "1,420 pieces, Changing weather"],
      ["clear", 2, ""],
    ]);
  });

  it("bring a slot back only once its button was held for the whole time, then close the panel", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await openBackups();
    const button = slot(1).get('[data-test="backup-bring-back"]');

    await button.trigger("mousedown", { button: 0 });
    expect(button.classes()).toContain("holding");
    vi.advanceTimersByTime(1199);
    await button.trigger("mouseup", { button: 0 });
    vi.advanceTimersByTime(1000);
    expect(sent()).toEqual([]);
    expect(button.classes()).not.toContain("holding");

    await button.trigger("mousedown", { button: 0 });
    vi.advanceTimersByTime(1200);
    await flushPromises();

    expect(sent()).toEqual([["bring-back", 1, ""]]);
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(1);
  });

  it("offer no save on an island with no pieces, but still bring a slot back", async () => {
    await openBackups({ pieces: 0 });

    expect(slot(3).get('[data-test="backup-save"]').attributes("disabled")).toBeDefined();
    expect(slot(3).get('[data-test="backup-place-first"]').text()).toBe(TEXTS.backups.placeFirst);
    expect(slot(1).get('[data-test="backup-save-over"]').attributes("disabled")).toBeDefined();
    expect(slot(1).get('[data-test="backup-bring-back"]').attributes("disabled")).toBeUndefined();
  });

  it("say in the panel why the server refused, and over the pieces too, where the dock's line is hidden", async () => {
    await openBackups();

    game.emit("Toast", "TooSoon");
    await flushPromises();

    expect(page.get('[data-test="island-toast"]').text()).toBe(TEXTS.toasts.TooSoon);
    await page.get('[data-test="to-pieces"]').trigger("click");
    expect(page.get('[data-test="catalogue-toast"]').text()).toBe(TEXTS.toasts.TooSoon);
  });

  it("stamp the slot the game says was just saved", async () => {
    await openBackups();

    game.emit("Backups", JSON.stringify({ ready: true, saved: 3, pieces: 1420, slots: [...SLOTS.slice(0, 2), { ...SLOTS[2], saved: true, note: "Towers", pieces: 1420 }] }));
    await flushPromises();

    expect(slot(3).classes()).toContain("stamp");
    expect(slot(3).get('[data-test="backup-note"]').text()).toBe("Towers");
    expect(page.get('[data-test="island-backups"]').text()).toBe(TEXTS.backups.count(3, 3));
  });

  it("say on the island card that a backup was brought back, until a while after the island stands", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open();

    game.emit("BroughtBack");
    game.emit("Hud", JSON.stringify({ ...HUD, rising: true }));
    await flushPromises();
    vi.advanceTimersByTime(250);
    await flushPromises();
    expect(page.get('[data-test="meter"]').text()).toContain(TEXTS.broughtBack);

    game.emit("Hud", JSON.stringify({ ...HUD, rising: false }));
    await flushPromises();
    vi.advanceTimersByTime(3999);
    await flushPromises();
    expect(page.get('[data-test="meter"]').text()).toContain(TEXTS.broughtBack);

    vi.advanceTimersByTime(1);
    await flushPromises();
    expect(page.get('[data-test="meter"]').text()).not.toContain(TEXTS.broughtBack);
    expect(page.get('[data-test="meter"]').text()).toContain("312 / 2,000");
  });
});

describe("who may come to the island", () => {
  const PEOPLE = [
    { id: 4, name: "Martin" },
    { id: 7, name: "Jauffre" },
    { id: 9, name: "" },
  ];
  const BARRED = [
    { account: "6f1d2c9e-3b7a-4e0f-9a51-1c2d3e4f5a6b", name: "Griefer" },
    { account: "0a9b8c7d-6e5f-4a3b-8c2d-1e0f9a8b7c6d", name: "" },
  ];

  function sendAccess(state) {
    game.emit("Access", JSON.stringify({ ready: true, access: "private", arrival: false, barred: [], people: [], ...state }));
  }

  async function openAccess(state = {}) {
    await open();
    sendAccess(state);
    await openIsland();
    await openSection("access");
  }

  const sent = () => game.readSent("CreativeAccess");
  const person = (id) => page.get(`[data-player="${id}"]`);

  it("is a section of the panel once the game has it, with the mode the server says, its line and its row's", async () => {
    await open();
    await openIsland();
    await openSection("access");
    expect(page.find('[data-test="access"]').exists()).toBe(false);

    sendAccess({ access: "invited" });
    await flushPromises();

    const modes = page.findAll('[data-test="access-mode"]');
    expect(modes.map((each) => each.text())).toEqual(["Private", "Invite only", "Public"]);
    expect(modes.filter((each) => each.classes("picked")).map((each) => each.attributes("data-access"))).toEqual(["invited"]);
    expect(page.get('[data-test="access-note"]').text()).toBe(TEXTS.access.modes.invited.line);
    expect(page.get('[data-test="access-nobody"]').text()).toBe(TEXTS.access.nobody);
    expect(page.get('[data-test="island-access"]').text()).toBe(TEXTS.access.modes.invited.name);
    expect(page.find('[data-test="weather-section"]').exists()).toBe(false);
  });

  it("sends a mode at once when nobody would go home, and shows the one the server says, not the one picked", async () => {
    await openAccess();

    await page.get('[data-access="public"]').trigger("click");
    await page.get('[data-access="invited"]').trigger("click");

    expect(sent()).toEqual([
      ["access", "public"],
      ["access", "invited"],
    ]);
    expect(page.get('[data-access="private"]').classes()).toContain("picked");
    expect(page.find('[data-test="access-question"]').exists()).toBe(false);

    sendAccess({ access: "public" });
    await flushPromises();
    expect(page.get('[data-access="public"]').classes()).toContain("picked");
  });

  it("asks in the card before a mode that sends people home, and goes ahead only when told to", async () => {
    await openAccess({ access: "public", people: PEOPLE });

    await page.get('[data-access="private"]').trigger("click");
    expect(page.get('[data-test="access-question"]').text()).toContain(TEXTS.access.modeQuestion.private(3));
    await page.get('[data-test="access-cancel"]').trigger("click");
    expect(page.find('[data-test="access-question"]').exists()).toBe(false);
    expect(sent()).toEqual([]);

    await page.get('[data-access="invited"]').trigger("click");
    expect(page.get('[data-test="access-question"]').text()).toContain("3 people are on your island. Invite only sends home everyone you did not invite.");
    // The button names the act, as Make private does
    expect(page.get('[data-test="access-confirm"]').text()).toBe("Make invite only");
    await page.get('[data-test="access-confirm"]').trigger("click");

    expect(sent()).toEqual([["access", "invited"]]);
    expect(page.find('[data-test="access-question"]').exists()).toBe(false);
  });

  // A question that would send nobody home asks nothing: "0 people are on your island" is never said.
  it("counts in the question those still here, and lets it go once nobody is left or the server holds the mode", async () => {
    await openAccess({ access: "public", people: PEOPLE });

    await page.get('[data-access="private"]').trigger("click");
    sendAccess({ access: "public", people: PEOPLE.slice(1) });
    await flushPromises();
    expect(page.get('[data-test="access-question"]').text()).toContain(TEXTS.access.modeQuestion.private(2));

    sendAccess({ access: "public", people: [] });
    await flushPromises();
    expect(page.find('[data-test="access-question"]').exists()).toBe(false);

    sendAccess({ access: "public", people: PEOPLE });
    await flushPromises();
    await page.get('[data-access="invited"]').trigger("click");
    sendAccess({ access: "invited", people: PEOPLE });
    await flushPromises();
    expect(page.find('[data-test="access-question"]').exists()).toBe(false);
    expect(sent()).toEqual([]);

    await page.get('[data-access="private"]').trigger("click");
    sendAccess({ access: "invited", people: PEOPLE.slice(2) });
    await flushPromises();
    expect(page.get('[data-test="access-question"]').text()).toContain(TEXTS.access.modeQuestion.private(1));
  });

  it("lists who else is on the island, sends one home, and bars one after a question in their row", async () => {
    await openAccess({ access: "public", people: PEOPLE });

    expect(page.get('[data-test="access-count"]').text()).toBe("3");
    expect(page.findAll('[data-test="access-person"]').map((each) => each.find(".access-name").text())).toEqual(["Martin", "Jauffre", TEXTS.access.someone]);

    await person(4).get('[data-test="access-send-home"]').trigger("click");
    await person(7).get('[data-test="access-bar"]').trigger("click");
    expect(person(7).get('[data-test="access-bar-question"]').text()).toBe(TEXTS.access.barQuestion("Jauffre"));
    expect(sent()).toEqual([["send-home", "4"]]);

    await person(7).get('[data-test="access-bar-confirm"]').trigger("click");

    expect(sent()).toEqual([
      ["send-home", "4"],
      ["bar", "7"],
    ]);
    expect(person(7).find('[data-test="access-bar-question"]').exists()).toBe(false);
  });

  // A choice of the owner's stays theirs: a list that comes after the question was asked leaves it where it was, and
  // takes it away only with the guest it is about.
  it("keeps a question about a guest while others come and go, and lets it go with them", async () => {
    await openAccess({ access: "public", people: PEOPLE });
    await person(7).get('[data-test="access-bar"]').trigger("click");

    sendAccess({ access: "public", people: [...PEOPLE, { id: 12, name: "Baurus" }] });
    await flushPromises();
    expect(person(7).find('[data-test="access-bar-question"]').exists()).toBe(true);

    sendAccess({ access: "public", people: PEOPLE.filter((each) => each.id !== 7) });
    await flushPromises();
    expect(page.find('[data-test="access-bar-question"]').exists()).toBe(false);
    expect(sent()).toEqual([]);
  });

  it("keeps the barred under a short list, and takes a bar back from it", async () => {
    await openAccess({ barred: BARRED });

    // How many are banned, of how many an island keeps
    const toggle = page.get('[data-test="access-barred"]');
    expect(toggle.text()).toBe(TEXTS.access.barred(2, 100));
    expect(toggle.text()).toContain("2 of 100");
    expect(page.find('[data-test="access-bar-row"]').exists()).toBe(false);

    await toggle.trigger("click");
    const rows = page.findAll('[data-test="access-bar-row"]');
    expect(rows.map((each) => each.find(".access-name").text())).toEqual(["Griefer", TEXTS.access.someone]);
    await rows[0].get('[data-test="access-unbar"]').trigger("click");

    expect(sent()).toEqual([["unbar", BARRED[0].account]]);
  });

  it("offers no bar past the most an island keeps", async () => {
    const barred = Array.from({ length: 100 }, (_, index) => ({ account: `a${index}`, name: `B${index}` }));
    await openAccess({ access: "public", people: PEOPLE, barred });

    expect(person(4).get('[data-test="access-bar"]').attributes("disabled")).toBeDefined();
    expect(person(4).get('[data-test="access-send-home"]').attributes("disabled")).toBeUndefined();
  });

  it("sets where guests arrive to where the owner stands by a button that says so, says whether it is set, and resets it", async () => {
    await openAccess();

    expect(page.get('[data-test="arrival-line"]').text()).toBe(TEXTS.access.arrivalMiddle);
    expect(page.find('[data-test="arrival-reset"]').exists()).toBe(false);
    expect(page.get('[data-test="arrival-set"]').text()).toBe("Set arrival point here");
    await page.get('[data-test="arrival-set"]').trigger("click");

    sendAccess({ arrival: true });
    await flushPromises();
    expect(page.get('[data-test="arrival-line"]').text()).toBe(TEXTS.access.arrivalSet);
    await page.get('[data-test="arrival-reset"]').trigger("click");

    expect(sent()).toEqual([
      ["arrival", ""],
      ["reset-arrival", ""],
    ]);
  });

  it("says in the panel why the server refused", async () => {
    await openAccess();

    game.emit("Toast", "ArrivalOutside", "");
    await flushPromises();

    expect(page.get('[data-test="island-toast"]').text()).toBe(TEXTS.toasts.ArrivalOutside);
  });

  it("shows a seal or an open gate by the island card's name while others may come, and nothing while private", async () => {
    await open();
    expect(page.find('[data-test="island-open"]').exists()).toBe(false);

    sendAccess({ access: "public" });
    await flushPromises();
    expect(page.get('[data-test="island-open"]').attributes("data-icon")).toBe("public");

    sendAccess({ access: "invited" });
    await flushPromises();
    expect(page.get('[data-test="island-open"]').attributes("data-icon")).toBe("invited");

    sendAccess({ access: "private" });
    await flushPromises();
    expect(page.find('[data-test="island-open"]').exists()).toBe(false);

    game.emit("Access", JSON.stringify({ ready: false, access: "public", arrival: false, barred: [], people: [] }));
    await flushPromises();
    expect(page.find('[data-test="island-open"]').exists()).toBe(false);
  });

  it("says by whom a player was sent home, and as the owner when the server did not know their name", async () => {
    await open({ ...HUD, building: false });

    game.emit("Toast", "MadePrivate", "Valen");
    await flushPromises();
    expect(page.get('[data-test="toast"]').text()).toBe("Valen made their island private, so you are home.");

    game.emit("Toast", "SentHome", "");
    await flushPromises();
    expect(page.get('[data-test="toast"]').text()).toBe("The island's owner sent you home.");

    game.emit("Toast", "SentHome", "Valen of the Western Reach, Count");
    await flushPromises();
    expect(page.get('[data-test="toast"]').text()).toBe("Valen of the Western Re… sent you home.");
  });
});

describe("going to other islands", () => {
  const VALENS = "5b1f0c3e-7d2a-4c8e-9f60-1a2b3c4d5e6f";
  const ISLANDS = [
    { owner: VALENS, name: "Valen", weather: "fog", pieces: 1420, people: 3, ownerHere: true, ownerOnline: true, invited: true, coBuilder: false },
    { owner: "b2", name: "Martin", weather: "", pieces: 312, people: 0, ownerHere: false, ownerOnline: true, invited: false, coBuilder: true },
    { owner: "c3", name: "Jauffre", weather: "snow", pieces: 80, people: 31, ownerHere: false, invited: false, coBuilder: false },
  ];

  function sendIslands(state = {}) {
    game.emit("Islands", JSON.stringify({ ready: true, islands: ISLANDS, players: [], ...state }));
  }

  async function openVisit(hud = HUD) {
    await open(hud);
    await openIsland();
    await page.get('[data-test="tab-visit"]').trigger("click");
  }

  const cards = () => page.findAll('[data-test="visit-card"]');
  const sentVisits = () => game.readSent("CreativeVisit");

  it("asks for the islands as their tab shows, lists them as the game says, and a visit closes the panel", async () => {
    await openVisit();
    expect(sentVisits()).toEqual([["ask", ""]]);
    expect(page.find('[data-test="visit-unread"]').exists()).toBe(true);

    sendIslands();
    await flushPromises();

    expect(cards().map((each) => each.get('[data-test="visit-name"]').text())).toEqual(["Valen's island", "Martin's island", "Jauffre's island"]);
    expect(cards().map((each) => each.get('[data-test="visit-who"]').text())).toEqual(["Valen is here, 3 on the island", "Martin is away", "Jauffre is offline, 31 on the island"]);
    expect(cards()[0].text()).toContain("1,420 pieces");
    expect(cards()[0].find('[data-test="visit-invited"]').exists()).toBe(true);
    expect(cards()[1].find('[data-test="visit-co-builder"]').exists()).toBe(true);
    expect(cards()[0].get(".visit-banner").attributes("style")).toContain("/img/weather/fog.webp");
    expect(cards()[1].get(".visit-banner").attributes("style")).toBeUndefined();
    // How many, beside the tab's name
    expect(page.get('[data-test="island-visit"]').text()).toBe("3");

    await cards()[0].get('[data-test="visit-go"]').trigger("click");

    expect(sentVisits()).toEqual([
      ["ask", ""],
      ["visit", VALENS],
    ]);
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(1);
  });

  // The owner's place is always kept: 31 others on an island, and it takes nobody else.
  it("offers no visit to an island with 31 others on it, and asks again on Refresh", async () => {
    await openVisit();
    sendIslands();
    await flushPromises();

    expect(cards()[2].get('[data-test="visit-go"]').attributes("disabled")).toBeDefined();
    expect(cards()[2].get('[data-test="visit-go"]').text()).toBe(TEXTS.visits.full);

    await page.get('[data-test="visit-refresh"]').trigger("click");
    expect(sentVisits()).toEqual([
      ["ask", ""],
      ["ask", ""],
    ]);
  });

  it("says so with its icon when no island is open, and narrows the islands by their owner's name in a box of its own", async () => {
    await openVisit();
    sendIslands({ islands: [] });
    await flushPromises();

    expect(page.get('[data-test="visit-empty"]').text()).toBe(TEXTS.visits.empty);
    expect(page.get('[data-test="visit-empty"] .empty-icon').attributes("data-empty")).toBe("islands");
    // Nothing to narrow: no box
    expect(page.find('[data-test="visit-search"]').exists()).toBe(false);

    sendIslands();
    await flushPromises();
    const search = page.get('[data-test="visit-search"]');
    expect(search.attributes("placeholder")).toBe(TEXTS.visits.searchPlaceholder);
    await search.setValue("jauf");

    expect(page.find('[data-test="visit"]').exists()).toBe(true);
    expect(cards().map((each) => each.get('[data-test="visit-name"]').text())).toEqual(["Jauffre's island"]);
    await search.setValue("nobody");
    expect(page.get('[data-test="visit-nothing"]').text()).toBe(TEXTS.visits.nothingFound);
  });

  it("puts the way home first in the panel while away, and it closes the panel", async () => {
    await open({ ...HUD, mayBuild: false, building: false, role: "guest", owner: "Valen" });

    // The island's key says so in the row at the foot of the screen, before the panel is open, in the words of the
    // button it leads to
    const island = page.findAll('[data-test="hints"] .hint').find((hint) => hint.text().includes(TEXTS.acts.islandAway.does));
    expect(island.get("kbd").text()).toBe(TEXTS.islandKey);
    expect(TEXTS.acts.islandAway.does.toLowerCase()).toContain(TEXTS.visits.home.toLowerCase());

    await openIsland();

    // Whose island it is, over who is on it, as the island card over the panel says it
    expect(page.get('[data-test="here-whose"]').text()).toBe("On Valen's island");
    expect(page.get('[data-test="here-line"]').text()).toBe(TEXTS.here.guest);
    const buttons = page.get('[data-test="island-panel"]').findAll("button").map((each) => each.attributes("data-test"));
    expect(buttons.slice(0, 2)).toEqual(["go-home", "panel-close"]);
    await page.get('[data-test="go-home"]').trigger("click");

    // The islands to visit were asked for as the panel showed them
    expect(game.readSent("CreativeVisit")).toEqual([["ask", ""], ["home", ""]]);
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(1);
  });

  it("lists the islands to visit under who is on the island while away, with their own title and count, narrowed by words typed", async () => {
    await open({ ...HUD, mayBuild: false, building: false, role: "guest", owner: "Valen" });
    await openIsland();
    sendIslands();
    await flushPromises();

    expect(page.get('[data-test="visit-title"]').text()).toContain(TEXTS.visits.title);
    expect(page.get('[data-test="visit-count"]').text()).toBe("3");
    expect(cards()).toHaveLength(3);
    // Who is here comes before the islands
    const order = page.get('[data-test="island-panel"] .panel-body').findAll('[data-test="here"], [data-test="visit"]').map((each) => each.attributes("data-test"));
    expect(order).toEqual(["here", "visit"]);

    await page.get('[data-test="visit-search"]').setValue("maz");
    expect(cards()).toHaveLength(0);
    await page.get('[data-test="visit-search"]').setValue("mar");
    expect(cards().map((each) => each.get('[data-test="visit-name"]').text())).toEqual(["Martin's island"]);
  });

  it("shows on the island one is on who else is there, and as a co-builder whether one builds now", async () => {
    await open({ ...HUD, role: "coBuilder", owner: "Valen" });
    game.emit("Access", JSON.stringify({ ready: false, peopleReady: true, people: [{ id: 1, name: "Valen", role: "owner" }, { id: 3, name: "", role: "guest" }] }));
    await openIsland();

    expect(page.get('[data-test="here-line"]').text()).toBe(TEXTS.here.building("Valen"));
    expect(page.findAll('[data-test="here-person"]').map((each) => each.text())).toEqual(["ValenOwner", TEXTS.access.someone]);
    expect(page.get('[data-test="island-here"]').text()).toBe("2");
    // One who builds here now has the pieces a key away, and the window's way back says whose island this is
    expect(page.find('[data-test="to-pieces"]').exists()).toBe(true);
    await page.get('[data-test="to-pieces"]').trigger("click");
    expect(page.get('[data-test="to-island"]').text()).toBe(TEXTS.tabs.here);
    expect(page.find('[data-test="catalogue-guide"]').exists()).toBe(false);
    await page.get('[data-test="to-island"]').trigger("click");

    game.emit("Hud", JSON.stringify({ ...HUD, building: false, mayBuild: false, role: "coBuilder", owner: "Valen" }));
    await flushPromises();

    expect(page.get('[data-test="here-line"]').text()).toBe(TEXTS.here.waiting("Valen"));
    expect(page.find('[data-test="to-pieces"]').exists()).toBe(false);
  });

  it("names the island card for its owner, says in the chip what the player is on it, and shows a guest no count", async () => {
    const chip = () => page.find('[data-test="chip"]');
    const card = () => page.get('[data-test="meter"] .meter-name').text();
    const count = () => page.find('[data-test="meter"] .meter-count');

    await open({ ...HUD, building: false, flying: false });
    expect([chip().exists(), card()]).toEqual([false, TEXTS.island]);
    expect(count().text()).toBe("312 / 2,000");

    game.emit("Hud", JSON.stringify({ ...HUD, building: false, flying: false, mayBuild: false, role: "guest", owner: "Valen" }));
    await flushPromises();
    expect([chip().text(), card()]).toEqual([TEXTS.visiting, "Valen's island"]);
    // A guest cannot build: no count against the island's most, and no bar
    expect(count().exists()).toBe(false);
    expect(page.find('[data-test="meter"] .meter-track').exists()).toBe(false);
    // One who may not build has the island's key, where the way home is, and the photo mode, and no B
    const row = page.get('[data-test="hints"]');
    expect(row.findAll(".hint-does").map((each) => each.text())).toEqual([TEXTS.acts.islandAway.does, TEXTS.acts.photo.does, TEXTS.acts.allKeys.does]);
    expect(row.findAll("kbd").map((each) => each.text())).toEqual([TEXTS.islandKey, "F10", "H"]);

    // A co-builder may build: the count is theirs to mind too
    game.emit("Hud", JSON.stringify({ ...HUD, building: false, flying: false, role: "coBuilder", owner: "Valen" }));
    await flushPromises();
    expect(chip().text()).toBe(TEXTS.coBuilding);
    expect(count().text()).toBe("312 / 2,000");
    expect(page.get('[data-test="hints"]').findAll(".hint-does").map((each) => each.text())).toEqual([TEXTS.acts.build.does, TEXTS.acts.islandAway.does, TEXTS.acts.allKeys.does]);

    game.emit("Hud", JSON.stringify({ ...HUD, flying: false, role: "coBuilder", owner: "Valen" }));
    await flushPromises();
    expect(chip().text()).toBe(TEXTS.coBuilding);
    expect(page.findAll(".corner-left .chip")).toHaveLength(1);
  });

  it("says an invitation at the top of the screen for twenty seconds, with the keys that reach the islands", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open({ ...HUD, building: false });

    game.emit("Invited", "Valen");
    await flushPromises();

    expect(page.get('[data-test="invitation"]').text()).toContain(TEXTS.invitation("Valen"));
    expect(page.findAll('[data-test="invitation"] kbd').map((each) => each.text())).toEqual([TEXTS.islandKey]);
    expect(page.get('[data-test="invitation"]').text()).toContain(TEXTS.invitationHow);

    vi.advanceTimersByTime(19_999);
    await flushPromises();
    expect(page.find('[data-test="invitation"]').exists()).toBe(true);
    vi.advanceTimersByTime(1);
    await flushPromises();
    expect(page.find('[data-test="invitation"]').exists()).toBe(false);
  });

  it("says under the island card who came, and nobody for the first list after a load", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open();
    const people = (list) => game.emit("Access", JSON.stringify({ ready: false, peopleReady: true, people: list }));

    people([{ id: 4, name: "Martin", role: "guest" }]);
    await flushPromises();
    expect(page.find('[data-test="came"]').exists()).toBe(false);

    people([{ id: 4, name: "Martin", role: "guest" }, { id: 7, name: "Jauffre", role: "guest" }]);
    await flushPromises();
    expect(page.get('[data-test="came"]').text()).toBe("Jauffre joined");

    vi.advanceTimersByTime(4000);
    await flushPromises();
    expect(page.find('[data-test="came"]').exists()).toBe(false);
  });

  it("says over the game whether a co-builder may build, by the owner's name", async () => {
    await open();

    game.emit("Toast", "OwnerLeft", "Valen");
    await flushPromises();

    expect(page.get('[data-test="toast"]').text()).toBe("Valen left. You can build again when they return.");
  });

  // A co-builder picks too few pieces for it.
  it("offers no Select all in the precise tool to one who picks fewer than a message carries", async () => {
    await open();
    const precise = (most) => game.emit("Precise", JSON.stringify({ on: true, looking: false, most, picked: [], primary: "", gizmo: "move", grid: 1, turn: 15, lift: 25 }));

    precise(20);
    await flushPromises();
    expect(page.find('[data-test="precise-all"]').exists()).toBe(false);
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "a", ctrlKey: true }));
    expect(game.readSent("PreciseDo").filter(([action]) => action === "all")).toEqual([]);

    precise(250);
    await flushPromises();
    expect(page.find('[data-test="precise-all"]').exists()).toBe(true);
  });
});

describe("co-builders and invitations on the access card", () => {
  const PEOPLE = [
    { id: 4, name: "Martin", role: "guest" },
    { id: 7, name: "Jauffre", role: "coBuilder" },
  ];

  async function openAccess(state = {}, players = []) {
    await open();
    game.emit("Access", JSON.stringify({ ready: true, access: "public", arrival: false, barred: [], coBuilders: [], peopleReady: true, people: PEOPLE, ...state }));
    game.emit("Islands", JSON.stringify({ ready: true, islands: [], players }));
    await openIsland();
    await openSection("access");
  }

  const sent = () => game.readSent("CreativeAccess");
  const row = (id) => page.get(`[data-test="access-person"][data-player="${id}"]`);

  it("asks for who is connected as it shows, and no longer says that going elsewhere is not in", async () => {
    await openAccess();

    expect(game.readSent("CreativeVisit")).toEqual([["ask", ""]]);
    expect(page.get('[data-test="access"]').text()).not.toContain("not in yet");
  });

  it("lets a guest build from their row by a box that is ticked or not, or no longer, as the server says them", async () => {
    await openAccess();

    expect(row(4).get('[data-test="access-co-builder"]').classes()).not.toContain("on");
    expect(row(7).get('[data-test="access-co-builder"]').classes()).toContain("on");
    expect(row(4).get('[data-test="access-co-builder"]').attributes("aria-checked")).toBe("false");
    expect(row(7).get('[data-test="access-co-builder"]').attributes("aria-checked")).toBe("true");
    expect(row(4).find('[data-test="access-co-builder"] .toggle-box path').exists()).toBe(false);
    expect(row(7).find('[data-test="access-co-builder"] .toggle-box path').exists()).toBe(true);

    await row(4).get('[data-test="access-co-builder"]').trigger("click");
    await row(7).get('[data-test="access-co-builder"]').trigger("click");

    expect(sent()).toEqual([
      ["co-builder-on", "4"],
      ["co-builder-off", "7"],
    ]);
  });

  it("keeps the co-builders under a short list, those offline greyed, and removes one by its Remove button", async () => {
    await openAccess({
      coBuilders: [
        { account: "a1", name: "Jauffre", online: true },
        { account: "b2", name: "Baurus", online: false },
      ],
    });

    await page.get('[data-test="access-co-builders"]').trigger("click");
    const rows = page.findAll('[data-test="access-co-builder-row"]');
    expect(page.get('[data-test="access-co-builders"]').text()).toBe(TEXTS.access.coBuilders(2, 16));
    expect(page.get('[data-test="access-co-builders"]').text()).toContain("2 of 16");
    expect(rows[1].text()).toContain("offline");
    expect(rows[1].get(".access-name").classes()).toContain("quiet");

    expect(rows[1].get('[data-test="access-remove"]').text()).toBe("Remove");
    await rows[1].get('[data-test="access-remove"]').trigger("click");

    expect(sent()).toEqual([["co-builder-remove", "b2"]]);
  });

  it("lets co-builders build while the owner is away, as a new island does, by a switch that says On or Off", async () => {
    await openAccess();

    const button = page.get('[data-test="access-alone"]');
    expect(page.get('[data-test="access-alone-name"]').text()).toBe(TEXTS.access.alone);
    // A switch, drawn and said as one: a track with its knob, the word for how it stands, and no button's look
    expect(button.attributes("role")).toBe("switch");
    expect(button.attributes("aria-checked")).toBe("true");
    expect(button.find(".switch-track .switch-knob").exists()).toBe(true);
    expect(button.classes()).not.toContain("backup-button");
    expect(button.classes()).toContain("on");
    expect(page.get('[data-test="access-alone-word"]').text()).toBe("On");
    await button.trigger("click");
    expect(sent()).toEqual([["co-builders-alone", "off"]]);

    game.emit("Access", JSON.stringify({ ready: true, access: "public", arrival: false, coBuildersAlone: false, barred: [], coBuilders: [], peopleReady: true, people: PEOPLE }));
    await flushPromises();
    expect(page.get('[data-test="access-alone"]').classes()).not.toContain("on");
    expect(page.get('[data-test="access-alone"]').attributes("aria-checked")).toBe("false");
    expect(page.get('[data-test="access-alone-word"]').text()).toBe("Off");
    await page.get('[data-test="access-alone"]').trigger("click");
    expect(sent()).toEqual([
      ["co-builders-alone", "off"],
      ["co-builders-alone", "on"],
    ]);
  });

  it("offers to let nobody more build past the most co-builders", async () => {
    await openAccess({ coBuilders: Array.from({ length: 16 }, (_, at) => ({ account: `a${at}`, name: "", online: false })) });

    expect(row(4).get('[data-test="access-co-builder"]').attributes("disabled")).toBeDefined();
    expect(row(7).get('[data-test="access-co-builder"]').attributes("disabled")).toBeUndefined();
  });

  it("invites a connected player who is not on the island, once, and nobody while the island is private", async () => {
    await openAccess({}, [
      { id: 4, name: "Martin" },
      { id: 12, name: "Baurus" },
      { id: 15, name: "" },
    ]);

    const invites = () => page.findAll('[data-test="access-invite-row"]');
    expect(invites().map((each) => each.get(".access-name").text())).toEqual(["Baurus", TEXTS.access.someone]);

    await invites()[0].get('[data-test="access-invite"]').trigger("click");
    await invites()[0].get('[data-test="access-invite"]').trigger("click");

    expect(sent()).toEqual([["invite", "12"]]);
    // For how long the invitation waits is said on the button that sent it
    expect(invites()[0].get('[data-test="access-invite"]').text()).toBe("Invited, 5 min");
    expect(invites()[1].get('[data-test="access-invite"]').text()).toBe(TEXTS.access.invite);
    expect(page.find('[data-test="access-invite-private"]').exists()).toBe(false);

    game.emit("Access", JSON.stringify({ ready: true, access: "private", arrival: false, barred: [], coBuilders: [], peopleReady: true, people: [] }));
    await flushPromises();
    expect(invites()[1].get('[data-test="access-invite"]').attributes("disabled")).toBeDefined();
    expect(page.get('[data-test="access-invite-private"]').text()).toBe(TEXTS.access.invitePrivate);
  });

  it("says in one line that nobody is connected, with no list and no button", async () => {
    await openAccess({}, [{ id: 4, name: "Martin" }]);

    const part = page.get('[data-test="access-invite-part"]');
    expect(part.get('[data-test="access-nobody-online"]').text()).toBe(TEXTS.access.nobodyOnline);
    expect(part.findAll("p")).toHaveLength(1);
    expect(part.find('[data-test="access-invite"]').exists()).toBe(false);
  });
});

describe("the account's own pieces", () => {
  const WALL = "StoneWall01";
  const BRAZIER = "Brazier02";
  const COLUMN = "ARColumn01";

  async function sendAccount(lists) {
    game.emit("Account", JSON.stringify({ ready: true, favourites: [], recent: [], ...lists }));
    await flushPromises();
  }

  const tileNames = () => page.findAll('[data-test="tile"] .tile-name').map((name) => name.text());

  it("offer no star and no list before the server has sent them", async () => {
    await open();
    await openCatalogue();

    expect(page.find('[data-test="star"]').exists()).toBe(false);
    expect(page.find('[data-test="favourites"]').exists()).toBe(false);
  });

  it("star a piece from its tile without taking it, and show it gold and counted once the game says so", async () => {
    await open();
    await sendAccount({ recent: [WALL] });
    await openCatalogue();
    await page.get('[data-test="recent"]').trigger("click");

    const tile = page.get('[data-test="tile"]');
    await tile.get('[data-test="star"]').trigger("click");

    expect(game.readSent("CreativeFavourite")).toEqual([[WALL, true]]);
    expect(game.readSent("CreativeCloseCatalogue")).toEqual([]);

    await sendAccount({ favourites: [WALL], recent: [WALL] });

    expect(page.get('[data-test="star"]').classes()).toContain("on");
    expect(page.get('[data-test="favourites"]').text()).toContain("1");
  });

  it("list Favourites the newest first, and keep one taken away there dimmed until another pack opens", async () => {
    await open();
    await sendAccount({ favourites: [BRAZIER, WALL] });
    await openCatalogue();

    await page.get('[data-test="favourites"]').trigger("click");
    expect(tileNames()).toEqual(["Brazier 02", "Stone Wall 01"]);

    await page.findAll('[data-test="star"]')[0].trigger("click");
    expect(game.readSent("CreativeFavourite")).toEqual([[BRAZIER, false]]);
    await sendAccount({ favourites: [WALL] });

    expect(tileNames()).toEqual(["Brazier 02", "Stone Wall 01"]);
    expect(page.findAll('[data-test="tile"]')[0].classes()).toContain("unstarred");

    await page.findAll('[data-test="pack"]')[0].trigger("click");
    await page.get('[data-test="favourites"]').trigger("click");
    expect(tileNames()).toEqual(["Stone Wall 01"]);
  });

  it("list Recently used as the server says, the last first, and search inside it", async () => {
    await open();
    await sendAccount({ recent: [COLUMN, WALL, BRAZIER] });
    await openCatalogue();

    await page.get('[data-test="recent"]').trigger("click");
    expect(tileNames()).toEqual(["Column 01", "Stone Wall 01", "Brazier 02"]);

    await page.get('[data-test="search"]').setValue("wall");
    expect(tileNames()).toEqual(["Stone Wall 01"]);
  });

  it("say how an empty list fills, and offer every piece when a search finds nothing in one", async () => {
    await open();
    await sendAccount({ favourites: [WALL] });
    await openCatalogue();

    await page.get('[data-test="recent"]').trigger("click");
    expect(page.get('[data-test="nothing"]').text()).toBe(TEXTS.recentEmpty);

    await page.get('[data-test="favourites"]').trigger("click");
    await page.get('[data-test="search"]').setValue("brazier");
    expect(page.get('[data-test="nothing"]').text()).toContain(TEXTS.listNothing);

    await page.get('[data-test="search-all"]').trigger("click");
    expect(page.findAll('[data-test="tile"]').length).toBeGreaterThan(0);
    expect(page.get('[data-test="search"]').element.value).toBe("brazier");

    await sendAccount({ favourites: [] });
    await page.get('[data-test="search"]').setValue("");
    await page.get('[data-test="favourites"]').trigger("click");
    expect(page.get('[data-test="nothing"]').text()).toBe(TEXTS.favouritesEmpty);
    expect(page.get('[data-test="nothing"] .empty-icon').attributes("data-empty")).toBe("favourites");
  });

  it("refuse a star past the most favourites with a line over the grid", async () => {
    await open();
    await sendAccount({ favourites: Array.from({ length: 200 }, (_, index) => `Gone${index}`) });
    await openCatalogue();

    await page.get('[data-test="star"]').trigger("click");

    expect(game.readSent("CreativeFavourite")).toEqual([]);
    expect(page.get('[data-test="favourites-full"]').text()).toBe(TEXTS.favouritesFull(200));
  });
});

describe("the saved groups", () => {
  const GROUPS = [
    { id: 9, name: "Gatehouse bay", cover: "CastleInt4way", pieces: 14, size: [620, 400, 550] },
    { id: 4, name: "Street lamp", cover: "Brazier02", pieces: 2, size: [40, 40, 300] },
    { id: 2, name: "Ayleid stair", cover: "ARColumn01", pieces: 31, size: [1280, 640, 900] },
  ];

  async function sendGroups(groups = GROUPS) {
    game.emit("Groups", JSON.stringify({ ready: true, groups }));
    await flushPromises();
  }

  async function openGroups(groups = GROUPS) {
    await open();
    await sendGroups(groups);
    await openCatalogue();
    await page.get('[data-test="groups"]').trigger("click");
  }

  const card = (id) => page.get(`[data-group="${id}"]`);
  const sent = () => game.readSent("CreativeGroup");

  it("are not in Yours before the game has them", async () => {
    await open();
    await openCatalogue();

    expect(page.find('[data-test="groups"]').exists()).toBe(false);
  });

  it("list the account's groups the newest first, each with its largest piece's picture, its size and its pieces", async () => {
    await openGroups();

    expect(page.get('[data-test="groups"]').text()).toContain("3");
    expect(page.get('[data-test="found"]').text()).toBe(TEXTS.groups.count(3));
    expect(page.findAll('[data-test="group-name"]').map((name) => name.text())).toEqual(["Gatehouse bay", "Street lamp", "Ayleid stair"]);
    expect(card(9).get('[data-test="group-meta"]').text()).toBe("6.2 x 4.0 x 5.5 m");
    expect(card(9).text()).toContain(TEXTS.groups.pieces(14));
    expect(card(9).find(".thumb img").exists()).toBe(true);
    expect(page.find('[data-test="filters"]').isVisible()).toBe(false);
  });

  it("take a group in hand with a click on its card, and close the catalogue", async () => {
    await openGroups();

    await card(4).trigger("click");

    expect(sent()).toEqual([["take", 4, ""]]);
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(1);
    expect(game.readSent("CreativeSlot")).toEqual([]);
  });

  it("find a group by the words of its name", async () => {
    await openGroups();

    await page.get('[data-test="search"]').setValue("lamp");
    expect(page.findAll('[data-test="group-name"]').map((name) => name.text())).toEqual(["Street lamp"]);

    await page.get('[data-test="search"]').setValue("tower");
    expect(page.get('[data-test="nothing"]').text()).toBe(TEXTS.groups.nothingFound);
  });

  it("rename a group in its card on Enter, and keep it on Esc without closing the catalogue", async () => {
    await openGroups();

    await card(9).get('[data-test="group-rename"]').trigger("click");
    const box = card(9).get('[data-test="group-name-box"]');
    expect(box.element.value).toBe("Gatehouse bay");
    expect(box.attributes("maxlength")).toBe("40");
    expect(document.activeElement).toBe(box.element);
    await card(9).trigger("click");
    expect(sent()).toEqual([]);

    await box.trigger("keydown", { key: "Escape" });
    expect(card(9).find('[data-test="group-name-box"]').exists()).toBe(false);
    expect(game.readSent("CreativeCloseCatalogue")).toEqual([]);

    await card(9).get('[data-test="group-rename"]').trigger("click");
    await card(9).get('[data-test="group-name-box"]').setValue("  West gate ");
    await card(9).get('[data-test="group-name-box"]').trigger("keydown", { key: "Enter" });

    expect(sent()).toEqual([["rename", 9, "West gate"]]);
  });

  it("ask before deleting a group, and say that the pieces on the island stay", async () => {
    await openGroups();

    await card(4).get('[data-test="group-delete"]').trigger("click");
    expect(card(4).get('[data-test="group-question"]').text()).toBe(TEXTS.groups.deleteQuestion("Street lamp"));
    await card(4).get('[data-test="group-keep"]').trigger("click");
    expect(sent()).toEqual([]);

    await card(4).get('[data-test="group-delete"]').trigger("click");
    await card(4).get('[data-test="group-confirm"]').trigger("click");
    expect(sent()).toEqual([["delete", 4, ""]]);

    await sendGroups([GROUPS[0], GROUPS[2]]);
    expect(page.find('[data-group="4"]').exists()).toBe(false);
  });

  it("say how a group is made when there is none, with its icon", async () => {
    await openGroups([]);

    expect(page.get('[data-test="nothing"]').text()).toBe(TEXTS.groups.empty);
    expect(page.get('[data-test="nothing"] .empty-icon').attributes("data-empty")).toBe("groups");
  });

  it("leave their view for every piece when they count as unread again", async () => {
    await openGroups();

    game.emit("Groups", JSON.stringify({ ready: false, groups: [] }));
    await flushPromises();

    expect(page.find('[data-test="saved-groups"]').exists()).toBe(false);
    expect(page.findAll('[data-test="tile"]').length).toBeGreaterThan(0);
  });

  it("show a group in hand by its name and pieces over the bar, with the chips and the acts that apply to it, and on the island card how full the island would be", async () => {
    await open({ ...HUD, held: "", slot: -1, group: "Gatehouse bay", groupPieces: 14, lift: 91 });

    expect(page.get('[data-test="group-in-hand"]').text()).toBe("Gatehouse bay, 14 pieces");
    expect(page.get('[data-test="meter"]').text()).toContain("312 + 14 / 2,000");
    // It stands upright at its pieces' own sizes: the grid and its height alone, and R resets nothing of it
    expect(page.findAll('[data-test="chips"] .hand-chip').map((each) => each.attributes("data-chip"))).toEqual(["grid", "height"]);
    expect(page.get('[data-test="chips"] [data-chip="height"]').classes()).toContain("lit");
    expect(page.find('[data-test="reset-piece"]').exists()).toBe(false);
    expect(page.get('[data-test="aim-differs"]').text()).toBe("+91 cm");
    const acts = TEXTS.acts;
    expect(page.findAll('[data-test="hints"] .hint-does').map((each) => each.text())).toEqual(
      [acts.placeGroup, acts.letGo, acts.rotate, acts.pickPlaced, acts.undo, acts.allKeys].map((act) => act.does),
    );

    // From above the precise tool is not at hand
    game.emit("Hud", JSON.stringify({ ...HUD, overview: true, flying: false, held: "", slot: -1, group: "Gatehouse bay", groupPieces: 14 }));
    await flushPromises();
    expect(page.get('[data-test="hints"]').text()).not.toContain(acts.pickPlaced.does);
  });

  it("show a piece being moved by a word before its name, with what the buttons do then and every chip of a piece", async () => {
    await open({ ...HUD, slot: -1, held: "CastleInt4way", moving: true });

    expect(page.get('[data-test="hand"] .hand-moving').text()).toBe(TEXTS.moving);
    expect(page.get('[data-test="hand-name"]').text()).toBe("Castle Interior 4 Way");
    const acts = TEXTS.acts;
    expect(page.findAll('[data-test="hints"] .hint-does').map((each) => each.text())).toEqual([acts.putDown, acts.putBack, acts.rotate, acts.undo, acts.allKeys].map((act) => act.does));
    // The left click places the piece where it hangs, the right one cancels the move: the words of the card of all keys
    expect([acts.putDown.does, acts.putBack.does, acts.letGo.does]).toEqual(["Place", "Cancel", "Cancel"]);
    expect([TEXTS.keyCard.rows.place.does, TEXTS.keyCard.rows.letGo.does]).toEqual(["Place", "Cancel"]);
    expect(page.findAll('[data-test="chips"] .hand-chip').map((each) => each.attributes("data-chip"))).toEqual(["grid", "snap", "height", "size"]);
  });

  it("say how much room the island lacks for a group that does not fit, and else that it cannot stand there", async () => {
    await open({ ...HUD, held: "", slot: -1, group: "Gatehouse bay", groupPieces: 14, count: 1995, fits: false });

    expect(page.get('[data-test="unfit"]').text()).toBe("Needs 14, room for 5");
    expect(page.get(".reticle").classes()).toContain("unfit");

    game.emit("Hud", JSON.stringify({ ...HUD, held: "", slot: -1, group: "Gatehouse bay", groupPieces: 14, fits: false }));
    await flushPromises();
    expect(page.get('[data-test="unfit"]').text()).toBe(TEXTS.cannotStand);
  });

  describe("saved from the precise tool", () => {
    const PICKED = Array.from({ length: 14 }, (_, index) => index + 1);
    const PRECISE = {
      on: true, looking: false, picked: PICKED, primary: "StoneWall01", collides: true, gizmo: "move", along: false,
      grid: 1, turn: 15, lift: 25, size: [620, 400, 550],
    };

    async function openPrecise(state = PRECISE, groups = GROUPS) {
      await open();
      await sendGroups(groups);
      game.emit("Precise", JSON.stringify(state));
      game.emit("PrecisePieces", JSON.stringify([[3, "StoneWall01"]]));
      await flushPromises();
    }

    it("offer the next free name, selected, and how many pieces and how big, and send the name on Enter", async () => {
      await openPrecise(PRECISE, [...GROUPS, { ...GROUPS[0], id: 1, name: "Group 4" }]);

      await page.get('[data-test="precise-save-group"]').trigger("click");
      const box = page.get('[data-test="group-name"]');
      expect(box.element.value).toBe("Group 5");
      expect(document.activeElement).toBe(box.element);
      expect(box.element.selectionStart).toBe(0);
      expect(box.element.selectionEnd).toBe("Group 5".length);
      expect(page.get('[data-test="group-meta"]').text()).toBe("14 pieces, 6.2 x 4.0 x 5.5 m");

      await box.setValue("  Gatehouse bay ");
      await box.trigger("keydown", { key: "Enter" });

      expect(sent()).toEqual([["save", 0, "Gatehouse bay"]]);
      expect(page.find('[data-test="save-group"]').exists()).toBe(false);
    });

    it("open on Ctrl+G, and close on Esc without letting go of what is picked", async () => {
      await openPrecise();

      window.dispatchEvent(new KeyboardEvent("keydown", { key: "g", ctrlKey: true }));
      await flushPromises();
      expect(page.find('[data-test="save-group"]').exists()).toBe(true);

      await page.get('[data-test="group-name"]').trigger("keydown", { key: "Escape" });

      expect(page.find('[data-test="save-group"]').exists()).toBe(false);
      expect(game.readSent("PreciseDo")).toEqual([]);
      expect(sent()).toEqual([]);
    });

    it.each([
      [[3], GROUPS, TEXTS.precise.pickToSave(2, 250)],
      [Array.from({ length: 251 }, (_, index) => index), GROUPS, TEXTS.precise.tooManyToSave(251, 250)],
      [PICKED, Array.from({ length: 50 }, (_, index) => ({ ...GROUPS[0], id: index + 1 })), TEXTS.precise.groupsFull(50)],
    ])("say why %#: the button stays, and Ctrl+G opens nothing", async (picked, groups, why) => {
      await openPrecise({ ...PRECISE, picked }, groups);

      expect(page.get('[data-test="precise-save-group"]').attributes("disabled")).toBeDefined();
      expect(page.get('[data-test="precise-save-why"]').text()).toBe(why);
      window.dispatchEvent(new KeyboardEvent("keydown", { key: "g", ctrlKey: true }));
      await flushPromises();
      expect(page.find('[data-test="save-group"]').exists()).toBe(false);
    });

    it("say that the server kept a group, over the precise tool", async () => {
      await openPrecise();

      game.emit("Toast", "GroupSaved");
      await flushPromises();

      expect(page.get('[data-test="toast"]').text()).toBe(TEXTS.toasts.GroupSaved);
    });
  });
});

describe("the catalogue", () => {
  const KIND_IDS = Object.keys(TEXTS.kinds);

  // A click on a set of the left column, by its name.
  async function pickSet(name) {
    await page.findAll('[data-test="pack"]').find((pack) => pack.get(".yours-name").text() === name).trigger("click");
  }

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
    expect(page.findAll('[data-test="tile"] .tile-name').map((name) => name.text())).toContain("Stone Wall Gate 01");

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
    // Under Everything there is nowhere wider to look.
    expect(page.find('[data-test="search-all"]').exists()).toBe(false);
  });

  it("offers every piece when a search finds nothing in a set", async () => {
    await open();
    await openCatalogue();
    await pickSet("Ships");

    await page.get('[data-test="search"]').setValue("chandelier");
    expect(page.findAll('[data-test="tile"]')).toHaveLength(0);
    await page.get('[data-test="search-all"]').trigger("click");

    expect(page.findAll('[data-test="pack"]')[0].classes()).toContain("picked");
    expect(page.findAll('[data-test="tile"]').length).toBeGreaterThan(0);
  });

  // The left column says where a piece is from, the chips what it is: no word stands in both.
  it("lists the sets on the left and the kinds on the chips, with no word in both", async () => {
    await open();
    await openCatalogue();

    const sets = page.findAll('[data-test="pack"] .yours-name').map((each) => each.text());
    const kinds = page.findAll('[data-test="kind"]').map((each) => each.text().replace(/[\d,]+$/, "").trim());

    expect(page.findAll(".packs-label").map((each) => each.text()).slice(-2)).toEqual([TEXTS.atmosphere, TEXTS.sets]);
    expect(sets).toEqual([
      TEXTS.everyPack, "Fort ruins", "Ayleid ruins", "Castles", "Imperial City", "Towns and farms", "House kits", "Upper-class homes", "Middle-class homes",
      "Lower-class homes", "Temples and graves", "Caves and mines", "Prison and sewers", "Planes of Oblivion", "Shivering Isles", "Ships", "Wilderness", "General",
    ]);
    expect(kinds).toEqual([TEXTS.anyKind, ...Object.values(TEXTS.kinds)]);
    expect(sets.filter((set) => kinds.includes(set))).toEqual([]);
    // The effects are of no set and no kind of piece: their row stands over the sets, and their word on no chip.
    expect(page.get('[data-test="effects"] .yours-name').text()).toBe("Effects");
    expect(sets).not.toContain("Effects");
    expect(kinds).not.toContain("Effects");
    // Each set has an icon of its own, but the general one, which has the dots.
    expect(page.findAll('[data-test="pack"] [data-test="pack-icon"]').filter((icon) => icon.classes("dots"))).toHaveLength(1);
  });

  it("shows on each kind's chip how many pieces it would show, for everything and for a set", async () => {
    await open();
    await openCatalogue();
    const countOn = (kind) => Number(page.get(`[data-kind="${kind}"] .chip-count`).text().replace(/\D/g, ""));
    const shown = () => Number(page.get('[data-test="found"]').text().replace(/\D/g, ""));

    const everyChair = countOn("furniture");
    expect(everyChair).toBeGreaterThan(400);
    // Every piece has a chip of its kind. The effects have none here: their chips are in their own place.
    const effects = Number(page.get('[data-test="effects"] .pack-count').text().replace(/\D/g, ""));
    expect(effects).toBeGreaterThan(100);
    expect(KIND_IDS.reduce((sum, kind) => sum + countOn(kind), 0)).toBe(shown() - effects);

    // Everything and a kind: every piece of that kind, whatever set it is of.
    await page.get('[data-kind="furniture"]').trigger("click");
    expect(shown()).toBe(everyChair);

    // A set and a kind: the castles' doors.
    await pickSet("Castles");
    const castleDoors = countOn("doors");
    expect(castleDoors).toBeGreaterThan(0);
    expect(countOn("furniture")).toBeLessThan(everyChair);
    await page.get('[data-kind="doors"]').trigger("click");
    expect(shown()).toBe(castleDoors);

    // The words searched count too.
    await page.get('[data-test="search"]').setValue("gate");
    expect(countOn("doors")).toBeLessThan(castleDoors);
    expect(shown()).toBe(countOn("doors"));
  });

  it("lays a chip flat that would show nothing, and keeps the picked one to let go of", async () => {
    await open();
    await openCatalogue();
    const chip = (kind) => page.get(`[data-kind="${kind}"]`);

    await pickSet("Wilderness");

    // The wilderness has plants and rocks, and no door.
    expect(chip("doors").attributes("disabled")).toBeDefined();
    expect(chip("doors").classes()).toContain("none");
    expect(chip("doors").get(".chip-count").text()).toBe("0");
    expect(chip("plants").attributes("disabled")).toBeUndefined();
    await chip("doors").trigger("click");
    expect(chip("doors").classes()).not.toContain("picked");

    // A kind picked elsewhere stays to be let go of, though this set has none of it.
    await pickSet("Castles");
    await chip("doors").trigger("click");
    await pickSet("Wilderness");
    expect(chip("doors").classes()).toContain("picked");
    expect(chip("doors").attributes("disabled")).toBeUndefined();
    expect(page.findAll('[data-test="tile"]')).toHaveLength(0);
    await page.findAll('[data-test="kind"]')[0].trigger("click");
    expect(page.findAll('[data-test="tile"]').length).toBeGreaterThan(0);

    // A part of a house kit has no size the catalogue knows: in the kits, no size's chip would show any.
    await pickSet("House kits");
    expect(page.findAll('[data-test="size"]').slice(1).every((each) => each.attributes("disabled") !== undefined)).toBe(true);
  });

  it("gives the effects a place of their own over the sets, with chips for what an effect shows and how big it looks", async () => {
    await open();
    await openCatalogue();
    const chips = (test) => page.findAll(`[data-test="${test}"]`).map((each) => each.text().replace(/[\d,]+$/, "").trim());
    const shown = () => Number(page.get('[data-test="found"]').text().replace(/\D/g, ""));
    const row = () => page.get('[data-test="effects"]');
    const count = Number(row().get(".pack-count").text());

    await page.get('[data-kind="furniture"]').trigger("click");
    await page.get('[data-sort="used"]').trigger("click");
    await row().trigger("click");

    expect(row().classes()).toContain("picked");
    expect(page.get('[data-test="found"]').text()).toBe(TEXTS.effectsFound(count));
    expect(page.findAll('[data-test="tile"]').length).toBeGreaterThan(0);
    // Their own chips, with none picked: a kind of piece kept from the sets would show nothing here.
    expect(chips("kind")).toEqual([TEXTS.anyKind, ...Object.values(TEXTS.effectKinds)]);
    expect(page.findAll('[data-test="kind"]')[0].classes()).toContain("picked");
    expect(chips("size")).toEqual([TEXTS.anySize, ...Object.values(TEXTS.effectSizes)]);
    expect(page.findAll('[data-test="size"]').every((each) => each.attributes("disabled") === undefined)).toBe(true);
    // The game's world places no effect: that order is not on offer, and the catalogue's own stands in its place.
    expect(page.findAll('[data-test="sort-option"]').map((each) => each.text())).toEqual([TEXTS.sort.byKind, TEXTS.sort.options.name, TEXTS.sort.options.small]);
    expect(page.get('[data-sort="set"]').attributes("aria-checked")).toBe("true");
    // An effect has no measure and is of no part: its tile says its name alone.
    expect(page.find('[data-test="tile-size"]').exists()).toBe(false);
    expect(page.find('[data-test="tile-from"]').exists()).toBe(false);

    const fires = Number(page.get('[data-kind="fire"] .chip-count').text());
    await page.get('[data-kind="fire"]').trigger("click");
    expect(shown()).toBe(fires);
    expect(fires).toBeLessThan(count);
    await page.get('[data-test="search"]').setValue("torch");
    expect(shown()).toBeLessThan(fires);
    expect(shown()).toBeGreaterThan(0);

    // Back among the sets: the pieces' chips again, none picked, and the order picked before.
    await page.get('[data-test="search"]').setValue("");
    await pickSet("Castles");
    expect(chips("kind")).toEqual([TEXTS.anyKind, ...Object.values(TEXTS.kinds)]);
    expect(page.findAll('[data-test="kind"]')[0].classes()).toContain("picked");
    expect(page.get('[data-sort="used"]').attributes("aria-checked")).toBe("true");

    // Under Everything an effect is found by the search, and says where it is from as a piece does.
    await pickSet(TEXTS.everyPack);
    await page.get('[data-test="search"]').setValue("vfx");
    expect(shown()).toBe(count);
    expect(page.get('[data-test="tile"] [data-test="tile-from"]').text()).toBe("Effects");
  });

  it("plays an effect in its tile once the mouse rests there, and leaves the picture where it cannot", async () => {
    await open();
    await openCatalogue();
    await page.get('[data-test="effects"]').trigger("click");
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    const [first, second] = page.findAll('[data-test="tile"]');
    const film = (tile) => tile.find('[data-test="thumb-film"]');

    // A sweep across the tiles fetches nothing.
    await first.trigger("mouseenter");
    vi.advanceTimersByTime(200);
    await flushPromises();
    expect(film(first).exists()).toBe(false);
    await second.trigger("mouseenter");
    vi.advanceTimersByTime(200);
    await flushPromises();
    expect(page.find('[data-test="thumb-film"]').exists()).toBe(false);

    // The mouse rests: the effect is fetched from the catalog's site, and shows once it plays, over its picture.
    vi.advanceTimersByTime(50);
    await flushPromises();
    expect(film(second).attributes("src")).toMatch(/^https:\/\/catalog\.obmp\.readym\.io\/media\/effects\/.+\.webm$/);
    expect(film(second).attributes("loop")).toBeDefined();
    expect(film(second).element.muted).toBe(true);
    expect(film(second).classes()).not.toContain("moving");
    expect(second.find(".thumb img").exists()).toBe(true);
    await film(second).trigger("playing");
    expect(film(second).classes()).toContain("moving");
    expect(page.findAll('[data-test="thumb-film"]')).toHaveLength(1);

    // The mouse goes: so does the film.
    await page.get(".grid-scroller").trigger("mouseleave");
    expect(page.find('[data-test="thumb-film"]').exists()).toBe(false);

    // A browser that cannot play it: the picture stays, and the tile does not ask again.
    await first.trigger("mouseenter");
    vi.advanceTimersByTime(250);
    await flushPromises();
    await film(first).trigger("error");
    expect(film(first).exists()).toBe(false);
    expect(first.find(".thumb img").exists()).toBe(true);
    await second.trigger("mouseenter");
    await first.trigger("mouseenter");
    vi.advanceTimersByTime(250);
    await flushPromises();
    expect(film(first).exists()).toBe(false);
    vi.useRealTimers();

    // A piece of a set plays nothing.
    await pickSet("Castles");
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await page.get('[data-test="tile"]').trigger("mouseenter");
    vi.advanceTimersByTime(1000);
    await flushPromises();
    expect(page.find('[data-test="thumb-film"]').exists()).toBe(false);
    vi.useRealTimers();
  });

  it("puts the pieces in the order picked on a control of its own, apart from the chips", async () => {
    await open();
    await openCatalogue();
    const names = () => page.findAll('[data-test="tile"] .tile-name').map((name) => name.text());
    const options = page.findAll('[data-test="sort-option"]');

    expect(page.get('[data-test="sort"] .sort-label').text()).toBe(TEXTS.sort.label);
    expect(options.map((each) => each.text())).toEqual(Object.values(TEXTS.sort.options));
    expect(options.map((each) => each.attributes("aria-checked"))).toEqual(["true", "false", "false", "false"]);
    expect(page.find('[data-test="filters"] .chips [data-test="sort-option"]').exists()).toBe(false);

    await pickSet("Ships");
    const bySet = names();
    await page.get('[data-sort="name"]').trigger("click");

    expect(names()).not.toEqual(bySet);
    expect(names()).toEqual([...names()].sort((one, other) => one.localeCompare(other, "en", { numeric: true })));
    expect(page.get('[data-sort="name"]').attributes("aria-checked")).toBe("true");
    expect(page.get('[data-sort="set"]').attributes("aria-checked")).toBe("false");
    // The order narrows nothing.
    expect(page.findAll('[data-test="tile"]')).toHaveLength(bySet.length);
  });

  it("says under a tile's name where the piece is from and how big it is", async () => {
    await open();
    await openCatalogue();
    const tile = () => page.get('[data-test="tile"]');

    // Under Everything: the set, or the part of it.
    await page.get('[data-test="search"]').setValue("RF1xCrtyrdWall");
    expect(tile().get(".tile-name").text()).toBe("Courtyard Wall");
    expect(tile().get('[data-test="tile-from"]').text()).toBe("Fort ruins");
    expect(tile().get('[data-test="tile-size"]').text()).toBe("9.7×12.1×5.1 m");
    expect(page.get(".grid-scroller").classes()).toContain("with-from");
    await page.get('[data-test="search"]').setValue("ANCastleCourtArc01");
    expect(tile().get('[data-test="tile-from"]').text()).toBe("Anvil");

    // In a set: the part alone, and nothing for a piece of none.
    await pickSet("Castles");
    expect(tile().get('[data-test="tile-from"]').text()).toBe("Anvil");
    await page.get('[data-test="search"]').setValue("StoneWall01");
    expect(tile().find('[data-test="tile-from"]').exists()).toBe(false);
    expect(page.get(".grid-scroller").classes()).toContain("with-from");

    // A set of no parts has no such line.
    await page.get('[data-test="search"]').setValue("");
    await pickSet("Ships");
    expect(page.find('[data-test="tile-from"]').exists()).toBe(false);
    expect(page.get(".grid-scroller").classes()).not.toContain("with-from");

    // A part of a house kit has no size the catalogue knows.
    await pickSet("House kits");
    expect(tile().find('[data-test="tile-size"]').exists()).toBe(false);
  });

  it("finds a piece by its key, by the editor's code and by its new name", async () => {
    await open();
    await openCatalogue();
    const names = () => page.findAll('[data-test="tile"] .tile-name').map((name) => name.text());

    for (const words of ["RF1xCrtyrdWall", "rf1x crtyrd wall", "courtyard wall fort"]) {
      await page.get('[data-test="search"]').setValue(words);
      expect(names()).toContain("Courtyard Wall");
    }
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

  it("a click on a slot picks it, and Delete with the mouse over one empties it", async () => {
    await open();
    await openCatalogue();
    const slots = page.findAll('[data-test="slot"]');
    const before = game.readSent("CreativeBar").length;

    await slots[4].trigger("click");
    // Over no slot the key is the search box's
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "Delete", cancelable: true }));
    await flushPromises();
    expect(game.readSent("CreativeBar")).toHaveLength(before);

    await slots[0].trigger("mouseenter");
    const pressed = new KeyboardEvent("keydown", { key: "Delete", cancelable: true });
    window.dispatchEvent(pressed);
    await flushPromises();

    expect(game.readSent("CreativeSlot")).toEqual([[4]]);
    expect(pressed.defaultPrevented).toBe(true);
    const bars = game.readSent("CreativeBar");
    expect(bars[bars.length - 1][0].split(BAR_SEPARATOR)[0]).toBe("");

    // A right-click empties nothing
    await slots[1].trigger("contextmenu");
    expect(game.readSent("CreativeBar")).toHaveLength(bars.length);
  });

  it("shows the bar with the pieces alone, and a slot under the mouse as the island's panel opens is emptied by no Delete", async () => {
    await open();
    await openCatalogue();
    expect(page.find(".bar.in-catalogue").exists()).toBe(true);
    await page.findAll('[data-test="slot"]')[0].trigger("mouseenter");
    const before = game.readSent("CreativeBar").length;

    await page.get('[data-test="to-island"]').trigger("click");
    await flushPromises();
    expect(page.find(".bar.in-catalogue").exists()).toBe(false);
    window.dispatchEvent(new KeyboardEvent("keydown", { key: "Delete", cancelable: true }));
    await flushPromises();
    expect(game.readSent("CreativeBar")).toHaveLength(before);

    await page.get('[data-test="tab-visit"]').trigger("click");
    await flushPromises();
    expect(page.find(".bar.in-catalogue").exists()).toBe(false);

    await page.get('[data-test="to-pieces"]').trigger("click");
    await flushPromises();
    expect(page.findAll('[data-test="slot"]')).toHaveLength(BAR_SLOTS);
  });

  it("shows the size and the description of the piece under the mouse", async () => {
    await open();
    await openCatalogue();
    await page.get('[data-test="search"]').setValue("StoneWall01");

    await page.get('[data-test="tile"]').trigger("mouseenter");

    const detail = page.get('[data-test="detail"]').text();
    expect(detail).toContain("Stone Wall 01");
    expect(detail).toContain("1.8 x 0.50 x 1.8 m");
    expect(page.get('[data-test="detail-from"]').text()).toBe("Castles");

    // A piece of a part of its set says both.
    await page.get('[data-test="search"]').setValue("ANCastleCourtArc01");
    await page.get('[data-test="tile"]').trigger("mouseenter");
    expect(page.get('[data-test="detail-from"]').text()).toBe("Castles · Anvil");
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

describe("the view from above", () => {
  const ABOVE = { ...HUD, overview: true, flying: false };

  const openAbove = () => open(ABOVE);

  const did = () => game.readSent("OverviewDo").map(([action, numbers]) => (numbers ? `${action} ${numbers}` : action));
  const layer = () => page.get('[data-test="overview"]');

  function mouse(type, init) {
    window.dispatchEvent(new MouseEvent(type, { bubbles: true, cancelable: true, ...init }));
  }

  function key(type, name, init = {}) {
    const event = new KeyboardEvent(type, { key: name, bubbles: true, cancelable: true, ...init });
    window.dispatchEvent(event);
    return event;
  }

  it("hears the mouse over the whole screen, shows no crosshair's ring, says the way back down, and the camera's keys on its card", async () => {
    await openAbove();

    expect(layer().exists()).toBe(true);
    expect(page.find(".reticle").exists()).toBe(false);
    expect(page.get('[data-test="chip"]').text()).toBe(TEXTS.overview.title);
    // Under the bar, the acts of the crosshair, and before H the way back down
    const acts = TEXTS.acts;
    expect(page.findAll('[data-test="hints"] .hint-does').map((each) => each.text())).toEqual(
      [acts.place, acts.remove, acts.rotate, acts.undo, acts.backDown, acts.allKeys].map((act) => act.does),
    );
    expect(acts.backDown.does).toBe("Exit overview");
    expect(page.find('[data-test="keys-card"]').exists()).toBe(false);

    // H is the page's to hear here: the card of this view, with the camera's keys and none that wait until one is down
    key("keydown", "h");
    key("keydown", "h");
    key("keyup", "h");
    await flushPromises();
    const card = page.get('[data-test="keys-card"]');
    const rows = TEXTS.keyCard.rows;
    for (const row of [rows.moveView, rows.turnView, rows.dragView, rows.zoom, rows.backDown]) expect(card.text()).toContain(row.does);
    for (const row of [rows.fly, rows.precise, rows.photo, rows.hide, rows.stop, rows.changeView]) expect(card.text()).not.toContain(row.does);
    expect(card.findAll("h3").map((each) => each.text())).toContain(TEXTS.keyCard.titles.view);

    key("keydown", "h");
    key("keyup", "h");
    await flushPromises();
    expect(page.find('[data-test="keys-card"]').exists()).toBe(false);

    game.emit("Hud", JSON.stringify({ ...ABOVE, overview: false }));
    await flushPromises();
    expect(page.find('[data-test="overview"]').exists()).toBe(false);
    expect(page.find(".reticle").exists()).toBe(true);
  });

  it("says where the cursor is, places on a left click, copies on the middle button and goes nearer and farther on the wheel", async () => {
    await openAbove();
    window.innerWidth = 1000;
    window.innerHeight = 500;

    mouse("mousemove", { clientX: 250, clientY: 100 });
    await layer().trigger("mousedown", { button: 0, clientX: 500, clientY: 250 });
    await layer().trigger("mousedown", { button: 1, clientX: 500, clientY: 250 });
    mouse("mouseup", { button: 1, clientX: 500, clientY: 250 });
    await layer().trigger("wheel", { deltaY: 120 });
    await layer().trigger("wheel", { deltaY: -120 });

    // Before a click the cursor's place goes at once, so the click lands where the cursor is: the middle button
    // says it as it goes down and again as it comes up, where the copy is made
    expect(did()).toEqual(["aim 0.25000,0.20000", "aim 0.50000,0.50000", "place", "aim 0.50000,0.50000", "aim 0.50000,0.50000", "copy", "zoom 1", "zoom -1"]);

    // A quick mouse says its place once a frame at most
    mouse("mousemove", { clientX: 100, clientY: 100 });
    mouse("mousemove", { clientX: 200, clientY: 100 });
    mouse("mousemove", { clientX: 300, clientY: 100 });
    expect(did().slice(8)).toEqual([]);
    await new Promise((resolve) => requestAnimationFrame(resolve));
    expect(did().slice(8)).toEqual(["aim 0.30000,0.20000"]);
  });

  it("turns what is in hand on the wheel with Ctrl, a notch a step, and raises it with Alt, up for higher", async () => {
    await openAbove();
    const before = did().length;

    // The modifier is the event's own from its making: none can be set on it after
    const wheel = (deltaY, held) => layer().element.dispatchEvent(new WheelEvent("wheel", { deltaY, bubbles: true, cancelable: true, ...held }));
    wheel(-120, { ctrlKey: true });
    wheel(120, { ctrlKey: true });
    wheel(-120, { altKey: true });
    wheel(120, { altKey: true });

    // Up is Q's way and higher, and none of them brings the view nearer
    expect(did().slice(before)).toEqual(["turn-once -1", "turn-once 1", "raise 1", "raise -1"]);
  });

  it("hears a key from its first moment, and takes one held under a window over it for not its own until it comes up", async () => {
    await openAbove();

    // No wait as the view comes up: a W pressed at once moves the view
    key("keydown", "w");
    key("keyup", "w");
    expect(did()).toEqual(["push 0,1,0", "push 0,0,0"]);

    // The Tab that closed the pieces, still held as they close
    await openCatalogue();
    key("keydown", "Tab");
    game.emit("Catalogue", false, "pieces");
    await flushPromises();
    key("keydown", "Tab");
    expect(did().slice(2)).toEqual([]);
    key("keyup", "Tab");
    key("keydown", "Tab");
    expect(did().slice(2)).toEqual(["pieces"]);
  });

  it("keeps the Tab or O that opened a surface from closing it again while the key is still held", async () => {
    await openAbove();

    for (const [name, opens, surface] of [
      ["Tab", "pieces", "catalogue"],
      ["o", "island", "island-panel"],
    ]) {
      const closedBefore = game.readSent("CreativeCloseCatalogue").length;
      key("keydown", name);
      expect(did().at(-1)).toBe(opens);
      game.emit("Catalogue", true, opens);
      await flushPromises();

      // Held past the keyboard's repeat delay: said down again and again, to this layer first
      expect(key("keydown", name).defaultPrevented).toBe(true);
      key("keydown", name);
      expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(closedBefore);
      expect(page.find(`[data-test="${surface}"]`).exists()).toBe(true);

      // Up and pressed again, the key is the surface's own: Tab closes the pieces, O the island's panel
      key("keyup", name);
      key("keydown", name);
      expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(closedBefore + 1);
      key("keyup", name);
      game.emit("Catalogue", false, opens);
      await flushPromises();
    }
  });

  it("turns and tilts the view with the arrows, and with the middle button dragged, which then copies nothing", async () => {
    await openAbove();
    window.innerWidth = 1000;
    window.innerHeight = 500;

    key("keydown", "ArrowLeft");
    key("keydown", "ArrowUp");
    key("keyup", "ArrowLeft");
    key("keyup", "ArrowUp");
    expect(did()).toEqual(["spin -1,0", "spin -1,1", "spin 0,1", "spin 0,0"]);

    await layer().trigger("mousedown", { button: 1, clientX: 500, clientY: 250 });
    mouse("mousemove", { buttons: 4, clientX: 600, clientY: 250 });
    mouse("mouseup", { button: 1, clientX: 600, clientY: 250 });
    const after = did().slice(4).filter((each) => !each.startsWith("aim"));
    expect(after).toEqual(["orbit 0.10000,0"]);
  });

  it("says G once as it goes down and shows or hides the grid's lines on L, once for a key held", async () => {
    await openAbove();

    key("keydown", "g");
    key("keyup", "g");
    key("keydown", "l");
    key("keydown", "l");
    key("keyup", "l");

    expect(did()).toEqual(["grid", "grid-lines"]);
  });

  it("does nothing on the brackets, and leaves the timing of G to the game, which reads the key itself", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await openAbove();

    key("keydown", "[");
    key("keyup", "[");
    key("keydown", "]");
    key("keyup", "]");
    expect(did()).toEqual([]);

    // A tap of G and a hold are each said once, as the key goes down: held, it is said down again and again, and
    // the game tells the two apart (the grid on or off, or its sizes shown)
    key("keydown", "g");
    vi.advanceTimersByTime(200);
    key("keyup", "g");
    vi.advanceTimersByTime(1000);
    key("keydown", "g");
    vi.advanceTimersByTime(300);
    key("keydown", "g");
    vi.advanceTimersByTime(1000);
    key("keyup", "g");
    vi.advanceTimersByTime(1000);
    expect(did()).toEqual(["grid", "grid"]);
  });

  it("says T as the snap to a surface and J as nothing, and the wheel to the game whatever shows: the game takes it for the grid's sizes while they do", async () => {
    await openAbove();

    key("keydown", "j");
    key("keyup", "j");
    expect(did()).toEqual([]);
    key("keydown", "t");
    key("keyup", "t");
    expect(did()).toEqual(["surface"]);

    game.emit("Hud", JSON.stringify({ ...ABOVE, gridPicker: true }));
    await flushPromises();
    await layer().trigger("wheel", { deltaY: 120 });
    await layer().trigger("wheel", { deltaY: -120 });
    expect(did().slice(1)).toEqual(["zoom 1", "zoom -1"]);
  });

  it("keeps a drag going where the game's browser says no button on a move, and ends one it saw go up unsaid", async () => {
    await openAbove();
    window.innerWidth = 1000;
    window.innerHeight = 500;
    const said = () => did().filter((each) => !each.startsWith("aim"));

    // A platform that says no buttons on a move: the right drag turns the view all the same, and so does the middle
    await layer().trigger("mousedown", { button: 2, clientX: 500, clientY: 250 });
    mouse("mousemove", { buttons: 0, clientX: 600, clientY: 250 });
    mouse("mousemove", { buttons: 0, clientX: 650, clientY: 250 });
    mouse("mouseup", { button: 2, clientX: 650, clientY: 250 });
    expect(said()).toEqual(["remove-begin", "remove-end", "orbit 0.10000,0", "orbit 0.05000,0"]);

    await layer().trigger("mousedown", { button: 1, clientX: 500, clientY: 250 });
    mouse("mousemove", { buttons: 0, clientX: 400, clientY: 250 });
    mouse("mouseup", { button: 1, clientX: 400, clientY: 250 });
    expect(said().slice(4)).toEqual(["orbit -0.10000,0"]);

    // One that does say them: a middle button seen down and then up with no word of it was a click
    await layer().trigger("mousedown", { button: 1, clientX: 500, clientY: 250 });
    mouse("mousemove", { buttons: 4, clientX: 501, clientY: 250 });
    mouse("mousemove", { buttons: 0, clientX: 502, clientY: 250 });
    expect(said().slice(5)).toEqual(["copy"]);
  });

  it("does nothing on F5, which is the game's own views' key, and reloads nothing", async () => {
    await openAbove();

    const pressed = key("keydown", "F5");
    key("keydown", "F5");
    key("keyup", "F5");

    expect(did()).toEqual([]);
    expect(pressed.defaultPrevented).toBe(true);
    // On foot, the card of all keys names the view from above by its own key
    expect(keyCard("building", true).flatMap((section) => section.rows).find((row) => row.keys[0] === "U").does).toBe("Overview");
  });

  it("works with Alt held, which keeps the piece's height: the keys and the clicks are the same", async () => {
    await openAbove();
    window.innerWidth = 1000;
    window.innerHeight = 500;

    expect(key("keydown", "Alt", { altKey: true }).defaultPrevented).toBe(true);
    key("keydown", "e", { altKey: true });
    key("keydown", "f", { altKey: true });
    await layer().trigger("mousedown", { button: 0, clientX: 500, clientY: 250, altKey: true });

    expect(did()).toEqual(["turn 1", "raise 1", "aim 0.50000,0.50000", "place"]);
    expect(keyCard("overview", true).flatMap((section) => section.rows).map((row) => row.keys[0])).toContain("Alt");
  });

  it("changes the axis on R, and held half a second sets the piece straight again", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await openAbove();

    // A tap: the next axis alone
    key("keydown", "r");
    vi.advanceTimersByTime(200);
    key("keyup", "r");
    vi.advanceTimersByTime(1000);
    expect(did()).toEqual(["axis"]);

    // Held, said down again and again: the axis once, and straight after half a second, once
    key("keydown", "r");
    vi.advanceTimersByTime(300);
    key("keydown", "r");
    vi.advanceTimersByTime(300);
    key("keydown", "r");
    vi.advanceTimersByTime(1000);
    key("keyup", "r");
    expect(did()).toEqual(["axis", "axis", "straighten"]);
  });

  it("says where the cursor is as a window over it closes, wherever the mouse went meanwhile", async () => {
    await openAbove();
    window.innerWidth = 1000;
    window.innerHeight = 500;
    mouse("mousemove", { clientX: 100, clientY: 100 });

    await openCatalogue();
    mouse("mousemove", { clientX: 800, clientY: 400 });
    expect(did()).toEqual(["aim 0.10000,0.20000"]);

    game.emit("Catalogue", false, "pieces");
    await flushPromises();
    expect(did()).toEqual(["aim 0.10000,0.20000", "aim 0.80000,0.80000"]);
  });

  it("turns the view on a drag with the right button, and lets go of the hand on a right click with none", async () => {
    await openAbove();
    window.innerWidth = 1000;
    window.innerHeight = 500;

    // Held still, the right button is a hold on the piece under the cursor, which the game times: down, and up
    await layer().trigger("mousedown", { button: 2, clientX: 400, clientY: 200 });
    mouse("mousemove", { clientX: 402, clientY: 200, buttons: 2 });
    mouse("mouseup", { button: 2, clientX: 402, clientY: 200 });
    expect(did().filter((each) => !each.startsWith("aim"))).toEqual(["remove-begin", "remove-end", "let-go"]);

    // Dragged, it is no hold any more, and turns the view
    await layer().trigger("mousedown", { button: 2, clientX: 400, clientY: 200 });
    mouse("mousemove", { clientX: 500, clientY: 250, buttons: 2 });
    mouse("mousemove", { clientX: 550, clientY: 250, buttons: 2 });
    mouse("mouseup", { button: 2, clientX: 550, clientY: 250 });
    expect(did().filter((each) => !each.startsWith("aim")).slice(3)).toEqual(["remove-begin", "remove-end", "orbit 0.10000,0.10000", "orbit 0.05000,0"]);

    // The game's browser does not always say that a button went up: a move with it up, after one that showed it
    // down, ends the drag and the hold
    await layer().trigger("mousedown", { button: 2, clientX: 400, clientY: 200 });
    mouse("mousemove", { clientX: 401, clientY: 200, buttons: 2 });
    mouse("mousemove", { clientX: 700, clientY: 200, buttons: 0 });
    expect(did().filter((each) => each.startsWith("orbit"))).toHaveLength(2);
    expect(did().filter((each) => !each.startsWith("aim")).slice(7)).toEqual(["remove-begin", "remove-end"]);
  });

  it("draws the ring of a hold round the cursor for as long as the game says the right button is held on a piece", async () => {
    await openAbove();
    mouse("mousemove", { clientX: 320, clientY: 180 });
    expect(page.find('[data-test="hold-ring"]').exists()).toBe(false);

    game.emit("Hud", JSON.stringify({ ...ABOVE, removing: 1, holds: 4 }));
    await flushPromises();

    const ring = page.get('[data-test="hold-ring"]');
    expect(ring.attributes("style")).toContain("--hold: 1s");
    expect(ring.attributes("style")).toContain("left: 320px");
    expect(ring.attributes("style")).toContain("top: 180px");

    // The next piece under the cursor, the button still down: a ring anew
    game.emit("Hud", JSON.stringify({ ...ABOVE, removing: 1, holds: 5 }));
    await flushPromises();
    expect(page.get('[data-test="hold-ring"]').element).not.toBe(ring.element);

    game.emit("Hud", JSON.stringify({ ...ABOVE, removing: 0, holds: 5 }));
    await flushPromises();
    expect(page.find('[data-test="hold-ring"]').exists()).toBe(false);
  });

  it("says which way the move keys push as they go down and come up, and in a hurry with Shift", async () => {
    await openAbove();

    key("keydown", "w");
    key("keydown", "w");
    key("keydown", "d");
    key("keydown", "Shift");
    key("keyup", "w");
    key("keyup", "d");
    key("keyup", "Shift");

    expect(did()).toEqual(["push 0,1,0", "push 1,1,0", "push 1,1,1", "push 1,0,1", "push 0,0,1", "push 0,0,0"]);
  });

  it("gives the crosshair's keys to the cursor: turn, a slot, undo, the two windows and the way down", async () => {
    await openAbove();

    key("keydown", "q");
    key("keyup", "q");
    key("keydown", "3");
    key("keydown", "0");
    // Held, Ctrl+Z takes one step back, however often the game's browser says the key down
    key("keydown", "z", { ctrlKey: true });
    key("keydown", "z", { ctrlKey: true });
    key("keyup", "z", { ctrlKey: true });
    key("keydown", "Z", { ctrlKey: true, shiftKey: true });
    // Held, a key that switches something does it once, and one that steps goes on. A turn is said once too: the
    // game goes on turning by itself while the key is down
    key("keydown", "g");
    key("keydown", "g");
    key("keydown", "e");
    key("keydown", "e");
    key("keyup", "e");
    key("keydown", "c");
    key("keydown", "c");
    // With Ctrl a turn is a fine one
    key("keydown", "q", { ctrlKey: true });
    key("keydown", "q", { ctrlKey: true });
    key("keyup", "q", { ctrlKey: true });
    key("keydown", "e", { ctrlKey: true });
    key("keyup", "e");
    const tab = key("keydown", "Tab");
    key("keyup", "Tab");
    key("keydown", "o");
    key("keyup", "o");
    key("keydown", "Escape");

    expect(did()).toEqual(["turn -1", "undo", "redo", "grid", "turn 1", "size 1", "size 1", "turn -1,1", "turn 1,1", "pieces", "island", "leave"]);
    expect(game.readSent("CreativeSlot")).toEqual([[2], [-1]]);
    expect(tab.defaultPrevented).toBe(true);
  });

  it("leaves the keys and the mouse to a window opened over it, and lets go of what was held", async () => {
    await openAbove();
    key("keydown", "w");

    await openCatalogue();
    key("keydown", "q");
    key("keydown", "d");
    mouse("mousemove", { clientX: 10, clientY: 10 });
    // A click beside the window, on the view's own layer, is nobody's
    await layer().trigger("mousedown", { button: 0, clientX: 5, clientY: 5 });
    await layer().trigger("wheel", { deltaY: 120 });

    expect(did()).toEqual(["push 0,1,0", "push 0,0,0"]);
    // The catalogue has no reason to close on a letter typed in its search
    expect(page.find('[data-test="catalogue"]').exists()).toBe(true);
  });
});

describe("what is heard of the page", () => {
  const heard = () => game.readSent("CreativeSound").map(([name]) => name);

  it("says a press of a button, a tab, a pack and a chip to the game by their sounds' names", async () => {
    await open();
    await openCatalogue();

    await page.get('[data-test="to-island"]').trigger("click");
    await page.get('[data-test="to-pieces"]').trigger("click");
    await page.findAll('[data-test="pack"]')[1].trigger("click");
    await page.findAll('[data-test="kind"]')[1].trigger("click");
    await page.findAll('[data-test="kind"]')[0].trigger("click");
    await page.get('[data-test="catalogue-guide"]').trigger("click");

    expect(heard()).toEqual(["tab", "tab", "section", "chip-on", "chip-off", "press"]);
  });

  it("leaves a tile, a slot and Close to the game half, which sounds as the piece is taken and the catalogue closes", async () => {
    await open();
    await openCatalogue();

    await page.findAll('[data-test="slot"]')[3].trigger("click");
    await page.get(".close").trigger("click");
    await page.get('[data-test="tile"]').trigger("click");

    expect(heard()).toEqual([]);
  });

  it("says the mouse coming onto a tile once, and again only for another", async () => {
    await open();
    await openCatalogue();
    const tiles = page.findAll('[data-test="tile"]');

    await tiles[0].trigger("mouseover");
    await tiles[0].get(".tile-name").trigger("mouseover");
    await tiles[1].trigger("mouseover");
    await page.get(".grid-scroller").trigger("mouseover");
    await tiles[1].trigger("mouseover");

    expect(heard()).toEqual(["hover", "hover", "hover"]);
  });

  it("takes the mouse on a tile's star for the mouse on the tile still", async () => {
    await open();
    game.emit("Account", JSON.stringify({ ready: true, favourites: [], recent: [] }));
    await openCatalogue();
    const tile = page.get('[data-test="tile"]');

    await tile.trigger("mouseover");
    await tile.get('[data-test="star"]').trigger("mouseover");
    await tile.get(".tile-name").trigger("mouseover");

    expect(heard()).toEqual(["hover"]);
  });

  it("leaves what the precise tool changes to the game half, which sounds as the change is made", async () => {
    await open();
    game.emit("Precise", JSON.stringify({ on: true, looking: false, picked: [3], primary: "StoneWall01", collides: true, gizmo: "move", along: false, grid: 1, turn: 15, lift: 25 }));
    game.emit("PrecisePieces", JSON.stringify([[3, "StoneWall01"]]));
    await flushPromises();

    await page.get('[data-test="precise-duplicate"]').trigger("click");
    await page.get('[data-test="precise-delete"]').trigger("click");
    await page.get('[data-test="precise-piece"]').trigger("click");
    expect(heard()).toEqual([]);

    // A setting of the panel is the page's own to sound
    await page.findAll(".precise-row .chip-button")[1].trigger("click");
    expect(heard()).toEqual(["press"]);
  });

  it("gives a star its own two sounds", async () => {
    await open();
    game.emit("Account", JSON.stringify({ ready: true, favourites: [], recent: [] }));
    await openCatalogue();
    const key = page.get('[data-test="tile"]').get('[data-test="star"]');

    await key.trigger("click");

    expect(heard()).toEqual(["star-on"]);
  });
});

describe("the guides", () => {
  // A new owner on their own island as it stands, empty, not building.
  const NEW = { ...HUD, building: false, slot: -1, held: "", count: 0, standing: 0, role: "owner", side: 128, menu: false, placings: 0, turns: 0 };
  const ALL_SEEN = ["checklist", "location", "precise", "welcome"];
  const PAGES = TEXTS.guides.welcome.pages().length;
  const PRECISE = { on: true, looking: false, picked: [], primary: "", collides: true, gizmo: "move", along: false, grid: 1, turn: 15, lift: 25 };
  const guide = () => page.find('[data-test="guide"]');

  // Where to build was asked before, unless a test says otherwise: on an island with no pieces it follows the
  // welcome (the island's location, below), and these are the welcome's own.
  async function arrive(hud = NEW, seen = ["location"]) {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open(hud);
    game.emit("Guides", JSON.stringify({ ready: true, seen }));
    await flushPromises();
  }

  // The page's watchers first, so a timer one of them sets runs within the time.
  async function wait(ms) {
    await flushPromises();
    vi.advanceTimersByTime(ms);
    await flushPromises();
  }

  async function hud(state) {
    game.emit("Hud", JSON.stringify(state));
    await flushPromises();
  }

  // As the game's browser says a key: to what has the keyboard, from where it comes up to the window.
  async function press(type, key) {
    document.body.dispatchEvent(new KeyboardEvent(type, { key, bubbles: true, cancelable: true }));
    await flushPromises();
  }

  async function pressAndRelease(key) {
    await press("keydown", key);
    await press("keyup", key);
  }

  it("rise once, a moment after a new owner's own island stands, saying the island's size and the keys, with the game's input held", async () => {
    await arrive();
    await wait(999);
    expect(guide().exists()).toBe(false);

    await wait(1);

    expect(guide().attributes("data-guide")).toBe("welcome");
    expect(guide().attributes("data-page")).toBe("1");
    expect(guide().text()).toContain("This island is yours");
    expect(guide().find("img").exists()).toBe(false);
    expect(guide().get('[data-test="guide-count"]').text()).toBe(TEXTS.guides.page(1, PAGES));
    expect(guide().findAll('[data-test="guide-dot"]')).toHaveLength(PAGES);
    expect(guide().get('[data-test="guide-begin"]').text()).toContain(TEXTS.guides.next);
    expect(game.readSent("CreativeCard")).toEqual([["welcome", true, false]]);
  });

  it("rise first for an account that has seen nothing, where to build not asked yet", async () => {
    await arrive(NEW, []);
    await wait(1000);

    expect(guide().attributes("data-guide")).toBe("welcome");
    expect(page.find('[data-test="location-chooser"]').exists()).toBe(false);
    expect(game.readSent("CreativeCard")).toEqual([["welcome", true, false]]);
  });

  it("turn a page on Enter, Space, the right arrow or a click, turn back on the left arrow, and say on the last where to find them again", async () => {
    await arrive();
    await wait(1000);
    await wait(600);

    await pressAndRelease("Enter");
    expect(guide().attributes("data-page")).toBe("2");
    // Building: the left button places, the right one held removes
    expect(guide().findAll("svg.mouse").map((mouse) => mouse.attributes("data-key"))).toEqual(["lmb", "rmb"]);
    // and the way back has its key, the left arrow, which is drawn and no letter
    expect(guide().findAll("kbd").map((cap) => cap.text())).toEqual(["Tab", "Q", "E", "Ctrl", "Z", "Esc", "", "Enter"]);

    await pressAndRelease(" ");
    expect(guide().attributes("data-page")).toBe("3");
    // Space twice is written as 2x and one key
    expect(guide().findAll(".key-times")).toHaveLength(1);
    expect(guide().text()).not.toContain(TEXTS.guides.welcome.footer);

    await pressAndRelease("ArrowLeft");
    expect(guide().attributes("data-page")).toBe("2");
    await pressAndRelease("ArrowLeft");
    await pressAndRelease("ArrowLeft");
    expect(guide().attributes("data-page")).toBe("1");

    await guide().findAll('[data-test="guide-dot"]')[2].trigger("click");
    expect(guide().attributes("data-page")).toBe("3");
    await pressAndRelease("ArrowRight");
    expect(guide().attributes("data-page")).toBe(String(PAGES));
    expect(guide().text()).toContain(TEXTS.guides.welcome.footer);
    expect(guide().get('[data-test="guide-begin"]').text()).toContain(TEXTS.guides.begin);
    expect(game.readSent("CreativeGuide")).toEqual([]);
    // Each page turned is heard
    expect(game.readSent("CreativeSound").filter(([name]) => name === "section")).toHaveLength(6);

    await guide().trigger("click");

    expect(guide().exists()).toBe(false);
    expect(game.readSent("CreativeGuide")).toEqual([["welcome"]]);
  });

  it("show the way back from the second page on, as a button with the left arrow on it", async () => {
    await arrive();
    await wait(1000);
    await wait(600);
    expect(guide().find('[data-test="guide-back"]').exists()).toBe(false);

    await pressAndRelease("Enter");
    await pressAndRelease("Enter");
    const back = guide().get('[data-test="guide-back"]');
    expect(back.text()).toContain(TEXTS.guides.back);
    expect(back.get("kbd").attributes("data-key")).toBe("left");

    await back.trigger("click");
    // The click is the button's alone: the card under it would turn to the next page
    expect(guide().attributes("data-page")).toBe("2");
    await guide().get('[data-test="guide-back"]').trigger("click");
    expect(guide().attributes("data-page")).toBe("1");
    expect(guide().find('[data-test="guide-back"]').exists()).toBe(false);
  });

  it("close only as the closing key comes up again, take every key from the page under them, and are seen for good", async () => {
    await arrive();
    await wait(1000);

    // The hand still on a key from before the card: nothing
    await pressAndRelease(" ");
    await wait(600);
    await press("keyup", "Enter");
    expect(guide().attributes("data-page")).toBe("1");
    await press("keydown", "Escape");
    await press("keydown", "b");
    expect(guide().exists()).toBe(true);
    expect(game.readSent("CreativeGuide")).toEqual([]);

    await press("keyup", "Escape");

    expect(guide().exists()).toBe(false);
    expect(game.readSent("CreativeCard")).toEqual([["welcome", true, false], ["welcome", false, false]]);
    expect(game.readSent("CreativeGuide")).toEqual([["welcome"]]);

    // The game's word that was on its way as the card closed does not bring it back
    game.emit("Guides", JSON.stringify({ ready: true, seen: ["location"] }));
    await wait(5000);
    expect(guide().exists()).toBe(false);
  });

  // The game's browser says a held key down again and again and never as a repeat (the platform does not pass Slate's
  // IsRepeat on): Space held to fly up, Enter or Esc, as the welcome rises.
  it.each([" ", "Enter", "Escape"])("take %j held from before the card for held until it comes up, however often the game says it down", async (key) => {
    await arrive();
    await wait(1000);

    await press("keydown", key);
    await wait(300);
    await press("keydown", key);
    await wait(300);
    for (let each = 0; each < 3; each++) await press("keydown", key);
    await press("keyup", key);

    expect(guide().exists()).toBe(true);
    expect(game.readSent("CreativeGuide")).toEqual([]);

    expect(guide().attributes("data-page")).toBe("1");

    // Pressed once the card is armed and held as long: it acts as it comes up, once. Esc closes the card, the others
    // turn its page
    for (let each = 0; each < 3; each++) await press("keydown", key);
    expect(guide().attributes("data-page")).toBe("1");
    await press("keyup", key);

    if (key === "Escape") {
      expect(guide().exists()).toBe(false);
      expect(game.readSent("CreativeGuide")).toEqual([["welcome"]]);
      return;
    }

    expect(guide().attributes("data-page")).toBe("2");
    expect(game.readSent("CreativeGuide")).toEqual([]);
  });

  it("close on Esc from any page, and after the last page on its button", async () => {
    await arrive();
    await wait(1000);
    await wait(600);
    await pressAndRelease("Enter");
    await pressAndRelease("Escape");
    expect(guide().exists()).toBe(false);

    page.unmount();
    await arrive();
    await wait(1000);
    await wait(600);
    for (let each = 1; each < PAGES; each++) await guide().get('[data-test="guide-begin"]').trigger("click");
    expect(guide().exists()).toBe(true);
    await guide().get('[data-test="guide-begin"]').trigger("click");
    expect(guide().exists()).toBe(false);
    expect(game.readSent("CreativeGuide")).toEqual([["welcome"]]);
  });

  it("never rise before the game has said which were seen, for a visitor, while the island rises, or over a menu of the game's own", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open(NEW);
    await wait(3000);
    expect(guide().exists()).toBe(false);

    game.emit("Guides", JSON.stringify({ ready: true, seen: ["location"] }));
    for (const state of [{ ...NEW, role: "guest", mayBuild: false, owner: "Valen" }, { ...NEW, rising: true }, { ...NEW, menu: true }]) {
      await hud(state);
      await wait(3000);
      expect(guide().exists()).toBe(false);
    }

    await hud(NEW);
    await wait(1000);
    expect(guide().exists()).toBe(true);
  });

  it("wait while the catalogue or the precise tool is open, and rise a moment after they close", async () => {
    await arrive(NEW, ["location", "precise"]);
    game.emit("Catalogue", true);
    await wait(3000);
    expect(guide().exists()).toBe(false);

    game.emit("Catalogue", false);
    await wait(1000);
    expect(guide().exists()).toBe(true);
  });

  it("rise for an owner who has built already too, once, and spare them the checklist of a new island", async () => {
    await arrive({ ...NEW, count: 4 });
    await wait(1000);

    expect(guide().attributes("data-guide")).toBe("welcome");
    expect(game.readSent("CreativeGuide")).toEqual([]);

    await wait(600);
    await pressAndRelease("Escape");

    expect(guide().exists()).toBe(false);
    expect(game.readSent("CreativeGuide")).toEqual([["welcome"], ["checklist"]]);
    expect(page.find('[data-test="checklist"]').exists()).toBe(false);

    // Undone to no pieces, the island is as a new one's: still no checklist, and no welcome again
    await hud(NEW);
    await wait(5000);
    expect(guide().exists()).toBe(false);
    expect(page.find('[data-test="checklist"]').exists()).toBe(false);
  });

  it("count the welcome read from the island's panel's ? before it rose as seen, so it does not rise after", async () => {
    await arrive(NEW, ["location", "precise"]);
    game.emit("Catalogue", true, "island");
    await flushPromises();
    await page.get('[data-test="island-guide"]').trigger("click");
    await wait(600);
    await pressAndRelease("Escape");

    expect(guide().exists()).toBe(false);
    expect(game.readSent("CreativeCard")).toEqual([["welcome", true, true], ["welcome", false, true]]);
    expect(game.readSent("CreativeGuide")).toEqual([["welcome"]]);

    game.emit("Catalogue", false);
    await wait(5000);
    expect(guide().exists()).toBe(false);
  });

  it("go unseen when the game says the card came over a menu of its own, and rise again once it is closed", async () => {
    await arrive();
    await wait(1000);
    game.emit("CardAway");
    await hud({ ...NEW, menu: true });

    expect(guide().exists()).toBe(false);
    expect(game.readSent("CreativeGuide")).toEqual([]);

    await hud(NEW);
    await wait(1000);
    expect(guide().exists()).toBe(true);
  });

  it("show the welcome again from the catalogue's ?, over it, and leave the catalogue open as it closes", async () => {
    await arrive(HUD, ALL_SEEN);
    game.emit("Catalogue", true);
    await flushPromises();

    await page.get('[data-test="catalogue-guide"]').trigger("click");

    expect(guide().attributes("data-guide")).toBe("welcome");
    await wait(600);
    await pressAndRelease("Tab");
    for (let each = 1; each < PAGES; each++) await pressAndRelease("Enter");
    expect(guide().get('[data-test="guide-begin"]').text()).toContain(TEXTS.guides.close);
    expect(guide().text()).not.toContain(TEXTS.guides.welcome.footer);
    await pressAndRelease("Enter");

    expect(guide().exists()).toBe(false);
    expect(page.find('[data-test="catalogue"]').exists()).toBe(true);
    expect(game.readSent("CreativeCloseCatalogue")).toEqual([]);
    expect(game.readSent("CreativeGuide")).toEqual([]);
    expect(game.readSent("CreativeCard")).toEqual([["welcome", true, true], ["welcome", false, true]]);
  });

  it("offer no ? to a visitor, whose panel is another's island", async () => {
    await arrive({ ...HUD, role: "guest", mayBuild: false, owner: "Valen", building: false }, ALL_SEEN);
    game.emit("Catalogue", true);
    await flushPromises();

    expect(page.find('[data-test="island-panel"]').exists()).toBe(true);
    expect(page.find('[data-test="island-guide"]').exists()).toBe(false);
    expect(page.find('[data-test="catalogue-guide"]').exists()).toBe(false);
  });

  it("show the welcome again from the island's panel's ?, over it, and leave the panel open as it closes", async () => {
    await arrive(HUD, ALL_SEEN);
    game.emit("Catalogue", true, "island");
    await flushPromises();

    await page.get('[data-test="island-guide"]').trigger("click");

    expect(guide().attributes("data-guide")).toBe("welcome");
    await wait(600);
    await pressAndRelease("Escape");

    expect(guide().exists()).toBe(false);
    expect(page.find('[data-test="island-panel"]').exists()).toBe(true);
    expect(game.readSent("CreativeCloseCatalogue")).toEqual([]);
  });

  it("show the precise tool's card as it first opens, keep its keys from the tool, and again from the panel's ?", async () => {
    await arrive(HUD, ["checklist", "welcome"]);
    game.emit("Precise", JSON.stringify(PRECISE));
    await flushPromises();

    expect(guide().attributes("data-guide")).toBe("precise");
    expect(guide().text()).toContain(TEXTS.guides.precise.title);
    await pressAndRelease("p");
    await pressAndRelease("Escape");
    expect(game.readSent("PreciseDo")).toEqual([]);
    expect(guide().exists()).toBe(true);

    await wait(600);
    await pressAndRelease(" ");

    expect(guide().exists()).toBe(false);
    expect(game.readSent("CreativeGuide")).toEqual([["precise"]]);
    expect(game.readSent("PreciseDo")).toEqual([]);

    await page.get('[data-test="precise-guide"]').trigger("click");
    expect(guide().attributes("data-guide")).toBe("precise");
    expect(guide().get('[data-test="guide-begin"]').text()).toContain(TEXTS.guides.close);
    // A card of one page has no page before
    expect(guide().find('[data-test="guide-back"]').exists()).toBe(false);
  });

  it("let the precise tool's card go unseen when the tool closes under it", async () => {
    await arrive(HUD, ["checklist", "welcome"]);
    game.emit("Precise", JSON.stringify(PRECISE));
    await flushPromises();
    game.emit("Precise", JSON.stringify({ on: false }));
    await flushPromises();

    expect(guide().exists()).toBe(false);
    expect(game.readSent("CreativeCard")).toEqual([["precise", true, false], ["precise", false, false]]);
    expect(game.readSent("CreativeGuide")).toEqual([]);
  });
});

describe("the checklist", () => {
  const NEW = { ...HUD, count: 0, standing: 0, role: "owner", side: 128, menu: false, placings: 4, turns: 2 };
  const steps = () => page.findAll('[data-test="checklist-step"]').map((step) => [step.attributes("data-step"), step.classes("done")]);

  async function arrive(hud = NEW, seen = ["location", "welcome"]) {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open(hud);
    game.emit("Guides", JSON.stringify({ ready: true, seen }));
    await flushPromises();
  }

  async function hud(state) {
    game.emit("Hud", JSON.stringify(state));
    await flushPromises();
  }

  it("follows the welcome on an island with no pieces and ticks a placing, a turn and the catalogue, an undo taking nothing back", async () => {
    await arrive();
    expect(page.get('[data-test="checklist"]').text()).toContain(TEXTS.guides.checklist.title);
    expect(steps()).toEqual([["place", false], ["turn", false], ["catalogue", false]]);

    await hud({ ...NEW, count: 1, placings: 5 });
    await hud({ ...NEW, count: 0, placings: 5 });
    expect(steps()).toEqual([["place", true], ["turn", false], ["catalogue", false]]);

    await hud({ ...NEW, placings: 5, turns: 3 });
    expect(steps()).toEqual([["place", true], ["turn", true], ["catalogue", false]]);
    expect(game.readSent("CreativeGuide")).toEqual([]);
  });

  it("ticks the pieces as their window opens, not as the island's panel does, and stays in sight beside the panel", async () => {
    await arrive();

    await openIsland();
    expect(page.find('[data-test="checklist"]').exists()).toBe(true);
    expect(steps()).toEqual([["place", false], ["turn", false], ["catalogue", false]]);

    await page.get('[data-test="to-pieces"]').trigger("click");
    await closeSurface();
    expect(steps()).toEqual([["place", false], ["turn", false], ["catalogue", true]]);
  });

  it("glows once all of it is done and goes for good", async () => {
    await arrive();
    await hud({ ...NEW, count: 1, placings: 5, turns: 3 });
    game.emit("Catalogue", true);
    await flushPromises();
    game.emit("Catalogue", false);
    await flushPromises();

    expect(page.get('[data-test="checklist"]').classes()).toContain("finished");
    expect(game.readSent("CreativeGuide")).toEqual([["checklist"]]);

    vi.advanceTimersByTime(1600);
    await flushPromises();
    expect(page.find('[data-test="checklist"]').exists()).toBe(false);

    await hud({ ...NEW, count: 0 });
    expect(page.find('[data-test="checklist"]').exists()).toBe(false);
  });

  it("done under the open catalogue, glows only once the catalogue closes", async () => {
    await arrive();
    await hud({ ...NEW, count: 1, placings: 5, turns: 3 });
    game.emit("Catalogue", true);
    await flushPromises();

    expect(game.readSent("CreativeGuide")).toEqual([["checklist"]]);
    vi.advanceTimersByTime(5000);
    await flushPromises();
    expect(page.get('[data-test="checklist"]').classes()).not.toContain("finished");

    game.emit("Catalogue", false);
    await flushPromises();
    expect(page.get('[data-test="checklist"]').classes()).toContain("finished");

    vi.advanceTimersByTime(1600);
    await flushPromises();
    expect(page.find('[data-test="checklist"]').exists()).toBe(false);
  });

  it("done in the precise tool, glows once the tool closes", async () => {
    await arrive(NEW, ["location", "welcome", "precise"]);
    game.emit("Precise", JSON.stringify({ on: true, looking: false, picked: [] }));
    await flushPromises();
    await hud({ ...NEW, count: 1, placings: 5, turns: 3 });
    game.emit("Catalogue", true);
    await flushPromises();
    game.emit("Catalogue", false);
    await flushPromises();

    expect(game.readSent("CreativeGuide")).toEqual([["checklist"]]);
    vi.advanceTimersByTime(5000);
    await flushPromises();

    game.emit("Precise", JSON.stringify({ on: false }));
    await flushPromises();
    expect(page.get('[data-test="checklist"]').classes()).toContain("finished");

    vi.advanceTimersByTime(1600);
    await flushPromises();
    expect(page.find('[data-test="checklist"]').exists()).toBe(false);
  });

  it("never shows on an island with pieces, before the welcome, before where to build was asked, nor once done", async () => {
    await arrive({ ...NEW, count: 3 });
    expect(page.find('[data-test="checklist"]').exists()).toBe(false);

    for (const seen of [[], ["welcome"], ["location"], ["location", "welcome", "checklist"]]) {
      page.unmount();
      await arrive({ ...NEW, building: false }, seen);
      expect(page.find('[data-test="checklist"]').exists()).toBe(false);
    }
  });

  it("stands under the island card while building and not over the precise tool", async () => {
    await arrive();
    expect(page.find('.corner-right [data-test="checklist"]').exists()).toBe(true);

    game.emit("Precise", JSON.stringify({ on: true, looking: false, picked: [] }));
    await flushPromises();
    expect(page.find('[data-test="checklist"]').exists()).toBe(false);
  });
});

describe("the island's location", () => {
  // The owner on their island from scratch, 312 pieces on it.
  const OWN = { ...HUD, role: "owner", location: "", menu: false };
  // A new owner on their own island as it stands, empty, not building.
  const NEW = { ...OWN, building: false, slot: -1, held: "", count: 0, standing: 0, placings: 0, turns: 0 };
  const PEOPLE = { ready: true, access: "public", arrival: false, barred: [], coBuilders: [], peopleReady: true, people: [] };
  const cards = () => page.findAll('[data-test="location"]');
  const picked = () => cards().filter((each) => each.classes("picked")).map((each) => each.attributes("data-location"));
  const chooser = () => page.find('[data-test="location-chooser"]');
  const more = () => page.get('[data-test="location-more"]');
  const everyPlace = () => page.find('[data-test="location-all"]');
  const banner = () => page.find('[data-test="place-banner"]');
  const moves = () => game.readSent("CreativeLocation");

  const panel = () => page.get('[data-test="island-panel"]');

  // The Location section of the island's panel, open in place.
  async function openSectionOfLocation(hud = OWN, access = PEOPLE) {
    await open(hud);
    game.emit("Access", JSON.stringify(access));
    await openIsland();
    await openSection("location");
  }

  // The places an island can stand at: the panel wide over the game, from the section's button.
  async function openLocation(hud = OWN, access = PEOPLE) {
    await openSectionOfLocation(hud, access);
    await page.get('[data-test="location-change"]').trigger("click");
  }

  // The account saw the welcome earlier, unless a test says otherwise: where to build is asked after it.
  async function arrive(hud = NEW, seen = ["welcome"]) {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open(hud);
    game.emit("Guides", JSON.stringify({ ready: true, seen }));
    await flushPromises();
  }

  const checklist = () => page.find('[data-test="checklist"]');
  const welcome = () => page.find('[data-test="guide"]');

  async function wait(ms) {
    await flushPromises();
    vi.advanceTimersByTime(ms);
    await flushPromises();
  }

  async function press(type, key) {
    document.body.dispatchEvent(new KeyboardEvent(type, { key, bubbles: true, cancelable: true }));
    await flushPromises();
  }

  async function pressAndRelease(key) {
    await press("keydown", key);
    await press("keyup", key);
  }

  it("says in its section where the island stands, by the place's picture and name, and opens the places wide from there", async () => {
    await openSectionOfLocation({ ...OWN, location: "kvatch" });

    expect(page.get('[data-section="location"] .panel-row-state').text()).toBe("Kvatch");
    expect(page.get('[data-test="location-line"]').text()).toBe(TEXTS.locations.line);
    expect(page.get('[data-test="location-now-name"]').text()).toBe("Kvatch");
    expect(page.get('[data-test="location-now"]').text()).toContain("The Gold Coast");
    expect(page.get('[data-test="location-now"] .location-picture img').attributes("src")).toBe(
      "https://catalog.obmp.readym.io/media/places/stills/kvatchmapmarker-1a82a6226a.webp",
    );
    // The narrow panel holds no cards to choose from: the game stays in sight beside it
    expect(cards()).toHaveLength(0);
    expect(panel().classes()).not.toContain("wide");
    expect(page.get(".hud").classes()).not.toContain("dimmed");

    await page.get('[data-test="location-change"]').trigger("click");

    expect(panel().classes()).toContain("wide");
    expect(page.get(".hud").classes()).toContain("dimmed");
    expect(cards()).toHaveLength(8);
    expect(page.find('[data-test="island-section"]').exists()).toBe(false);
    expect(page.get('[data-test="location-leave"]').text()).toContain(TEXTS.tabs.island);
    expect(page.get('[data-test="location-leave"] kbd').text()).toBe("Esc");

    // Back: the narrow panel again, at the section it was left on
    await page.get('[data-test="location-leave"]').trigger("click");
    expect(panel().classes()).not.toContain("wide");
    expect(page.get(".hud").classes()).not.toContain("dimmed");
    expect(page.get('[data-section="location"]').classes()).toContain("picked");
    expect(game.readSent("CreativeCloseCatalogue")).toEqual([]);
  });

  it("says where an island from scratch stands by the page's own drawing of the slab", async () => {
    await openSectionOfLocation();

    expect(page.get('[data-section="location"] .panel-row-state').text()).toBe(TEXTS.locations.places[""].short);
    expect(page.get('[data-test="location-now-name"]').text()).toBe(TEXTS.locations.places[""].name);
    expect(page.get('[data-test="location-now"] .location-picture svg').exists()).toBe(true);
  });

  it("lists nine tiles with from scratch first, Kvatch second and More places last, marks the island's, and shows the one picked with what one finds there", async () => {
    await openLocation({ ...OWN, location: "kvatch" });

    expect(cards().map((each) => each.attributes("data-location"))).toEqual(FIRST);
    expect(cards()).toHaveLength(8);
    expect(cards().slice(0, 2).map((each) => each.get(".location-name").text())).toEqual(["Start from scratch", "Kvatch"]);
    // The ninth tile: the game's own map of Cyrodiil, and how many places it opens
    expect(page.get('.location-grid > :last-child').attributes("data-test")).toBe("location-more");
    expect(more().text()).toContain(TEXTS.locations.more.name);
    expect(more().text()).toContain(TEXTS.locations.more.count(PLACES.length));
    expect(more().get(".location-picture.map img").attributes("src")).toBe("https://catalog.obmp.readym.io/media/places/maps/cyrodiil-resized-b528e77f04.webp");
    expect(picked()).toEqual(["kvatch"]);
    expect(page.findAll('[data-test="location-here"]')).toHaveLength(1);
    expect(page.get('[data-location="kvatch"] [data-test="location-here"]').text()).toBe(TEXTS.locations.here);
    // Kvatch by the still of the hill below it, without the gate to Oblivion
    expect(page.get('[data-location="kvatch"] .location-picture img').attributes("src")).toBe(
      "https://catalog.obmp.readym.io/media/places/stills/kvatchmapmarker-1a82a6226a.webp",
    );
    // From scratch is the page's own drawing: the catalog has no picture of the slab
    expect(page.get('[data-location=""] .location-picture svg').exists()).toBe(true);
    // The place the island stands at is not moved to
    expect(page.get('[data-test="location-is-here"]').text()).toBe(TEXTS.locations.isHere);
    expect(page.find('[data-test="location-move"]').exists()).toBe(false);

    await page.get('[data-location="shardrock"]').trigger("click");

    expect(picked()).toEqual(["shardrock"]);
    expect(page.get('[data-test="location-title"]').text()).toBe("Shardrock");
    expect(page.get('[data-test="location-detail"]').text()).toContain(TEXTS.locations.places.shardrock.ground);
    expect(page.get('[data-test="location-detail"]').text()).toContain(TEXTS.locations.places.shardrock.around);
    expect(page.get('[data-test="location-move"]').text()).toBe(TEXTS.locations.move);
    expect(moves()).toEqual([]);
  });

  it("moves an empty island with nobody else on it at once: the panel closes and the HUD says where it goes until the game shows it there", async () => {
    await openLocation({ ...OWN, count: 0 });

    await page.get('[data-location="kvatch"]').trigger("click");
    await page.get('[data-test="location-move"]').trigger("click");

    expect(moves()).toEqual([["kvatch"]]);
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(1);
    game.emit("Catalogue", false);
    await flushPromises();
    expect(banner().text()).toContain(TEXTS.locations.movingTo);
    expect(banner().get('[data-test="place-name"]').text()).toBe("Kvatch");
    // Opened again, the panel is the narrow one
    await openIsland();
    expect(panel().classes()).not.toContain("wide");
    await closeSurface();

    // The game loaded, and the island stands there
    game.emit("Hud", JSON.stringify({ ...OWN, count: 0, location: "kvatch" }));
    await flushPromises();
    expect(banner().exists()).toBe(false);
  });

  it("asks before a move that carries pieces or people along, and stays on Stay here", async () => {
    await openLocation(OWN, { ...PEOPLE, people: [{ id: 4, name: "Martin", role: "guest" }] });

    await page.get('[data-location="lake-rumare"]').trigger("click");
    await page.get('[data-test="location-move"]').trigger("click");

    const question = page.get('[data-test="location-question"]');
    expect(question.text()).toContain(TEXTS.locations.question("Lake Rumare"));
    expect(question.text()).toContain(TEXTS.locations.carries(312));
    expect(question.text()).toContain(TEXTS.locations.others(1));
    // No arrival point was set: nothing is said of one
    expect(question.find('[data-test="location-arrival"]').exists()).toBe(false);
    expect(moves()).toEqual([]);

    await page.get('[data-test="location-stay"]').trigger("click");
    expect(page.find('[data-test="location-question"]').exists()).toBe(false);
    expect(moves()).toEqual([]);

    // Another place picked meanwhile is asked about anew
    await page.get('[data-test="location-move"]').trigger("click");
    await page.get('[data-location="weatherleah"]').trigger("click");
    expect(page.find('[data-test="location-question"]').exists()).toBe(false);

    await page.get('[data-test="location-move"]').trigger("click");
    expect(page.get('[data-test="location-question"]').text()).toContain(TEXTS.locations.question("Weatherleah"));
    await page.get('[data-test="location-confirm"]').trigger("click");

    expect(moves()).toEqual([["weatherleah"]]);
  });

  it("asks of a move back to from scratch by its own words, and says nothing of people where there are none", async () => {
    await openLocation({ ...OWN, location: "kvatch" });

    await page.get('[data-location=""]').trigger("click");
    await page.get('[data-test="location-move"]').trigger("click");

    const question = page.get('[data-test="location-question"]').text();
    expect(question).toContain(TEXTS.locations.questionScratch);
    expect(question).not.toContain("travel");
  });

  it("says in the question that a move resets the arrival point, where the owner set one", async () => {
    await openLocation(OWN, { ...PEOPLE, arrival: true });

    await page.get('[data-location="lake-rumare"]').trigger("click");
    await page.get('[data-test="location-move"]').trigger("click");

    expect(page.get('[data-test="location-arrival"]').text()).toBe(TEXTS.locations.arrivalResets);
  });

  it("opens every place from More places: by name, searched in a box of their own, narrowed to a region and a kind, and moved to as from the first screen", async () => {
    await openLocation({ ...OWN, location: "kvatch", count: 0 });
    expect(everyPlace().exists()).toBe(false);

    await more().trigger("click");

    expect(everyPlace().exists()).toBe(true);
    expect(cards()).toHaveLength(PLACES.length);
    const names = cards().map((each) => each.get(".location-name").text());
    expect(names).toEqual([...names].sort((one, other) => one.localeCompare(other, "en")));
    // A picture is asked for as its card comes near the view
    expect(cards()[0].get("img").attributes("loading")).toBe("lazy");
    // The island's own place is picked and marked there
    expect(picked()).toEqual(["kvatch"]);
    expect(page.findAll('[data-test="location-here"]')).toHaveLength(1);
    expect(page.get('[data-location="kvatch"] [data-test="location-here"]').exists()).toBe(true);
    expect(page.get('[data-test="location-found"]').text()).toBe(TEXTS.locations.all.found(PLACES.length));

    // Every place has a search box of its own, and the way back to the narrow panel says no key: Esc is the box's here
    const search = page.get('[data-test="location-search"]');
    expect(search.attributes("placeholder")).toBe(TEXTS.locations.all.search);
    expect(page.find('[data-test="location-leave"] kbd').exists()).toBe(false);
    await search.setValue("fort");
    expect(cards().length).toBeGreaterThan(10);
    expect(cards().length).toBeLessThan(PLACES.length);
    await search.setValue("sutch fort");
    expect(cards().map((each) => each.attributes("data-location"))).toEqual(["fortsutchmapmarker"]);
    expect(picked()).toEqual(["fortsutchmapmarker"]);
    await search.setValue("no such place");
    expect(cards()).toHaveLength(0);
    expect(page.get('[data-test="location-nothing"]').text()).toBe(TEXTS.locations.all.nothing);
    await search.setValue("");
    expect(everyPlace().exists()).toBe(true);

    await page.get('[data-region="The Jerall Mountains"]').trigger("click");
    const inJerall = cards().length;
    expect(inJerall).toBeGreaterThan(5);
    expect(cards().every((each) => each.get(".location-region").text() === "The Jerall Mountains")).toBe(true);
    await page.get('[data-kind="cave"]').trigger("click");
    expect(cards().length).toBeGreaterThan(0);
    expect(cards().length).toBeLessThan(inJerall);
    expect(page.get('[data-test="location-found"]').text()).toBe(TEXTS.locations.all.found(cards().length));
    await page.findAll('[data-test="location-kind"]')[0].trigger("click");
    expect(cards()).toHaveLength(inJerall);

    await page.get('[data-location="dragonclawrockmapmarker"]').trigger("click");
    expect(picked()).toEqual(["dragonclawrockmapmarker"]);
    expect(page.get('[data-test="location-title"]').text()).toBe("Dragonclaw Rock");
    expect(page.get('[data-test="location-detail"]').text()).toContain(TEXTS.locations.kinds.landmark.one);
    expect(page.get('[data-test="location-detail"]').text()).toContain(TEXTS.locations.land);
    await page.get('[data-test="location-move"]').trigger("click");

    expect(moves()).toEqual([["dragonclawrockmapmarker"]]);
  });

  it("moves the pick with the arrows, opens the ninth tile on Enter, and goes back a layer on each Esc: every place, a question, the wide view, then the panel", async () => {
    await openLocation({ ...OWN, location: "kvatch" });

    await press("keydown", "ArrowDown");
    expect(picked()).toEqual(["applewatchmapmarker"]);
    await press("keydown", "ArrowDown");
    await press("keydown", "ArrowRight");
    expect(picked()).toEqual([]);
    expect(more().classes()).toContain("picked");
    expect(page.get('[data-test="location-title"]').text()).toBe(TEXTS.locations.more.name);
    expect(page.get('[data-test="location-open"]').text()).toBe(TEXTS.locations.more.open);
    expect(page.find('[data-test="location-move"]').exists()).toBe(false);

    await press("keydown", "Enter");
    expect(everyPlace().exists()).toBe(true);
    expect(picked()).toEqual(["kvatch"]);

    // Rows of four there
    const keys = cards().map((each) => each.attributes("data-location"));
    await press("keydown", "ArrowDown");
    expect(picked()).toEqual([keys[keys.indexOf("kvatch") + 4]]);
    await press("keydown", "ArrowUp");
    expect(picked()).toEqual(["kvatch"]);

    await pressAndRelease("Escape");
    expect(everyPlace().exists()).toBe(false);
    expect(panel().classes()).toContain("wide");
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(0);
    expect(picked()).toEqual(["kvatch"]);

    // Enter on a place asks for the move as its button does, and does not answer the question
    await press("keydown", "ArrowRight");
    expect(picked()).toEqual(["lake-rumare"]);
    await press("keydown", "Enter");
    expect(page.get('[data-test="location-question"]').text()).toContain(TEXTS.locations.question("Lake Rumare"));
    await press("keydown", "Enter");
    expect(moves()).toEqual([]);

    // Esc lets the question go, and the places stay
    await pressAndRelease("Escape");
    expect(page.find('[data-test="location-question"]').exists()).toBe(false);
    expect(panel().classes()).toContain("wide");
    expect(picked()).toEqual(["lake-rumare"]);

    // A place with no card on the first screen shows on the ninth tile there
    await more().trigger("click");
    await page.get('[data-location="fortsutchmapmarker"]').trigger("click");
    await page.get('[data-test="location-back"]').trigger("click");
    expect(everyPlace().exists()).toBe(false);
    expect(more().classes()).toContain("picked");

    // Esc on the first screen: back to the narrow panel, and only then out of it
    await pressAndRelease("Escape");
    expect(panel().classes()).not.toContain("wide");
    expect(page.get('[data-section="location"]').classes()).toContain("picked");
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(0);

    await pressAndRelease("Escape");
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(1);
  });

  it("marks the ninth tile for an island that stands at a place behind it, and the place among all of them", async () => {
    await openSectionOfLocation({ ...OWN, location: "fortsutchmapmarker" });
    expect(page.get('[data-section="location"] .panel-row-state').text()).toBe("Fort Sutch");
    expect(page.get('[data-test="location-now-name"]').text()).toBe("Fort Sutch");
    await page.get('[data-test="location-change"]').trigger("click");

    expect(picked()).toEqual([]);
    expect(more().classes()).toEqual(expect.arrayContaining(["picked", "here"]));
    expect(more().get('[data-test="location-here"]').text()).toBe(TEXTS.locations.here);
    expect(page.get('[data-test="location-title"]').text()).toBe("Fort Sutch");
    expect(page.get('[data-test="location-is-here"]').exists()).toBe(true);

    await more().trigger("click");
    expect(picked()).toEqual(["fortsutchmapmarker"]);
    expect(page.get('[data-location="fortsutchmapmarker"] [data-test="location-here"]').exists()).toBe(true);
  });

  it("says in the Ground section that at a location the land is the island's ground, in place of the section's own line", async () => {
    await openSectionOfLocation({ ...OWN, location: "bruma", ground: "sand" });
    await openSection("ground");

    expect(page.get('[data-test="ground-line"]').text()).toBe(TEXTS.islandSettings.landLine("Bruma"));
    expect(page.get('[data-test="ground-line"]').text()).toContain("Bruma has its own land");
  });

  it("welcomes a new owner first, asks where to build a moment after the welcome is closed, and begins the first steps at the place chosen once the game shows the island there", async () => {
    await arrive(NEW, []);
    await wait(1000);

    // The welcome, and for as long as it is up nothing else
    expect(welcome().attributes("data-guide")).toBe("welcome");
    expect(chooser().exists()).toBe(false);
    await wait(5000);
    expect(chooser().exists()).toBe(false);
    expect(checklist().exists()).toBe(false);

    await pressAndRelease("Escape");

    // Closed: where to build is not asked in the same frame, and the first steps wait for the answer
    expect(welcome().exists()).toBe(false);
    expect(game.readSent("CreativeGuide")).toEqual([["welcome"]]);
    expect(chooser().exists()).toBe(false);
    expect(checklist().exists()).toBe(false);
    await wait(999);
    expect(chooser().exists()).toBe(false);
    await wait(1);
    expect(chooser().exists()).toBe(true);
    expect(checklist().exists()).toBe(false);
    expect(game.readSent("CreativeCard")).toEqual([["welcome", true, false], ["welcome", false, false], ["location", true, false]]);

    await wait(600);
    await page.get('[data-location="kvatch"]').trigger("click");
    await page.get('[data-test="location-build"]').trigger("click");

    expect(chooser().exists()).toBe(false);
    expect(moves()).toEqual([["kvatch"]]);
    expect(game.readSent("CreativeGuide")).toEqual([["welcome"], ["location"]]);

    // On its way: the game is about to load, and nothing begins on the island it leaves
    expect(checklist().exists()).toBe(false);
    await wait(5000);
    expect(checklist().exists()).toBe(false);

    // The game loads: it asks for its guides anew, and the island rises at the place
    game.emit("Guides", JSON.stringify({ ready: false, seen: ["location", "welcome"] }));
    game.emit("Hud", JSON.stringify({ ...NEW, location: "kvatch", rising: true }));
    await flushPromises();
    expect(checklist().exists()).toBe(false);

    // There, the first steps, and no card again
    game.emit("Guides", JSON.stringify({ ready: true, seen: ["location", "welcome"] }));
    game.emit("Hud", JSON.stringify({ ...NEW, location: "kvatch" }));
    await flushPromises();
    expect(checklist().exists()).toBe(true);
    await wait(5000);
    expect(welcome().exists()).toBe(false);
    expect(chooser().exists()).toBe(false);
    expect(game.readSent("CreativeGuide")).toEqual([["welcome"], ["location"]]);
  });

  it("begins the first steps on the island from scratch when a move chosen never comes: the wait ends by itself", async () => {
    await arrive();
    await wait(1000);
    await wait(600);
    await page.get('[data-location="kvatch"]').trigger("click");
    await page.get('[data-test="location-build"]').trigger("click");

    await wait(MOVING_MS - 1);
    expect(checklist().exists()).toBe(false);
    await wait(1);
    expect(checklist().exists()).toBe(true);
  });

  it("asks an owner who saw the welcome earlier where to build a moment after their empty island stands, with from scratch picked, and builds at the place chosen with the arrows and Enter", async () => {
    await arrive();
    await wait(999);
    expect(chooser().exists()).toBe(false);
    await wait(1);

    expect(chooser().exists()).toBe(true);
    expect(welcome().exists()).toBe(false);
    expect(checklist().exists()).toBe(false);
    expect(chooser().text()).toContain(TEXTS.locations.ask);
    expect(picked()).toEqual([""]);
    expect(page.find('[data-test="location-here"]').exists()).toBe(false);
    expect(page.find('[data-test="location-move"]').exists()).toBe(false);
    expect(game.readSent("CreativeCard")).toEqual([["location", true, false]]);

    await wait(600);
    await press("keydown", "ArrowRight");
    expect(picked()).toEqual(["kvatch"]);
    await press("keydown", "ArrowDown");
    expect(picked()).toEqual(["applewatchmapmarker"]);
    await press("keydown", "ArrowUp");
    await press("keydown", "ArrowLeft");
    await press("keydown", "ArrowLeft");
    expect(picked()).toEqual([""]);
    await press("keydown", "ArrowRight");

    // Enter acts as it comes up, so its release does not reach the game
    await press("keydown", "Enter");
    expect(chooser().exists()).toBe(true);
    await press("keyup", "Enter");

    expect(chooser().exists()).toBe(false);
    expect(moves()).toEqual([["kvatch"]]);
    expect(game.readSent("CreativeGuide")).toEqual([["location"]]);
    expect(game.readSent("CreativeCard")).toEqual([["location", true, false], ["location", false, false]]);

    // Nothing rises or begins while the island is on its way: the game is about to load
    await wait(5000);
    expect(welcome().exists()).toBe(false);
    expect(checklist().exists()).toBe(false);

    // There, the first steps
    game.emit("Hud", JSON.stringify({ ...NEW, location: "kvatch" }));
    await flushPromises();
    expect(checklist().exists()).toBe(true);
    await wait(5000);
    expect(welcome().exists()).toBe(false);
  });

  it("keeps the island from scratch on Esc and on Build here with from scratch picked, moves nothing, and the first steps begin where the builder stands", async () => {
    await arrive();
    await wait(1000);
    await wait(600);
    expect(checklist().exists()).toBe(false);

    await pressAndRelease("Escape");

    expect(chooser().exists()).toBe(false);
    expect(moves()).toEqual([]);
    expect(game.readSent("CreativeGuide")).toEqual([["location"]]);
    expect(checklist().exists()).toBe(true);
    await wait(5000);
    expect(welcome().exists()).toBe(false);

    page.unmount();
    await arrive();
    await wait(1000);
    await wait(600);
    await page.get('[data-location="shardrock"]').trigger("click");
    await page.get('[data-location=""]').trigger("click");
    await page.get('[data-test="location-build"]').trigger("click");

    expect(chooser().exists()).toBe(false);
    expect(moves()).toEqual([]);
    expect(checklist().exists()).toBe(true);
  });

  it("asks where to build once the island's panel is closed, for a welcome read from its ? before it rose", async () => {
    await arrive(NEW, []);
    game.emit("Catalogue", true, "island");
    await flushPromises();
    await page.get('[data-test="island-guide"]').trigger("click");
    await wait(600);
    await pressAndRelease("Escape");
    expect(game.readSent("CreativeGuide")).toEqual([["welcome"]]);

    // The panel is still open: the choice waits for it
    await wait(5000);
    expect(chooser().exists()).toBe(false);

    await closeSurface();
    await wait(1000);
    expect(chooser().exists()).toBe(true);
  });

  it("asks nothing and begins nothing over a piece placed in the moment after the welcome, until the island is undone to no pieces", async () => {
    await arrive(NEW, []);
    await wait(1000);
    await wait(600);
    await pressAndRelease("Escape");
    game.emit("Hud", JSON.stringify({ ...NEW, building: true, count: 1, standing: 1, placings: 1 }));

    await wait(5000);
    expect(chooser().exists()).toBe(false);
    expect(checklist().exists()).toBe(false);
    expect(game.readSent("CreativeGuide")).toEqual([["welcome"]]);

    game.emit("Hud", JSON.stringify({ ...NEW, building: true, placings: 1 }));
    await wait(1000);
    expect(chooser().exists()).toBe(true);
    await wait(600);
    await pressAndRelease("Escape");
    expect(checklist().exists()).toBe(true);
  });

  it("never asks an owner who has built, also after the welcome they read over what they built", async () => {
    await arrive({ ...NEW, count: 3 }, []);
    await wait(1000);
    expect(welcome().attributes("data-guide")).toBe("welcome");
    await wait(600);
    await pressAndRelease("Escape");

    await wait(5000);
    expect(chooser().exists()).toBe(false);
    expect(game.readSent("CreativeCard")).toEqual([["welcome", true, false], ["welcome", false, false]]);
  });

  it("builds at a card clicked and then Build here", async () => {
    await arrive();
    await wait(1000);
    await wait(600);

    await page.get('[data-location="waters-edge"]').trigger("click");
    expect(chooser().exists()).toBe(true);
    await page.get('[data-test="location-build"]').trigger("click");

    expect(moves()).toEqual([["waters-edge"]]);
  });

  it("opens every place from the chooser's ninth tile, where words typed are its search box's, Esc comes back and Enter builds at the place picked", async () => {
    await arrive();
    await wait(1000);
    await wait(600);

    // On the first screen a letter is the card's, and goes nowhere
    const letter = new KeyboardEvent("keydown", { key: "f", bubbles: true, cancelable: true });
    document.body.dispatchEvent(letter);
    expect(letter.defaultPrevented).toBe(true);

    await press("keydown", "ArrowDown");
    await press("keydown", "ArrowDown");
    await press("keydown", "ArrowRight");
    await press("keydown", "ArrowRight");
    expect(picked()).toEqual([]);
    expect(more().classes()).toContain("picked");
    expect(page.get('[data-test="location-build"]').text()).toContain(TEXTS.locations.more.open);
    await pressAndRelease("Enter");

    expect(chooser().exists()).toBe(true);
    expect(everyPlace().exists()).toBe(true);
    expect(moves()).toEqual([]);
    expect(cards()).toHaveLength(PLACES.length);
    expect(page.find('[data-test="location-here"]').exists()).toBe(false);
    expect(picked()).toEqual([cards()[0].attributes("data-location")]);
    expect(page.get('[data-test="location-build"]').text()).toContain(TEXTS.locations.build);

    // A letter goes on to the search box now, and the arrows to what the search finds
    const typed = new KeyboardEvent("keydown", { key: "f", bubbles: true, cancelable: true });
    document.body.dispatchEvent(typed);
    expect(typed.defaultPrevented).toBe(false);
    await page.get('[data-test="location-search"]').setValue("applewatch");
    expect(cards().map((each) => each.attributes("data-location"))).toEqual(["applewatchmapmarker"]);
    // What the search finds is picked, where it no longer finds what was
    expect(picked()).toEqual(["applewatchmapmarker"]);
    await press("keydown", "ArrowRight");
    expect(picked()).toEqual(["applewatchmapmarker"]);

    // Enter on a search that finds nothing builds nowhere
    await page.get('[data-test="location-search"]').setValue("no such place");
    await pressAndRelease("Enter");
    expect(chooser().exists()).toBe(true);
    expect(moves()).toEqual([]);
    await page.get('[data-test="location-search"]').setValue("applewatch");

    // Esc comes back to the first screen, the chooser still up: Applewatch has a card there
    await pressAndRelease("Escape");
    expect(chooser().exists()).toBe(true);
    expect(everyPlace().exists()).toBe(false);
    expect(picked()).toEqual(["applewatchmapmarker"]);

    await more().trigger("click");
    expect(cards()).toHaveLength(PLACES.length);
    await page.get('[data-location="fortsutchmapmarker"]').trigger("click");
    await pressAndRelease("Enter");

    expect(chooser().exists()).toBe(false);
    expect(moves()).toEqual([["fortsutchmapmarker"]]);
  });

  it("takes a key held as the chooser rose for held until it comes up", async () => {
    await arrive();
    await wait(1000);
    await press("keydown", "Enter");
    await wait(600);
    await press("keydown", "Enter");
    await press("keyup", "Enter");
    expect(chooser().exists()).toBe(true);

    await pressAndRelease("Enter");
    expect(chooser().exists()).toBe(false);
  });

  it("never asks where to build over an island with pieces, one that stands at a place, another's, or once asked", async () => {
    for (const [hud, seen] of [
      [{ ...NEW, count: 3 }, ["welcome"]],
      [{ ...NEW, location: "kvatch" }, ["welcome"]],
      [{ ...NEW, role: "guest", mayBuild: false, owner: "Valen" }, ["welcome"]],
      [NEW, ["welcome", "location"]],
    ]) {
      await arrive(hud, seen);
      await wait(5000);
      expect(chooser().exists()).toBe(false);
      page.unmount();
      vi.useRealTimers();
    }
  });

  it("names the place over the game as anyone arrives on an island that stands at one, and nothing from scratch", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await open({ ...OWN, building: false, location: "kvatch", arriving: true });

    expect(banner().get('[data-test="place-name"]').text()).toBe("Kvatch");
    expect(banner().text()).toContain("The Gold Coast");
    expect(banner().get('[data-test="place-sub"]').text()).toBe(TEXTS.locations.yours);

    // It stays a moment past the arrival's end, and goes
    game.emit("Hud", JSON.stringify({ ...OWN, building: false, location: "kvatch", arriving: false }));
    await wait(5999);
    expect(banner().exists()).toBe(true);
    await wait(1);
    expect(banner().exists()).toBe(false);

    // On another's island, by its owner's name
    game.emit("Hud", JSON.stringify({ ...OWN, building: false, mayBuild: false, role: "guest", owner: "Valen", location: "bruma", arriving: true }));
    await flushPromises();
    expect(banner().get('[data-test="place-name"]').text()).toBe("Bruma");
    expect(banner().get('[data-test="place-sub"]').text()).toBe("Valen's island");

    page.unmount();
    await open({ ...OWN, building: false, arriving: true });
    expect(banner().exists()).toBe(false);
  });

  it("says on an island's card to visit where it stands, with the place's picture where it stands at one", async () => {
    await open(OWN);
    await openIsland();
    await page.get('[data-test="tab-visit"]').trigger("click");
    game.emit(
      "Islands",
      JSON.stringify({
        ready: true,
        players: [],
        islands: [
          { owner: "a1", name: "Valen", weather: "fog", location: "kvatch", pieces: 1420, people: 1, ownerHere: true, invited: false, coBuilder: false },
          { owner: "b2", name: "Martin", weather: "fog", location: "", pieces: 12, people: 0, ownerHere: false, invited: false, coBuilder: false },
        ],
      }),
    );
    await flushPromises();

    const visit = page.findAll('[data-test="visit-card"]');
    expect(visit.map((each) => each.get('[data-test="visit-where"]').text())).toEqual(["Kvatch, 1,420 pieces", "From scratch, 12 pieces"]);
    expect(visit[0].get(".visit-banner").attributes("style")).toContain("/media/places/stills/kvatchmapmarker-1a82a6226a.webp");
    expect(visit[1].get(".visit-banner").attributes("style")).toContain("/img/weather/fog.webp");
  });
});

describe("the photo mode", () => {
  // Three of the game's looks, with the numbers it says them by.
  const LOOKS = [
    { key: "natural", saturation: 1, contrast: 1, tint: [1, 1, 1], vignette: 0, grain: 0, focus: 0 },
    { key: "oldfilm", saturation: 0.3, contrast: 1, tint: [1, 1, 1], vignette: 0.7, grain: 0.6, focus: 0 },
    { key: "portrait", saturation: 1, contrast: 1, tint: [1, 1, 1], vignette: 0.3, grain: 0, focus: 300 },
  ];
  const ON = { on: true, row: "look", look: "oldfilm", vignette: 0.7, grain: 0.6, focus: 0, aperture: 2.8, focusAt: 0, apertureAt: 0.3, changed: false };
  const panel = () => page.find('[data-test="photo"]');
  const rows = () => Object.fromEntries(panel().findAll('[data-test="photo-row"]').map((row) => [row.attributes("data-row"), row]));

  async function shoot(state = ON, hud = HUD) {
    await open(hud);
    game.emit("PhotoLooks", JSON.stringify(LOOKS));
    game.emit("Photo", JSON.stringify(state));
    await flushPromises();
  }

  it("shows its panel in place of the HUD, and its own keys at the foot of the screen", async () => {
    await open();
    expect(panel().exists()).toBe(false);

    game.emit("PhotoLooks", JSON.stringify(LOOKS));
    game.emit("Photo", JSON.stringify(ON));
    await flushPromises();

    expect(panel().text()).toContain(TEXTS.photo.title);
    for (const gone of ["chip", "meter", "bar", "hand", "keys-card"]) expect(page.find(`[data-test="${gone}"]`).exists()).toBe(false);
    expect(page.find(".reticle").exists()).toBe(false);
    const hints = page.get('[data-test="hints"]');
    expect(hints.findAll("kbd.arrow-key").map((key) => key.attributes("data-key"))).toEqual(["up", "down", "left", "right"]);
    for (const hint of [TEXTS.photo.reset, TEXTS.photo.camera, TEXTS.hidePage, TEXTS.photo.leave]) expect(hints.text()).toContain(hint.does);
    expect(hints.text()).toContain(TEXTS.switchToWalk);
    expect(hints.text()).not.toContain(TEXTS.acts.place.does);
    // Its keys are all on the screen: no H among them
    expect(hints.findAll("kbd").map((cap) => cap.text())).not.toContain("H");

    game.emit("Photo", JSON.stringify({ on: false }));
    await flushPromises();

    expect(panel().exists()).toBe(false);
    expect(page.find('[data-test="bar"]').exists()).toBe(true);
  });

  it("shows every look the game says as a picture with its name, the one over the game marked", async () => {
    await shoot();

    const looks = panel().findAll('[data-test="photo-look"]');
    expect(looks.map((look) => look.attributes("data-look"))).toEqual(["natural", "oldfilm", "portrait"]);
    expect(looks.map((look) => look.get(".photo-look-name").text())).toEqual(["Natural", "Old film", "Portrait"]);
    expect(looks.filter((look) => look.classes("picked")).map((look) => look.attributes("data-look"))).toEqual(["oldfilm"]);
    expect(panel().get('[data-test="photo-look-now"]').text()).toBe("Old film");
    expect(rows().look.classes()).toContain("picked");

    game.emit("Photo", JSON.stringify({ ...ON, look: "portrait" }));
    await flushPromises();

    expect(panel().get('[data-test="photo-look-now"]').text()).toBe("Portrait");
    expect(panel().findAll('[data-test="photo-look"].picked').map((look) => look.attributes("data-look"))).toEqual(["portrait"]);
  });

  it("draws a look's picture through the look's own numbers: its colours, its grain, its corners and its focus", async () => {
    await shoot();

    const [natural, oldFilm, portrait] = panel().findAll(".look-picture");
    // The same still for every look, from the catalog site the pieces' pictures come from
    for (const picture of [natural, oldFilm, portrait]) expect(picture.get("img").attributes("src")).toContain("/media/places/stills/wawnetinnmapmarker-4ed7ac0206.webp");
    expect(natural.get("feColorMatrix").attributes("values")).toBe("1 0 0 0 0 0 1 0 0 0 0 0 1 0 0 0 0 0 1 0");
    expect(oldFilm.get("feColorMatrix").attributes("values").split(" ").slice(0, 3).map(Number)).toEqual([0.4488, 0.5006, 0.0505]);
    expect(oldFilm.get(".look-scene").attributes("style")).toContain("url(#look-colours-oldfilm)");
    expect(oldFilm.get(".look-grain").attributes("style")).toContain("opacity: 0.6");
    expect(oldFilm.get(".look-vignette").attributes("style")).toContain("opacity: 0.7");
    expect(natural.find(".look-grain").exists() || natural.find(".look-vignette").exists() || natural.find(".look-blur").exists()).toBe(false);
    expect(portrait.find(".look-blur").exists()).toBe(true);
    expect(oldFilm.find(".look-blur").exists()).toBe(false);

    // A still that does not load leaves the page's own drawing, through the same colours
    await oldFilm.get("img").trigger("error");
    expect(oldFilm.find("img").exists()).toBe(false);
    expect(oldFilm.get(".look-scene svg").exists()).toBe(true);
  });

  it("says each setting in words with a track as full as it is, lights the row the arrows change and dims the aperture while the focus is off", async () => {
    await shoot({ ...ON, row: "vignette" });

    const now = rows();
    expect(Object.keys(now)).toEqual(["look", "vignette", "grain", "focus", "aperture"]);
    expect(["vignette", "grain", "focus", "aperture"].map((row) => now[row].get(".photo-value").text())).toEqual(["70%", "60%", TEXTS.photo.off, "f/2.8"]);
    expect(now.vignette.get(".photo-fill").attributes("style")).toContain("width: 70%");
    expect(now.focus.get(".photo-fill").attributes("style")).toContain("width: 0%");
    expect(now.vignette.classes()).toContain("picked");
    expect(now.look.classes()).not.toContain("picked");
    expect(now.aperture.classes()).toContain("idle");

    game.emit("Photo", JSON.stringify({ ...ON, row: "aperture", vignette: 0, grain: 0, focus: 300, aperture: 1.4, focusAt: 0.4, apertureAt: 0.1, changed: true }));
    await flushPromises();

    const then = rows();
    expect(["vignette", "grain", "focus", "aperture"].map((row) => then[row].get(".photo-value").text())).toEqual([TEXTS.photo.gamesOwn, TEXTS.photo.gamesOwn, "3 m", "f/1.4"]);
    expect(then.aperture.classes()).toContain("picked");
    expect(then.aperture.classes()).not.toContain("idle");
    expect(then.aperture.get(".photo-fill").attributes("style")).toContain("width: 10%");
  });

  it("lets Backspace wait until something differs from the look's own", async () => {
    await shoot();
    const reset = () => page.findAll('[data-test="hints"] .hint').find((hint) => hint.text().includes(TEXTS.photo.reset.does));
    expect(reset().classes()).toContain("dim");

    game.emit("Photo", JSON.stringify({ ...ON, grain: 0.2, changed: true }));
    await flushPromises();

    expect(reset().classes()).not.toContain("dim");
  });

  it("goes with everything else of the page on F1, and keeps its keys and its panel on H, which has no card to show there", async () => {
    await open();
    game.emit("ToggleKeys");
    await flushPromises();
    expect(page.find('[data-test="keys-card"]').exists()).toBe(true);

    // The card goes as the mode comes on, and H brings none up in it
    game.emit("PhotoLooks", JSON.stringify(LOOKS));
    game.emit("Photo", JSON.stringify(ON));
    await flushPromises();
    game.emit("ToggleKeys");
    await flushPromises();
    expect(page.find('[data-test="keys-card"]').exists()).toBe(false);
    expect(page.find('[data-test="hints"]').exists()).toBe(true);
    expect(panel().exists()).toBe(true);

    game.emit("Hud", JSON.stringify({ ...HUD, hidden: true }));
    await flushPromises();
    expect(panel().exists()).toBe(false);
    expect(page.find('[data-test="hidden"]').exists()).toBe(true);

    game.emit("Hud", JSON.stringify({ ...HUD, hidden: false }));
    await flushPromises();
    expect(panel().exists()).toBe(true);
  });

  it("is there for a guest on another's island too, and still shows a line for the player", async () => {
    await shoot(ON, { ...HUD, building: false, mayBuild: false, role: "guest", owner: "Valen", flying: false });

    expect(panel().exists()).toBe(true);
    expect(page.get('[data-test="hints"]').text()).toContain(TEXTS.switchToFly);

    game.emit("Toast", "NoGroundYet", "");
    await flushPromises();

    expect(page.get('[data-test="toast"]').text()).toBe(TEXTS.toasts.NoGroundYet);
  });

  it("says nothing to the game: the game hears the mode's keys itself", async () => {
    await shoot();
    const sent = game.readSent("CreativeSound").length;

    for (const key of ["ArrowLeft", "ArrowDown", "Backspace", "F1", "F10", "Escape"]) window.dispatchEvent(new KeyboardEvent("keydown", { key, bubbles: true, cancelable: true }));
    await flushPromises();

    expect(panel().exists()).toBe(true);
    expect(game.readSent("CreativeCloseCatalogue")).toEqual([]);
    expect(game.readSent("CreativeSound")).toHaveLength(sent);
  });

  it("keeps the welcome down while it is on", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await shoot(ON, { ...HUD, building: false, slot: -1, held: "", count: 0, standing: 0, role: "owner", menu: false });
    game.emit("Guides", JSON.stringify({ ready: true, seen: ["location"] }));
    await flushPromises();
    vi.advanceTimersByTime(5000);
    await flushPromises();
    expect(page.find('[data-test="guide"]').exists()).toBe(false);

    game.emit("Photo", JSON.stringify({ on: false }));
    await flushPromises();
    vi.advanceTimersByTime(1000);
    await flushPromises();

    expect(page.find('[data-test="guide"]').attributes("data-guide")).toBe("welcome");
  });
});

describe("the island's size", () => {
  const tiles = () => page.findAll('[data-test="size"]');

  it("is picked by a tile of the panel, and the one the island has is marked", async () => {
    await open();
    await openIsland();
    await openSection("size");
    expect(tiles().map((tile) => tile.find(".weather-name").text())).toEqual(["Small", "Medium", "Large"]);
    expect(tiles().map((tile) => tile.classes("picked"))).toEqual([false, true, false]);

    await tiles()[2].trigger("click");
    expect(game.readSent("CreativeSize")).toEqual([["large"]]);
  });

  it("cannot be one that pieces are in the way of, and says how many", async () => {
    await open({ ...HUD, sizes: [{ key: "small", side: 64, outside: 38 }, { key: "", side: 128, outside: 0 }] });
    await openIsland();
    await openSection("size");
    expect(tiles()[0].attributes("disabled")).toBeDefined();
    expect(tiles()[0].get('[data-test="size-side"]').text()).toBe("38 pieces outside");
    expect(tiles()[1].get('[data-test="size-side"]').text()).toBe("128 x 128 m");
  });
});

describe("every piece off the island at once", () => {
  const button = () => page.get('[data-test="clear-button"]');

  it("goes only once the button was held, and closes the panel on the empty island", async () => {
    await open();
    await openIsland();
    expect(page.get('[data-test="island-clear"]').text()).toBe(TEXTS.clearIsland.pieces(312));
    await openSection("clear");
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });

    await button().trigger("mousedown", { button: 0 });
    vi.advanceTimersByTime(HOLD_MS - 1);
    await button().trigger("mouseup");
    vi.advanceTimersByTime(HOLD_MS);
    expect(game.readSent("CreativeClearIsland")).toHaveLength(0);

    await button().trigger("mousedown", { button: 0 });
    vi.advanceTimersByTime(HOLD_MS);
    expect(game.readSent("CreativeClearIsland")).toHaveLength(1);
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(1);
  });

  it("has nothing to hold on an island with no piece", async () => {
    await open({ ...HUD, count: 0, standing: 0 });
    await openIsland();
    await openSection("clear");
    expect(button().attributes("disabled")).toBeDefined();
  });

  it("says over the game how many go while the two keys are held, in place of what the aim is on", async () => {
    await open({ ...HUD, clearingIsland: 1.5, aimed: "StoneWall01" });
    expect(page.get('[data-test="clearing-island"]').text()).toBe("Hold to remove all 312 pieces");
    expect(page.get('[data-test="hold-ring"]').attributes("style")).toContain("1.5s");
    expect(page.find('[data-test="aimed-piece"]').exists()).toBe(false);
  });

  it("is on the card of all keys for the owner alone", () => {
    const rows = (own) => keyCard("building", own).flatMap((section) => section.rows);
    expect(rows(true)).toContain(TEXTS.keyCard.rows.clearIsland);
    expect(rows(false)).not.toContain(TEXTS.keyCard.rows.clearIsland);
  });
});

describe("the island's surroundings", () => {
  const KVATCH = { ...HUD, location: "kvatch", cleared: 12, mostCleared: 1000 };

  async function openSurroundings(hud = KVATCH) {
    await open(hud);
    await openIsland();
    await openSection("surroundings");
  }

  const section = () => page.get('[data-test="surroundings"]');
  const button = () => page.get('[data-test="surroundings-bring-back"]');

  it("say under the crosshair that the aim is on a thing of the game's own, which no outline can", async () => {
    await open({ ...HUD, slot: -1, held: "" });
    expect(page.find('[data-test="aimed-world"]').exists()).toBe(false);

    game.emit("Hud", JSON.stringify({ ...HUD, slot: -1, held: "", world: true }));
    await flushPromises();

    const label = page.get('[data-test="aimed-world"]');
    expect(label.classes()).toContain("at-reticle");
    expect(label.text()).toContain(TEXTS.surroundings.aimed);
    // The hold that removes it, in the words of the hold that removes a piece
    expect([label.get(".hint-how").text(), label.get(".hint-does").text()]).toEqual([TEXTS.acts.remove.how, TEXTS.acts.remove.does]);
    expect(label.get(".mouse").attributes("data-key")).toBe("rmb");
  });

  it("close the hold's ring in another colour on a thing of the game's own than on a piece", async () => {
    await open({ ...HUD, slot: -1, held: "", removing: 0.5, holds: 1 });
    expect(page.get('[data-test="hold-ring"]').classes()).not.toContain("world");

    game.emit("Hud", JSON.stringify({ ...HUD, slot: -1, held: "", removing: 0.5, holds: 2, world: true, clearing: true }));
    await flushPromises();

    expect(page.get('[data-test="hold-ring"]').classes()).toContain("world");
    // While the hold runs the word stays and the way to do it goes: it is being done
    const label = page.get('[data-test="aimed-world"]');
    expect(label.classes()).toContain("clearing");
    expect(label.text()).toBe(TEXTS.surroundings.aimed);
  });

  it("say the piece the cursor is on and what differs of the piece in hand by the cursor too, in the view from above", async () => {
    await open({ ...HUD, overview: true, flying: false, lift: 91, aimed: "StoneWall01" });
    window.dispatchEvent(new MouseEvent("mousemove", { bubbles: true, clientX: 320, clientY: 180 }));
    await flushPromises();

    const piece = page.get('[data-test="overview"] [data-test="aimed-piece"]');
    expect(piece.classes()).toContain("at-cursor");
    expect(piece.attributes("style")).toContain("left: 320px");
    expect(piece.get(".aim-name").text()).toBe("Stone Wall 01");
    const above = page.get('[data-test="overview"] [data-test="aim-differs"]');
    expect([above.classes("at-cursor"), above.text()]).toEqual([true, "+91 cm"]);
    // Once, at the cursor: none at the middle of the screen, where no crosshair is
    expect(page.findAll('[data-test="aim-differs"]')).toHaveLength(1);
  });

  it("say the same by the cursor in the view from above", async () => {
    await open({ ...HUD, overview: true, flying: false, slot: -1, held: "", world: true, clearing: true, removing: 0.5, holds: 1 });
    window.dispatchEvent(new MouseEvent("mousemove", { bubbles: true, clientX: 320, clientY: 180 }));
    await flushPromises();

    const label = page.get('[data-test="aimed-world"]');
    expect(label.classes()).toContain("at-cursor");
    expect(label.attributes("style")).toContain("left: 320px");
    expect(page.get('[data-test="hold-ring"]').classes()).toContain("world");
  });

  it("list how many are removed beside the section's name, and in it of how many, with how it is done as two keys", async () => {
    await openSurroundings();

    expect(page.get('[data-test="island-surroundings"]').text()).toBe(TEXTS.surroundings.state(12));
    expect(page.get('[data-test="surroundings-count"]').text()).toBe("12 of 1,000 removed");
    expect(page.get('[data-test="surroundings-line"]').text()).toBe(TEXTS.surroundings.line);
    // How it is done: the hold over the game and the way back, a key each, and no list of rules under them
    const how = page.get('[data-test="surroundings-how"]');
    expect(how.findAll(".hint-does").map((each) => each.text())).toEqual(TEXTS.surroundings.how.map((each) => each.does));
    expect(how.get(".hint-how").text()).toBe("hold");
    expect(how.find('[data-key="rmb"]').exists()).toBe(true);
    expect(section().findAll("li")).toHaveLength(0);
    expect(section().findAll("p")).toHaveLength(1);
    expect(button().text()).toBe(TEXTS.surroundings.bringBack);
    expect(button().attributes("disabled")).toBeUndefined();

    // The server's word after another builder removed one more
    game.emit("Hud", JSON.stringify({ ...KVATCH, cleared: 13 }));
    await flushPromises();
    expect(page.get('[data-test="surroundings-count"]').text()).toBe("13 of 1,000 removed");
  });

  it("bring everything back only once the button was held for the whole time, then close the panel", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    await openSurroundings();

    await button().trigger("mousedown", { button: 0 });
    expect(button().classes()).toContain("holding");
    vi.advanceTimersByTime(1199);
    await button().trigger("mouseup", { button: 0 });
    vi.advanceTimersByTime(1000);
    expect(game.readSent("CreativeSurroundings")).toEqual([]);
    expect(button().classes()).not.toContain("holding");

    await button().trigger("mousedown", { button: 0 });
    vi.advanceTimersByTime(1200);
    await flushPromises();

    expect(game.readSent("CreativeSurroundings")).toEqual([["bring-back"]]);
    expect(game.readSent("CreativeCloseCatalogue")).toHaveLength(1);
  });

  it("offer nothing to bring back where nothing is removed, from scratch as anywhere", async () => {
    await openSurroundings({ ...HUD, cleared: 0, mostCleared: 1000 });

    expect(page.get('[data-test="island-surroundings"]').text()).toBe(TEXTS.surroundings.none);
    expect(page.get('[data-test="surroundings-count"]').text()).toBe("0 of 1,000 removed");
    expect(page.get('[data-test="surroundings-line"]').text()).toBe(TEXTS.surroundings.line);
    expect(button().attributes("disabled")).toBeDefined();
  });

  it("are no section for one away from home, who removes and undoes over the game alone", async () => {
    await open({ ...HUD, role: "coBuilder", owner: "Valen", cleared: 12, mostCleared: 1000 });
    await openIsland();

    expect(page.find('[data-test="island-panel"]').exists()).toBe(true);
    expect(page.find('[data-section="surroundings"]').exists()).toBe(false);
    expect(page.find('[data-test="surroundings"]').exists()).toBe(false);
  });
});
