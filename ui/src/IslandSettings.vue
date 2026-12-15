<script setup>
import { computed, inject, nextTick, ref } from "vue";
import AccessIcon from "./AccessIcon.vue";
import { NO_ACCESS } from "./access.js";
import { SLOTS } from "./backups.js";
import { GROUNDS } from "./grounds.js";
import HourIcon from "./HourIcon.vue";
import { clockOf, HOURS } from "./hours.js";
import IslandAccess from "./IslandAccess.vue";
import IslandBackups from "./IslandBackups.vue";
import IslandClear from "./IslandClear.vue";
import IslandSize from "./IslandSize.vue";
import IslandSurroundings from "./IslandSurroundings.vue";
import LocationPicture from "./LocationPicture.vue";
import { SCRATCH, shortName, wordsOf } from "./locations.js";
import { SECTIONS } from "./panel.js";
import { SOUNDS } from "./sounds.js";
import { TEXTS } from "./texts.js";
import { NO_VISITS } from "./visits.js";
import WeatherIcon from "./WeatherIcon.vue";

// The owner's sections of the island's panel: a row each, with its name and how it stands now (the place, the weather
// by its short name, the ground, how many things of the game's own are removed, how many backups are saved, who may
// come, how many pieces stand), and nothing of what the game has not sent. A click opens a row in place, one at a time, and a click on the
// open one closes it. Under an open row's name one line says what the section changes, then come its controls: the
// place the island stands at with the way to another (the places themselves open wide, IslandPanel.vue), its size
// (IslandSize.vue), the weather
// it is held in, a key the server knows ("" for the game's own), its time of day (hours.js: a time picked is the
// island's now and its day goes on from there, "" gives it the world's time again), the ground its slab is laid with
// (grounds.js, "" for the plain slab), what of the game's own things at its place is removed
// (IslandSurroundings.vue), its backups
// (IslandBackups.vue), who may come (IslandAccess.vue) and the removal of every piece (IslandClear.vue). A section the game has not sent yet says it is on its way.
// A pick goes to the server, and the island shows it once the server has said so: the game stands beside the panel, so
// a weather, a time of day or a ground picked can be seen as it comes. Each held weather shows the catalog site's
// picture of it, the
// Imperial City at noon under that sky, at the site's lasting address for it.
const props = defineProps({
  // The section open: one of SECTIONS (panel.js), "" for none.
  section: { type: String, default: "" },
  weather: { type: String, required: true },
  // How many hours the island's sky is ahead of the world's clock, 0 for the world's own time.
  hourShift: { type: Number, default: 0 },
  ground: { type: String, default: "" },
  // The location the island stands at, by the server's key, "" for from scratch.
  location: { type: String, default: SCRATCH },
  // How big the island is, by the server's key, and every size it can have (IslandSize.vue).
  size: { type: String, default: "" },
  sizes: { type: Array, default: () => [] },
  // How many pieces stand on the island, of how many at most.
  pieces: { type: Number, default: 0 },
  most: { type: Number, default: 0 },
  // How many things of the game's own are removed at the place the island stands at, and how many may be.
  cleared: { type: Number, default: 0 },
  mostCleared: { type: Number, default: 0 },
  // Any address on the catalog site (the catalogue's pictures of pieces come from there), "" for no pictures.
  pictureSite: { type: String, default: "" },
  // The island's backups as the game says them (IslandBackups.vue).
  backups: { type: Object, default: () => ({ ready: false, saved: 0, pieces: 0, received: 0, slots: [] }) },
  // Who may come to the island as the game says it (access.js), and the players connected, whom the owner may invite
  // (visits.js).
  access: { type: Object, default: () => NO_ACCESS },
  visits: { type: Object, default: () => NO_VISITS },
});

// visit: "ask" for who is connected. places: the owner asks for the places an island can stand at, which open wide.
// surroundings: "bring-back" everything removed at the island's place.
const emit = defineEmits(["update:section", "weather", "hour", "ground", "backup", "access", "visit", "places", "surroundings", "clear", "size"]);

const sound = inject("sound", () => {});

const NAMES = {
  location: TEXTS.locations.title,
  size: TEXTS.islandSize.title,
  weather: TEXTS.islandSettings.weather,
  hour: TEXTS.islandSettings.hour,
  ground: TEXTS.islandSettings.ground,
  surroundings: TEXTS.surroundings.title,
  backups: TEXTS.backups.title,
  access: TEXTS.access.title,
  clear: TEXTS.clearIsland.title,
};

// The game's own first (key ""), then the held ones, each with its picture.
const WEATHERS = TEXTS.islandSettings.weathers;

