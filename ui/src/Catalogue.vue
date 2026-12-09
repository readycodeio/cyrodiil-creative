<script setup>
import { computed, inject, nextTick, onBeforeUnmount, onMounted, ref, watch } from "vue";
import AccessIcon from "./AccessIcon.vue";
import { NO_ACCESS } from "./access.js";
import { SLOTS } from "./backups.js";
import EmptyIcon from "./EmptyIcon.vue";
import KeyGlyph from "./KeyGlyph.vue";
import IslandSettings from "./IslandSettings.vue";
import WeatherIcon from "./WeatherIcon.vue";
import KeyHints from "./KeyHints.vue";
import PackIcon from "./PackIcon.vue";
import PieceThumb from "./PieceThumb.vue";
import SavedGroups from "./SavedGroups.vue";
import StarIcon from "./StarIcon.vue";
import { columnsThatFit, rowsInView } from "./grid.js";
import { SOUNDS } from "./sounds.js";
import { searchGroups } from "./groups.js";
import { shortName } from "./locations.js";
import { KINDS, MOST_FAVOURITES, SIZES, findPiece, formatSize, search } from "./pieces.js";
import { TEXTS } from "./texts.js";
import { NO_VISITS } from "./visits.js";

// The mode's window, in three tabs side by side, each opened by a key of its own or a click on it.
// Pieces (Tab): every piece the builder may stand, by style pack and by words, and over the packs the account's own
// lists, its Favourites, the pieces it placed last and its saved groups (SavedGroups.vue). Only the tiles in view are in
// the page, since there are thousands. A click takes a piece into the picked slot of the bar and into the hand, or a
// group into the hand; a click on a tile's star keeps it in Favourites, or takes it out. Delete with the mouse over a
// slot of the bar empties it. Offered while building only.
// Your island (O): for the island's owner its settings, each a section listed in the left column as a pack is, with how
// it stands, and shown beside it one at a time (IslandSettings.vue): its location, its weather, its ground, its
// surroundings (what of the game's own things there is removed), its backups and who may come. Away
// from home the tab is This island: whose it is and who is on it, and Back to your island stands in the header.
// Visit: the islands one may go to. On one's own island a "?" in the header shows the welcome again.
// The window is made anew each time it opens. What its Pieces tab showed (the pack, the words searched, the chips and
// how far the grid was scrolled) is handed to the page as it closes (keep) and given back as it opens (kept), so Tab
// brings the builder back where they left.
const props = defineProps({
  catalogue: { type: Object, required: true },
  bar: { type: Array, required: true },
  pickedSlot: { type: Number, required: true },
  mayBuild: { type: Boolean, default: false },
  // Building is on: the Pieces tab and the bar are offered only then.
  building: { type: Boolean, default: true },
  // What the player is on the island ("owner", "guest" or "coBuilder") and its owner's nickname.
  role: { type: String, default: "owner" },
  owner: { type: String, default: "" },
  weather: { type: String, default: "" },
  // The ground the island's slab is laid with, by its key, "" for the plain slab.
  ground: { type: String, default: "" },
  // The location the island stands at, by its key, "" for from scratch, and how many pieces stand on it.
  location: { type: String, default: "" },
  pieces: { type: Number, default: 0 },
  // How many things of the game's own are removed at the place the island stands at, and how many may be.
  cleared: { type: Number, default: 0 },
  mostCleared: { type: Number, default: 0 },
  // The account's piece lists by key, the newest and the last first, and whether the server has sent them yet.
  account: { type: Object, default: () => ({ ready: false, favourites: [], recent: [] }) },
  // "pieces", "island" or "visit": the game says which as it opens the window, and a click changes it.
  tab: { type: String, default: "pieces" },
  // The island tab's section, kept by the page while the window is closed: one this island does not have shows as its
  // first.
  section: { type: String, default: "weather" },
  // The island's backups as the game says them, for the Islands tab (IslandBackups.vue).
  backups: { type: Object, default: () => ({ ready: false, saved: 0, pieces: 0, received: 0, slots: [] }) },
  // The account's saved groups as the game says them (groups.js), and whether the server has sent them yet.
  groups: { type: Object, default: () => ({ ready: false, groups: [] }) },
  // Who may come to the island as the game says it, for the Islands tab (access.js).
  access: { type: Object, default: () => NO_ACCESS },
  // The islands to visit and the players connected, as the game says them (visits.js).
  visits: { type: Object, default: () => NO_VISITS },
  // The line for the builder the HUD shows (a refusal, a notice): the HUD is hidden under the catalogue, so it shows
  // here over the catalogue's content while it lasts.
  toast: { type: String, default: "" },
  // What the Pieces tab showed as the window last closed, null the first time: pack, query, kind, size,
  // mostUsedFirst, kit and scrollTop.
  kept: { type: Object, default: null },
});

