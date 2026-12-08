<script setup>
import { computed, ref, watch } from "vue";
import { NO_ACCESS } from "./access.js";
import { GROUNDS } from "./grounds.js";
import IslandAccess from "./IslandAccess.vue";
import IslandBackups from "./IslandBackups.vue";
import IslandHere from "./IslandHere.vue";
import IslandSurroundings from "./IslandSurroundings.vue";
import IslandVisit from "./IslandVisit.vue";
import LocationPicker from "./LocationPicker.vue";
import { SCRATCH, shortName } from "./locations.js";
import { TEXTS } from "./texts.js";
import { NO_VISITS } from "./visits.js";
import WeatherIcon from "./WeatherIcon.vue";

// The catalogue's Islands tab, one section at a time as the left column picks it. For the island's owner its own
// settings: the location it stands at (LocationPicker.vue, "" for from scratch), the weather it is held in, a key the
// server knows ("" for the game's own), the ground its slab is laid
// with (grounds.js, "" for the plain slab), the island's backups
// (IslandBackups.vue), who may come (IslandAccess.vue) and what of the game's own things at its place is removed
// (IslandSurroundings.vue). Away from home, the island one is on (IslandHere.vue). For
// everyone, the islands to visit (IslandVisit.vue). A section the game has not sent yet says it is on its way. A pick
// goes to the server, and the island shows it once the server has said so. Each held weather shows the catalog site's
// picture of it, the Imperial City at noon under that sky, at the site's lasting address for it.
const props = defineProps({
  // The section shown: "location", "weather", "ground", "surroundings", "backups", "access", "here" or "visit".
  section: { type: String, default: "weather" },
  weather: { type: String, required: true },
  ground: { type: String, default: "" },
  // The location the island stands at, by the server's key, "" for from scratch, and how many pieces stand on it: a
  // move carries them along.
  location: { type: String, default: SCRATCH },
  pieces: { type: Number, default: 0 },
  // How many things of the game's own are removed at the place the island stands at, and how many may be.
  cleared: { type: Number, default: 0 },
  mostCleared: { type: Number, default: 0 },
  // Any address on the catalog site (the catalogue's pictures of pieces come from there), "" for no pictures.
  pictureSite: { type: String, default: "" },
  // The island's backups as the game says them (IslandBackups.vue).
  backups: { type: Object, default: () => ({ ready: false, saved: 0, pieces: 0, received: 0, slots: [] }) },
  // Who may come to the island as the game says it (access.js).
  access: { type: Object, default: () => NO_ACCESS },
  // The islands to visit and the players connected (visits.js), the HUD's state for the island one is on, and the
  // catalogue's search, which narrows the islands by their owner's name, and the places while all of them show.
  visits: { type: Object, default: () => NO_VISITS },
  hud: { type: Object, default: () => ({}) },
  query: { type: String, default: "" },
});

// visit: "ask" for the islands to visit, or "visit" one by its owner's account. location: the place the owner moves the
// island to, by its key. places: every place shows in the Location section (true) or no longer does, so the window's
// search box is the places' meanwhile. surroundings: "bring-back" everything removed at the island's place.
const emit = defineEmits(["weather", "ground", "location", "backup", "access", "visit", "places", "surroundings"]);

// The place picked in the Location section, or its ninth tile: where the island stands, until another card is
// clicked, and again once the island stands somewhere else.
const pickedLocation = ref(props.location);
watch(
  () => props.location,
  (location) => (pickedLocation.value = location),
);

const locationNote = computed(() => (props.location === SCRATCH ? TEXTS.locations.scratchNote : TEXTS.locations.note(shortName(props.location))));

// Everyone else on the island, who travels with it: the owner is told who is on it with who may come.
const others = computed(() => (props.access.peopleReady ? props.access.people.length : 0));

// The game's own first (key ""), then the held ones, each with its picture.
const WEATHERS = TEXTS.islandSettings.weathers;

const pictures = computed(() => {
  if (!props.pictureSite) return {};
  const base = new URL("/img/weather/", props.pictureSite).href;
  return Object.fromEntries(WEATHERS.filter((each) => each.key).map((each) => [each.key, `url("${base}${each.key}.webp")`]));
});

