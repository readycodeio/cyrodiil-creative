<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, reactive, ref, watch } from "vue";
import { GRID_SIZES } from "./buildGrid.js";
import { LONGEST_NAME, MOST_PIECES, defaultName, whyNotSave } from "./groups.js";
import KeyHints from "./KeyHints.vue";
import { findPiece, formatSize, nameWithPart } from "./pieces.js";
import { TEXTS } from "./texts.js";

// The precise tool: the page has the mouse and the keys, and says to the game what the builder does with them. A click
// on the world picks a piece, a drag over it draws a box that picks every piece inside, and a drag on the gizmo moves or
// turns what is picked. The gizmo is drawn here, over everything, at the points of the screen the game gives. What is
// picked is saved as a group from a card beside the panel (Save as group, Ctrl+G), under a name. A "?" in the panel's
// header shows the tool's guide again.
const props = defineProps({
  // {on, looking, most, picked: [ids], primary: key, collides, gizmo: "move"|"turn", along, grid, turn, lift,
  //  shape: {c, x, y, z, ring} in shares of the screen, or absent, size: [x, y, z] of what is picked in cm}: most, how
  //  many pieces may be picked at once, fewer for a co-builder, who has no Pick all
  state: { type: Object, required: true },
  // The island's pieces: [[id, key], ...].
  pieces: { type: Array, required: true },
  catalogue: { type: Object, required: true },
  // The account's saved groups (groups.js): a new one's name, and whether there is room for it.
  groups: { type: Object, default: () => ({ ready: false, groups: [] }) },
});

// An action for the game, by name, and its numbers; a name to save what is picked under, as a group; and the "?" clicked.
const emit = defineEmits(["do", "save-group", "guide"]);

// The parts of the gizmo, by the number the game knows each by.
const HANDLES = { x: 0, y: 1, z: 2, ring: 3 };
const TURN_STEPS = [90, 45, 15, 5, 1];
const LIFT_STEPS = [100, 50, 25, 10, 5, 1];
// The grid's sizes from the coarsest to the finest, which the brackets go through, and then none: the chips of the
// panel, each picked with a click.
const GRID_STEPS = [...GRID_SIZES, 0];
// The size a grid comes on at when the tool has had none yet: whole tiles, as at the crosshair.
const FIRST_GRID = 1;

// How far the mouse goes with its button down before a click becomes a box, in pixels.
const BOX_AFTER_PX = 6;
// The most rows the list shows at once: a search narrows a long one.
const MOST_ROWS = 150;

const view = reactive({ width: window.innerWidth, height: window.innerHeight });
const box = ref(null);
const world = ref(null);
const listQuery = ref("");
const hoveredHandle = ref("");

let pressed = null;
let dragging = null;
let frame = 0;
let pendingMove = null;

const picked = computed(() => new Set(props.state.picked ?? []));

const pickedCount = computed(() => props.state.picked?.length ?? 0);

// A co-builder picks fewer pieces than a message carries, so Pick all is not theirs.
const mayPickAll = computed(() => !(props.state.most < MOST_PIECES));

// Why what is picked cannot be saved as a group, "" when it can, and the card that saves it while it is open.
const whyNot = computed(() => whyNotSave(pickedCount.value, props.groups));
const saving = ref(false);
const groupName = ref("");
const nameBox = ref(null);
const groupMeta = computed(() => TEXTS.precise.groupMeta(pickedCount.value, props.state.size ? formatSize(props.state.size) : ""));

function openSave() {
  if (whyNot.value) return;
  saving.value = true;
  groupName.value = defaultName(props.groups.groups);
  nextTick(() => {
    nameBox.value?.focus();
    nameBox.value?.select();
  });
}

function closeSave() {
  saving.value = false;
}

// What is picked can no longer be saved (let go, or more picked than a group holds): the card goes.
watch(whyNot, (why) => {
  if (why) closeSave();
});

function saveGroup() {
  const name = groupName.value.trim().slice(0, LONGEST_NAME);
  if (!name || whyNot.value) return;
  emit("save-group", name);
  closeSave();
}

const nameOf = (key) => nameWithPart(findPiece(props.catalogue, key));

