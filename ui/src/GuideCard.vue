<script setup>
import { computed, inject, onBeforeUnmount, onMounted, ref } from "vue";
import { GUIDES } from "./guides.js";
import KeyGlyph from "./KeyGlyph.vue";
import { SOUNDS } from "./sounds.js";
import { TEXTS } from "./texts.js";

// A guide's card over the darkened game: black bands slide in at the top and the bottom, and a page rises in the
// middle of the screen, a title and three short lines in large letters, their keys drawn as the HUD draws them. No
// picture for now: the user had the first ones taken out. A guide is one page or several:
// Space, Enter, the right arrow or a click turns to the next and closes the card after the last, the left arrow or
// Backspace turns back, and Esc closes it from any page. From the second page on a button beside the one that goes on
// says the way back, with its key: players asked how to turn back, and the keys alone were said nowhere.
// While it is up every key and click is the card's: none reaches the catalogue or the precise tool under it, and the
// game has none either, as the page holds them. A key acts only as it comes up again, so its release does not reach the
// game once the page lets go (Esc would open the game's menu, Space lift the flyer). A key heard down in the first
// moment is the hand still on it from before the card: it does nothing until it comes up, however long held.
const props = defineProps({
  // GUIDES.welcome or GUIDES.precise.
  guide: { type: String, required: true },
  // Shown again from a "?": its last button says Close, and nothing says where to find it again.
  again: { type: Boolean, default: false },
});

const emit = defineEmits(["close"]);

// What a click or a page turned sounds as (sounds.js): nothing where the page has no game behind it.
const sound = inject("sound", () => {});

const ARM_MS = 600;
const NEXT_KEYS = new Set([" ", "Enter", "ArrowRight"]);
const BACK_KEYS = new Set(["ArrowLeft", "Backspace"]);
const CLOSE_KEY = "Escape";

const texts = computed(() => (props.guide === GUIDES.precise ? TEXTS.guides.precise : TEXTS.guides.welcome));
const pages = computed(() => texts.value.pages());
const at = ref(0);
// A page was turned: the next one's steps come at once, where the first page's follow the card's rise.
const turned = ref(false);
const page = computed(() => pages.value[at.value]);
const last = computed(() => at.value === pages.value.length - 1);

let armed = false;
let armTimer = 0;
let closed = false;
// The keys held from before the card was armed, each until it comes up. The game's browser says a held key down again
// and again and never as a repeat, so a key is held from before when the card heard it down before it was armed, and
// stays so through every press it says after.
const heldBefore = new Set();
// The card's key pressed since it was armed, until it comes up.
let pressed = null;

function close() {
  if (closed || !armed) return;
  closed = true;
  emit("close");
}

function turnTo(index) {
  if (closed || !armed || index === at.value || index < 0 || index >= pages.value.length) return;
  at.value = index;
  turned.value = true;
  sound(SOUNDS.section);
}

// The next page, or after the last one the card closed.
function next() {
  if (last.value) close();
  else turnTo(at.value + 1);
}

function onKeyDown(event) {
  if (closed) return;
  event.preventDefault();
  event.stopImmediatePropagation();
  const key = event.key;
  if (key === pressed) return;
  if (!armed || event.repeat || heldBefore.has(key)) heldBefore.add(key);
  else if (NEXT_KEYS.has(key) || BACK_KEYS.has(key) || key === CLOSE_KEY) pressed = key;
}

function onKeyUp(event) {
  if (closed) return;
  event.preventDefault();
  event.stopImmediatePropagation();
  if (heldBefore.delete(event.key)) return;
  if (pressed === null || event.key !== pressed) return;
  pressed = null;
  if (event.key === CLOSE_KEY) close();
  else if (BACK_KEYS.has(event.key)) turnTo(at.value - 1);
  else next();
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
    :data-page="at + 1"
    data-test="guide"
    @mousedown.stop.prevent
    @mouseup.stop
    @click.stop="next"
    @contextmenu.prevent
    @wheel.stop.prevent
  >
    <div class="guide-veil" aria-hidden="true" />
    <div class="guide-band guide-band-top" aria-hidden="true" />

    <div class="guide-body">
      <div :key="at" class="guide-text" :class="{ turned }">
        <p class="guide-eyebrow">
          {{ texts.eyebrow }}
          <span v-if="pages.length > 1" class="guide-count" data-test="guide-count">{{ TEXTS.guides.page(at + 1, pages.length) }}</span>
        </p>
        <h1 id="guide-title" class="guide-title">{{ page.title }}</h1>
        <ol class="guide-steps">
          <li v-for="(step, index) in page.steps" :key="index" class="guide-step" :style="{ '--order': index }" data-test="guide-step">
            <span class="guide-line">
              <template v-for="(part, each) in step" :key="each">
                <KeyGlyph v-if="typeof part === 'object'" :name="part.key" />
                <template v-else>{{ part }}</template>
              </template>
            </span>
          </li>
        </ol>
      </div>
    </div>

    <div class="guide-band guide-band-bottom">
      <p class="guide-footer">
        <template v-if="!last"><KeyGlyph name="Esc" /> {{ TEXTS.guides.skip }}</template>
        <template v-else-if="!again">{{ texts.footer }}</template>
      </p>
      <nav v-if="pages.length > 1" class="guide-dots" :aria-label="TEXTS.guides.page(at + 1, pages.length)">
        <button
          v-for="(each, index) in pages"
          :key="index"
          type="button"
          class="guide-dot"
          :class="{ on: index === at, read: index < at }"
          :title="each.title"
          :aria-label="each.title"
          data-sound=""
          data-test="guide-dot"
          @click.stop="turnTo(index)"
        />
      </nav>
      <button v-if="at > 0" type="button" class="guide-back" data-sound="" data-test="guide-back" @click.stop="turnTo(at - 1)">
        <KeyGlyph name="left" />
        {{ TEXTS.guides.back }}
      </button>
      <button type="button" class="guide-begin" data-sound="" data-test="guide-begin" @click.stop="next">
        {{ !last ? TEXTS.guides.next : again ? TEXTS.guides.close : TEXTS.guides.begin }}
        <KeyGlyph name="Enter" />
      </button>
    </div>
  </div>
</template>