// At a location the land is the island's ground: the one picked here waits for the slab.
const groundNote = computed(() => {
  if (props.location !== SCRATCH) return TEXTS.islandSettings.landNote(shortName(props.location));
  return props.ground && TEXTS.islandSettings.grounds[props.ground] ? TEXTS.islandSettings.groundNote(TEXTS.islandSettings.grounds[props.ground]) : TEXTS.islandSettings.plainNote;
});

const note = computed(() => {
  const now = WEATHERS.find((each) => each.key === props.weather);
  return now && now.key ? TEXTS.islandSettings.heldNote(now.name) : TEXTS.islandSettings.gamesNote;
});
</script>

<template>
  <section class="island-settings" data-test="island-settings">
    <div v-if="section === 'location'" class="setting" data-test="location-section">
      <h2>{{ TEXTS.locations.title }}</h2>
      <p class="setting-note" data-test="location-note">{{ locationNote }}</p>
      <LocationPicker
        v-model:picked="pickedLocation"
        :location="location"
        :site="pictureSite"
        :pieces="pieces"
        :others="others"
        :query="query"
        @move="(key) => emit('location', key)"
        @update:all="(shown) => emit('places', shown)"
      />
    </div>

    <div v-else-if="section === 'weather'" class="setting" data-test="weather-section">
      <h2>{{ TEXTS.islandSettings.weather }}</h2>
      <p class="setting-note" data-test="weather-note">{{ note }}</p>
      <div class="weathers">
        <template v-for="each in WEATHERS" :key="each.key">
          <button
            type="button"
            class="weather-tile"
            :class="{ picked: weather === each.key, pictured: each.key !== '' }"
            :style="pictures[each.key] ? { backgroundImage: pictures[each.key] } : null"
            :data-weather="each.key"
            data-test="weather"
            @click="emit('weather', each.key)"
          >
            <WeatherIcon :weather="each.key" />
            <span>{{ each.name }}</span>
          </button>
          <span v-if="each.key === ''" class="weathers-divider" />
        </template>
      </div>
    </div>

    <div v-else-if="section === 'ground'" class="setting" data-test="ground-section">
      <h2>{{ TEXTS.islandSettings.ground }}</h2>
      <p class="setting-note" data-test="ground-note">{{ groundNote }}</p>
      <div class="weathers grounds">
        <template v-for="each in GROUNDS" :key="each.key">
          <button
            type="button"
            class="weather-tile ground-tile pictured"
            :class="{ picked: ground === each.key }"
            :style="{ backgroundImage: `linear-gradient(${each.colour}, ${each.colour})` }"
            :data-ground="each.key"
            data-test="ground"
            @click="emit('ground', each.key)"
          >
            <span>{{ TEXTS.islandSettings.grounds[each.key] }}</span>
          </button>
          <span v-if="each.key === ''" class="weathers-divider" />
        </template>
      </div>
    </div>

    <IslandSurroundings
      v-else-if="section === 'surroundings'"
      :count="cleared"
      :most="mostCleared"
      :place="location === SCRATCH ? TEXTS.surroundings.here : TEXTS.surroundings.at(shortName(location))"
      @bring-back="emit('surroundings', 'bring-back')"
    />

    <template v-else-if="section === 'backups'">
      <IslandBackups
        v-if="backups.ready"
        :backups="backups"
        :weather="weather"
        @save="(slot, note) => emit('backup', 'save', slot, note)"
        @clear="(slot) => emit('backup', 'clear', slot, '')"
        @bring-back="(slot) => emit('backup', 'bring-back', slot, '')"
      />
      <div v-else class="setting" data-test="section-unread">
        <h2>{{ TEXTS.backups.title }}</h2>
        <p class="setting-note">{{ TEXTS.backups.unread }}</p>
      </div>
    </template>

    <template v-else-if="section === 'access'">
      <IslandAccess
        v-if="access.ready"
        :access="access"
        :visits="visits"
        @access="(action, value) => emit('access', action, value)"
        @ask="emit('visit', 'ask', '')"
      />
      <div v-else class="setting" data-test="section-unread">
        <h2>{{ TEXTS.access.title }}</h2>
        <p class="setting-note">{{ TEXTS.access.unread }}</p>
      </div>
    </template>

    <IslandHere v-else-if="section === 'here'" :hud="hud" :people="access.people" />

    <IslandVisit
      v-else-if="section === 'visit'"
      :visits="visits"
      :query="query"
      :picture-site="pictureSite"
      @ask="emit('visit', 'ask', '')"
      @visit="(owner) => emit('visit', 'visit', owner)"
    />
  </section>
</template>
