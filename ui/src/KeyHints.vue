<script setup>
import KeyGlyph from "./KeyGlyph.vue";

// What the keys do, in groups a glance can tell apart: each hint is the keys to press and a word or two.
defineProps({
  // [[{ keys: ["Q", "E"], does: "turn" }, ...], ...]: a list of groups, each a list of hints. A hint with dim waits.
  groups: { type: Array, required: true },
});
</script>

<template>
  <div class="hints">
    <div v-for="(group, index) in groups" :key="index" class="hint-group">
      <span v-for="hint in group" :key="hint.does" class="hint" :class="{ dim: hint.dim }">
        <span class="hint-keys"><KeyGlyph v-for="(key, at) in hint.keys" :key="at" :name="key" /></span>
        <span class="hint-does">{{ hint.does }}</span>
      </span>
    </div>
  </div>
</template>