const weatherNow = computed(() => WEATHERS.find((each) => each.key === props.weather) ?? WEATHERS[0]);
const sideNow = computed(() => props.sizes.find((each) => each.key === props.size)?.side ?? 0);
const states = computed(() => ({
  location: shortName(props.location),
  size: sideNow.value ? TEXTS.islandSize.state(sideNow.value) : "",
  weather: weatherNow.value.short,
  hour: props.hourShift === 0 ? TEXTS.islandSettings.hourStates.worlds : TEXTS.islandSettings.hourStates.own,
  ground: TEXTS.islandSettings.grounds[props.ground] ?? TEXTS.islandSettings.grounds[""],
  surroundings: props.cleared > 0 ? TEXTS.surroundings.state(props.cleared) : TEXTS.surroundings.none,
  backups: props.backups.ready ? TEXTS.backups.count(props.backups.slots.filter((slot) => slot.saved).length, SLOTS) : "",
  access: props.access.ready ? (TEXTS.access.modes[props.access.access]?.name ?? "") : "",
  clear: TEXTS.clearIsland.pieces(props.pieces),
}));

// A key the page does not know shows no section: every row closed.
const open = computed(() => (SECTIONS.includes(props.section) ? props.section : ""));

const rows = ref([]);
const backupsCard = ref(null);
const accessCard = ref(null);

// A row opened is brought into view with what it holds: where the panel now has more than it shows at once, the row
// goes to the panel's top, so no row over it is left cut in half.
function toggle(section) {
  const opens = open.value !== section;
  emit("update:section", opens ? section : "");
  if (!opens) return;
  nextTick(() => {
    const whole = rows.value.find((row) => row.dataset.section === section)?.parentElement;
    const body = whole?.closest(".panel-body");
    if (body && body.scrollHeight > body.clientHeight) whole.scrollIntoView?.({ block: "start" });
  });
}

const words = computed(() => wordsOf(props.location));

const pictures = computed(() => {
  if (!props.pictureSite) return {};
  const base = new URL("/img/weather/", props.pictureSite).href;
  return Object.fromEntries(WEATHERS.filter((each) => each.key).map((each) => [each.key, `url("${base}${each.key}.webp")`]));
});

// At a location the land is the island's ground: the one picked here waits for the slab, and the line says so.
const groundLine = computed(() => (props.location === SCRATCH ? TEXTS.islandSettings.groundLine : TEXTS.islandSettings.landLine(shortName(props.location))));

// Esc: a question the open section asks is let go, true where there was one.
function back() {
  const asked = [backupsCard.value, accessCard.value].flat().some((card) => card?.back());
  if (asked) sound(SOUNDS.chipOff);
  return asked;
}

defineExpose({ back });
</script>