const rows = computed(() => {
  const words = listQuery.value.toLowerCase().split(/\s+/).filter(Boolean);
  const found = [];
  for (const [id, key] of props.pieces) {
    const name = nameOf(key);
    const text = `${name} ${key}`.toLowerCase();
    if (words.every((word) => text.includes(word))) found.push({ id, name });
  }
  return found;
});

const shownRows = computed(() => rows.value.slice(0, MOST_ROWS));

// The gizmo's points in pixels of the page.
const shape = computed(() => {
  const given = props.state.shape;
  if (!given || props.state.looking) return null;
  const at = (point) => (point ? { x: point[0] * view.width, y: point[1] * view.height } : null);
  return { c: at(given.c), x: at(given.x), y: at(given.y), z: at(given.z), ring: (given.ring ?? []).map(at) };
});

const ringPoints = computed(() => (shape.value?.ring ?? []).map((point) => `${point.x},${point.y}`).join(" "));

const share = (event) => [event.clientX / view.width, event.clientY / view.height];
const number = (value) => (Number.isInteger(value) ? String(value) : value.toFixed(5));
const act = (action, ...numbers) => emit("do", action, numbers.map(number));
const adds = (event) => (event.ctrlKey || event.shiftKey ? 1 : 0);

function onWorldDown(event) {
  if (event.button === 2) {
    act("look", 1);
    return;
  }
  if (event.button !== 0) return;
  pressed = { x: event.clientX, y: event.clientY };
}

// The game's browser does not always say that a button went up: a move with no button down says it then.
function onMouseMove(event) {
  if (event.buttons === 0 && (dragging || pressed)) {
    if (dragging) endDrag(event);
    pressed = null;
    box.value = null;
    return;
  }
  if (dragging) {
    // At most once a frame, so a quick mouse does not flood the game.
    pendingMove = share(event);
    if (!frame) {
      frame = requestAnimationFrame(() => {
        frame = 0;
        if (dragging && pendingMove) act("drag-move", ...pendingMove);
      });
    }
    return;
  }
  if (!pressed) return;
  if (!box.value && Math.hypot(event.clientX - pressed.x, event.clientY - pressed.y) < BOX_AFTER_PX) return;
  box.value = {
    left: Math.min(pressed.x, event.clientX),
    top: Math.min(pressed.y, event.clientY),
    right: Math.max(pressed.x, event.clientX),
    bottom: Math.max(pressed.y, event.clientY),
  };
}

function endDrag(event) {
  cancelAnimationFrame(frame);
  frame = 0;
  dragging = null;
  act("drag-end", ...share(event), event.ctrlKey ? 1 : 0);
}

function onMouseUp(event) {
  if (dragging) {
    endDrag(event);
    return;
  }
  if (!pressed || event.button !== 0) return;
  const drawn = box.value;
  pressed = null;
  box.value = null;
  if (drawn) {
    act("box", drawn.left / view.width, drawn.top / view.height, drawn.right / view.width, drawn.bottom / view.height, adds(event));
    return;
  }
  // A click is one on the world only when the button goes up over the world too: let go over the panel, it picks
  // nothing and lets go of nothing.
  if (event.target === world.value) act("point", ...share(event), adds(event));
}

function grab(handle, event) {
  if (event.button !== 0) return;
  dragging = handle;
  act("drag-begin", HANDLES[handle], ...share(event), view.width / view.height);
}

function onWheel(event) {
  if (pickedCount.value > 0 && event.deltaY !== 0) act("turn", event.deltaY > 0 ? 1 : -1);
}

// The size the grid last had, which it comes back at once it is off.
const lastGrid = ref(FIRST_GRID);
watch(
  () => props.state.grid,
  (grid) => {
    if (GRID_SIZES.includes(grid)) lastGrid.value = grid;
  },
  { immediate: true },
);

// G, as at the crosshair: the grid off, and on again at the size it had.
function toggleGrid() {
  emit("do", "set", ["grid", String(props.state.grid === 0 ? lastGrid.value : 0)]);
}

// A grid a size finer (1) or coarser (-1), no farther than the ends. A grid that is off comes back at the size it had.
function gridSize(direction) {
  const at = GRID_SIZES.indexOf(props.state.grid);
  const to = at < 0 ? GRID_SIZES.indexOf(lastGrid.value) : Math.min(Math.max(at + direction, 0), GRID_SIZES.length - 1);
  if (GRID_SIZES[to] !== props.state.grid) emit("do", "set", ["grid", String(GRID_SIZES[to])]);
}

