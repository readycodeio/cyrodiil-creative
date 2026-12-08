<script setup>
import { computed, ref, watch } from "vue";
import LocationPicture from "./LocationPicture.vue";
import { LOCATIONS, SCRATCH, asksFirst, shortName, wordsOf } from "./locations.js";
import { TEXTS } from "./texts.js";

// The places an island can stand at, a card each with its picture, and beside them the one picked, large, with what
// one finds there: the island's ground and what stands round it. From scratch first, then Kvatch. Used twice: in the
// island's window, where the place the island stands at is marked and another is moved to, after a question when the
// island has pieces on it or others are on it; and in the chooser over the game (LocationChooser.vue), which has the
// one button itself, so this shows none.
const props = defineProps({
  // The card picked, by its location's key: the parent keeps it.
  picked: { type: String, required: true },
  // Where the island stands now, by the server's key, "" for from scratch.
  location: { type: String, default: SCRATCH },
  // Any address on the catalog site, "" for no pictures.
  site: { type: String, default: "" },
  // The chooser: no place is marked as the island's, and the move is the chooser's to make.
  choosing: { type: Boolean, default: false },
  // How many pieces stand on the island, and how many others are on it: what a move carries along.
  pieces: { type: Number, default: 0 },
  others: { type: Number, default: 0 },
});

const emit = defineEmits(["update:picked", "move"]);

// The question before a move shows for the place it asks about, by its key, and goes as another is picked: null for
// none, as from scratch's key is the empty one.
const asking = ref(null);

const words = computed(() => wordsOf(props.picked));
const isHere = computed(() => props.picked === props.location);
const question = computed(() => (props.picked === SCRATCH ? TEXTS.locations.questionScratch : TEXTS.locations.question(words.value.name)));

function pick(key) {
  asking.value = null;
  emit("update:picked", key);
}

function move() {
  if (asksFirst(props.pieces, props.others) && asking.value !== props.picked) {
    asking.value = props.picked;
    return;
  }

  asking.value = null;
  emit("move", props.picked);
}

watch(
  () => props.location,
  () => (asking.value = null),
);
</script>

<template>
  <div class="locations" data-test="locations">
    <div class="location-grid">
      <button
        v-for="each in LOCATIONS"
        :key="each.key"
        type="button"
        class="location-card"
        :class="{ picked: each.key === picked, here: !choosing && each.key === location }"
        :data-location="each.key"
        data-test="location"
        @click.stop="pick(each.key)"
      >
        <LocationPicture :location="each.key" :site="site" />
        <span class="location-caption">
          <span class="location-name">{{ wordsOf(each.key).name }}</span>
          <span class="location-region">{{ wordsOf(each.key).region }}</span>
        </span>
        <span v-if="!choosing && each.key === location" class="location-here" data-test="location-here">{{ TEXTS.locations.here }}</span>
      </button>
    </div>

    <aside class="location-detail" :data-location="picked" data-test="location-detail">
      <LocationPicture :location="picked" :site="site" />
      <p class="location-region">{{ words.region }}</p>
      <h3 class="location-title" data-test="location-title">{{ words.name }}</h3>
      <p class="location-line">{{ words.line }}</p>
      <dl class="location-facts">
        <dt>{{ TEXTS.locations.facts.ground }}</dt>
        <dd>{{ words.ground }}</dd>
        <dt>{{ TEXTS.locations.facts.around }}</dt>
        <dd>{{ words.around }}</dd>
      </dl>

      <template v-if="!choosing">
        <div v-if="asking === picked && !isHere" class="location-question" data-test="location-question">
          <p class="location-ask">{{ question }}</p>
          <p v-if="pieces > 0">{{ TEXTS.locations.carries(pieces) }} {{ TEXTS.locations.back }}</p>
          <p v-if="others > 0">{{ TEXTS.locations.others(others) }}</p>
          <div class="backup-actions">
            <button type="button" class="backup-button main" data-sound="" data-test="location-confirm" @click="move">{{ TEXTS.locations.confirm }}</button>
            <button type="button" class="backup-button" data-test="location-stay" @click="asking = null">{{ TEXTS.locations.stay }}</button>
          </div>
        </div>
        <p v-else-if="isHere" class="location-is-here" data-test="location-is-here">{{ TEXTS.locations.isHere }}</p>
        <button v-else type="button" class="backup-button main location-move" :data-sound="asksFirst(pieces, others) ? undefined : ''" data-test="location-move" @click="move">
          {{ TEXTS.locations.move }}
        </button>
      </template>
    </aside>
  </div>
</template>
