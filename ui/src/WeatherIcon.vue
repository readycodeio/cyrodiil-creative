<script setup>
import { computed } from "vue";

// A weather drawn in lines of the text's colour, as the page's other icons are: by the server's key, "" for the game's
// own weather, which changes, drawn as a turning arrow.
const props = defineProps({
  weather: { type: String, required: true },
});

// A cloud the rain, the storm and the snow fall from.
const CLOUD = "M7 14.5h10a3.5 3.5 0 0 0 .4-6.98A5 5 0 0 0 7.6 8.8 2.9 2.9 0 0 0 7 14.5z";

const PATHS = {
  "": ["M19.5 12a7.5 7.5 0 0 1-13.4 4.6", "M4.5 12a7.5 7.5 0 0 1 13.4-4.6", "M18.5 3.5v4h-4", "M5.5 20.5v-4h4"],
  clear: ["M12 8.2a3.8 3.8 0 1 0 0 7.6 3.8 3.8 0 1 0 0-7.6z", "M12 2.5v2", "M12 19.5v2", "M2.5 12h2", "M19.5 12h2", "M5.3 5.3l1.4 1.4", "M17.3 17.3l1.4 1.4", "M5.3 18.7l1.4-1.4", "M17.3 6.7l1.4-1.4"],
  cloudy: ["M9 10.1A3.2 3.2 0 0 1 13.6 6", "M9.5 3v1.4", "M4.6 5.1l1 1", "M3 9.6h1.4", "M8 19.5h9.5a3.8 3.8 0 0 0 .5-7.56 5.3 5.3 0 0 0-10.2 1.5A3.1 3.1 0 0 0 8 19.5z"],
  overcast: ["M6.5 19.5h11a4 4 0 0 0 .5-7.97 6 6 0 0 0-11.6 1.6A3.2 3.2 0 0 0 6.5 19.5z", "M9.4 7.4a4.6 4.6 0 0 1 8.4 1.1"],
  fog: ["M4 7.5h16", "M2.5 11.5h19", "M5 15.5h14", "M8 19.5h8"],
  rain: [CLOUD, "M8.5 17.5l-1 3", "M12.5 17.5l-1 3", "M16.5 17.5l-1 3"],
  thunderstorm: [CLOUD, "M13 16l-2.2 3h3l-2.2 3"],
  snow: [CLOUD, "M8.5 18.5v.01", "M12 20.5v.01", "M15.5 18.5v.01", "M10.2 21.5v.01", "M13.8 21.5v.01"],
};

const paths = computed(() => PATHS[props.weather] ?? PATHS[""]);
</script>

<template>
  <svg class="weather-icon" viewBox="0 0 24 24" aria-hidden="true" :data-icon="weather">
    <path v-for="(path, index) in paths" :key="index" :d="path" />
  </svg>
</template>