// group: what the builder did with a saved group, "take", "rename" or "delete", its id, and a new name. access: what the
// owner did on the access card, an action and its value (IslandAccess.vue). visit: "ask" for the islands to visit,
// "visit" one by its owner's account, or "home". guide: the "?" was clicked. keep: what the Pieces tab shows, as the
// window closes. location: the place the owner moves the island to, by its key. surroundings: "bring-back" everything
// of the game's own that was removed at the island's place.
const emit = defineEmits([
  "pick", "select-slot", "clear-slot", "close", "weather", "ground", "location", "favourite", "backup", "group", "access", "visit", "guide", "keep", "update:tab",
  "update:section", "surroundings",
]);

// The rows kept ready above and below the view. How far apart tiles and rows are is style.css's to say (--tile-pitch
// and --row-pitch on the scroller), and is read from there.
const SPARE_ROWS = 2;

// Where the page cannot be measured (a test without a layout): a grid of this many columns and rows.
const FALLBACK_COLUMNS = 6;
const FALLBACK_ROWS = 6;

// The account's lists stand among the packs under these ids, which no pack has.
const FAVOURITES = "@favourites";
const RECENT = "@recent";
const GROUPS = "@groups";

// What is heard of the page, by a sound's name (sounds.js): nothing where no game is behind it.
const sound = inject("sound", () => {});

// As the window was left, or at its start. The saved groups show only once the game has sent them.
const kept = props.kept ?? {};
const pack = ref(kept.pack === GROUPS && !props.groups.ready ? "" : (kept.pack ?? ""));
// The words kept are the pieces' own: they come back when the window opens on the pieces, and not on the island's tab,
// from where they would narrow the islands to visit.
const query = ref(props.tab === "pieces" ? (kept.query ?? "") : "");
// The Pieces tab is there for one who builds now; without it the window opens on the island.
const piecesOffered = computed(() => props.mayBuild && props.building);
const tabShown = computed(() => (props.tab === "pieces" && !piecesOffered.value ? "island" : props.tab));
const islandShown = computed(() => tabShown.value !== "pieces");
const away = computed(() => props.role !== "owner");
// What the chips narrow the pieces to, "" for any, and whether the pieces the game places most come first.
const kind = ref(kept.kind ?? "");
const size = ref(kept.size ?? "");
const mostUsedFirst = ref(kept.mostUsedFirst ?? false);
// The house kit whose parts show, in the pack of the kits: "" for every kit. A part is made for its own kit's house.
const kit = ref(kept.kit ?? "");
const KITS_PACK = "kits";
const KIT_FOLDER = "kits/";

const starred = computed(() => new Set(props.account.favourites));
// The favourites as their view opened: one taken away there stays, dimmed, until another pack is opened, so a slip is
// undone by a click on the same spot.
const favouritesShown = ref(pack.value === FAVOURITES ? [...props.account.favourites] : []);
// A star past the most favourites was not sent: said over the grid until the next star or another pack.
const full = ref(false);
// The piece whose star was just filled, which pops once: tiles come and go as the grid scrolls, and one that comes in
// starred does not.
const popped = ref("");

