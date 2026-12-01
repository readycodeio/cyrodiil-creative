// A stand-in for the game behind the page in a browser. The scenario is the address's hash:
//   (none)      building, a wall in hand
//   #catalogue  the catalogue open
//   #idle       on the island, not building
//   #full       an island nearly full, a piece that may not stand, and a line for the builder
//   #empty      building with an empty hand
//   #precise    the precise tool, two pieces picked and the gizmo over them
//   #turning    the precise tool with the ring that turns
// B, Tab and the keys 1 to 9 work as in the game, so the page can be tried by hand.
import { BAR_SEPARATOR } from "../bridge.js";

const BASE = {
  building: true,
  onIsland: true,
  mayBuild: true,
  flying: true,
  groundStands: true,
  slot: 1,
  held: "StoneWall01",
  count: 312,
  most: 2000,
  waiting: 0,
  grid: 1,
  axis: "Yaw",
  scale: 1,
  lift: 0,
  locked: false,
  fits: true,
};

const SCENARIOS = {
  "": {},
  catalogue: {},
  idle: { building: false, slot: -1, held: "" },
  full: { count: 1988, fits: false, scale: 2.5, lift: 46, locked: true, grid: 0, axis: "Pitch" },
  empty: { slot: -1, held: "" },
  precise: {},
  turning: {},
};

// The precise tool as the game would say it, for a look at it in a browser.
const RING = Array.from({ length: 32 }, (_, index) => {
  const angle = (index / 32) * Math.PI * 2;
  return [0.56 + Math.cos(angle) * 0.07, 0.52 + Math.sin(angle) * 0.045];
});
const PRECISE = {
  on: true,
  looking: false,
  dragging: false,
  picked: [3, 7],
  primary: "StoneWall01",
  collides: true,
  gizmo: "move",
  along: false,
  grid: 1,
  turn: 15,
  lift: 25,
  shape: { c: [0.56, 0.52], x: [0.63, 0.55], y: [0.52, 0.57], z: [0.56, 0.4], ring: [] },
};
const ISLAND_PIECES = [
  [1, "ARColumn01"], [2, "Brazier02"], [3, "StoneWall01"], [4, "StoneWall01"], [5, "CastleInt4way"], [6, "KvatchIntStairs01"],
  [7, "StoneWall01"], [8, "TreeDogwoodSU"], [9, "fire.campfire"], [10, "LandscapeIvy01"],
];

export function pretendGame(readym) {
  const scenario = window.location.hash.slice(1);
  const state = { ...BASE, ...(SCENARIOS[scenario] ?? {}) };
  let bar = [];
  let open = false;

  const sendHud = () => readym.emit("Hud", JSON.stringify(state));
  const setOpen = (value) => {
    open = value;
    readym.emit("Catalogue", open);
  };

  function selectSlot(slot) {
    state.slot = slot;
    state.held = slot >= 0 ? (bar[slot] ?? "") : "";
    sendHud();
  }

  readym.onSend((name, args) => {
    switch (name) {
      case "CreativeReady":
        sendHud();
        if (scenario === "catalogue") setOpen(true);
        if (scenario === "full") readym.emit("Toast", "IslandFull");
        if (scenario === "precise" || scenario === "turning") {
          const turning = scenario === "turning";
          readym.emit("Precise", JSON.stringify({ ...PRECISE, gizmo: turning ? "turn" : "move", shape: { ...PRECISE.shape, ring: turning ? RING : [] } }));
          readym.emit("PrecisePieces", JSON.stringify(ISLAND_PIECES));
        }
        break;
      case "CreativeBar":
        bar = args[0].split(BAR_SEPARATOR);
        if (state.slot >= 0) selectSlot(state.slot);
        break;
      case "CreativeSlot":
        selectSlot(args[0]);
        break;
      case "CreativeHold":
        state.held = args[0];
        state.slot = bar.indexOf(args[0]);
        sendHud();
        break;
      case "CreativeCloseCatalogue":
        setOpen(false);
        break;
      default:
        break;
    }
  });

  window.addEventListener("keydown", (event) => {
    if (open) return;
    if (event.key === "Tab") {
      event.preventDefault();
      if (state.building) setOpen(true);
    } else if (event.key.toLowerCase() === "b") {
      state.building = !state.building;
      sendHud();
    } else if (/^[1-9]$/.test(event.key) && state.building) {
      selectSlot(Number(event.key) - 1);
    } else if (event.key === "0" && state.building) {
      selectSlot(-1);
    }
  });
}
