<script setup>
import { onBeforeUnmount, onMounted, reactive, watch } from "vue";
import AimPlates from "./AimPlates.vue";
import HoldRing from "./HoldRing.vue";

// The view from above: the page has the mouse and the keys, and says to the game what the builder does with them
// (BuildOverlay's OverviewDo). The mouse's cursor is the tool's aim: where it is goes to the game as it moves, a left
// click places what is in hand there, the middle button takes the like of the piece under it, and the keys are the
// crosshair's own (Q and E turn, M moves, and the rest). The camera is the builder's too, as in a game that builds from
// above: W A S D move it over the island, Shift faster, the arrows turn and tilt it, the middle button held and dragged
// does the same (as does the right one), and the wheel goes nearer and farther. While the grid's sizes show (G held,
// which the game times from the key itself, as it does a turn), the game takes the wheel's notches for the sizes.
//
// A move says which buttons are down (buttons) only where the game's browser is told so: a platform that does not
// tell says none on every move, which must not end a drag. So a button counts as gone up unsaid only after a move of
// its own hold has shown it down (seen). The right button held still on a piece takes it away once the hold is through, with a ring closing round the
// cursor meanwhile, and held on, each next piece the cursor comes onto. A right click with no drag lets go of what the
// hand carries, as at the crosshair. Q and E say their press once: the game goes on turning while the key is down. Alt held
// keeps the piece at its height, as at the crosshair: the game reads that key itself, and every other key works with it.
// Nothing else shows here but the plates at the cursor (AimPlates.vue), which is the aim: this is the layer that hears.
// The bar, the hints and the island card are the HUD's.
const props = defineProps({
  // A window of the page is open over the view or beside it (the pieces, the island's panel, a guide's card): the
  // keys and the mouse are that window's.
  covered: { type: Boolean, default: false },
  // The right button is held on a piece to take it away: how long the hold takes, in seconds, 0 for none. And how
  // many holds began: the ring is drawn anew for each piece the button is held on.
  removing: { type: Number, default: 0 },
  holds: { type: Number, default: 0 },
  // The surroundings, the game's own things at the island's place: the cursor is on one the hold would take, and the
  // hold that runs is on one. A word by the cursor says so, as under the crosshair (Hud.vue).
  world: { type: Boolean, default: false },
  clearing: { type: Boolean, default: false },
  // Alt holds the height of what is in hand: the middle button then takes the height of the piece under the cursor.
  locked: { type: Boolean, default: false },
  // What differs from plain of the piece in hand, in words, and the name of the piece of the island the cursor is on,
  // each "" for none: said at the cursor, as at the crosshair.
  differs: { type: String, default: "" },
  aimed: { type: String, default: "" },
});

// Where the cursor is, in pixels: the ring of a hold is drawn round it.
const cursor = reactive({ x: 0, y: 0 });

// do: an action for the game, by name, and its numbers. slot: a slot of the bar, -1 for the empty hand. keys: H, the
// card of all keys.
const emit = defineEmits(["do", "slot", "keys"]);

// How far the mouse goes with the right button down before a click becomes a drag, in pixels.
const DRAG_AFTER_PX = 4;

const number = (value) => (Number.isInteger(value) ? String(value) : value.toFixed(5));
const act = (action, ...numbers) => emit("do", action, numbers.map(number));
const share = (event) => [event.clientX / window.innerWidth, event.clientY / window.innerHeight];

// The cursor's place goes to the game at once, and then at most once a frame: a quick mouse does not flood it. Before
// a click it goes at once whatever was sent this frame, so the click lands where the cursor is and not where it was.
let frame = 0;
let pendingAim = null;

function aimNow(event) {
  cursor.x = event.clientX;
  cursor.y = event.clientY;
  pendingAim = null;
  act("aim", ...share(event));
}

// Where the mouse was last, under a window over the view too: its moves there are the window's and are not said, so as
// the window closes the cursor's place is said anew, and what is in hand hangs where the cursor is, not where it was
// as the window opened.
let last = null;

function aim(event) {
  cursor.x = event.clientX;
  cursor.y = event.clientY;
  const at = share(event);
  if (frame) {
    pendingAim = at;
    return;
  }
  act("aim", ...at);
  frame = requestAnimationFrame(() => {
    frame = 0;
    if (pendingAim) act("aim", ...pendingAim);
    pendingAim = null;
  });
}

// The right button held: where the mouse was last, and whether it has gone far enough to be a drag. And the same of
// the middle button.
let turning = null;
let orbiting = null;

function onMouseDown(event) {
  // Beside a window opened over the view (its margins): the click is nobody's.
  if (props.covered) return;
  aimNow(event);
  if (event.button === 0) act("place");
  else if (event.button === 1) {
    // The browser would start its own scrolling on the middle button. Let go where it went down, it takes the like of
    // the piece under it; dragged, it turns the view.
    event.preventDefault();
    orbiting = { x: event.clientX, y: event.clientY, from: { x: event.clientX, y: event.clientY }, dragged: false, seen: false };
  } else if (event.button === 2) {
    // Held still, it takes the piece under the cursor away; dragged, it turns the view. The game times the hold.
    turning = { x: event.clientX, y: event.clientY, from: { x: event.clientX, y: event.clientY }, dragged: false, seen: false };
    act("remove-begin");
  }
}