const kits = computed(() => [...new Set(props.catalogue.pieces.filter((piece) => piece.p === KITS_PACK).map((piece) => piece.c.slice(KIT_FOLDER.length)))]);
const hovered = ref(null);
const scroller = ref(null);
const searchBox = ref(null);
const columns = ref(FALLBACK_COLUMNS);
const viewRows = ref(FALLBACK_ROWS);
const scrollTop = ref(0);
const rowPx = ref(0);
// How far the grid was scrolled as the window was left, until the grid is laid out and scrolled there again: only the
// rows in view are in the page, so the place is kept as a number. Null once it is done, or a new search began.
let scrollBack = kept.scrollTop > 0 ? kept.scrollTop : null;

// The keys of the list in view, or null for a pack.
const listed = computed(() => (pack.value === FAVOURITES ? favouritesShown.value : pack.value === RECENT ? props.account.recent : null));

const found = computed(() => {
  const filters = { kind: kind.value, size: size.value, mostUsedFirst: mostUsedFirst.value };
  if (listed.value) {
    // A key of a piece the catalogue no longer has shows nowhere.
    const pieces = listed.value.map((key) => findPiece(props.catalogue, key)).filter((piece) => !piece.unknown);
    return search(pieces, "", query.value, filters);
  }

  const pieces = search(props.catalogue.pieces, pack.value, query.value, filters);
  return pack.value === KITS_PACK && kit.value ? pieces.filter((piece) => piece.c === KIT_FOLDER + kit.value) : pieces;
});

const rowCount = computed(() => Math.ceil(found.value.length / columns.value));

const shown = computed(() => {
  const { from, to } = rowsInView({ scrollTop: scrollTop.value, rowPx: rowPx.value, viewRows: viewRows.value, rowCount: rowCount.value, spare: SPARE_ROWS });
  return { from, pieces: found.value.slice(from * columns.value, to * columns.value) };
});

const slots = computed(() => props.bar.map((key) => (key ? findPiece(props.catalogue, key) : null)));

const total = computed(() => props.catalogue.pieces.length);

// The saved groups the search finds, while they show.
const groupsFound = computed(() => searchGroups(props.groups.groups, query.value));
const groupsShown = computed(() => pack.value === GROUPS && props.groups.ready);

// The sections of the island tab, in the order they are listed: its owner's settings, or away from home the island
// itself, alone and so with no list. What each one's entry says of it now: the place it stands at, the weather by its
// short name, how many things of the game's own are removed there, how many
// backups are saved and who may come; and on the tabs, who is on the island one visits and how many islands are
// listed. Nothing of what the game has not sent. A section kept from elsewhere shows as the first one here.
const OWN_SECTIONS = ["location", "weather", "ground", "surroundings", "backups", "access"];
const SECTION_NAMES = {
  location: TEXTS.locations.title,
  weather: TEXTS.islandSettings.weather,
  ground: TEXTS.islandSettings.ground,
  surroundings: TEXTS.surroundings.title,
  backups: TEXTS.backups.title,
  access: TEXTS.access.title,
};
const islandSections = computed(() => (away.value ? ["here"] : OWN_SECTIONS));
const sectionShown = computed(() => (islandSections.value.includes(props.section) ? props.section : islandSections.value[0]));
const visitShown = computed(() => tabShown.value === "visit");
// What shows beside the left column, and what the footer says of it.
const partShown = computed(() => (visitShown.value ? "visit" : sectionShown.value));
// Every place shows in the Location section (LocationPicker.vue): the words typed are a search among them, and start
// empty there and after. They are emptied while they are the places', so their going is no search for pieces.
const placesShown = ref(false);
function showPlaces(shown) {
  placesShown.value = true;
  query.value = "";
  placesShown.value = shown;
}
// The left column lists the packs, or the island's sections where there is more than one.
const columnShown = computed(() => tabShown.value === "pieces" || (tabShown.value === "island" && islandSections.value.length > 1));
const weatherNow = computed(() => TEXTS.islandSettings.weathers.find((each) => each.key === props.weather) ?? TEXTS.islandSettings.weathers[0]);
const sectionStates = computed(() => ({
  location: shortName(props.location),
  weather: weatherNow.value.short,
  ground: TEXTS.islandSettings.grounds[props.ground] ?? TEXTS.islandSettings.grounds[""],
  surroundings: props.cleared > 0 ? TEXTS.surroundings.state(props.cleared) : TEXTS.surroundings.none,
  backups: props.backups.ready ? TEXTS.backups.count(props.backups.slots.filter((slot) => slot.saved).length, SLOTS) : "",
  access: props.access.ready ? (TEXTS.access.modes[props.access.access]?.name ?? "") : "",
  here: props.access.peopleReady ? String(props.access.people.length) : "",
  visit: props.visits.ready ? TEXTS.visits.count(props.visits.islands.length) : "",
}));
const hereState = computed(() => ({ role: props.role, owner: props.owner, mayBuild: props.mayBuild }));