// What each key does: by the key's own name, lowered. With Ctrl held, the keys under "ctrl".
const KEYS = {
  tab: () => act("look", 0),
  p: () => act("leave"),
  w: () => act("nudge", 1, 0),
  arrowup: () => act("nudge", 1, 0),
  s: () => act("nudge", -1, 0),
  arrowdown: () => act("nudge", -1, 0),
  a: () => act("nudge", 0, -1),
  arrowleft: () => act("nudge", 0, -1),
  d: () => act("nudge", 0, 1),
  arrowright: () => act("nudge", 0, 1),
  f: () => act("raise", 1),
  v: () => act("raise", -1),
  q: () => act("turn", -1),
  e: () => act("turn", 1),
  x: () => act("size", -1),
  c: () => act("size", 1),
  g: toggleGrid,
  "[": () => gridSize(1),
  "]": () => gridSize(-1),
  t: () => emit("do", "set", ["gizmo", props.state.gizmo === "turn" ? "0" : "1"]),
  r: () => emit("do", "set", ["along", props.state.along ? "0" : "1"]),
  " ": () => act("floor"),
  k: () => act("collide"),
  delete: () => act("delete"),
  backspace: () => act("delete"),
};

const CTRL_KEYS = {
  d: () => act("duplicate"),
  g: openSave,
  a: () => mayPickAll.value && act("all"),
  z: () => act("undo"),
  y: () => act("redo"),
};

// With Ctrl and Shift held: redo, as in many editors.
const CTRL_SHIFT_KEYS = {
  z: () => act("redo"),
};

// The game took the keyboard from the page (a level load, another window): whatever the mouse was doing is over, and
// no button's going up will be heard.
function onBlur() {
  cancelAnimationFrame(frame);
  frame = 0;
  pressed = null;
  box.value = null;
  if (dragging) {
    dragging = null;
    act("drag-cancel");
  }
}

// The keys that switch something: held down, such a key would switch it back and forth as it repeats.
const SWITCHES = new Set(["tab", "p", "g", "t", "r", "k", " "]);

function onKeyDown(event) {
  if (props.state.looking) return;
  const typing = event.target instanceof HTMLInputElement;
  const key = event.key.toLowerCase();
  if (key === "escape") {
    event.preventDefault();
    if (typing) event.target.blur();
    else if (dragging) {
      dragging = null;
      act("drag-cancel");
    } else if (pickedCount.value > 0) act("none");
    else act("leave");
    return;
  }
  if (typing || event.altKey || event.metaKey) return;
  // Ctrl alone, or Ctrl and Shift: Ctrl+Shift+Z is redo, never undo
  const run = event.ctrlKey ? (event.shiftKey ? CTRL_SHIFT_KEYS : CTRL_KEYS)[key] : KEYS[key];
  if (!run) return;
  event.preventDefault();
  if (event.repeat && (event.ctrlKey || SWITCHES.has(key))) return;
  run();
}

function onResize() {
  view.width = window.innerWidth;
  view.height = window.innerHeight;
}

onMounted(() => {
  window.addEventListener("keydown", onKeyDown);
  window.addEventListener("mousemove", onMouseMove);
  window.addEventListener("mouseup", onMouseUp);
  window.addEventListener("resize", onResize);
  window.addEventListener("blur", onBlur);
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", onKeyDown);
  window.removeEventListener("mousemove", onMouseMove);
  window.removeEventListener("mouseup", onMouseUp);
  window.removeEventListener("resize", onResize);
  window.removeEventListener("blur", onBlur);
  cancelAnimationFrame(frame);
});
</script>

