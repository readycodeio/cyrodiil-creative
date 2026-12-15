<script setup>
import { computed, onBeforeUnmount, onMounted, ref, watch } from "vue";
import { NO_ACCESS } from "./access.js";
import IslandHere from "./IslandHere.vue";
import IslandSettings from "./IslandSettings.vue";
import IslandVisit from "./IslandVisit.vue";
import KeyGlyph from "./KeyGlyph.vue";
import KeyHint from "./KeyHint.vue";
import LocationPicker from "./LocationPicker.vue";
import { SCRATCH } from "./locations.js";
import { PANEL_SIDE, takesWords } from "./panel.js";
import { SOUNDS } from "./sounds.js";
import { TEXTS } from "./texts.js";
import { NO_VISITS } from "./visits.js";

// The island's panel, which O opens and closes: docked at one edge of the screen (panel.js), under the island card
// whose key it is, about a third of the screen wide and no higher than what it holds. It is solid, and the game is
// not dimmed or covered beside it: a weather, a time of day or a ground picked can be seen in the world as it comes.
//
// For the island's owner, two tabs: Your island, its sections as rows that open in place one at a time
// (IslandSettings.vue), and Visit, the islands one may go to (IslandVisit.vue). Away from home the panel is one
// column with no tabs: the way home first and largest, then who is on the island (IslandHere.vue), then the islands to
// visit. For one who is off the island, their own or another's, the way back onto it stands under the head, as large as
// the way home, and goes as they are back. At its foot, the way to the Pieces window (Tab) for one who builds now, and for the owner the "?" that shows
// the welcome again.
//
// The places an island can stand at need more room than a third of the screen: Change location in the Location
// section widens the panel over the game (LocationPicker.vue, its pictures large enough to choose by), and Back, Esc
// or a move brings the narrow panel back.
//
// Esc closes the top layer, one a press: a question first, then every place, then the wide view, then the panel
// (back). The close button shows the key that closes: O, or Esc while a text field has the keyboard, where O is a
// letter. The page hears those keys (App.vue). A line for the builder (a refusal, a notice) shows at the panel's foot
// while it lasts: the eye is here, not on the dock.
const props = defineProps({
  // What the player is on the island ("owner", "guest" or "coBuilder"), its owner's nickname, and whether they may
  // build on it now.
  role: { type: String, default: "owner" },
  owner: { type: String, default: "" },
  mayBuild: { type: Boolean, default: false },
  // The player is off the island: travelled by the game's map, or flown away.
  off: { type: Boolean, default: false },
  // The Pieces window is there to go to: the player builds now.
  piecesOffered: { type: Boolean, default: false },
  weather: { type: String, default: "" },
  // How many hours the island's sky is ahead of the world's clock, 0 for the world's own time.
  hourShift: { type: Number, default: 0 },
  // The ground the island's slab is laid with, by its key, "" for the plain slab.
  ground: { type: String, default: "" },
  // The location the island stands at, by its key, "" for from scratch, and how many pieces stand on it, of how many
  // at most.
  location: { type: String, default: SCRATCH },
  pieces: { type: Number, default: 0 },
  most: { type: Number, default: 0 },
  // How big the island is, by its key, and every size it can have (IslandSize.vue).
  size: { type: String, default: "" },
  sizes: { type: Array, default: () => [] },
  // How many things of the game's own are removed at the place the island stands at, and how many may be.
  cleared: { type: Number, default: 0 },
  mostCleared: { type: Number, default: 0 },
  // Any address on the catalog site, "" for no pictures.
  pictureSite: { type: String, default: "" },
  // The island's backups, who may come to it, and the islands to visit with the players connected, as the game says
  // them (IslandBackups.vue, access.js, visits.js).
  backups: { type: Object, default: () => ({ ready: false, saved: 0, pieces: 0, received: 0, slots: [] }) },
  access: { type: Object, default: () => NO_ACCESS },
  visits: { type: Object, default: () => NO_VISITS },
  // The line for the builder the HUD would show over the dock, "" for none.
  toast: { type: String, default: "" },
  // The owner's tab, "island" or "visit", and the section open on the first, "" for none: the page keeps both while
  // the panel is closed.
  tab: { type: String, default: "island" },
  section: { type: String, default: "" },
});

