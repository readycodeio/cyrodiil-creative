<script setup>
import { inject, onBeforeUnmount, onMounted, ref } from "vue";
import KeyGlyph from "./KeyGlyph.vue";
import LocationPicker from "./LocationPicker.vue";
import { LOCATIONS, SCRATCH, stepFrom } from "./locations.js";
import { SOUNDS } from "./sounds.js";
import { TEXTS } from "./texts.js";

// Where will you build: the choice an owner makes the first time they stand on an island with no pieces, over the
// darkened game, between the bands a guide's card has (GuideCard.vue). From scratch is picked as it rises, the place
// every island starts at, so Enter at once changes nothing. The arrows move from card to card, a click picks one, and
// Enter or the button builds there; Esc keeps the island where it stands. As on a guide's card, every key and click is
// this card's while it is up, and Enter and Esc act only as the key comes up again, so nothing of the press reaches
// the game once the page lets go; a key heard down in the first moment is the hand still on it from before the card.
const props = defineProps({
  // Where the island stands now, by the server's key: the card picked as the chooser rises.
  location: { type: String, default: SCRATCH },
  // Any address on the catalog site, "" for no pictures.
  site: { type: String, default: "" },
});

// choose: the location to build at, by its key. The one the island stands at already moves nothing.
const emit = defineEmits(["choose"]);

const sound = inject("sound", () => {});

const ARM_MS = 600;
const BUILD_KEY = "Enter";
const KEEP_KEY = "Escape";

const picked = ref(props.location);

let armed = false;
let armTimer = 0;
let closed = false;
const heldBefore = new Set();
let pressed = null;

function choose(location) {
  if (closed || !armed) return;
  closed = true;
  emit("choose", location);
}

function onKeyDown(event) {
  if (closed) return;
  event.preventDefault();
  event.stopImmediatePropagation();
  const key = event.key;
  if (key === pressed) return;
  if (!armed || event.repeat || heldBefore.has(key)) {
    heldBefore.add(key);
    return;
  }

  if (key === BUILD_KEY || key === KEEP_KEY) {
    pressed = key;
    return;
  }

  const at = LOCATIONS.findIndex((each) => each.key === picked.value);
  const to = stepFrom(at, key);
  if (to !== at) {
    picked.value = LOCATIONS[to].key;
    sound(SOUNDS.section);
  }
}

function onKeyUp(event) {
  if (closed) return;
  event.preventDefault();
  event.stopImmediatePropagation();
  if (heldBefore.delete(event.key)) return;
  if (pressed === null || event.key !== pressed) return;
  pressed = null;
  choose(event.key === KEEP_KEY ? props.location : picked.value);
}

onMounted(() => {
  // Before anything else of the page hears the keys.
  window.addEventListener("keydown", onKeyDown, true);
  window.addEventListener("keyup", onKeyUp, true);
  armTimer = setTimeout(() => (armed = true), ARM_MS);
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", onKeyDown, true);
  window.removeEventListener("keyup", onKeyUp, true);
  clearTimeout(armTimer);
});
</script>

<template>
  <div
    class="guide choosing"
    role="dialog"
    aria-modal="true"
    aria-labelledby="chooser-title"
    data-guide="location"
    data-test="location-chooser"
    @mousedown.stop
    @mouseup.stop
    @contextmenu.prevent
  >
    <div class="guide-veil" aria-hidden="true" />
    <div class="guide-band guide-band-top" aria-hidden="true" />

    <div class="guide-body">
      <div class="chooser">
        <p class="guide-eyebrow">{{ TEXTS.locations.eyebrow }}</p>
        <h1 id="chooser-title" class="guide-title">{{ TEXTS.locations.ask }}</h1>
        <LocationPicker v-model:picked="picked" :location="location" :site="site" choosing />
      </div>
    </div>

    <div class="guide-band guide-band-bottom">
      <p class="guide-footer">
        <template v-for="(part, index) in TEXTS.locations.later" :key="index">
          <KeyGlyph v-if="typeof part === 'object'" :name="part.key" />
          <template v-else>{{ part }}</template>
        </template>
      </p>
      <button type="button" class="guide-begin" data-sound="" data-test="location-build" @click.stop="choose(picked)">
        {{ TEXTS.locations.build }}
        <KeyGlyph name="Enter" />
      </button>
    </div>
  </div>
</template>