<template>
  <div v-if="state.looking" class="precise looking" data-test="precise-looking">
    <KeyHints class="precise-hints" :groups="TEXTS.precise.lookHints" />
  </div>

  <div v-else class="precise" data-test="precise" @contextmenu.prevent>
    <div ref="world" class="precise-world" data-test="precise-world" @mousedown="onWorldDown" @wheel.passive="onWheel" />

    <div v-if="box" class="precise-box" :style="{ left: `${box.left}px`, top: `${box.top}px`, width: `${box.right - box.left}px`, height: `${box.bottom - box.top}px` }" />

    <svg v-if="shape && shape.c" class="gizmo" :viewBox="`0 0 ${view.width} ${view.height}`" data-test="gizmo">
      <template v-if="state.gizmo === 'turn'">
        <polygon class="gizmo-ring" :class="{ hot: hoveredHandle === 'ring' }" :points="ringPoints" />
        <polygon
          class="gizmo-grab"
          :points="ringPoints"
          data-test="gizmo-ring"
          @mousedown.stop="grab('ring', $event)"
          @mouseenter="hoveredHandle = 'ring'"
          @mouseleave="hoveredHandle = ''"
        />
      </template>
      <template v-else>
        <template v-for="axis in ['x', 'y', 'z']" :key="axis">
          <g v-if="shape[axis]" :class="[`gizmo-${axis}`, { hot: hoveredHandle === axis }]">
            <line class="gizmo-arm" :x1="shape.c.x" :y1="shape.c.y" :x2="shape[axis].x" :y2="shape[axis].y" />
            <circle class="gizmo-tip" :cx="shape[axis].x" :cy="shape[axis].y" />
            <line
              class="gizmo-grab"
              :x1="shape.c.x"
              :y1="shape.c.y"
              :x2="shape[axis].x"
              :y2="shape[axis].y"
              :data-test="`gizmo-${axis}`"
              @mousedown.stop="grab(axis, $event)"
              @mouseenter="hoveredHandle = axis"
              @mouseleave="hoveredHandle = ''"
            />
          </g>
        </template>
      </template>
      <circle class="gizmo-middle" :cx="shape.c.x" :cy="shape.c.y" />
    </svg>

    <aside class="precise-panel" data-test="precise-panel">
      <header class="precise-head">
        <h2>{{ TEXTS.precise.title }}</h2>
        <div class="precise-head-buttons">
          <button type="button" class="help small" :title="TEXTS.guides.again" :aria-label="TEXTS.guides.again" data-test="precise-guide" @click="emit('guide')">?</button>
          <button type="button" class="chip-button" data-sound="" @click="act('leave')">{{ TEXTS.precise.leave }}</button>
        </div>
      </header>

      <p class="precise-picked" data-test="precise-picked">
        <template v-if="pickedCount === 0">{{ TEXTS.precise.nothingPicked }}</template>
        <template v-else-if="pickedCount === 1">{{ nameOf(state.primary) }}</template>
        <template v-else>{{ TEXTS.precise.manyPicked(pickedCount) }}</template>
      </p>

      <div class="precise-row">
        <span class="precise-label">{{ TEXTS.precise.gizmo }}</span>
        <div class="chips">
          <button type="button" class="chip-button" :class="{ picked: state.gizmo === 'move' }" @click="emit('do', 'set', ['gizmo', '0'])">{{ TEXTS.precise.move }}</button>
          <button type="button" class="chip-button" :class="{ picked: state.gizmo === 'turn' }" @click="emit('do', 'set', ['gizmo', '1'])">{{ TEXTS.precise.turn }}</button>
        </div>
      </div>
      <div class="precise-row">
        <span class="precise-label">{{ TEXTS.precise.axes }}</span>
        <div class="chips">
          <button type="button" class="chip-button" :class="{ picked: !state.along }" @click="emit('do', 'set', ['along', '0'])">{{ TEXTS.precise.world }}</button>
          <button type="button" class="chip-button" :class="{ picked: state.along }" @click="emit('do', 'set', ['along', '1'])">{{ TEXTS.precise.piece }}</button>
        </div>
      </div>
      <div class="precise-row">
        <span class="precise-label">{{ TEXTS.precise.grid }}</span>
        <div class="chips">
          <button v-for="step in GRID_STEPS" :key="step" type="button" class="chip-button" :class="{ picked: state.grid === step }" @click="emit('do', 'set', ['grid', String(step)])">
            {{ TEXTS.precise.gridSteps[step] }}
          </button>
        </div>
      </div>
      <div class="precise-row">
        <span class="precise-label">{{ TEXTS.precise.turnStep }}</span>
        <div class="chips">
          <button v-for="step in TURN_STEPS" :key="step" type="button" class="chip-button" :class="{ picked: state.turn === step }" @click="emit('do', 'set', ['turn', String(step)])">
            {{ step }}&deg;
          </button>
        </div>
      </div>
      <div class="precise-row">
        <span class="precise-label">{{ TEXTS.precise.liftStep }}</span>
        <div class="chips">
          <button v-for="step in LIFT_STEPS" :key="step" type="button" class="chip-button" :class="{ picked: state.lift === step }" @click="emit('do', 'set', ['lift', String(step)])">
            {{ step }}
          </button>
        </div>
      </div>

      <div class="precise-actions" :class="{ idle: pickedCount === 0 }">
        <button type="button" class="chip-button" data-sound="" data-test="precise-duplicate" @click="act('duplicate')">{{ TEXTS.precise.duplicate }}</button>
        <button type="button" class="chip-button" :disabled="pickedCount !== 1" @click="act('floor')">{{ TEXTS.precise.toFloor }}</button>
        <button type="button" class="chip-button" :class="{ picked: pickedCount > 0 && !state.collides }" data-sound="" @click="act('collide')">{{ TEXTS.precise.walkThrough }}</button>
        <button type="button" class="chip-button" data-sound="" @click="act('tip', 1)">{{ TEXTS.precise.tip }}</button>
        <button type="button" class="chip-button" data-sound="" @click="act('lean', 1)">{{ TEXTS.precise.lean }}</button>
        <button type="button" class="chip-button" data-sound="" @click="act('straighten')">{{ TEXTS.precise.straighten }}</button>
        <button type="button" class="chip-button danger" data-sound="" data-test="precise-delete" @click="act('delete')">{{ TEXTS.precise.remove }}</button>
        <button
          type="button"
          class="chip-button"
          :class="{ picked: saving }"
          :disabled="Boolean(whyNot)"
          :title="whyNot || TEXTS.precise.saveGroupKey"
          data-test="precise-save-group"
          @click="saving ? closeSave() : openSave()"
        >
          {{ TEXTS.precise.saveGroup }}
        </button>
        <p v-if="whyNot && pickedCount > 0" class="precise-why" data-test="precise-save-why">{{ whyNot }}</p>
      </div>

      <div class="precise-list">
        <input v-model="listQuery" class="search small" type="text" spellcheck="false" autocomplete="off" :placeholder="TEXTS.precise.listPlaceholder(pieces.length)" data-test="precise-search">
        <div class="precise-rows">
          <button
            v-for="row in shownRows"
            :key="row.id"
            type="button"
            class="precise-piece"
            :class="{ picked: picked.has(row.id) }"
            data-sound=""
            data-test="precise-piece"
            @click="act('pick', row.id, adds($event))"
          >
            {{ row.name }}
          </button>
          <p v-if="rows.length > shownRows.length" class="precise-more">{{ TEXTS.precise.more(rows.length - shownRows.length) }}</p>
        </div>
        <button v-if="mayPickAll" type="button" class="chip-button" data-test="precise-all" @click="act('all')">{{ TEXTS.precise.pickAll }}</button>
      </div>
    </aside>

    <section v-if="saving && !whyNot" class="precise-card" data-test="save-group">
      <h3>{{ TEXTS.precise.saveGroup }}</h3>
      <input
        ref="nameBox"
        v-model="groupName"
        class="search small"
        type="text"
        spellcheck="false"
        autocomplete="off"
        :maxlength="LONGEST_NAME"
        :aria-label="TEXTS.precise.groupName"
        data-test="group-name"
        @keydown.enter.prevent="saveGroup"
        @keydown.esc.stop.prevent="closeSave"
      >
      <p class="precise-card-meta" data-test="group-meta">{{ groupMeta }}</p>
      <div class="group-actions">
        <button type="button" class="backup-button main" :disabled="!groupName.trim()" data-test="group-save" @click="saveGroup">{{ TEXTS.precise.save }}</button>
        <button type="button" class="backup-button" data-test="group-cancel" @click="closeSave">{{ TEXTS.precise.cancel }}</button>
      </div>
    </section>

    <KeyHints class="precise-hints" :groups="pickedCount > 0 ? TEXTS.precise.pickedHints : TEXTS.precise.hints" data-test="precise-hints" />
  </div>
</template>
