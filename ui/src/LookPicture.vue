<script setup>
import { computed, ref } from "vue";
import { pictureOf } from "./locations.js";
import { lookMatrix } from "./photo.js";

// A look of the photo mode as a picture. The page cannot filter the game, which is drawn under it, so this is one
// still of the game's world (the asset catalog site's picture of Lake Rumare, as the locations show it) drawn through
// the look's own numbers: its colours as a colour matrix (photo.js), its vignette as dark corners, its grain as
// noise, and its focus as a blur round the middle. Without the site, and where the still does not load, a small
// drawing of the page's own stands in: a sky, hills and a house.
const props = defineProps({
  // {key, saturation, contrast, tint, vignette, grain, focus} as the game says a look.
  look: { type: Object, required: true },
  // Any address on the catalog site, "" for no pictures.
  site: { type: String, default: "" },
});

const SCENE = "lake-rumare";

const failed = ref(false);
const address = computed(() => (failed.value ? "" : pictureOf(SCENE, props.site)));
const colours = computed(() => `look-colours-${props.look.key}`);
const noise = computed(() => `look-noise-${props.look.key}`);
</script>

<template>
  <span class="look-picture" :data-look="look.key">
    <svg class="look-filters" aria-hidden="true">
      <filter :id="colours" color-interpolation-filters="sRGB">
        <feColorMatrix type="matrix" :values="lookMatrix(look)" />
      </filter>
      <filter v-if="look.grain > 0" :id="noise" x="0" y="0" width="100%" height="100%">
        <feTurbulence type="fractalNoise" baseFrequency="0.9" numOctaves="2" />
        <feColorMatrix type="matrix" values="1 0 0 0 0  1 0 0 0 0  1 0 0 0 0  0 0 0 0 1" />
      </filter>
    </svg>
    <span class="look-scene" :style="{ filter: `url(#${colours})` }">
      <svg viewBox="0 0 160 90" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
        <rect width="160" height="90" fill="#7fa3cf" />
        <rect y="40" width="160" height="22" fill="#b9cbe0" />
        <path fill="#5f7f96" d="M0 58l30-16 26 12 32-20 40 22 32-10v44H0z" />
        <path fill="#5d7a3c" d="M0 66q40-10 80-4t80-6v34H0z" />
        <path fill="#c8a25c" d="M62 50l18-12 18 12z" />
        <path fill="#8a6a48" d="M66 50h28v16H66z" />
        <path fill="#3b2a1c" d="M77 56h6v10h-6z" />
      </svg>
      <img v-if="address" :src="address" alt="" decoding="async" draggable="false" @error="failed = true">
    </span>
    <span v-if="look.focus > 0" class="look-blur" />
    <svg v-if="look.grain > 0" class="look-grain" :style="{ opacity: look.grain }" aria-hidden="true">
      <rect width="100%" height="100%" :filter="`url(#${noise})`" />
    </svg>
    <span v-if="look.vignette > 0" class="look-vignette" :style="{ opacity: look.vignette }" />
  </span>
</template>