<template>
  <section class="island-settings" data-test="island-settings">
    <div v-for="each in SECTIONS" :key="each" class="panel-section" :class="{ open: open === each }">
      <button
        ref="rows"
        type="button"
        class="panel-row"
        :class="{ picked: open === each }"
        :aria-expanded="open === each"
        :data-section="each"
        :data-sound="SOUNDS.section"
        data-test="island-section"
        @click="toggle(each)"
      >
        <span class="panel-row-name">
          <WeatherIcon v-if="each === 'weather'" :weather="weather" />
          <HourIcon v-else-if="each === 'hour'" hour="" />
          <AccessIcon v-else-if="each === 'access'" :access="access.access" />
          <svg v-else-if="each === 'location'" class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M12 21s-6.5-6.2-6.5-11a6.5 6.5 0 0 1 13 0c0 4.8-6.5 11-6.5 11z" />
            <circle cx="12" cy="10" r="2.25" />
          </svg>
          <svg v-else-if="each === 'size'" class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M4 9.5V4h5.5M20 14.5V20h-5.5M4 4l6 6M20 20l-6-6" />
          </svg>
          <svg v-else-if="each === 'ground'" class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M3 18h18M5 21h14M7 18l1-5 1 5M11.5 18l1-7 1 7M16 18l1-4 1 4" />
          </svg>
          <svg v-else-if="each === 'surroundings'" class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M2.5 19.5h19M5 19.5l2.5-8 4.5-3.5 5 2 2.5 9.5M12 8l1.5 6 3.5-3.5M7.5 11.5l6 2.5-2 5.5" />
          </svg>
          <svg v-else-if="each === 'clear'" class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M4.5 7h15M9.5 7V4.5h5V7M6.5 7l1 12.5h9l1-12.5M10.5 10.5v5.5M13.5 10.5v5.5" />
          </svg>
          <svg v-else class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M12 3.5 3.5 7.5l8.5 4 8.5-4z" />
            <path d="M3.5 12l8.5 4 8.5-4" />
            <path d="M3.5 16.5l8.5 4 8.5-4" />
          </svg>
          {{ NAMES[each] }}
        </span>
        <span class="panel-row-state" :data-test="`island-${each}`">{{ states[each] }}</span>
        <svg class="panel-row-chevron" viewBox="0 0 24 24" aria-hidden="true"><path d="M9 6l6 6-6 6" /></svg>
      </button>

      <div v-if="open === each" class="panel-section-body">
        <template v-if="each === 'location'">
          <p class="section-line" data-test="location-line">{{ TEXTS.locations.line }}</p>
          <div class="location-now" :data-at="location" data-test="location-now">
            <LocationPicture :location="location" :site="pictureSite" />
            <span class="location-now-words">
              <span class="location-region">{{ words.region }}</span>
              <span class="location-title" data-test="location-now-name">{{ words.name }}</span>
            </span>
          </div>
          <div class="backup-actions">
            <button type="button" class="backup-button main" data-test="location-change" @click="emit('places')">{{ TEXTS.locations.change }}</button>
          </div>
        </template>

        <IslandSize v-else-if="each === 'size'" :size="size" :sizes="sizes" :most="most" @size="(key) => emit('size', key)" />

        <template v-else-if="each === 'weather'">
          <p class="section-line" data-test="weather-line">{{ TEXTS.islandSettings.weatherLine }}</p>
          <div class="weathers skies" data-test="weather-section">
            <button
              v-for="sky in WEATHERS"
              :key="sky.key"
              type="button"
              class="weather-tile"
              :class="{ picked: weather === sky.key, pictured: sky.key !== '' }"
              :style="pictures[sky.key] ? { backgroundImage: pictures[sky.key] } : null"
              :data-weather="sky.key"
              data-test="weather"
              @click="emit('weather', sky.key)"
            >
              <WeatherIcon :weather="sky.key" />
              <span class="weather-name">{{ sky.name }}</span>
              <span v-if="sky.key === ''" class="weather-when" data-test="weather-when">{{ TEXTS.islandSettings.gamesOwnFrom }}</span>
            </button>
          </div>
        </template>

        <template v-else-if="each === 'hour'">
          <p class="section-line" data-test="hour-line">{{ TEXTS.islandSettings.hourLine }}</p>
          <div class="weathers hours" data-test="hour-section">
            <button
              v-for="time in HOURS"
              :key="time.key"
              type="button"
              class="weather-tile"
              :class="{ picked: time.key === '' && hourShift === 0 }"
              :data-hour="time.key"
              data-test="hour"
              @click="emit('hour', time.key)"
            >
              <HourIcon :hour="time.key" />
              <span class="weather-name">{{ TEXTS.islandSettings.hours[time.key] }}</span>
              <span v-if="time.hour !== null" class="weather-when" data-test="hour-clock">{{ clockOf(time.hour) }}</span>
              <span v-else class="weather-when" data-test="hour-worlds">{{ TEXTS.islandSettings.worldsHours }}</span>
            </button>
          </div>
        </template>

        <template v-else-if="each === 'ground'">
          <p class="section-line" data-test="ground-line">{{ groundLine }}</p>
          <div class="weathers grounds" data-test="ground-section">
            <button
              v-for="soil in GROUNDS"
              :key="soil.key"
              type="button"
              class="weather-tile ground-tile pictured"
              :class="{ picked: ground === soil.key }"
              :style="{ backgroundImage: `linear-gradient(${soil.colour}, ${soil.colour})` }"
              :data-ground="soil.key"
              data-test="ground"
              @click="emit('ground', soil.key)"
            >
              <span>{{ TEXTS.islandSettings.grounds[soil.key] }}</span>
            </button>
          </div>
        </template>

        <IslandSurroundings v-else-if="each === 'surroundings'" :count="cleared" :most="mostCleared" @bring-back="emit('surroundings', 'bring-back')" />

        <template v-else-if="each === 'backups'">
          <IslandBackups
            v-if="backups.ready"
            ref="backupsCard"
            :backups="backups"
            :weather="weather"
            @save="(slot, note) => emit('backup', 'save', slot, note)"
            @clear="(slot) => emit('backup', 'clear', slot, '')"
            @bring-back="(slot) => emit('backup', 'bring-back', slot, '')"
          />
          <p v-else class="section-line" data-test="section-unread">{{ TEXTS.backups.unread }}</p>
        </template>

        <IslandClear v-else-if="each === 'clear'" :pieces="pieces" @clear="emit('clear')" />

        <template v-else>
          <IslandAccess
            v-if="access.ready"
            ref="accessCard"
            :access="access"
            :visits="visits"
            @access="(action, value) => emit('access', action, value)"
            @ask="emit('visit', 'ask', '')"
          />
          <p v-else class="section-line" data-test="section-unread">{{ TEXTS.access.unread }}</p>
        </template>
      </div>
    </div>
  </section>
</template>
