<script setup>
import { computed, onBeforeUnmount, ref, watch } from "vue";
import { BANNER_MS, SCRATCH, wordsOf } from "./locations.js";
import { TEXTS } from "./texts.js";

// The name of a place over the game, as a game says where one has come. For a few seconds as anyone arrives on an
// island that stands at a location, with where in Cyrodiil that is and whose island it is: after every load there,
// one's own island and another's alike. Not from scratch: every island began there, and the sea has nothing to say.
// And for the owner who moved the island, from that moment until the game loads, with where it goes.
const props = defineProps({
  hud: { type: Object, required: true },
  // The location the island is on its way to, by its key, null for none.
  moving: { type: String, default: null },
});

const arrived = ref(false);
let timer = 0;

// Held where one arrived, a moment after a load: the arrival the banner is for. Once for each, and again where the
// island's location changed under it. Not off the island, where the place under one's feet is another.
watch(
  () => [Boolean(props.hud.arriving) && !props.hud.off, props.hud.location ?? SCRATCH],
  ([arriving, location], before) => {
    const [was, from] = before ?? [false, location];
    if (!arriving || (was && location === from)) return;
    clearTimeout(timer);
    arrived.value = location !== SCRATCH;
    timer = setTimeout(() => (arrived.value = false), BANNER_MS);
  },
  { immediate: true },
);

const shown = computed(() => {
  if (props.moving !== null) {
    const to = wordsOf(props.moving);
    return { key: `to-${props.moving}`, eyebrow: TEXTS.locations.movingTo, name: props.moving === SCRATCH ? to.region : to.name, sub: "" };
  }

  if (!arrived.value || !props.hud.onIsland) return null;
  const at = wordsOf(props.hud.location);
  const whose = (props.hud.role ?? "owner") === "owner" ? TEXTS.locations.yours : TEXTS.locations.islandOf(props.hud.owner);
  return { key: `at-${props.hud.location}`, eyebrow: at.region, name: at.name, sub: whose };
});

onBeforeUnmount(() => clearTimeout(timer));
</script>

<template>
  <Transition name="place">
    <div v-if="shown" :key="shown.key" class="place-banner" data-test="place-banner">
      <span class="place-eyebrow">{{ shown.eyebrow }}</span>
      <span class="place-name" data-test="place-name">{{ shown.name }}</span>
      <span v-if="shown.sub" class="place-sub" data-test="place-sub">{{ shown.sub }}</span>
    </div>
  </Transition>
</template>
