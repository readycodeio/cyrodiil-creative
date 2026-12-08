<script setup>
import { computed, ref, watch } from "vue";
import { MORE, SCRATCH, pictureOf } from "./locations.js";

// A location's picture: the asset catalog site's still of the place, for the tile that opens every place the game's
// own map of Cyrodiil from the same site, or for from scratch a drawing of the page's own, the slab over the sea in
// the map's ink and parchment, since the game has no picture of what the mode stands there. Without the site, and
// where the picture does not load, the frame stays dark: the card's words say what it is. A picture loads as its card
// comes near the view, so a list of three hundred asks for a few at a time, and shows once it has loaded: one that
// came while nothing else changed was not drawn until something did.
const props = defineProps({
  location: { type: String, required: true },
  // Any address on the catalog site, "" for no pictures.
  site: { type: String, default: "" },
});

const failed = ref(false);
const loaded = ref(false);
const address = computed(() => (failed.value ? "" : pictureOf(props.location, props.site)));

watch(address, () => (loaded.value = false));
watch(
  () => props.location,
  () => (failed.value = false),
);
</script>

<template>
  <span class="location-picture" :class="{ scratch: location === SCRATCH, map: location === MORE }">
    <svg v-if="location === SCRATCH" viewBox="0 0 320 152" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
      <rect width="320" height="152" fill="#b9a47f" />
      <rect y="74" width="320" height="78" fill="#a8926d" />
      <path class="scratch-sea" d="M0 74H320M22 96h34M252 92h44M36 126h52M214 132h40M118 142h30M268 112h26M54 110h18" />
      <path fill="#6d5a3e" d="M74 80l86 28v13L74 93z" />
      <path fill="#57462e" d="M246 80l-86 28v13l86-28z" />
      <path fill="#d8c8a4" d="M160 52l86 28-86 28-86-28z" />
      <path class="scratch-grid" d="M138.5 59l86 28M117 66l86 28M95.5 73l86 28M181.5 59l-86 28M203 66l-86 28M224.5 73l-86 28" />
      <path class="scratch-ink" d="M160 52l86 28-86 28-86-28zM74 80v13l86 28 86-28V80M160 108v13" />
    </svg>
    <img v-else-if="address" :class="{ loaded }" :src="address" alt="" loading="lazy" decoding="async" draggable="false" @load="loaded = true" @error="failed = true">
  </span>
</template>
