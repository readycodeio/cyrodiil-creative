<script setup>
import { HOLD_MS } from "./backups.js";
import { useHold } from "./hold.js";
import KeyHint from "./KeyHint.vue";
import { TEXTS } from "./texts.js";

// Every piece off the island at once, the last section of the island's panel, for its owner: one line that says what
// goes, the same by two keys over the game and the way back, and the button that removes them all, held until its rim
// fills as a backup's is. How many stand, the section's row says.
defineProps({
  // How many pieces stand on the island.
  pieces: { type: Number, default: 0 },
});

const emit = defineEmits(["clear"]);

const { holding, hold, letGo } = useHold(() => emit("clear"));
</script>

<template>
  <div class="surroundings" data-test="clear-island">
    <p class="section-line" data-test="clear-line">{{ TEXTS.clearIsland.line }}</p>
    <div class="surroundings-how">
      <KeyHint v-for="hint in TEXTS.clearIsland.how" :key="hint.does" :hint="hint" />
    </div>
    <div class="section-foot">
      <button
        type="button"
        class="backup-button main bring-back clear-button"
        :class="{ holding }"
        :style="{ '--hold': `${HOLD_MS}ms` }"
        :disabled="pieces === 0"
        data-test="clear-button"
        @mousedown.left="hold"
        @mouseup="letGo"
        @mouseleave="letGo"
      >
        <span>{{ TEXTS.clearIsland.button }}</span>
      </button>
    </div>
  </div>
</template>
