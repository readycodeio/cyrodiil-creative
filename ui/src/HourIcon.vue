<script setup>
import { computed } from "vue";

// A time of day drawn in lines of the text's colour, as the page's other icons are: by the server's key, "" for the
// game's own clock, which runs, drawn as a clock's face. The sun stands over a line of the horizon where it is in the
// sky at that time: half risen at dawn with a ray up, low in the morning, high at noon, low again in the afternoon,
// half set at dusk with nothing over it, and a moon for the night.
const props = defineProps({
  hour: { type: String, required: true },
});

const HORIZON = "M2.5 18.5h19";

const PATHS = {
  "": ["M12 3.5a8.5 8.5 0 1 0 0 17 8.5 8.5 0 1 0 0-17z", "M12 7.5V12l3 2"],
  dawn: [HORIZON, "M7 18.5a5 5 0 0 1 10 0", "M12 9.5v-4", "M9.8 7.4 12 5.2l2.2 2.2", "M4.6 13.2l1.6 1.2", "M19.4 13.2l-1.6 1.2"],
  morning: [HORIZON, "M8 9.5a3.5 3.5 0 1 0 0 7 3.5 3.5 0 1 0 0-7z", "M8 5.5v1.6", "M3.2 8.2l1.2 1.2", "M12.8 8.2l-1.2 1.2", "M14 13h1.6"],
  noon: ["M12 8.2a3.8 3.8 0 1 0 0 7.6 3.8 3.8 0 1 0 0-7.6z", "M12 2.5v2", "M12 19.5v2", "M2.5 12h2", "M19.5 12h2", "M5.3 5.3l1.4 1.4", "M17.3 17.3l1.4 1.4", "M5.3 18.7l1.4-1.4", "M17.3 6.7l1.4-1.4"],
  afternoon: [HORIZON, "M16 9.5a3.5 3.5 0 1 0 0 7 3.5 3.5 0 1 0 0-7z", "M16 5.5v1.6", "M20.8 8.2l-1.2 1.2", "M11.2 8.2l1.2 1.2", "M10 13H8.4"],
  dusk: [HORIZON, "M7 18.5a5 5 0 0 1 10 0", "M12 5.2v4.3", "M9.8 7.3 12 9.5l2.2-2.2", "M4.6 13.2l1.6 1.2", "M19.4 13.2l-1.6 1.2"],
  night: ["M19.5 14.2A8 8 0 0 1 9.8 4.5a8 8 0 1 0 9.7 9.7z", "M16 5.5v.01", "M19.5 8.5v.01"],
};

const paths = computed(() => PATHS[props.hour] ?? PATHS[""]);
</script>

<template>
  <svg class="weather-icon hour-icon" viewBox="0 0 24 24" aria-hidden="true" :data-icon="hour">
    <path v-for="(path, index) in paths" :key="index" :d="path" />
  </svg>
</template>
