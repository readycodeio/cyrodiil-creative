<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from "vue";
import AccessIcon from "./AccessIcon.vue";
import { NO_ACCESS } from "./access.js";
import favouritesPicture from "./assets/favourites-empty.webp";
import { SLOTS } from "./backups.js";
import KeyGlyph from "./KeyGlyph.vue";
import IslandSettings from "./IslandSettings.vue";
import WeatherIcon from "./WeatherIcon.vue";
import KeyHints from "./KeyHints.vue";
import PieceThumb from "./PieceThumb.vue";
import SavedGroups from "./SavedGroups.vue";
import StarIcon from "./StarIcon.vue";
import { columnsThatFit, rowsInView } from "./grid.js";
import { searchGroups } from "./groups.js";
import { KINDS, MOST_FAVOURITES, SIZES, findPiece, formatSize, search } from "./pieces.js";
import { TEXTS } from "./texts.js";
import { NO_VISITS, islandName } from "./visits.js";

// The catalogue, in two tabs. Catalogue: every piece the builder may stand, by style pack and by words, and over the
// packs the account's own lists, its Favourites, the pieces it placed last and its saved groups (SavedGroups.vue). Only
// the tiles in view are in the page, since there are thousands. A click takes a piece into the picked slot of the bar
// and into the hand, or a group into the hand; a click on a tile's star keeps it in Favourites, or takes it out.
// Islands: for the island's owner its own settings, its weather, its backups and who may come; away from home the
// island one is on, and Back to your island at the top; for everyone the islands to visit. Each is a section listed in
// the left column as a pack is, with how it stands, and shown beside it one at a time (IslandSettings.vue). One who may
// not build where they are has the Islands tab alone. On one's own island a "?" in the header shows the welcome again.
const props = defineProps({
  catalogue: { type: Object, required: true },
  bar: { type: Array, required: true },
  pickedSlot: { type: Number, required: true },
  mayBuild: { type: Boolean, default: false },
  // What the player is on the island ("owner", "guest" or "coBuilder") and its owner's nickname.
  role: { type: String, default: "owner" },
  owner: { type: String, default: "" },
  weather: { type: String, default: "" },
  // The account's piece lists by key, the newest and the last first, and whether the server has sent them yet.
  account: { type: Object, default: () => ({ ready: false, favourites: [], recent: [] }) },
  // "catalogue" or "islands", kept by the page while the catalogue is closed.
  tab: { type: String, default: "catalogue" },
  // The Islands tab's section, kept by the page as the tab is: one this island does not have shows as its first.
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
});

// group: what the builder did with a saved group, "take", "rename" or "delete", its id, and a new name. access: what the
// owner did on the access card, an action and its value (IslandAccess.vue). visit: "ask" for the islands to visit,
// "visit" one by its owner's account, or "home". guide: the "?" was clicked.
const emit = defineEmits(["pick", "select-slot", "clear-slot", "close", "weather", "favourite", "backup", "group", "access", "visit", "guide", "update:tab", "update:section"]);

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

const pack = ref("");
const query = ref("");
const islandShown = computed(() => props.tab === "islands" || !props.mayBuild);
const away = computed(() => props.role !== "owner");
// What the chips narrow the pieces to, "" for any, and whether the pieces the game places most come first.
const kind = ref("");
const size = ref("");
const mostUsedFirst = ref(false);
// The house kit whose parts show, in the pack of the kits: "" for every kit. A part is made for its own kit's house.
const kit = ref("");
const KITS_PACK = "kits";
const KIT_FOLDER = "kits/";

const starred = computed(() => new Set(props.account.favourites));
// The favourites as their view opened: one taken away there stays, dimmed, until another pack is opened, so a slip is
// undone by a click on the same spot.
const favouritesShown = ref([]);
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

