<script setup>
import KeyGlyph from "./KeyGlyph.vue";

// One key hint: the keys to press, how to press where a press alone is not enough ("hold"), quieter than the rest,
// and what it does. Dim: the key waits for now (nothing in hand to place).
defineProps({
  // { keys: ["rmb"], how: "hold", does: "Remove", dim: false }
  hint: { type: Object, required: true },
});
</script>

<template>
  <span class="hint" :class="{ dim: hint.dim }">
    <span class="hint-keys"><KeyGlyph v-for="(key, at) in hint.keys" :key="at" :name="key" /></span>
    <span v-if="hint.how" class="hint-how">{{ hint.how }}</span>
    <span class="hint-does">{{ hint.does }}</span>
  </span>
</template>
