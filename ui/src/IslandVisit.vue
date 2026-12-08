<script setup>
import { computed, onMounted } from "vue";
import emptyPicture from "./assets/islands-empty.webp";
import { pictureOf, shortName } from "./locations.js";
import { TEXTS } from "./texts.js";
import { isFull, islandName, searchIslands, whoIsThere } from "./visits.js";
import WeatherIcon from "./WeatherIcon.vue";

// The islands the player may visit, a section of the Islands tab: a card each, with a banner of where one would
// arrive (the catalog site's still of the place the island stands at, or for an island from scratch its render of the
// weather the island is held in), whose it is, who is on it, where it stands and how many pieces stand on it, and Visit. Invitations first,
// then the islands the player builds on, then those open to anyone, as the server orders them. The catalogue's search
// narrows them by the owner's name. The list is asked for as the section shows, and again on Look again.
const props = defineProps({
  // {ready, islands, players} (visits.js).
  visits: { type: Object, required: true },
  query: { type: String, default: "" },
  // Any address on the catalog site, "" for no pictures.
  pictureSite: { type: String, default: "" },
});

const emit = defineEmits(["ask", "visit"]);

const shown = computed(() => searchIslands(props.visits.islands, props.query));

const weathers = computed(() => {
  if (!props.pictureSite) return {};
  const base = new URL("/img/weather/", props.pictureSite).href;
  return Object.fromEntries(TEXTS.islandSettings.weathers.filter((each) => each.key).map((each) => [each.key, `url("${base}${each.key}.webp")`]));
});

// A card's banner: the place, where the island stands at one, else its weather.
function bannerOf(card) {
  const place = pictureOf(card.location ?? "", props.pictureSite);
  return place ? `url("${place}")` : weathers.value[card.weather];
}

onMounted(() => emit("ask"));
</script>

<template>
  <section class="setting visit" data-test="visit">
    <div class="visit-head">
      <div>
        <h2>{{ TEXTS.visits.title }}</h2>
        <p class="setting-note">{{ TEXTS.visits.note }}</p>
      </div>
      <button type="button" class="backup-button" data-test="visit-refresh" @click="emit('ask')">{{ TEXTS.visits.refresh }}</button>
    </div>

    <p v-if="!visits.ready" class="setting-note" data-test="visit-unread">{{ TEXTS.visits.unread }}</p>
    <div v-else-if="visits.islands.length === 0" class="nothing visit-nothing" data-test="visit-empty">
      <img class="empty-picture" :src="emptyPicture" alt="">
      <p>{{ TEXTS.visits.empty }}</p>
    </div>
    <p v-else-if="shown.length === 0" class="setting-note" data-test="visit-nothing">{{ TEXTS.visits.nothingFound }}</p>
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
          <span v-if="card.invited" class="visit-tag" data-test="visit-invited">{{ TEXTS.visits.invited }}</span>
          <span v-else-if="card.coBuilder" class="visit-tag" data-test="visit-co-builder">{{ TEXTS.visits.coBuilder }}</span>
        </div>
        <div class="visit-body">
          <span class="visit-name" data-test="visit-name">{{ islandName(card.name) }}</span>
          <span class="visit-line" :class="{ here: card.ownerHere }" data-test="visit-who">{{ whoIsThere(card) }}</span>
          <span class="visit-line" data-test="visit-where">{{ TEXTS.visits.where(shortName(card.location ?? ""), TEXTS.visits.pieces(card.pieces)) }}</span>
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
  </section>
</template>