// The sections of the island one is on in the Islands tab, in the order they are listed: its owner's settings, or away
// from home the island itself. Then, for everyone, the islands to visit. What each one's entry says of it now: the
// weather by its short name, how many backups are saved, who may come, who is on the island and how many islands are
// listed, nothing of what the game has not sent. A section kept from elsewhere shows as the first one here.
const OWN_SECTIONS = ["weather", "backups", "access"];
const SECTION_NAMES = {
  weather: TEXTS.islandSettings.weather,
  backups: TEXTS.backups.title,
  access: TEXTS.access.title,
  here: TEXTS.here.people,
  visit: TEXTS.visits.title,
};
const islandSections = computed(() => (away.value ? ["here"] : OWN_SECTIONS));
const sectionShown = computed(() => ([...islandSections.value, "visit"].includes(props.section) ? props.section : islandSections.value[0]));
const visitShown = computed(() => islandShown.value && sectionShown.value === "visit");
const weatherNow = computed(() => TEXTS.islandSettings.weathers.find((each) => each.key === props.weather) ?? TEXTS.islandSettings.weathers[0]);
const sectionStates = computed(() => ({
  weather: weatherNow.value.short,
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

// Words typed are a search for pieces, or with the islands to visit shown, for an island by its owner's name. One who
// may not build has no pieces to search: their words go to the islands.
watch(query, () => {
  if (visitShown.value) return;
  if (props.mayBuild) emit("update:tab", "catalogue");
  else emit("update:section", "visit");
});

// The groups count as unread again after a load or a reconnect, until the game has them anew.
watch(
  () => props.groups.ready,
  (ready) => {
    if (!ready && pack.value === GROUPS) showPack("");
  },
);

// A new search starts at its top, and says nothing of a piece that may no longer be in it.
watch([pack, query, kind, size, mostUsedFirst, kit], () => {
  scrollTop.value = 0;
  hovered.value = null;
  if (scroller.value) scroller.value.scrollTop = 0;
});

function focusSearch() {
  searchBox.value?.focus();
}

// A press on a button would take the keyboard from the search box: the box keeps it, and the button is still clicked.
function keepSearchFocused(event) {
  if (event.target.closest("button, [role='button']")) event.preventDefault();
}

let observer = null;

onMounted(async () => {
  // The game takes the keyboard from the page at a level load and gives it back without a caret.
  window.addEventListener("focus", focusSearch);
  await nextTick();
  measure();
  if (typeof ResizeObserver !== "undefined" && scroller.value) {
    observer = new ResizeObserver(measure);
    observer.observe(scroller.value);
  }

  focusSearch();
});

onBeforeUnmount(() => {
  window.removeEventListener("focus", focusSearch);
  observer?.disconnect();
});
</script>

<template>
  <div class="catalogue" :class="{ 'island-view': islandShown }" data-test="catalogue" @contextmenu.prevent @mousedown="keepSearchFocused">
    <header class="catalogue-head">
      <nav class="tabs">
        <button v-if="mayBuild" type="button" class="tab" :class="{ picked: !islandShown }" data-test="tab-catalogue" @click="emit('update:tab', 'catalogue')">
          {{ TEXTS.tabs.catalogue }}
        </button>
        <button type="button" class="tab" :class="{ picked: islandShown }" data-test="tab-islands" @click="emit('update:tab', 'islands')">
          {{ TEXTS.tabs.islands }}
        </button>
      </nav>
      <input
        ref="searchBox"
        v-model="query"
        class="search"
        type="text"
        spellcheck="false"
        autocomplete="off"
        :placeholder="visitShown || !mayBuild ? TEXTS.visits.searchPlaceholder : TEXTS.searchPlaceholder"
        data-test="search"
      >
      <span v-show="!islandShown" class="found" data-test="found">{{ groupsShown ? TEXTS.groups.count(groupsFound.length) : TEXTS.pieces(found.length) }}</span>
      <button v-if="!away" class="help" type="button" :title="TEXTS.guides.again" :aria-label="TEXTS.guides.again" data-test="catalogue-guide" @click="emit('guide')">?</button>
      <button class="close" type="button" @click="emit('close')">{{ TEXTS.close }} <KeyGlyph name="Tab" /></button>
    </header>

    <div class="catalogue-body">
      <nav class="packs">
        <template v-if="islandShown">
          <button v-if="away" type="button" class="go-home" data-test="go-home" @click="emit('visit', 'home', '')">
            <svg class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
              <path d="M4 11.5 12 4.5l8 7" />
              <path d="M6.5 9.5V19.5h11V9.5" />
              <path d="M10.5 19.5v-5h3v5" />
            </svg>
            {{ TEXTS.visits.home }}
          </button>
          <p class="packs-label" :class="{ first: !away }" data-test="island-label">{{ away ? islandName(owner) : TEXTS.islandSettings.nav }}</p>
          <template v-for="(group, at) in [islandSections, ['visit']]" :key="at">
            <p v-if="at === 1" class="packs-label">{{ TEXTS.visits.nav }}</p>
            <button
              v-for="each in group"
              :key="each"
              type="button"
              class="pack yours"
              :class="{ picked: sectionShown === each }"
              :data-section="each"
              data-test="island-section"
              @click="emit('update:section', each)"
            >
              <span class="yours-name">
                <WeatherIcon v-if="each === 'weather'" :weather="weather" />
                <AccessIcon v-else-if="each === 'access'" :access="access.access" />
                <svg v-else-if="each === 'backups'" class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
                  <path d="M12 3.5 3.5 7.5l8.5 4 8.5-4z" />
                  <path d="M3.5 12l8.5 4 8.5-4" />
                  <path d="M3.5 16.5l8.5 4 8.5-4" />
                </svg>
                <svg v-else-if="each === 'here'" class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
                  <circle cx="9" cy="8" r="3" />
                  <path d="M3.5 19.5c.6-3.4 2.8-5.5 5.5-5.5s4.9 2.1 5.5 5.5" />
                  <path d="M15.5 5.5a3 3 0 0 1 0 5.5M17.5 14.5c1.6.8 2.6 2.6 3 5" />
                </svg>
                <svg v-else class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
                  <path d="M2.5 17.5c1.5 1 3 1 4.5 0s3-1 4.5 0 3 1 4.5 0 3-1 4.5 0" />
                  <path d="M5 14.5h6l-1-3H6z" />
                  <path d="M13.5 13.5h6l-1.2-3.5h-3.6z" />
                  <path d="M8 11.5V8M16.5 10V6.5" />
                </svg>
                {{ SECTION_NAMES[each] }}
              </span>
              <span class="pack-count" :data-test="`island-${each}`">{{ sectionStates[each] }}</span>
            </button>
          </template>
        </template>
        <template v-else>
          <p v-if="account.ready || groups.ready" class="packs-label first">{{ TEXTS.yours }}</p>
          <template v-if="account.ready">
            <button type="button" class="pack yours" :class="{ picked: pack === FAVOURITES }" data-test="favourites" @click="showPack(FAVOURITES)">
              <span class="yours-name"><StarIcon />{{ TEXTS.favourites }}</span>
              <span class="pack-count">{{ account.favourites.length }}</span>
            </button>
            <button type="button" class="pack yours" :class="{ picked: pack === RECENT }" data-test="recent" @click="showPack(RECENT)">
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
          <button v-if="groups.ready" type="button" class="pack yours" :class="{ picked: pack === GROUPS }" data-test="groups" @click="showPack(GROUPS)">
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
            <button type="button" class="pack" :class="{ picked: pack === '' }" data-test="pack" @click="showPack('')">
              <span>{{ TEXTS.everyPack }}</span><span class="pack-count">{{ total.toLocaleString("en") }}</span>
            </button>
            <button
              v-for="each in catalogue.packs"
              :key="each.id"
              type="button"
              class="pack"
              :class="{ picked: pack === each.id }"
              data-test="pack"
              @click="showPack(each.id)"
            >
              <span>{{ each.name }}</span><span class="pack-count">{{ each.count.toLocaleString("en") }}</span>
            </button>
          </div>
        </template>
      </nav>

      <IslandSettings
        v-if="islandShown"
        :section="sectionShown"
        :weather="weather"
        :picture-site="catalogue.thumbBase"
        :backups="backups"
        :access="access"
        :visits="visits"
        :hud="hereState"
        :query="query"
        @weather="(each) => emit('weather', each)"
        @backup="(action, slot, note) => emit('backup', action, slot, note)"
        @access="(action, value) => emit('access', action, value)"
        @visit="(action, value) => emit('visit', action, value)"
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
            <button type="button" class="chip-button" :class="{ picked: kind === '' }" data-test="kind" @click="kind = ''">{{ TEXTS.anyKind }}</button>
            <button v-for="each in KINDS" :key="each" type="button" class="chip-button" :class="{ picked: kind === each }" data-test="kind" @click="kind = each">
              {{ TEXTS.kinds[each] }}
            </button>
          </div>
          <div class="chips">
            <button type="button" class="chip-button" :class="{ picked: size === '' }" data-test="size" @click="size = ''">{{ TEXTS.anySize }}</button>
            <button v-for="each in SIZES" :key="each.id" type="button" class="chip-button" :class="{ picked: size === each.id }" data-test="size" @click="size = each.id">
              {{ TEXTS.sizes[each.id] }}
            </button>
          </div>
          <button type="button" class="chip-button" :class="{ picked: mostUsedFirst }" data-test="most-used" @click="mostUsedFirst = !mostUsedFirst">
            {{ TEXTS.mostUsedFirst }}
          </button>
          <div v-if="pack === KITS_PACK" class="chips wide" data-test="kits">
            <button type="button" class="chip-button" :class="{ picked: kit === '' }" data-test="kit" @click="kit = ''">{{ TEXTS.everyKit }}</button>
            <button v-for="each in kits" :key="each" type="button" class="chip-button" :class="{ picked: kit === each }" data-test="kit" @click="kit = each">
              {{ each }}
            </button>
          </div>
        </div>

        <p v-if="full" class="full-line" data-test="favourites-full">{{ TEXTS.favouritesFull(MOST_FAVOURITES) }}</p>

        <div ref="scroller" class="grid-scroller" @scroll.passive="onScroll" @mouseleave="hovered = null">
          <div v-if="found.length === 0 && total > 0" class="nothing" data-test="nothing">
            <template v-if="pack === FAVOURITES && favouritesShown.length === 0">
              <img class="empty-picture" :src="favouritesPicture" alt="">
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
        <span v-if="islandShown" class="detail-text">{{ TEXTS.islandSettings.footers[sectionShown] }}</span>
        <template v-else-if="hovered">
          <strong>{{ hovered.name }}</strong>
          <span class="detail-size">{{ formatSize(hovered.s) }}</span>
          <span class="detail-text">{{ hovered.d }}</span>
        </template>
        <KeyHints v-else class="plain" :groups="groupsShown ? TEXTS.groupCatalogueHints : TEXTS.catalogueHints" />
      </div>

      <div v-if="mayBuild" class="bar in-catalogue">
        <button
          v-for="(piece, index) in slots"
          :key="index"
          type="button"
          class="slot"
          :class="{ picked: index === pickedSlot }"
          data-test="slot"
          @click="emit('select-slot', index)"
          @contextmenu.prevent="emit('clear-slot', index)"
        >
          <PieceThumb :piece="piece" :thumb-base="catalogue.thumbBase" />
          <span class="slot-key">{{ index + 1 }}</span>
        </button>
      </div>
    </footer>
  </div>
</template>
