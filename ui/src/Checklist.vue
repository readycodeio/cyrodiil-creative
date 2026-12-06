<script setup>
import KeyGlyph from "./KeyGlyph.vue";
import { TEXTS } from "./texts.js";

// A new builder's first steps, small under the island card: each ticks in the accent as it is done, and once all are the list
// glows and goes for good. Nothing here takes the mouse.
defineProps({
  // [{ id: "place" | "turn" | "catalogue", done }], in their order.
  steps: { type: Array, required: true },
  // All of it is done: it glows on its way out.
  finished: { type: Boolean, default: false },
});
</script>

<template>
  <section class="checklist" :class="{ finished }" data-test="checklist">
    <p class="checklist-title">{{ TEXTS.guides.checklist.title }}</p>
    <ul class="checklist-steps">
      <li v-for="step in steps" :key="step.id" class="checklist-step" :class="{ done: step.done }" :data-step="step.id" data-test="checklist-step">
        <svg class="checklist-mark" viewBox="0 0 16 16" aria-hidden="true">
          <rect x="1.5" y="1.5" width="13" height="13" rx="2.5" />
          <path v-if="step.done" d="M4.5 8.5l2.5 2.5 4.5-5.5" />
        </svg>
        <span class="checklist-text">{{ TEXTS.guides.checklist.steps[step.id].text }}</span>
        <span class="checklist-keys"><KeyGlyph v-for="key in TEXTS.guides.checklist.steps[step.id].keys" :key="key" :name="key" /></span>
      </li>
    </ul>
  </section>
</template>
