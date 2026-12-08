<script setup>
// What stands over a list that has nothing yet: the list's own icon from the left column, drawn large in the same thin
// line, by the list's name. Drawn by the page, as every icon of it is: no picture made elsewhere.
defineProps({ kind: { type: String, required: true } });

const PATHS = {
  // The star of a favourite (StarIcon).
  favourites: ["M12 3.2l2.6 5.5 6 0.7-4.5 4.1 1.2 5.9-5.3-3-5.3 3 1.2-5.9-4.5-4.1 6-0.7z"],
  // Saved groups: two blocks and a third set on them, as in the column.
  groups: ["M4 20h16", "M6 20v-6h5v6", "M13 20V9h5v11", "M7.5 10.5 10 4l3 4"],
  // Islands to visit: a slab on the water.
  islands: ["M3.5 11.5 12 8l8.5 3.5L12 15z", "M3.5 11.5v1.5L12 16.5l8.5-3.5v-1.5", "M2.5 19.5c1.6-.9 3.1-.9 4.7 0s3.1.9 4.8 0 3.1-.9 4.8 0 3.1.9 4.7 0"],
};
</script>

<template>
  <svg class="empty-icon" viewBox="0 0 24 24" aria-hidden="true" :data-empty="kind">
    <path v-for="path in PATHS[kind]" :key="path" :d="path" />
  </svg>
</template>
