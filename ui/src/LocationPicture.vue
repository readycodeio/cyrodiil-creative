<script setup>
import { computed, ref, watch } from "vue";
import { SCRATCH, pictureOf } from "./locations.js";

// A location's picture: the asset catalog site's still of the place, or for from scratch a drawing of the page's own,
// the slab over the sea, since the game has no picture of what the mode stands there. Without the site, and where the
// picture does not load, the frame stays dark: the card's words say what it is.
const props = defineProps({
  location: { type: String, required: true },
  // Any address on the catalog site, "" for no pictures.
  site: { type: String, default: "" },
});

const failed = ref(false);
const address = computed(() => (failed.value ? "" : pictureOf(props.location, props.site)));

watch(
  () => props.location,
  () => (failed.value = false),
);
</script>

<template>
  <span class="location-picture" :class="{ scratch: location === SCRATCH }">
    <svg v-if="location === SCRATCH" viewBox="0 0 320 152" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
      <rect width="320" height="152" fill="#221a12" />
      <rect y="72" width="320" height="80" fill="#17110a" />
      <path class="scratch-sea" d="M0 72H320M22 92h34M250 88h46M36 122h52M214 128h40M118 138h30M268 108h26" />
      <path fill="#544d40" d="M82 84l78 26v12L82 96z" />
      <path fill="#3d372d" d="M238 84l-78 26v12l78-26z" />
      <path fill="#989080" d="M160 58l78 26-78 26-78-26z" />
      <path class="scratch-grid" d="M121 71l78 26M199 71l-78 26M140.5 64.5l78 26M179.5 64.5l-78 26M101.5 77.5l78 26M218.5 77.5l-78 26" />
    </svg>
    <img v-else-if="address" :src="address" alt="" loading="lazy" decoding="async" draggable="false" @error="failed = true">
  </span>
</template>