function onMouseMove(event) {
  last = { clientX: event.clientX, clientY: event.clientY };
  if (props.covered) return;

  // The game's browser does not always say that a button went up: a move with it up ends the drag.
  if (turning && (event.buttons & 2) !== 0) turning.seen = true;
  if (turning && turning.seen && (event.buttons & 2) === 0) {
    turning = null;
    act("remove-end");
  }
  if (turning) {
    if (!turning.dragged && Math.hypot(event.clientX - turning.from.x, event.clientY - turning.from.y) >= DRAG_AFTER_PX) {
      turning.dragged = true;
      act("remove-end");
    }
    if (turning.dragged) act("orbit", (event.clientX - turning.x) / window.innerWidth, (event.clientY - turning.y) / window.innerHeight);
    turning.x = event.clientX;
    turning.y = event.clientY;
  }
  // A middle button that went up unsaid, never dragged, was a click.
  if (orbiting && (event.buttons & 4) !== 0) orbiting.seen = true;
  if (orbiting && orbiting.seen && (event.buttons & 4) === 0) {
    if (!orbiting.dragged) act("copy");
    orbiting = null;
  }
  if (orbiting) {
    if (!orbiting.dragged && Math.hypot(event.clientX - orbiting.from.x, event.clientY - orbiting.from.y) >= DRAG_AFTER_PX) orbiting.dragged = true;
    if (orbiting.dragged) act("orbit", (event.clientX - orbiting.x) / window.innerWidth, (event.clientY - orbiting.y) / window.innerHeight);
    orbiting.x = event.clientX;
    orbiting.y = event.clientY;
  }
  aim(event);
}

function onMouseUp(event) {
  if (event.button === 1 && orbiting) {
    const dragged = orbiting.dragged;
    orbiting = null;
    if (!dragged && !props.covered) {
      // The copy is of what the cursor is on now, not of where it was a frame ago
      aimNow(event);
      act("copy");
    }
    return;
  }
  if (event.button !== 2 || !turning) return;
  const dragged = turning.dragged;
  turning = null;
  if (dragged) return;
  act("remove-end");
  if (!props.covered) act("let-go");
}

// The wheel brings the view nearer and farther. With Ctrl held it turns what is in hand, a notch a step, and with Alt
// it raises and lowers it, up for higher, both as at the crosshair. The browser's own zoom on Ctrl and the wheel is
// not wanted.
function onWheel(event) {
  if (event.ctrlKey || event.altKey) event.preventDefault();
  if (props.covered || event.deltaY === 0) return;
  if (event.ctrlKey) act("turn-once", event.deltaY > 0 ? 1 : -1);
  else if (event.altKey) act("raise", event.deltaY > 0 ? -1 : 1);
  else act("zoom", event.deltaY > 0 ? 1 : -1);
}

// The move keys held now, by their lowered names, and what was last said of them to the game.
const held = new Set();
let pushed = "0,0,0";

const PUSH = {
  w: [0, 1],
  s: [0, -1],
  a: [-1, 0],
  d: [1, 0],
};

// The arrows turn the view to the left and right and tilt it: up looks from higher.
const SPIN = {
  arrowleft: [-1, 0],
  arrowright: [1, 0],
  arrowup: [0, 1],
  arrowdown: [0, -1],
};
let spun = "0,0";

function sayPush() {
  let right = 0;
  let ahead = 0;
  for (const key of held) {
    const way = PUSH[key];
    if (!way) continue;
    right += way[0];
    ahead += way[1];
  }
  const now = [Math.sign(right), Math.sign(ahead), held.has("shift") ? 1 : 0];
  if (now.join() === pushed) return;
  pushed = now.join();
  act("push", ...now);
}

function saySpin() {
  let turn = 0;
  let tilt = 0;
  for (const key of held) {
    const way = SPIN[key];
    if (!way) continue;
    turn += way[0];
    tilt += way[1];
  }
  const now = [Math.sign(turn), Math.sign(tilt)];
  if (now.join() === spun) return;
  spun = now.join();
  act("spin", ...now);
}

function release() {
  held.clear();
  clearTimeout(straightening);
  if (turning) act("remove-end");
  turning = null;
  orbiting = null;
  sayPush();
  saySpin();
}

// R: the next axis at once, and held this long, the piece straight and whole again, as at the crosshair.
const STRAIGHTEN_AFTER_MS = 500;
let straightening = 0;

function axis() {
  act("axis");
  clearTimeout(straightening);
  straightening = setTimeout(() => act("straighten"), STRAIGHTEN_AFTER_MS);
}

