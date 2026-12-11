<script setup>
// A set's icon, before its name in the Pieces window's left column: one family of icons, drawn as lines of one weight
// in the row's own colour, by the set's id in the catalogue ("all" for every set, "effects" for the effects' own
// place: sparks flying up). A set the family has no icon for shows the three dots of the general one.
defineProps({ pack: { type: String, required: true } });

const PATHS = {
  all: "M4 4h7v7H4zM13 4h7v7h-7zM4 13h7v7H4zM13 13h7v7h-7z",
  fort: "M7 21V9H5V4h3v2h2.5V4h3v2H16V4h3v5h-2v12zM10.5 21v-4.5a1.5 1.5 0 0 1 3 0V21",
  ayleid: "M5 21V11a7 7 0 0 1 14 0v10M9 21v-9.5a3 3 0 0 1 6 0V21M12 2v2M4 21h16",
  castle: "M3 21V8h3v3h3V8h6v3h3V8h3v13zM10 21v-4a2 2 0 0 1 4 0v4",
  imperial: "M4 21h16M5 21v-9M9 21v-9M15 21v-9M19 21v-9M3.5 12h17M5.5 12a6.5 6.5 0 0 1 13 0M12 5.5V3",
  towns: "M4 11l8-7 8 7M6 9.5V20h12V9.5M10 20v-5h4v5",
  kits: "M4 20V11l8-7 8 7v9zM4 11h16M12 4v16M4 20l8-9 8 9",
  sacred: "M7 21V9a5 5 0 0 1 10 0v12zM5 21h14M12 8v6M10 10h4",
  caves: "M2 20h20M4 20c1-8 4-13 8-13s7 5 8 13M9 20v-4a3 3 0 0 1 6 0v4",
  prison: "M5 4h14v16H5zM9 4v16M12 4v16M15 4v16",
  oblivion: "M4 21c0-6 1-11 3-17 1 4 2 5 3 6 0-3 1-5 2-8 1 3 2 5 2 8 1-1 2-2 3-6 2 6 3 11 3 17M9 21v-5a3 3 0 0 1 6 0v5",
  isles: "M4 11a8 6 0 0 1 16 0zM10.5 11c.5 4 0 7-1 10h5c-1-3-1.5-6-1-10",
  ships: "M3 16h18l-2.5 4h-13zM12 3v13M12 5l6 8h-6M12 7l-5 6h5",
  // The three classes of homes: a goblet, a chair, a stool.
  upper: "M7 3h10v3a5 5 0 0 1-10 0zM12 11v7M8 21h8M9 18h6",
  middle: "M7 3v18M7 12h10M17 12v9M7 16.5h10M7 3h4v9",
  lower: "M5 11h14M7 11v10M17 11v10M7 16h10",
  wild: "M12 21v-6M12 15c-4 0-6-2.5-6-5.5C6 6 8.5 3 12 3s6 3 6 6.5c0 3-2 5.5-6 5.5zM9 21h6",
  general: "M6 12h.01M12 12h.01M18 12h.01",
  effects: "M12 3v4M12 17v4M3 12h4M17 12h4M6.5 6.5l2 2M15.5 15.5l2 2M17.5 6.5l-2 2M8.5 15.5l-2 2",
};
</script>

<template>
  <svg class="list-icon pack-icon" :class="{ dots: !PATHS[pack] || pack === 'general' }" viewBox="0 0 24 24" aria-hidden="true" data-test="pack-icon">
    <path :d="PATHS[pack] ?? PATHS.general" />
  </svg>
</template>
