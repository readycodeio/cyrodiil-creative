<script setup>
import { computed } from "vue";
import KeyHint from "./KeyHint.vue";
import { TEXTS } from "./texts.js";

// The small plates at the aim, which is the crosshair in the middle of the screen or, in the view from above, the
// mouse's cursor. Above it, the values of what the hand holds that differ from plain ("+91 cm · 0.5x · tilted"), with
// no keys: the piece hangs right there, and a builder who looks at it and not at the bar sees why it hangs as it
// does. Under it, what the aim is on, when the buttons would act on that: a piece that stands on the island, by its
// name, with the keys that copy, move and remove it (while Alt holds the height of what is in hand, the middle button
// takes that piece's height and copies nothing: the plate says so), or a thing of the surroundings (the game outlines
// none of its own), with the hold that removes it. The middle of the screen is the game's: both are a line or two, on a dark
// plate, and nothing stands there while there is nothing to say.
defineOptions({ inheritAttrs: false });

const props = defineProps({
  // Where the cursor is, in pixels, in the view from above: null at the crosshair.
  cursor: { type: Object, default: null },
  // The values that differ, in words, "" for none.
  differs: { type: String, default: "" },
  // The name of the piece the aim is on, "" for none.
  piece: { type: String, default: "" },
  // The aim is on a thing of the surroundings, and the hold that runs is on one.
  world: { type: Boolean, default: false },
  clearing: { type: Boolean, default: false },
  // Alt holds the height of what is in hand.
  locked: { type: Boolean, default: false },
});

const place = computed(() => (props.cursor ? "at-cursor" : "at-reticle"));
const at = computed(() => (props.cursor ? { left: `${props.cursor.x}px`, top: `${props.cursor.y}px` } : null));
const pieceActs = computed(() => [props.locked ? TEXTS.acts.matchHeight : TEXTS.acts.copy, TEXTS.acts.move, TEXTS.acts.remove]);
</script>

<template>
  <div v-if="differs" class="aim-plate above" :class="place" :style="at" data-test="aim-differs">{{ differs }}</div>
  <div v-if="world" class="aim-plate below aimed-world" :class="[place, { clearing }]" :style="at" data-test="aimed-world">
    <span class="aim-name">{{ TEXTS.surroundings.aimed }}</span>
    <span v-if="!clearing" class="aim-acts"><KeyHint :hint="TEXTS.acts.remove" /></span>
  </div>
  <div v-else-if="piece" class="aim-plate below aimed-piece" :class="place" :style="at" data-test="aimed-piece">
    <span class="aim-name">{{ piece }}</span>
    <span class="aim-acts">
      <KeyHint v-for="act in pieceActs" :key="act.does" :hint="act" />
    </span>
  </div>
</template>
