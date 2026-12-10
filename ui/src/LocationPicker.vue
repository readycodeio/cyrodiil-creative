<script setup>
import { computed, inject, nextTick, onBeforeUnmount, onMounted, ref, watch } from "vue";
import KeyGlyph from "./KeyGlyph.vue";
import LocationPicture from "./LocationPicture.vue";
import { ALL_COLUMNS, COLUMNS, FIRST, KINDS, MORE, PLACES, REGIONS, SCRATCH, asksFirst, searchPlaces, stepFrom, tileOf, wordsOf } from "./locations.js";
import { SOUNDS } from "./sounds.js";
import { TEXTS } from "./texts.js";

// The places an island can stand at, a card each with its picture, and beside them the one picked, large, with what
// one finds there: the island's ground and what stands round it. The first screen is nine tiles: from scratch, Kvatch,
// six places picked for their ground, and "More places", which opens every place there is, to scroll through, with a
// search and chips that narrow them to a region and a kind. The arrows move from card to card, a click picks one,
// Enter opens the ninth tile and Esc goes back from what it opens.
//
// Used twice: in the wide view of the island's panel (IslandPanel.vue), where the place the island stands at is marked
// and another is moved to, after a question when the island has pieces on it or others are on it, and where the keys
// are this picker's to hear; and in the chooser over the game (LocationChooser.vue), which hears the keys itself and
// has the one button, so this shows none. Every place has a search box of its own in both.
const props = defineProps({
  // The card picked, by its location's key, or the ninth tile (MORE): the parent keeps it.
  picked: { type: String, required: true },
  // Where the island stands now, by the server's key, "" for from scratch.
  location: { type: String, default: SCRATCH },
  // Any address on the catalog site, "" for no pictures.
  site: { type: String, default: "" },
  // The chooser: no place is marked as the island's, and the move and the keys are the chooser's.
  choosing: { type: Boolean, default: false },
  // How many pieces stand on the island, and how many others are on it: what a move carries along. And whether the
  // owner set where arrivals stand: a move puts that back.
  pieces: { type: Number, default: 0 },
  others: { type: Number, default: 0 },
  arrival: { type: Boolean, default: false },
});

// update:all: every place shows (true) or the first screen does.
const emit = defineEmits(["update:picked", "move", "update:all"]);

const sound = inject("sound", () => {});

// Every place shows, in place of the first screen.
const all = ref(false);
const region = ref("");
const kind = ref("");
const typed = ref("");
const scroller = ref(null);
const searchBox = ref(null);

// The question before a move shows for the place it asks about, by its key, and goes as another is picked: null for
// none, as from scratch's key is the empty one.
const asking = ref(null);

const words = computed(() => wordsOf(props.picked));
const isHere = computed(() => props.picked === props.location);
const question = computed(() => (props.picked === SCRATCH ? TEXTS.locations.questionScratch : TEXTS.locations.question(words.value.name)));
// The tiles of the first screen the pick and the island show under: a place listed behind the ninth shows on it.
const tile = computed(() => tileOf(props.picked));
const hereTile = computed(() => (props.choosing ? null : tileOf(props.location)));
const found = computed(() => searchPlaces(typed.value, region.value, kind.value));
// What the detail says of the place picked, each fact under its heading.
const facts = computed(() => {
  if (props.picked === MORE) return [];
  const said = words.value;
  return [
    [TEXTS.locations.facts.ground, said.ground ?? TEXTS.locations.land],
    ...(said.around ? [[TEXTS.locations.facts.around, said.around]] : []),
    ...(said.kind ? [[TEXTS.locations.facts.kind, TEXTS.locations.kinds[said.kind]?.one ?? said.kind]] : []),
  ];
});

function pick(key) {
  asking.value = null;
  emit("update:picked", key);
}

// Every place: the island's own is picked, where it stands at one, else the first of them.
function open() {
  if (all.value) return;
  all.value = true;
  emit("update:all", true);
  const at = props.picked !== MORE && props.picked !== SCRATCH ? props.picked : props.location;
  pick(at !== SCRATCH ? at : (found.value[0]?.key ?? PLACES[0].key));
  nextTick(() => {
    searchBox.value?.focus();
    show(props.picked);
  });
}

