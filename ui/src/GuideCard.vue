<script setup>
import { computed, onBeforeUnmount, onMounted } from "vue";
import precisePicture from "./assets/guide-precise.webp";
import welcomePicture from "./assets/guide-welcome.webp";
import { GUIDES } from "./guides.js";
import KeyGlyph from "./KeyGlyph.vue";
import { TEXTS } from "./texts.js";

// A guide's card over the darkened game: black bands slide in at the top and the bottom, and the card rises with its
// picture on the left and three steps, their keys drawn as the HUD draws them. Space, Enter, Esc or a click closes it.
// While it is up every key and click is the card's: none reaches the catalogue or the precise tool under it, and the
// game has none either, as the page holds them. A key closes the card only as it comes up again, so its release does not
// reach the game once the page lets go (Esc would open the game's menu, Space lift the flyer). A key heard down in the
// first moment is the hand still on it from before the card: it does nothing until it comes up, however long held.
const props = defineProps({
  // GUIDES.welcome or GUIDES.precise.
  guide: { type: String, required: true },
  // Shown again from a "?": its button says Back, and nothing says where to find it again.
  again: { type: Boolean, default: false },
  // The island's side in metres (0 when not known) and the most pieces it holds, for the welcome's first step.
  side: { type: Number, default: 0 },
  most: { type: Number, default: 0 },
});

const emit = defineEmits(["close"]);

const ARM_MS = 600;
const CLOSING_KEYS = new Set([" ", "Enter", "Escape"]);

const texts = computed(() => (props.guide === GUIDES.precise ? TEXTS.guides.precise : TEXTS.guides.welcome));
const picture = computed(() => (props.guide === GUIDES.precise ? precisePicture : welcomePicture));
const steps = computed(() => (props.guide === GUIDES.precise ? TEXTS.guides.precise.steps : TEXTS.guides.welcome.steps(props.side, props.most)));

let armed = false;
let armTimer = 0;
let closed = false;
// The keys held from before the card was armed, each until it comes up. The game's browser says a held key down again
// and again and never as a repeat, so a key is held from before when the card heard it down before it was armed, and
// stays so through every press it says after.
const heldBefore = new Set();
// The closing key pressed since the card was armed, until it comes up.
let pressed = null;

function close() {
  if (closed || !armed) return;
  closed = true;
  emit("close");
}

function onKeyDown(event) {
  if (closed) return;
  event.preventDefault();
  event.stopImmediatePropagation();
  const key = event.key;
  if (key === pressed) return;
  if (!armed || event.repeat || heldBefore.has(key)) heldBefore.add(key);
  else if (CLOSING_KEYS.has(key)) pressed = key;
}

function onKeyUp(event) {
  if (closed) return;
  event.preventDefault();
  event.stopImmediatePropagation();
  if (heldBefore.delete(event.key)) return;
  if (pressed !== null && event.key === pressed) close();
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
    class="guide"
    role="dialog"
    aria-modal="true"
    aria-labelledby="guide-title"
    :data-guide="guide"
    data-test="guide"
    @mousedown.stop.prevent
    @mouseup.stop
    @click.stop="close"
    @contextmenu.prevent
    @wheel.stop.prevent
  >
    <div class="guide-veil" aria-hidden="true" />
    <div class="guide-band guide-band-top" aria-hidden="true" />

    <div class="guide-body">
      <figure class="guide-plate">
        <img class="guide-picture" :src="picture" alt="">
      </figure>
      <div class="guide-text">
        <p class="guide-eyebrow">{{ texts.eyebrow }}</p>
        <h1 id="guide-title" class="guide-title">{{ texts.title }}</h1>
        <ol class="guide-steps">
          <li v-for="(step, at) in steps" :key="at" class="guide-step" :style="{ '--order': at }" data-test="guide-step">
            <span class="guide-number" aria-hidden="true">{{ at + 1 }}</span>
            <span class="guide-line">
              <template v-for="(part, index) in step" :key="index">
                <KeyGlyph v-if="typeof part === 'object'" :name="part.key" />
                <template v-else>{{ part }}</template>
              </template>
            </span>
          </li>
        </ol>
      </div>
    </div>

    <div class="guide-band guide-band-bottom">
      <p class="guide-footer">{{ again ? "" : texts.footer }}</p>
      <button type="button" class="guide-begin" data-test="guide-begin" @click.stop="close">
        {{ again ? TEXTS.guides.back : TEXTS.guides.begin }}
        <KeyGlyph name="Enter" />
      </button>
    </div>
  </div>
</template>
