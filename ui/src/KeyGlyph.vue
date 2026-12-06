<script setup>
import { computed } from "vue";

// One key as the player knows it: a mouse with the button to press lit, or a keycap with the key's name. "+" between
// two keys held together is drawn as the sign alone, and "2x" before a key pressed twice as the words alone.
const props = defineProps({
  name: { type: String, required: true },
});

// The part of the mouse each name lights: a button, the wheel pressed, or the wheel turned (scroll), drawn ridged.
const MOUSE = { lmb: "left", rmb: "right", mmb: "wheel", scroll: "scroll" };

const SPOKEN = { lmb: "Left mouse button", rmb: "Right mouse button", mmb: "Middle mouse button", scroll: "Mouse wheel" };

const lit = computed(() => MOUSE[props.name.toLowerCase()] ?? null);
</script>

<template>
  <svg v-if="lit" class="mouse" viewBox="0 0 20 28" role="img" :aria-label="SPOKEN[name.toLowerCase()]" :data-key="name.toLowerCase()">
    <rect class="mouse-body" x="1.5" y="1.5" width="17" height="25" rx="8.5" />
    <path v-if="lit === 'left'" class="mouse-lit" d="M10 1.5 A8.5 8.5 0 0 0 1.5 10 V12.5 H10 Z" />
    <path v-if="lit === 'right'" class="mouse-lit" d="M10 1.5 A8.5 8.5 0 0 1 18.5 10 V12.5 H10 Z" />
    <path class="mouse-line" d="M1.5 12.5 H18.5 M10 1.5 V12.5" />
    <template v-if="lit === 'scroll'">
      <rect class="mouse-wheel lit" x="7.5" y="3.5" width="5" height="8.5" rx="2.5" />
      <path class="mouse-ridges" d="M8.75 5.75 H11.25 M8.75 7.75 H11.25 M8.75 9.75 H11.25" />
    </template>
    <rect v-else class="mouse-wheel" :class="{ lit: lit === 'wheel' }" x="8" y="4.5" width="4" height="6" rx="2" />
  </svg>
  <span v-else-if="name === '+'" class="key-plus">+</span>
  <span v-else-if="name === '2x'" class="key-times">2x</span>
  <kbd v-else :data-key="name">{{ name }}</kbd>
</template>