// pieces: the way to the Pieces window was taken. guide: the "?" was clicked. location: the place the owner moves the
// island to, by its key. access: what the owner did on the access card, an action and its value. visit: "ask" for the
// islands to visit, "visit" one by its owner's account, "home", or "return" onto the island one is off. surroundings: "bring-back". clear: every piece
// off the island. update:wide: the places
// show, wide over the game, or no longer do.
const emit = defineEmits([
  "close", "pieces", "guide", "weather", "hour", "ground", "location", "size", "surroundings", "clear", "backup", "access", "visit", "update:tab", "update:section", "update:wide",
]);

const away = computed(() => props.role !== "owner");
const tabShown = computed(() => (props.tab === "visit" ? "visit" : "island"));
// Whose island one is off, for the words of the way back: null for one's own.
const whose = computed(() => (away.value ? props.owner : null));
const hereState = computed(() => ({ role: props.role, owner: props.owner, mayBuild: props.mayBuild }));

// The places show, wide: for the owner alone, and from the Location section. Every place of them shows (the picker's
// second screen), which has Esc and a Back of its own.
const wide = ref(false);
const everyPlace = ref(false);
const picker = ref(null);
const settings = ref(null);

// The place picked among the cards: where the island stands, until another is clicked.
const pickedLocation = ref(props.location);
watch(
  () => props.location,
  (location) => (pickedLocation.value = location),
);

// Everyone else on the island, who travels with it: the owner is told who is on it with who may come.
const others = computed(() => (props.access.peopleReady ? props.access.people.length : 0));

function showPlaces(shown) {
  if (wide.value === shown) return;
  wide.value = shown;
  everyPlace.value = false;
  if (shown) pickedLocation.value = props.location;
  emit("update:wide", shown);
}

// One who is no longer the owner (sent home under the open panel) has no places to pick.
watch(away, (now) => now && showPlaces(false));

// Esc, a layer a press: true where something of the panel took it, false where it is the panel's own to close on.
// Every place is left by the picker itself, which hears the key first.
function back() {
  if (wide.value) {
    if (!picker.value?.letGo()) showPlaces(false);
    return true;
  }

  return Boolean(settings.value?.back());
}

defineExpose({ back });

// Whether a text field of the panel has the keyboard: O is a letter there, and Esc the key that closes.
const typing = ref(false);

function onFocus() {
  typing.value = takesWords(document.activeElement);
}

onMounted(() => {
  document.addEventListener("focusin", onFocus);
  document.addEventListener("focusout", onFocus);
});

onBeforeUnmount(() => {
  document.removeEventListener("focusin", onFocus);
  document.removeEventListener("focusout", onFocus);
  if (wide.value) emit("update:wide", false);
});
</script>