function measure() {
  const element = scroller.value;
  if (!element || element.clientWidth === 0) return;
  const style = getComputedStyle(element);
  const rem = parseFloat(getComputedStyle(document.documentElement).fontSize) || 16;
  const tilePx = parseFloat(style.getPropertyValue("--tile-pitch")) * rem;
  const rowPitchPx = parseFloat(style.getPropertyValue("--row-pitch")) * rem;
  if (!(tilePx > 0) || !(rowPitchPx > 0)) return;
  // The tiles stand inside the scroller's padding.
  const width = element.clientWidth - parseFloat(style.paddingLeft) - parseFloat(style.paddingRight);
  columns.value = columnsThatFit(width, tilePx);
  rowPx.value = rowPitchPx;
  viewRows.value = Math.ceil(element.clientHeight / rowPitchPx);
  onScroll();
  if (scrollBack === null) return;

  // Once the grid has its rows at the columns just measured: before that it may be too short to scroll that far.
  const top = scrollBack;
  scrollBack = null;
  nextTick(() => {
    if (!scroller.value) return;
    scroller.value.scrollTop = top;
    onScroll();
  });
}

function onScroll() {
  scrollTop.value = scroller.value.scrollTop;
}

function showPack(id) {
  pack.value = id;
  full.value = false;
  if (id === FAVOURITES) favouritesShown.value = [...props.account.favourites];
}

function toggleStar(piece) {
  const on = !starred.value.has(piece.k);
  full.value = on && props.account.favourites.length >= MOST_FAVOURITES;
  if (full.value) return;
  popped.value = on ? piece.k : "";
  emit("favourite", piece.k, on);
}

// Words typed are a search for pieces, or with the islands to visit shown, for an island by its owner's name, or with
// every place shown, for a place. One who has no Pieces tab has no pieces to search: their words go to the islands.
// Heard as they change, so words emptied for the places are not taken for the pieces' a moment later.
watch(
  query,
  () => {
    if (visitShown.value || placesShown.value) return;
    emit("update:tab", piecesOffered.value ? "pieces" : "visit");
  },
  { flush: "sync" },
);

// The groups count as unread again after a load or a reconnect, until the game has them anew.
watch(
  () => props.groups.ready,
  (ready) => {
    if (!ready && pack.value === GROUPS) showPack("");
  },
);

// A new search starts at its top, and says nothing of a piece that may no longer be in it.
watch([pack, query, kind, size, mostUsedFirst, kit], () => {
  scrollBack = null;
  scrollTop.value = 0;
  hovered.value = null;
  if (scroller.value) scroller.value.scrollTop = 0;
});

function focusSearch() {
  searchBox.value?.focus();
}

