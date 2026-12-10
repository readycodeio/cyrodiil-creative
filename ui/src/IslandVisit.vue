<script setup>
import { computed, onMounted, ref } from "vue";
import EmptyIcon from "./EmptyIcon.vue";
import { pictureOf, shortName } from "./locations.js";
import { TEXTS } from "./texts.js";
import { isFull, islandName, searchIslands, whoIsThere } from "./visits.js";
import WeatherIcon from "./WeatherIcon.vue";

// The islands the player may visit, in the island's panel: the second of its two tabs for an owner at home, and away
// from home the list under who is on the island, with a title of its own. A row each, with a picture of where one would
// arrive (the catalog site's still of the place the island stands at, or for an island from scratch its render of the
// weather the island is held in), whose it is, who is on it, where it stands and how many pieces stand on it, and
// Visit. Invitations first, then the islands the player builds on, then those open to anyone, as the server orders
// them: a mark over a row's name says which it is. A box of its own narrows them by the owner's name. The list is asked for as
// it shows, and again on Refresh.
const props = defineProps({
  // {ready, islands, players} (visits.js).
  visits: { type: Object, required: true },
  // Any address on the catalog site, "" for no pictures.
  pictureSite: { type: String, default: "" },
  // The list stands under something else of the panel and says what it is: its title, and how many islands.
  titled: { type: Boolean, default: false },
});

const emit = defineEmits(["ask", "visit"]);

// The words typed, which narrow the islands by their owner's name.
const query = ref("");

const shown = computed(() => searchIslands(props.visits.islands, query.value));

const weathers = computed(() => {
  if (!props.pictureSite) return {};
  const base = new URL("/img/weather/", props.pictureSite).href;
  return Object.fromEntries(TEXTS.islandSettings.weathers.filter((each) => each.key).map((each) => [each.key, `url("${base}${each.key}.webp")`]));
});

// A row's picture: the place, where the island stands at one, else its weather.
function bannerOf(card) {
  const place = pictureOf(card.location ?? "", props.pictureSite);
  return place ? `url("${place}")` : weathers.value[card.weather];
}

onMounted(() => emit("ask"));
</script>

<template>
  <div class="visit" data-test="visit">
    <div class="visit-head">
      <h3 v-if="titled" class="visit-title" data-test="visit-title">
        {{ TEXTS.visits.title }} <span v-if="visits.ready" class="access-count" data-test="visit-count">{{ visits.islands.length }}</span>
      </h3>
      <input
        v-if="visits.ready && visits.islands.length > 0"
        v-model="query"
        class="search small"
        type="text"
        spellcheck="false"
        autocomplete="off"
        :placeholder="TEXTS.visits.searchPlaceholder"
        data-test="visit-search"
      >
      <button type="button" class="backup-button visit-refresh" data-test="visit-refresh" @click="emit('ask')">{{ TEXTS.visits.refresh }}</button>
    </div>

    <p v-if="!visits.ready" class="section-line" data-test="visit-unread">{{ TEXTS.visits.unread }}</p>
    <div v-else-if="visits.islands.length === 0" class="nothing visit-nothing" data-test="visit-empty">
      <EmptyIcon kind="islands" />
      <p>{{ TEXTS.visits.empty }}</p>
    </div>
    <p v-else-if="shown.length === 0" class="section-line" data-test="visit-nothing">{{ TEXTS.visits.nothingFound }}</p>
    <div v-else class="visit-grid">
      <article
        v-for="card in shown"
        :key="card.owner"
        class="visit-card"
        :class="{ invited: card.invited }"
        :data-owner="card.owner"
        data-test="visit-card"
      >
        <div class="visit-banner" :class="{ pictured: bannerOf(card) }" :style="bannerOf(card) ? { backgroundImage: bannerOf(card) } : null">
          <WeatherIcon :weather="card.weather" />
        </div>
        <div class="visit-body">
          <span v-if="card.invited" class="visit-tag" data-test="visit-invited">{{ TEXTS.visits.invited }}</span>
          <span v-else-if="card.coBuilder" class="visit-tag" data-test="visit-co-builder">{{ TEXTS.visits.coBuilder }}</span>
          <span class="visit-name" data-test="visit-name">{{ islandName(card.name) }}</span>
          <span class="visit-line" :class="{ here: card.ownerHere }" data-test="visit-who">{{ whoIsThere(card) }}</span>
          <span class="visit-line" data-test="visit-where">{{ TEXTS.visits.where(shortName(card.location ?? ""), TEXTS.visits.pieces(card.pieces)) }}</span>
        </div>
        <div class="visit-side">
          <button
            type="button"
            class="backup-button main visit-go"
            :disabled="isFull(card)"
            data-sound=""
            data-test="visit-go"
            @click="emit('visit', card.owner)"
          >
            {{ isFull(card) ? TEXTS.visits.full : TEXTS.visits.visit }}
          </button>
        </div>
      </article>
    </div>
  </div>
</template>
