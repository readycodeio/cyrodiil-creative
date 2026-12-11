<script setup>
import { computed, inject, onBeforeUnmount, ref, watch } from "vue";

// A piece's picture. Most come from the public asset catalog. A piece the catalog has none of (a part of a house kit)
// is drawn by the game, asked for once when a tile first shows it. A fire is drawn as a flame. Offline, until a picture
// is there, and for a key the catalogue does not hold, the piece shows its name. A picture's path is under the props'
// folder of thumbnails, or, starting with "/", from the root of the catalog's site (an effect's).
// An effect plays in its picture while the mouse is on its tile: the catalog's own few seconds of it, going round,
// over the still. Where the browser plays none of it, the still stays.
const props = defineProps({
  piece: { type: Object, default: null },
  thumbBase: { type: String, default: "" },
  // The mouse is on the piece's tile.
  playing: { type: Boolean, default: false },
});

// How long the mouse rests on a tile before its effect is fetched: a sweep across the tiles fetches nothing.
const PLAY_AFTER_MS = 250;

// The pictures the game drew, and the way to ask for one (App.vue). Absent where a tile stands alone, as in a test.
const pictures = inject("pictures", null);

const failed = ref(false);

// The effect playing: where it is served, whether it is in the page, and whether it has a frame to show yet.
const unplayable = ref(false);
const fetched = ref(false);
const moving = ref(false);

const isFire = computed(() => props.piece?.r === "FIRE");

const fromCatalog = computed(() => {
  const path = props.piece?.t;
  if (!path || !props.thumbBase || failed.value) return "";
  return path.startsWith("/") ? new URL(path, props.thumbBase).href : props.thumbBase + path;
});

const film = computed(() => {
  const path = props.piece?.v;
  return path && props.thumbBase && !unplayable.value ? new URL(path, props.thumbBase).href : "";
});

let rest = null;

watch(
  () => props.playing && Boolean(film.value),
  (wanted) => {
    clearTimeout(rest);
    moving.value = false;
    fetched.value = false;
    if (wanted) rest = setTimeout(() => (fetched.value = true), PLAY_AFTER_MS);
  },
);

onBeforeUnmount(() => clearTimeout(rest));

// The game draws what the catalogue holds and the catalog has no picture of.
const drawnByGame = computed(() => Boolean(props.piece) && !props.piece.t && !props.piece.unknown && !isFire.value);

const fromGame = computed(() => (drawnByGame.value ? (pictures?.drawn.get(props.piece.k) ?? "") : ""));

watch(
  () => [props.piece?.k, drawnByGame.value],
  () => {
    failed.value = false;
    unplayable.value = false;
    if (drawnByGame.value) pictures?.ask(props.piece.k);
  },
  { immediate: true },
);
</script>

<template>
  <span class="thumb">
    <img v-if="fromCatalog" :src="fromCatalog" alt="" loading="lazy" decoding="async" draggable="false" @error="failed = true">
    <svg v-else-if="isFire" class="thumb-icon" viewBox="0 0 24 24" role="img" :aria-label="piece.name">
      <path fill="currentColor" d="M12 2c1 3.5-1.5 5-3 7.2C7.6 11.3 7 12.8 7 14.5 7 18 9.2 21 12 21s5-3 5-6.5c0-2.3-1.1-4-2.3-5.600-.4 1.300-1.100 2.100-2 2.600C13.500 8.500 13.800 5 12 2z" />
      <path fill="#fff3c4" d="M12 20c-1.500 0-2.600-1.300-2.600-3 0-1.600 1.200-2.700 2.200-4.200.3 1.500 1.100 2.200 2 3.200.6.700 1 1.300 1 2.100C14.600 19 13.500 20 12 20z" />
    </svg>
    <img v-else-if="fromGame" :src="fromGame" alt="" draggable="false">
    <span v-else-if="piece" class="thumb-name">{{ piece.name }}</span>
    <video
      v-if="fetched && film"
      class="thumb-film"
      :class="{ moving }"
      :src="film"
      autoplay
      muted
      loop
      playsinline
      disablepictureinpicture
      data-test="thumb-film"
      @playing="moving = true"
      @error="unplayable = true"
    />
  </span>
</template>
