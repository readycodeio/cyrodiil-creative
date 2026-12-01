<script setup>
import { onBeforeUnmount, onMounted, provide, reactive, ref, shallowRef } from "vue";
import { NO_SLOT, SLOTS, findSlotFor, loadBar, saveBar, withSlot } from "./bar.js";
import Catalogue from "./Catalogue.vue";
import { watchGameCursor } from "./cursor.js";
import Hud from "./Hud.vue";
import { indexByKey, prepare } from "./pieces.js";
import Precise from "./Precise.vue";
import { TEXTS } from "./texts.js";

const props = defineProps({ bridge: { type: Object, required: true } });

// How long a line for the builder stays, in milliseconds.
const TOAST_MS = 3500;

const hud = reactive({
  building: false,
  onIsland: false,
  mayBuild: false,
  flying: false,
  slot: NO_SLOT,
  held: "",
  count: 0,
  most: 0,
  grid: 1,
  axis: "Yaw",
  scale: 1,
  lift: 0,
  locked: false,
  fits: true,
  moving: false,
  hidden: false,
});

// The pictures the game drew of pieces the catalog has none of (the parts of the house kits), by key, and the keys
// asked for already: a picture is asked for once, when a tile first shows the piece.
const pictures = reactive(new Map());
const asked = new Set();
provide("pictures", {
  drawn: pictures,
  ask(key) {
    if (asked.has(key)) return;
    asked.add(key);
    props.bridge.askPicture(key);
  },
});

// The precise tool as the game says it, whole anew with every message, and the island's pieces for its list.
const precise = shallowRef({ on: false });
const islandPieces = shallowRef([]);

const bar = ref(loadBar());
const catalogueOpen = ref(false);
const toast = ref("");
// The catalogue's data: about 9,000 pieces, read once and never changed, so nothing of it needs to be reactive.
const catalogue = shallowRef({ pieces: [], packs: [], thumbBase: "", index: new Map() });

let toastTimer = 0;

function showToast(code) {
  toast.value = TEXTS.toasts[code] ?? code;
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => (toast.value = ""), TOAST_MS);
}

function setBar(keys) {
  bar.value = keys;
  saveBar(keys);
  props.bridge.setBar(keys);
}

// A piece out of the catalogue goes to the picked slot and into the hand. Kept open, the next slot is picked, so a
// bar is filled with one click a piece.
function pick(key, keepOpen) {
  const slot = findSlotFor(bar.value, hud.slot);
  setBar(withSlot(bar.value, slot, key));
  if (keepOpen) {
    props.bridge.selectSlot((slot + 1) % SLOTS);
    return;
  }

  props.bridge.selectSlot(slot);
  props.bridge.closeCatalogue();
}

function clearSlot(slot) {
  setBar(withSlot(bar.value, slot, ""));
}

function onKeyDown(event) {
  if (!catalogueOpen.value) return;
  if (event.key === "Escape" || event.key === "Tab") {
    event.preventDefault();
    props.bridge.closeCatalogue();
  }
}

onMounted(async () => {
  props.bridge.onHud((state) => Object.assign(hud, state));
  props.bridge.onCatalogue((open) => (catalogueOpen.value = open));
  props.bridge.onToast(showToast);
  props.bridge.onPrecise((state) => (precise.value = state));
  props.bridge.onPrecisePieces((pieces) => (islandPieces.value = pieces));
  props.bridge.onPicture((key, picture) => pictures.set(key, picture));
  watchGameCursor(props.bridge.reportCursor);
  window.addEventListener("keydown", onKeyDown);
  props.bridge.signalReady();
  props.bridge.setBar(bar.value);

  // The catalogue is a file of the page's own: one that does not load leaves the page without pieces, and says why
  // where a page's errors are read.
  try {
    const data = (await import("./data/catalogue.json")).default;
    const pieces = prepare(data.pieces);
    catalogue.value = { pieces, packs: data.packs, thumbBase: data.thumbBase, index: indexByKey(pieces) };
  } catch (error) {
    console.error("The catalogue did not load.", error);
  }
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", onKeyDown);
  clearTimeout(toastTimer);
});
</script>

<template>
  <Hud :hud="hud" :bar="bar" :catalogue="catalogue" :toast="toast" :dimmed="catalogueOpen" :precise="precise.on" />
  <Precise v-if="precise.on" :state="precise" :pieces="islandPieces" :catalogue="catalogue" @do="(action, numbers) => bridge.precise(action, numbers)" />
  <Catalogue
    v-if="catalogueOpen"
    :catalogue="catalogue"
    :bar="bar"
    :picked-slot="hud.slot"
    @pick="pick"
    @select-slot="(slot) => bridge.selectSlot(slot)"
    @clear-slot="clearSlot"
    @close="bridge.closeCatalogue()"
  />
</template>
