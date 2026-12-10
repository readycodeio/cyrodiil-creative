<script setup>
import { computed } from "vue";

// One key as the player knows it: a mouse with the button to press lit, or a keycap with the key's name. "+" between
// two keys held together is drawn as the sign alone, "2x" before a key pressed twice as the words alone, and "to"
// between the first and the last of a run of keys (1 to 9) as the word alone. An arrow key ("up", "down", "left",
// "right") is a keycap with its arrow drawn, which no font has to hold.
const props = defineProps({
  name: { type: String, required: true },
});

// The part of the mouse each name lights: a button, the wheel pressed, or the wheel turned (scroll), drawn ridged.
const MOUSE = { lmb: "left", rmb: "right", mmb: "wheel", scroll: "scroll" };

const SPOKEN = { lmb: "Left mouse button", rmb: "Right mouse button", mmb: "Middle mouse button", scroll: "Mouse wheel" };

// The arrow keys: the head of each arrow, in a square of twelve.
const ARROWS = { up: "M2.5 7.5L6 4l3.5 3.5", down: "M2.5 4.5L6 8l3.5-3.5", left: "M7.5 2.5L4 6l3.5 3.5", right: "M4.5 2.5L8 6l-3.5 3.5" };

const lit = computed(() => MOUSE[props.name.toLowerCase()] ?? null);
const arrow = computed(() => ARROWS[props.name] ?? null);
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
  <kbd v-else-if="arrow" class="arrow-key" role="img" :aria-label="`Arrow ${name}`" :data-key="name">
    <svg viewBox="0 0 12 12" aria-hidden="true"><path :d="arrow" /></svg>
  </kbd>
  <span v-else-if="name === '+' || name === 'to'" class="key-plus">{{ name }}</span>
  <span v-else-if="name === '2x'" class="key-times">2x</span>
  <kbd v-else :data-key="name">{{ name }}</kbd>
</template>