<template>
  <aside class="island-panel" :class="[`at-${PANEL_SIDE}`, { wide, away }]" data-test="island-panel" @contextmenu.prevent>
    <template v-if="wide">
      <header class="panel-head">
        <button type="button" class="backup-button panel-back" :data-sound="SOUNDS.tab" data-test="location-leave" @click="showPlaces(false)">
          <svg class="list-icon" viewBox="0 0 24 24" aria-hidden="true"><path d="M14.5 5.5 8 12l6.5 6.5" /></svg>
          {{ TEXTS.tabs.island }}
          <KeyGlyph v-if="!everyPlace" name="Esc" />
        </button>
        <h2 class="panel-title">{{ TEXTS.locations.title }}</h2>
      </header>
      <div class="panel-body" data-test="location-section">
        <LocationPicker
          ref="picker"
          v-model:picked="pickedLocation"
          :location="location"
          :site="pictureSite"
          :pieces="pieces"
          :others="others"
          :arrival="access.ready && access.arrival"
          @move="(key) => emit('location', key)"
          @update:all="(shown) => (everyPlace = shown)"
        />
      </div>
    </template>

    <template v-else>
      <header class="panel-head">
        <button v-if="away" type="button" class="go-home" data-sound="" data-test="go-home" @click="emit('visit', 'home', '')">
          <svg class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M4 11.5 12 4.5l8 7" />
            <path d="M6.5 9.5V19.5h11V9.5" />
            <path d="M10.5 19.5v-5h3v5" />
          </svg>
          {{ TEXTS.visits.home }}
        </button>
        <nav v-else class="tabs">
          <button type="button" class="tab" :class="{ picked: tabShown === 'island' }" :data-sound="SOUNDS.tab" data-test="tab-island" @click="emit('update:tab', 'island')">
            {{ TEXTS.tabs.island }}
          </button>
          <button type="button" class="tab" :class="{ picked: tabShown === 'visit' }" :data-sound="SOUNDS.tab" data-test="tab-visit" @click="emit('update:tab', 'visit')">
            {{ TEXTS.tabs.visit }}
            <span v-if="visits.ready" class="tab-count" data-test="island-visit">{{ visits.islands.length }}</span>
          </button>
        </nav>
        <button class="close" type="button" data-sound="" data-test="panel-close" @click="emit('close')">
          {{ TEXTS.close }} <KeyGlyph :name="typing ? 'Esc' : TEXTS.islandKey" />
        </button>
      </header>

      <div v-if="off" class="off-island" data-test="off-island">
        <p class="section-line">{{ TEXTS.visits.off(whose) }}</p>
        <button type="button" class="go-home" data-sound="" data-test="return" @click="emit('visit', 'return', '')">
          <svg class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
            <path d="M3.5 19.5c2.5-2 5-2 8.5-2s6 0 8.5 2" />
            <path d="M12 3.5v10M7.5 9.5l4.5 4.5 4.5-4.5" />
          </svg>
          {{ TEXTS.visits.back(whose) }}
        </button>
      </div>

      <div class="panel-body">
        <template v-if="away">
          <IslandHere :hud="hereState" :people="access.people" />
          <IslandVisit titled :visits="visits" :picture-site="pictureSite" @ask="emit('visit', 'ask', '')" @visit="(account) => emit('visit', 'visit', account)" />
        </template>
        <IslandSettings
          v-else-if="tabShown === 'island'"
          ref="settings"
          :section="section"
          :weather="weather"
          :hour-shift="hourShift"
          :ground="ground"
          :location="location"
          :size="size"
          :sizes="sizes"
          :pieces="pieces"
          :most="most"
          :cleared="cleared"
          :most-cleared="mostCleared"
          :picture-site="pictureSite"
          :backups="backups"
          :access="access"
          :visits="visits"
          @update:section="(each) => emit('update:section', each)"
          @weather="(each) => emit('weather', each)"
          @hour="(each) => emit('hour', each)"
          @ground="(each) => emit('ground', each)"
          @surroundings="(action) => emit('surroundings', action)"
          @clear="emit('clear')"
          @size="(each) => emit('size', each)"
          @backup="(action, slot, note) => emit('backup', action, slot, note)"
          @access="(action, value) => emit('access', action, value)"
          @visit="(action, value) => emit('visit', action, value)"
          @places="showPlaces(true)"
        />
        <IslandVisit v-else :visits="visits" :picture-site="pictureSite" @ask="emit('visit', 'ask', '')" @visit="(account) => emit('visit', 'visit', account)" />
      </div>

      <footer v-if="piecesOffered || !away" class="panel-foot">
        <button v-if="piecesOffered" type="button" class="panel-link" :data-sound="SOUNDS.tab" data-test="to-pieces" @click="emit('pieces')">
          <KeyHint :hint="TEXTS.acts.pieces" />
        </button>
        <button v-if="!away" class="help small" type="button" :title="TEXTS.guides.again" :aria-label="TEXTS.guides.again" data-test="island-guide" @click="emit('guide')">?</button>
      </footer>
    </template>

    <p v-if="toast" class="toast panel-toast" data-test="island-toast">{{ toast }}</p>
  </aside>
</template>