// The bar shows with the pieces alone: on the island's tabs it would only take room.
const barShown = computed(() => piecesOffered.value && !islandShown.value);

// The slot of the bar the mouse is over, null for none: Delete empties it, as it takes a piece off the island. Over a
// slot the key is not the search box's. A bar that goes from under the mouse says no mouseleave.
const slotUnder = ref(null);
watch(barShown, (shown) => {
  if (!shown) slotUnder.value = null;
});

function onDelete(event) {
  if (event.key !== "Delete" || slotUnder.value === null) return;
  event.preventDefault();
  if (props.bar[slotUnder.value]) sound(SOUNDS.chipOff);
  emit("clear-slot", slotUnder.value);
}

// A press on a button would take the keyboard from the search box: the box keeps it, and the button is still clicked.
function keepSearchFocused(event) {
  if (event.target.closest("button, [role='button']")) event.preventDefault();
}

let observer = null;

onMounted(async () => {
  // The game takes the keyboard from the page at a level load and gives it back without a caret.
  window.addEventListener("focus", focusSearch);
  window.addEventListener("keydown", onDelete);
  await nextTick();
  measure();
  if (typeof ResizeObserver !== "undefined" && scroller.value) {
    observer = new ResizeObserver(measure);
    observer.observe(scroller.value);
  }

  focusSearch();
  // Words kept from the last time are picked whole: typing starts a new search, and leaving them be keeps the old.
  if (query.value) searchBox.value?.select();
});

onBeforeUnmount(() => {
  emit("keep", {
    pack: pack.value,
    // Words typed for the islands to visit, or on the island's tab, are not the pieces': the ones kept before stay.
    query: tabShown.value === "pieces" ? query.value : (kept.query ?? ""),
    kind: kind.value,
    size: size.value,
    mostUsedFirst: mostUsedFirst.value,
    kit: kit.value,
    scrollTop: scrollBack ?? scrollTop.value,
  });
  window.removeEventListener("focus", focusSearch);
  window.removeEventListener("keydown", onDelete);
  observer?.disconnect();
});
</script>

