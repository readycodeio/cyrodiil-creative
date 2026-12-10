<script setup>
import KeyHint from "./KeyHint.vue";

// What the keys do, in groups a glance can tell apart: each hint is the keys to press and a word or two (KeyHint.vue).
defineProps({
  // [[{ keys: ["Q", "E"], does: "Rotate" }, { keys: ["rmb"], how: "hold", does: "Remove" }, ...], ...]: a list of
  // groups, each a list of hints. A hint with dim waits.
  groups: { type: Array, required: true },
});
</script>

<template>
  <div class="hints">
    <div v-for="(group, index) in groups" :key="index" class="hint-group">
      <KeyHint v-for="hint in group" :key="hint.does" :hint="hint" />
    </div>
  </div>
</template>
