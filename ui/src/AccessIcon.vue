<script setup>
import { computed } from "vue";

// Who may come to the island, drawn in lines of the text's colour, as the weather is: a lock for private, a letter
// under a seal for by invitation, a gate standing open for public.
const props = defineProps({
  access: { type: String, required: true },
});

const PATHS = {
  private: ["M6 11h12v9.5H6z", "M8.5 11V8a3.5 3.5 0 0 1 7 0v3", "M12 14.5v2.5"],
  invited: ["M3 6h18v12.5H3z", "M3 6l9 7 9-7", "M12 11.4a2.3 2.3 0 1 0 0 4.6 2.3 2.3 0 1 0 0-4.6z"],
  public: ["M7 21V7", "M17 21V7", "M7 7a5 3.5 0 0 1 10 0", "M7 9 2.5 7.5v12L7 21", "M17 9l4.5-1.5v12L17 21", "M2.5 13.5 7 15", "M21.5 13.5 17 15"],
};

const paths = computed(() => PATHS[props.access] ?? PATHS.private);
</script>

<template>
  <svg class="access-icon" viewBox="0 0 24 24" aria-hidden="true" :data-icon="access">
    <path v-for="(path, index) in paths" :key="index" :d="path" />
  </svg>
</template>