<template>
  <div class="catalogue" data-test="catalogue" @contextmenu.prevent @mousedown="keepSearchFocused">
    <header class="catalogue-head">
      <nav class="tabs">
        <button v-if="piecesOffered" type="button" class="tab" :class="{ picked: tabShown === 'pieces' }" :data-sound="SOUNDS.tab" data-test="tab-catalogue" @click="emit('update:tab', 'pieces')">
          {{ TEXTS.tabs.pieces }}
        </button>
        <button type="button" class="tab" :class="{ picked: tabShown === 'island' }" :data-sound="SOUNDS.tab" data-test="tab-islands" @click="emit('update:tab', 'island')">
          {{ away ? TEXTS.tabs.here : TEXTS.tabs.island }}
          <span v-if="away && sectionStates.here" class="tab-count" data-test="island-here">{{ sectionStates.here }}</span>
        </button>
        <button type="button" class="tab" :class="{ picked: visitShown }" :data-sound="SOUNDS.tab" data-test="tab-visit" @click="emit('update:tab', 'visit')">
          {{ TEXTS.tabs.visit }}
          <span v-if="sectionStates.visit" class="tab-count" data-test="island-visit">{{ sectionStates.visit }}</span>
        </button>
      </nav>
      <input
        ref="searchBox"
        v-model="query"
        class="search"
        type="text"
        spellcheck="false"
        autocomplete="off"
        :placeholder="placesShown ? TEXTS.locations.all.search : visitShown || !piecesOffered ? TEXTS.visits.searchPlaceholder : TEXTS.searchPlaceholder"
        data-test="search"
      >
      <span v-show="!islandShown" class="found" data-test="found">{{ groupsShown ? TEXTS.groups.count(groupsFound.length) : TEXTS.pieces(found.length) }}</span>
      <button v-if="away" type="button" class="go-home" data-sound="" data-test="go-home" @click="emit('visit', 'home', '')">
        <svg class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
          <path d="M4 11.5 12 4.5l8 7" />
          <path d="M6.5 9.5V19.5h11V9.5" />
          <path d="M10.5 19.5v-5h3v5" />
        </svg>
        {{ TEXTS.visits.home }}
      </button>
      <button v-if="!away" class="help" type="button" :title="TEXTS.guides.again" :aria-label="TEXTS.guides.again" data-test="catalogue-guide" @click="emit('guide')">?</button>
      <button class="close" type="button" data-sound="" @click="emit('close')">{{ TEXTS.close }} <KeyGlyph name="Tab" /></button>
    </header>

    <div class="catalogue-body">
      <nav v-if="columnShown" class="packs">
        <template v-if="islandShown">
          <p class="packs-label first" data-test="island-label">{{ TEXTS.islandSettings.nav }}</p>
          <button
            v-for="each in islandSections"
            :key="each"
            type="button"
            class="pack yours"
            :class="{ picked: sectionShown === each }"
            :data-section="each"
            :data-sound="SOUNDS.section"
            data-test="island-section"
            @click="emit('update:section', each)"
          >
            <span class="yours-name">
              <WeatherIcon v-if="each === 'weather'" :weather="weather" />
              <AccessIcon v-else-if="each === 'access'" :access="access.access" />
              <svg v-else-if="each === 'location'" class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M12 21s-6.5-6.2-6.5-11a6.5 6.5 0 0 1 13 0c0 4.8-6.5 11-6.5 11z" />
                <circle cx="12" cy="10" r="2.25" />
              </svg>
              <svg v-else-if="each === 'ground'" class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M3 18h18M5 21h14M7 18l1-5 1 5M11.5 18l1-7 1 7M16 18l1-4 1 4" />
              </svg>
              <svg v-else-if="each === 'surroundings'" class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M2.5 19.5h19M5 19.5l2.5-8 4.5-3.5 5 2 2.5 9.5M12 8l1.5 6 3.5-3.5M7.5 11.5l6 2.5-2 5.5" />
              </svg>
              <svg v-else class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M12 3.5 3.5 7.5l8.5 4 8.5-4z" />
                <path d="M3.5 12l8.5 4 8.5-4" />
                <path d="M3.5 16.5l8.5 4 8.5-4" />
              </svg>
              {{ SECTION_NAMES[each] }}
            </span>
            <span class="pack-count" :data-test="`island-${each}`">{{ sectionStates[each] }}</span>
          </button>
        </template>
        <template v-else>
          <p v-if="account.ready || groups.ready" class="packs-label first">{{ TEXTS.yours }}</p>
          <template v-if="account.ready">
            <button type="button" class="pack yours" :class="{ picked: pack === FAVOURITES }" :data-sound="SOUNDS.section" data-test="favourites" @click="showPack(FAVOURITES)">
              <span class="yours-name"><StarIcon />{{ TEXTS.favourites }}</span>
              <span class="pack-count">{{ account.favourites.length }}</span>
            </button>
            <button type="button" class="pack yours" :class="{ picked: pack === RECENT }" :data-sound="SOUNDS.section" data-test="recent" @click="showPack(RECENT)">
              <span class="yours-name">
                <svg class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
                  <path d="M3.5 12a8.5 8.5 0 1 0 2.5-6" />
                  <path d="M3 4v4h4" />
                  <path d="M12 7.5V12l3 2" />
                </svg>
                {{ TEXTS.recent }}
              </span>
              <span class="pack-count">{{ account.recent.length }}</span>
            </button>
          </template>
          <button v-if="groups.ready" type="button" class="pack yours" :class="{ picked: pack === GROUPS }" :data-sound="SOUNDS.section" data-test="groups" @click="showPack(GROUPS)">
            <span class="yours-name">
              <svg class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
                <path d="M4 20h16" />
                <path d="M6 20v-6h5v6" />
                <path d="M13 20V9h5v11" />
                <path d="M7.5 10.5 10 4l3 4" />
              </svg>
              {{ TEXTS.groups.title }}
            </span>
            <span class="pack-count">{{ groups.groups.length }}</span>
          </button>
          <p class="packs-label" :class="{ first: !account.ready && !groups.ready }">{{ TEXTS.islandSettings.packs }}</p>
          <div class="pack-list">
            <button type="button" class="pack" :class="{ picked: pack === '' }" :data-sound="SOUNDS.section" data-test="pack" @click="showPack('')">
              <span class="yours-name"><PackIcon pack="all" />{{ TEXTS.everyPack }}</span><span class="pack-count">{{ total.toLocaleString("en") }}</span>
            </button>
            <button
              v-for="each in catalogue.packs"
              :key="each.id"
              type="button"
              class="pack"
              :class="{ picked: pack === each.id }"
              :data-sound="SOUNDS.section"
              data-test="pack"
              @click="showPack(each.id)"
            >
              <span class="yours-name"><PackIcon :pack="each.id" />{{ each.name }}</span><span class="pack-count">{{ each.count.toLocaleString("en") }}</span>
            </button>
          </div>
        </template>
      </nav>

      <IslandSettings
        v-if="islandShown"
        :section="partShown"
        :weather="weather"
        :ground="ground"
        :location="location"
        :pieces="pieces"
        :cleared="cleared"
        :most-cleared="mostCleared"
        :picture-site="catalogue.thumbBase"
        :backups="backups"
        :access="access"
        :visits="visits"
        :hud="hereState"
        :query="query"
        @weather="(each) => emit('weather', each)"
        @ground="(each) => emit('ground', each)"
        @location="(each) => emit('location', each)"
        @surroundings="(action) => emit('surroundings', action)"
        @backup="(action, slot, note) => emit('backup', action, slot, note)"
        @access="(action, value) => emit('access', action, value)"
        @visit="(action, value) => emit('visit', action, value)"
        @places="showPlaces"
      />
      <SavedGroups
        v-if="!islandShown && groupsShown"
        :groups="groups.groups"
        :query="query"
        :catalogue="catalogue"
        @take="(id) => emit('group', 'take', id, '')"
        @rename="(id, name) => emit('group', 'rename', id, name)"
        @delete="(id) => emit('group', 'delete', id, '')"
      />
      <div v-show="!islandShown && !groupsShown" class="pieces">
        <div class="filters" data-test="filters">
          <div class="chips">
            <button type="button" class="chip-button" :class="{ picked: kind === '' }" :data-sound="SOUNDS.chipOff" data-test="kind" @click="kind = ''">{{ TEXTS.anyKind }}</button>
            <button v-for="each in KINDS" :key="each" type="button" class="chip-button" :class="{ picked: kind === each }" :data-sound="SOUNDS.chipOn" data-test="kind" @click="kind = each">
              {{ TEXTS.kinds[each] }}
            </button>
          </div>
          <div class="chips">
            <button type="button" class="chip-button" :class="{ picked: size === '' }" :data-sound="SOUNDS.chipOff" data-test="size" @click="size = ''">{{ TEXTS.anySize }}</button>
            <button v-for="each in SIZES" :key="each.id" type="button" class="chip-button" :class="{ picked: size === each.id }" :data-sound="SOUNDS.chipOn" data-test="size" @click="size = each.id">
              {{ TEXTS.sizes[each.id] }}
            </button>
          </div>
          <button type="button" class="chip-button" :class="{ picked: mostUsedFirst }" :data-sound="mostUsedFirst ? SOUNDS.chipOff : SOUNDS.chipOn" data-test="most-used" @click="mostUsedFirst = !mostUsedFirst">
            {{ TEXTS.mostUsedFirst }}
          </button>
          <div v-if="pack === KITS_PACK" class="chips wide" data-test="kits">
            <button type="button" class="chip-button" :class="{ picked: kit === '' }" :data-sound="SOUNDS.chipOff" data-test="kit" @click="kit = ''">{{ TEXTS.everyKit }}</button>
            <button v-for="each in kits" :key="each" type="button" class="chip-button" :class="{ picked: kit === each }" :data-sound="SOUNDS.chipOn" data-test="kit" @click="kit = each">
              {{ each }}
            </button>
          </div>
        </div>

        <p v-if="full" class="full-line" data-test="favourites-full">{{ TEXTS.favouritesFull(MOST_FAVOURITES) }}</p>

        <div ref="scroller" class="grid-scroller" @scroll.passive="onScroll" @mouseleave="hovered = null">
          <div v-if="found.length === 0 && total > 0" class="nothing" data-test="nothing">
            <template v-if="pack === FAVOURITES && favouritesShown.length === 0">
              <EmptyIcon kind="favourites" />
              <p>{{ TEXTS.favouritesEmpty }}</p>
            </template>
            <p v-else-if="pack === RECENT && account.recent.length === 0">{{ TEXTS.recentEmpty }}</p>
            <template v-else-if="listed">
              <p>{{ TEXTS.listNothing }}</p>
              <button type="button" class="search-all" data-test="search-all" @click="showPack('')">{{ TEXTS.searchAll(total) }}</button>
            </template>
            <p v-else>{{ TEXTS.nothingFound }}</p>
          </div>
          <div class="grid-space" :style="{ '--rows': rowCount }">
            <div class="grid" :style="{ '--columns': columns, '--from': shown.from }">
              <button
                v-for="piece in shown.pieces"
                :key="piece.k"
                type="button"
                class="tile"
                :class="{ unstarred: pack === FAVOURITES && !starred.has(piece.k) }"
                data-sound=""
                data-test="tile"
                @click="emit('pick', piece.k, $event.shiftKey)"
                @mouseenter="hovered = piece"
              >
                <PieceThumb :piece="piece" :thumb-base="catalogue.thumbBase" />
                <span class="tile-name">{{ piece.name }}</span>
                <span
                  v-if="account.ready"
                  class="star"
                  :class="{ on: starred.has(piece.k), pop: popped === piece.k }"
                  role="button"
                  :title="starred.has(piece.k) ? TEXTS.unstar : TEXTS.star"
                  :data-sound="starred.has(piece.k) ? SOUNDS.starOff : SOUNDS.starOn"
                  data-hover=""
                  data-test="star"
                  @click.stop="toggleStar(piece)"
                  @animationend="popped = ''"
                >
                  <StarIcon />
                </span>
              </button>
            </div>
          </div>
        </div>
      </div>

      <p v-if="toast" class="toast catalogue-toast" data-test="catalogue-toast">{{ toast }}</p>
    </div>

    <footer class="catalogue-foot">
      <div class="detail" data-test="detail">
        <span v-if="islandShown" class="detail-text">{{ TEXTS.islandSettings.footers[partShown] }}</span>
        <template v-else-if="hovered">
          <strong>{{ hovered.name }}</strong>
          <span class="detail-size">{{ formatSize(hovered.s) }}</span>
          <span class="detail-text">{{ hovered.d }}</span>
        </template>
        <KeyHints v-else class="plain" :groups="groupsShown ? TEXTS.groupCatalogueHints : TEXTS.catalogueHints" />
      </div>

      <div v-if="barShown" class="bar in-catalogue">
        <button
          v-for="(piece, index) in slots"
          :key="index"
          type="button"
          class="slot"
          :class="{ picked: index === pickedSlot }"
          data-sound=""
          data-test="slot"
          @click="emit('select-slot', index)"
          @mouseenter="slotUnder = index"
          @mouseleave="slotUnder = null"
        >
          <PieceThumb :piece="piece" :thumb-base="catalogue.thumbBase" />
          <span class="slot-key">{{ index + 1 }}</span>
        </button>
      </div>
    </footer>
  </div>
</template>