// Back from every place to the first screen, true where they showed: a place that has no card there shows on the
// ninth tile.
function back() {
  if (!all.value) return false;
  all.value = false;
  typed.value = "";
  emit("update:all", false);
  pick(tileOf(props.picked));
  return true;
}

// The card of a place scrolled into view among all of them.
function show(key) {
  [...(scroller.value?.querySelectorAll("[data-location]") ?? [])].find((card) => card.dataset.location === key)?.scrollIntoView?.({ block: "nearest" });
}

// An arrow key moves the pick, true where it did. Among all the places, from a place the search no longer finds, to
// the first it does.
function step(key) {
  const keys = all.value ? found.value.map((place) => place.key) : [...FIRST, MORE];
  const at = keys.indexOf(all.value ? props.picked : tile.value);
  const to = at < 0 ? 0 : stepFrom(at, key, keys.length, all.value ? ALL_COLUMNS : COLUMNS);
  if (keys.length === 0 || to === at) return false;
  pick(keys[to]);
  sound(SOUNDS.section);
  if (all.value) nextTick(() => show(keys[to]));
  return true;
}

// Enter on the ninth tile opens every place, true where Enter is done with: on a place it is the parent's, but for
// a search that finds none, where it is nobody's.
function enter() {
  if (all.value) return found.value.length === 0;
  if (props.picked !== MORE) return false;
  open();
  return true;
}

function move() {
  if (asksFirst(props.pieces, props.others) && asking.value !== props.picked) {
    asking.value = props.picked;
    return;
  }

  asking.value = null;
  emit("move", props.picked);
}

// In the island's panel: the arrows move the pick, Enter opens the ninth tile or asks for the move as its button
// does (the question before a move is answered with the mouse, and Esc lets it go: letGo), and Esc leaves every place
// for the first screen before it is the panel's to hear.
function onKeyDown(event) {
  const key = event.key;
  if (key.startsWith("Arrow")) {
    event.preventDefault();
    step(key);
  } else if (key === "Enter") {
    event.preventDefault();
    if (!enter() && props.picked !== MORE && !isHere.value && asking.value === null) move();
  } else if (key === "Escape" && all.value) {
    event.preventDefault();
    event.stopImmediatePropagation();
    back();
  }
}

watch(
  () => props.location,
  () => (asking.value = null),
);

// A new search starts at its top, and where it no longer finds the place picked, the first it finds is: Enter never
// goes to a place out of sight.
watch([typed, region, kind], () => {
  if (scroller.value) scroller.value.scrollTop = 0;
  if (all.value && found.value.length > 0 && !found.value.some((place) => place.key === props.picked)) pick(found.value[0].key);
});

onMounted(() => {
  // Before the panel hears Esc.
  if (!props.choosing) window.addEventListener("keydown", onKeyDown, true);
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", onKeyDown, true);
  if (all.value) emit("update:all", false);
});

// Esc: the question before a move is let go, true where there was one.
function letGo() {
  if (asking.value === null) return false;
  asking.value = null;
  return true;
}

defineExpose({ all, step, enter, back, letGo });
</script>

