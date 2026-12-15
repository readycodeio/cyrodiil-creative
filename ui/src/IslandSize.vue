<script setup>
import { computed } from "vue";
import { TEXTS } from "./texts.js";

// How big the island is, a section of the island's panel for its owner: one line that says what it changes and what it
// does not, and a tile for each size, with its square drawn to the same scale as the others, its name and its side. The
// game says the sizes and how many pieces would stand outside each: a size some piece is in the way of cannot be
// picked, and says how many are.
const props = defineProps({
  // The size the island has, by the server's key, "" for the usual one.
  size: { type: String, default: "" },
  // Every size: { key, side, outside }, the side in metres.
  sizes: { type: Array, default: () => [] },
  // The most pieces the island holds, at every size the same.
  most: { type: Number, default: 0 },
});

const emit = defineEmits(["size"]);

const widest = computed(() => Math.max(1, ...props.sizes.map((each) => each.side)));
// The square's side in a picture 32 units wide.
const drawn = (side) => (side / widest.value) * 28;
</script>

<template>
  <p class="section-line" data-test="size-line">{{ TEXTS.islandSize.line(most) }}</p>
  <div class="weathers sizes" data-test="size-section">
    <button
      v-for="each in sizes"
      :key="each.key"
      type="button"
      class="weather-tile size-tile"
      :class="{ picked: size === each.key }"
      :disabled="each.outside > 0 && size !== each.key"
      :data-size="each.key"
      data-test="size"
      @click="emit('size', each.key)"
    >
      <svg class="size-square" viewBox="0 0 32 32" aria-hidden="true">
        <rect class="size-widest" x="2" y="2" width="28" height="28" />
        <rect :x="16 - drawn(each.side) / 2" :y="16 - drawn(each.side) / 2" :width="drawn(each.side)" :height="drawn(each.side)" />
      </svg>
      <span class="weather-name">{{ TEXTS.islandSize.names[each.key] ?? each.key }}</span>
      <span class="weather-when" data-test="size-side">{{ each.outside > 0 && size !== each.key ? TEXTS.islandSize.outside(each.outside) : TEXTS.islandSize.side(each.side) }}</span>
    </button>
  </div>
</template>