// What each key does, by the key's own name, lowered: the crosshair's keys, here for the cursor.
const KEYS = {
  m: () => act("grab"),
  q: () => act("turn", -1),
  e: () => act("turn", 1),
  r: axis,
  x: () => act("size", -1),
  c: () => act("size", 1),
  f: () => act("raise", 1),
  v: () => act("raise", -1),
  // G is said once as it goes down: the game reads the key itself from there, a tap from a hold (BuildTool.PressGridKey).
  g: () => act("grid"),
  l: () => act("grid-lines"),
  t: () => act("surface"),
  n: () => act("row"),
  tab: () => openOver("tab", "pieces"),
  o: () => openOver("o", "island"),
  u: () => act("leave"),
  escape: () => act("leave"),
  // F5 goes through the game's own views and is none of this view's: here it does nothing, and reloads no page.
  f5: () => {},
  h: () => emit("keys"),
  0: () => emit("slot", -1),
};
for (let slot = 1; slot <= 9; slot++) KEYS[slot] = () => emit("slot", slot - 1);

// With Ctrl, Q and E turn by a degree.
const CTRL_KEYS = { z: () => act("undo"), y: () => act("redo"), q: () => act("turn", -1, 1), e: () => act("turn", 1, 1) };
const CTRL_SHIFT_KEYS = { z: () => act("redo") };

// The keys that switch or open something, and N, which stands a piece: held down, such a key would do it again and
// again as it repeats. Q and E are said once too: the game reads the key itself and goes on turning at its own pace while it is down.
const ONCE = new Set(["tab", "o", "u", "escape", "h", "l", "g", "t", "r", "m", "n", "q", "e"]);
const down = new Set();

// The keys that are not this view's until they come up: one heard down under a window was the window's (the Tab or
// Esc that closes it). The game's browser says a held key down again and again, so without this the Tab that closed
// the pieces would open them again. The key that brought the builder up here (U) is no such key: the platform drops
// the repeats of a press one of the game's binds took.
const stale = new Set();

// The key that opened a window over the view (Tab, O), until it comes up: held on, it is said down again and again,
// and the window, which closes on that key, would close as soon as it opened. Its presses stop here meanwhile, before
// the window's own listener hears them: this layer listens as the event goes down the page (capture).
let opener = null;

function openOver(key, which) {
  opener = key;
  act(which);
}

function onKeyDown(event) {
  const key = event.key.toLowerCase();
  if (key === opener) {
    event.preventDefault();
    event.stopImmediatePropagation();
    return;
  }
  if (props.covered) {
    stale.add(key);
    return;
  }
  if (stale.has(key) || event.metaKey) return;
  // Alt holds the piece's height, which the game reads from the key itself. The browser does nothing with it.
  if (key === "alt") {
    event.preventDefault();
    return;
  }
  if (event.ctrlKey) {
    const run = (event.shiftKey ? CTRL_SHIFT_KEYS : CTRL_KEYS)[key];
    if (run) {
      event.preventDefault();
      if (!event.repeat && !down.has(key)) run();
      down.add(key);
    }
    return;
  }
  if (key in PUSH || key in SPIN || key === "shift") {
    if (key !== "shift") event.preventDefault();
    held.add(key);
    sayPush();
    saySpin();
    return;
  }
  const run = KEYS[key];
  if (!run) return;
  event.preventDefault();
  // The game's browser says a held key down again and again, and never as a repeat.
  const again = event.repeat || down.has(key);
  down.add(key);
  if (again && ONCE.has(key)) return;
  run();
}

function onKeyUp(event) {
  const key = event.key.toLowerCase();
  if (key === opener) opener = null;
  if (key === "r") clearTimeout(straightening);
  stale.delete(key);
  down.delete(key);
  if (held.delete(key)) {
    sayPush();
    saySpin();
  }
}

// A window opened over the view: whatever was held is let go, since its going up will be the window's to hear. Closed
// again, the cursor is where the mouse went meanwhile.
watch(
  () => props.covered,
  (covered) => {
    if (covered) release();
    else if (last) aimNow(last);
  },
);

function onBlur() {
  opener = null;
  release();
}

onMounted(() => {
  window.addEventListener("keydown", onKeyDown, true);
  window.addEventListener("keyup", onKeyUp, true);
  window.addEventListener("mousemove", onMouseMove);
  window.addEventListener("mouseup", onMouseUp);
  window.addEventListener("blur", onBlur);
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", onKeyDown, true);
  window.removeEventListener("keyup", onKeyUp, true);
  window.removeEventListener("mousemove", onMouseMove);
  window.removeEventListener("mouseup", onMouseUp);
  window.removeEventListener("blur", onBlur);
  cancelAnimationFrame(frame);
  clearTimeout(straightening);
});
</script>

<template>
  <div class="overview" data-test="overview" @mousedown="onMouseDown" @wheel="onWheel" @contextmenu.prevent>
    <HoldRing v-if="removing > 0" :key="holds" class="at-cursor" :class="{ world: clearing }" :seconds="removing" :style="{ left: `${cursor.x}px`, top: `${cursor.y}px` }" />
    <AimPlates :cursor="cursor" :differs="differs" :piece="aimed" :world="world" :clearing="clearing" :locked="locked" />
  </div>
</template>
