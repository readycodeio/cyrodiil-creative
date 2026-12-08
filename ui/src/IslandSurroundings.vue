<script setup>
import { onBeforeUnmount, onMounted, ref } from "vue";
import { HOLD_MS } from "./backups.js";
import KeyHints from "./KeyHints.vue";
import { TEXTS } from "./texts.js";

// The island's surroundings, in the Your island tab for its owner: what the game itself stands at the island's place
// (a rock, a wall, a ruin), of which a builder takes things away over the game, with the hold that takes a piece away.
// Here: how that is done, how many are removed at this place of how many at most, and the button that brings all of
// them back, held until its rim fills as a backup's is. The picture is the page's own drawing: the aim on a rock among
// the things of a place, with the hold's ring round it.
defineProps({
  // How many things of the surroundings are removed at the place the island stands at, and how many may be.
  count: { type: Number, default: 0 },
  most: { type: Number, default: 0 },
  // The place, as a sentence says it: "here" from scratch, "at Kvatch".
  place: { type: String, default: "" },
});

const emit = defineEmits(["bring-back"]);

const holding = ref(false);
let holdTimer = 0;

// Held for the whole time, it goes; let go sooner, nothing happens.
function hold() {
  clearTimeout(holdTimer);
  holding.value = true;
  holdTimer = setTimeout(() => {
    holding.value = false;
    emit("bring-back");
  }, HOLD_MS);
}

function letGo() {
  clearTimeout(holdTimer);
  holding.value = false;
}

// The game takes the mouse from the page as a load begins: a hold ends there.
onMounted(() => window.addEventListener("blur", letGo));

onBeforeUnmount(() => {
  clearTimeout(holdTimer);
  window.removeEventListener("blur", letGo);
});
</script>

<template>
  <section class="setting surroundings" data-test="surroundings">
    <div class="backups-head">
      <h2>{{ TEXTS.surroundings.title }}</h2>
      <span class="backups-count" data-test="surroundings-count">{{ TEXTS.surroundings.count(count, most) }}</span>
    </div>
    <p class="setting-note">{{ TEXTS.surroundings.about(place) }}</p>

    <div class="surroundings-body">
      <svg class="surroundings-picture" viewBox="0 0 320 150" aria-hidden="true">
        <path class="surroundings-ground" d="M6 122 C60 116 110 126 160 120 S262 114 314 121" />
        <!-- A stretch of wall with its posts, a ruined arch behind it. -->
        <path class="surroundings-thing" d="M22 121 V86 H38 V121 M38 96 H86 V121 M86 121 V86 H102 V121 M44 96 V121 M62 96 V121 M80 96 V121" />
        <path class="surroundings-thing" d="M236 119 V58 Q262 26 288 58 V119 M250 119 V66 Q262 50 274 66 V119" />
        <!-- The rock at the aim: what the hold takes. -->
        <path class="surroundings-aimed" d="M124 121 L135 93 L152 79 L173 85 L188 104 L196 121" />
        <circle class="surroundings-ring-track" cx="160" cy="102" r="20" />
        <path class="surroundings-ring" d="M160 82 A20 20 0 1 1 141.2 95.2" />
        <circle class="surroundings-reticle" cx="160" cy="102" r="6.5" />
      </svg>

      <div class="surroundings-how">
        <KeyHints class="plain" :groups="[TEXTS.surroundings.how]" data-test="surroundings-how" />
        <div class="backup-actions">
          <button
            type="button"
            class="backup-button main bring-back"
            :class="{ holding }"
            :style="{ '--hold': `${HOLD_MS}ms` }"
            :disabled="count === 0"
            data-test="surroundings-bring-back"
            @mousedown.left="hold"
            @mouseup="letGo"
            @mouseleave="letGo"
          >
            <span>{{ TEXTS.surroundings.bringBack }}</span>
          </button>
        </div>
        <p class="backup-line" data-test="surroundings-line">{{ count > 0 ? TEXTS.surroundings.holdNote(count) : TEXTS.surroundings.nothing }}</p>
      </div>
    </div>

    <ul class="surroundings-notes">
      <li v-for="note in TEXTS.surroundings.notes" :key="note">{{ note }}</li>
    </ul>
  </section>
</template>