<template>
  <div class="locations" :class="{ all }" data-test="locations">
    <div v-if="!all" class="location-grid">
      <button
        v-for="each in FIRST"
        :key="each"
        type="button"
        class="location-card"
        :class="{ picked: each === tile, here: each === hereTile }"
        :data-location="each"
        data-test="location"
        @click.stop="pick(each)"
      >
        <LocationPicture :location="each" :site="site" />
        <span class="location-caption">
          <span class="location-name">{{ wordsOf(each).name }}</span>
          <span class="location-region">{{ wordsOf(each).region }}</span>
        </span>
        <span v-if="each === hereTile" class="location-here" data-test="location-here">{{ TEXTS.locations.here }}</span>
      </button>
      <button type="button" class="location-card more" :class="{ picked: tile === MORE, here: hereTile === MORE }" :data-location="MORE" data-test="location-more" @click.stop="open">
        <LocationPicture :location="MORE" :site="site" />
        <span class="location-caption">
          <span class="location-name">{{ wordsOf(MORE).name }}</span>
          <span class="location-region">{{ wordsOf(MORE).region }}</span>
        </span>
        <span v-if="hereTile === MORE" class="location-here" data-test="location-here">{{ TEXTS.locations.here }}</span>
      </button>
    </div>

    <div v-else class="location-all" data-test="location-all">
      <div class="location-bar">
        <button type="button" class="backup-button location-back" data-test="location-back" @click.stop="back">
          <svg class="list-icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M14.5 5.5 8 12l6.5 6.5" /></svg>
          {{ TEXTS.locations.all.back }}
          <KeyGlyph name="Esc" />
        </button>
        <h3 class="location-all-title">{{ TEXTS.locations.all.title }}</h3>
        <input
          ref="searchBox"
          v-model="typed"
          class="search small"
          type="text"
          spellcheck="false"
          autocomplete="off"
          :placeholder="TEXTS.locations.all.search"
          data-test="location-search"
        >
        <span class="found" data-test="location-found">{{ TEXTS.locations.all.found(found.length) }}</span>
      </div>
      <div class="chips" data-test="location-regions">
        <button type="button" class="chip-button" :class="{ picked: region === '' }" :data-sound="SOUNDS.chipOff" data-test="location-region" @click.stop="region = ''">
          {{ TEXTS.locations.all.anyRegion }}
        </button>
        <button
          v-for="each in REGIONS"
          :key="each"
          type="button"
          class="chip-button"
          :class="{ picked: region === each }"
          :data-region="each"
          :data-sound="SOUNDS.chipOn"
          data-test="location-region"
          @click.stop="region = each"
        >
          {{ each.replace(/^The /, "") }}
        </button>
      </div>
      <div class="chips" data-test="location-kinds">
        <button type="button" class="chip-button" :class="{ picked: kind === '' }" :data-sound="SOUNDS.chipOff" data-test="location-kind" @click.stop="kind = ''">
          {{ TEXTS.locations.all.anyKind }}
        </button>
        <button
          v-for="each in KINDS"
          :key="each"
          type="button"
          class="chip-button"
          :class="{ picked: kind === each }"
          :data-kind="each"
          :data-sound="SOUNDS.chipOn"
          data-test="location-kind"
          @click.stop="kind = each"
        >
          {{ TEXTS.locations.kinds[each].many }}
        </button>
      </div>
      <div ref="scroller" class="location-scroll">
        <p v-if="found.length === 0" class="nothing" data-test="location-nothing">{{ TEXTS.locations.all.nothing }}</p>
        <div class="location-grid">
          <button
            v-for="each in found"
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
              <span class="location-name">{{ each.name }}</span>
              <span class="location-region">{{ each.region }}</span>
            </span>
            <span v-if="!choosing && each.key === location" class="location-here" data-test="location-here">{{ TEXTS.locations.here }}</span>
          </button>
        </div>
      </div>
    </div>

    <aside class="location-detail" :data-location="picked" data-test="location-detail">
      <LocationPicture :location="picked" :site="site" />
      <p class="location-region">{{ words.region }}</p>
      <h3 class="location-title" data-test="location-title">{{ words.name }}</h3>
      <p class="location-line">{{ words.line }}</p>
      <dl v-if="facts.length > 0" class="location-facts">
        <template v-for="[heading, said] in facts" :key="heading">
          <dt>{{ heading }}</dt>
          <dd>{{ said }}</dd>
        </template>
      </dl>

      <template v-if="!choosing">
        <button v-if="picked === MORE" type="button" class="backup-button main location-move" data-test="location-open" @click.stop="open">
          {{ TEXTS.locations.more.open }}
        </button>
        <div v-else-if="asking === picked && !isHere" class="location-question" data-test="location-question">
          <p class="location-ask">{{ question }}</p>
          <p v-if="pieces > 0">{{ TEXTS.locations.carries(pieces) }} {{ TEXTS.locations.back }}</p>
          <p v-if="others > 0">{{ TEXTS.locations.others(others) }}</p>
          <p v-if="arrival" data-test="location-arrival">{{ TEXTS.locations.arrivalResets }}</p>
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
