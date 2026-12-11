<script setup>
import { computed, inject, nextTick, onBeforeUnmount, onMounted, ref, watch } from "vue";
import EmptyIcon from "./EmptyIcon.vue";
import KeyGlyph from "./KeyGlyph.vue";
import KeyHints from "./KeyHints.vue";
import PackIcon from "./PackIcon.vue";
import PieceThumb from "./PieceThumb.vue";
import SavedGroups from "./SavedGroups.vue";
import StarIcon from "./StarIcon.vue";
import { columnsThatFit, rowsInView } from "./grid.js";
import { SOUNDS } from "./sounds.js";
import { searchGroups } from "./groups.js";
import { EFFECTS, EFFECT_KINDS, KINDS, MOST_FAVOURITES, SIZES, SORTS, countChips, findPiece, formatSize, search } from "./pieces.js";
import { TEXTS } from "./texts.js";

// The Pieces window, which Tab opens and closes while building: every piece the builder may stand, by set and by
// words, and over the sets the account's own lists, its Favourites, the pieces it placed last and its saved groups
// (SavedGroups.vue). The left column says where a piece is from (its set: a kind of ruin, a city, a class of home),
// the chips what it is (its kind) and how big, and no word stands in both: Everything and a chip shows every chair,
// a set and a chip a castle's doors. A chip says how many pieces it would show, and lies flat where it would show
// none. The order the pieces come in is a control of its own beside the chips.
// The effects (fire, fog, falling water, fireflies) are from no place and are no kind of piece: they stand in the left
// column in a place of their own, between the account's lists and the sets, and their word is on no chip. In that
// place the chips say what an effect shows and how big it looks, and a tile plays its effect while the mouse is on it.
// Only the tiles in view are in the page, since there are thousands. A tile says its piece's name, where it is from
// (the part of its set: a town, a region, a kit) and its size. A click takes a piece into the picked slot of the bar
// and into the hand, or a group into the hand; a click on a tile's star keeps it in Favourites, or takes it out.
// Delete with the mouse over a slot of the bar empties it.
// It holds the pieces alone. The island (its sections, the islands to visit, the way home) is a panel of its own
// beside the game (IslandPanel.vue, O), and a button in this window's header leads there. On one's own island a "?" in
// the header shows the welcome again.
// The window is made anew each time it opens. What it showed (the set, the words searched, the chips, the order and how
// far the grid was scrolled) is handed to the page as it closes (keep) and given back as it opens (kept), so Tab brings the
// builder back where they left.
const props = defineProps({
  catalogue: { type: Object, required: true },
  bar: { type: Array, required: true },
  pickedSlot: { type: Number, required: true },
  // The player is on another's island: the way to the island's panel says so, and there is no "?".
  away: { type: Boolean, default: false },
  // The account's piece lists by key, the newest and the last first, and whether the server has sent them yet.
  account: { type: Object, default: () => ({ ready: false, favourites: [], recent: [] }) },
  // The account's saved groups as the game says them (groups.js), and whether the server has sent them yet.
  groups: { type: Object, default: () => ({ ready: false, groups: [] }) },
  // The line for the builder the HUD shows (a refusal, a notice): the HUD is hidden under the catalogue, so it shows
  // here over the catalogue's content while it lasts.
  toast: { type: String, default: "" },
  // What the window showed as it last closed, null the first time: pack, query, kind, size, sort, kit and scrollTop.
  kept: { type: Object, default: null },
});

// group: what the builder did with a saved group, "take", "rename" or "delete", its id, and a new name. guide: the "?"
// was clicked. keep: what the window shows, as it closes. island: the way to the island's panel was taken.
const emit = defineEmits(["pick", "select-slot", "clear-slot", "close", "favourite", "group", "guide", "keep", "island"]);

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
const query = ref(kept.query ?? "");
// What the chips narrow the pieces to, "" for any, and the order the pieces come in (SORTS). The effects have kinds of
// their own: a kind kept from the other of the two would show nothing.
const kindsOf = (id) => (id === EFFECTS ? EFFECT_KINDS : KINDS);
const kind = ref(kindsOf(pack.value).includes(kept.kind) ? kept.kind : "");
const size = ref(kept.size ?? "");
const sort = ref(SORTS.includes(kept.sort) ? kept.sort : SORTS[0]);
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

// The pieces the chips narrow: a list's own, in its order, or the catalogue's, and in the set of the kits one kit's.
const within = computed(() => {
  // A key of a piece the catalogue no longer has shows nowhere.
  if (listed.value) return listed.value.map((key) => findPiece(props.catalogue, key)).filter((piece) => !piece.unknown);
  return pack.value === KITS_PACK && kit.value ? props.catalogue.pieces.filter((piece) => piece.c === KIT_FOLDER + kit.value) : props.catalogue.pieces;
});

// The set the pieces are narrowed to, "" for every set and for a list.
const set = computed(() => (listed.value ? "" : pack.value));

// The effects alone show: their own chips stand over them.
const effectsShown = computed(() => pack.value === EFFECTS);

// The orders on offer, and the one in force. The game's own world places no effect, so the effects are never put in
// the order of what it places most: one who comes to them with that order sees them in the catalogue's.
const sorts = computed(() => (effectsShown.value ? SORTS.filter((each) => each !== "used") : SORTS));
const order = computed(() => (sorts.value.includes(sort.value) ? sort.value : SORTS[0]));

const found = computed(() => search(within.value, set.value, query.value, { kind: kind.value, size: size.value, sort: order.value }));

// How many pieces each chip would show, as the set, the words and the other chips stand.
const counts = computed(() => countChips(within.value, set.value, query.value, { kind: kind.value, size: size.value }));

// A chip that would show nothing lies flat and cannot be picked, but for the one that is picked, which is how to let
// go of it.
const kindChips = computed(() =>
  kindsOf(pack.value)
    .map((id) => ({ id, name: (effectsShown.value ? TEXTS.effectKinds : TEXTS.kinds)[id], count: counts.value.kinds[id] ?? 0 }))
    .map((chip) => ({ ...chip, none: chip.count === 0 && kind.value !== chip.id })),
);
// An effect has no measure: its sizes are said by what it would fill, a hand or a room.
const sizeChips = computed(() =>
  SIZES.map(({ id }) => ({ id, name: (effectsShown.value ? TEXTS.effectSizes : TEXTS.sizes)[id], none: !counts.value.sizes[id] && size.value !== id })),
);

// Under its name a tile says where its piece is from: in a view of many sets (Everything, a list) its part or else
// its set, and in a set the part alone, the set being picked beside it. A piece of no part has no such line there,
// and a set of no parts makes no room for one. Then the piece's size, where the catalogue knows it.
const parted = computed(() => new Set(props.catalogue.pieces.filter((piece) => piece.o).map((piece) => piece.p)));
const fromShown = computed(() => set.value === "" || parted.value.has(set.value));
const fromOf = (piece) => (set.value === "" ? piece.from : (piece.o ?? ""));
const setName = (piece) => [...props.catalogue.packs, props.catalogue.effects].find((each) => each?.id === piece.p)?.name ?? "";
// A piece that was measured says its size on its tile. An effect was not.
const measured = (piece) => piece.s.some((cm) => cm > 0);
// Under the mouse, in the window's foot: the set and the part, with a dot between them.
const fromLine = (piece) => TEXTS.differs.join([setName(piece), piece.o].filter(Boolean));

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
  if (kindsOf(id) !== kindsOf(pack.value)) kind.value = "";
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

// The groups count as unread again after a load or a reconnect, until the game has them anew.
watch(
  () => props.groups.ready,
  (ready) => {
    if (!ready && pack.value === GROUPS) showPack("");
  },
);

// A new search starts at its top, and says nothing of a piece that may no longer be in it.
watch([pack, query, kind, size, sort, kit], () => {
  scrollBack = null;
  scrollTop.value = 0;
  hovered.value = null;
  if (scroller.value) scroller.value.scrollTop = 0;
});

// The rows are higher where a tile says where its piece is from: measured anew once the page has them so.
watch(fromShown, () => nextTick(measure));

function focusSearch() {
  searchBox.value?.focus();
}

// The slot of the bar the mouse is over, null for none: Delete empties it, as it takes a piece off the island. Over a
// slot the key is not the search box's.
const slotUnder = ref(null);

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
    query: query.value,
    kind: kind.value,
    size: size.value,
    sort: sort.value,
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
      <h1 class="window-title" data-test="window-title">{{ TEXTS.tabs.pieces }}</h1>
      <input ref="searchBox" v-model="query" class="search" type="text" spellcheck="false" autocomplete="off" :placeholder="TEXTS.searchPlaceholder" data-test="search">
      <span class="found" data-test="found">{{ groupsShown ? TEXTS.groups.count(groupsFound.length) : effectsShown ? TEXTS.effectsFound(found.length) : TEXTS.pieces(found.length) }}</span>
      <button type="button" class="to-island" :data-sound="SOUNDS.tab" data-test="to-island" @click="emit('island')">
        <svg class="list-icon" viewBox="0 0 24 24" aria-hidden="true">
          <path d="M3.5 11.5 12 8l8.5 3.5L12 15z" />
          <path d="M3.5 11.5v1.5L12 16.5l8.5-3.5v-1.5" />
          <path d="M2.5 19.5c1.6-.9 3.1-.9 4.7 0s3.1.9 4.8 0 3.1-.9 4.8 0 3.1.9 4.7 0" />
        </svg>
        {{ away ? TEXTS.tabs.here : TEXTS.tabs.island }}
      </button>
      <button v-if="!away" class="help" type="button" :title="TEXTS.guides.again" :aria-label="TEXTS.guides.again" data-test="catalogue-guide" @click="emit('guide')">?</button>
      <button class="close" type="button" data-sound="" data-test="catalogue-close" @click="emit('close')">{{ TEXTS.close }} <KeyGlyph name="Tab" /></button>
    </header>

    <div class="catalogue-body">
      <nav class="packs">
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
        <template v-if="catalogue.effects">
          <p class="packs-label" :class="{ first: !account.ready && !groups.ready }">{{ TEXTS.atmosphere }}</p>
          <button type="button" class="pack" :class="{ picked: effectsShown }" :data-sound="SOUNDS.section" data-test="effects" @click="showPack(EFFECTS)">
            <span class="yours-name"><PackIcon :pack="EFFECTS" />{{ catalogue.effects.name }}</span><span class="pack-count">{{ catalogue.effects.count.toLocaleString("en") }}</span>
          </button>
        </template>
        <p class="packs-label" :class="{ first: !account.ready && !groups.ready && !catalogue.effects }">{{ TEXTS.sets }}</p>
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
      </nav>

      <SavedGroups
        v-if="groupsShown"
        :groups="groups.groups"
        :query="query"
        :catalogue="catalogue"
        @take="(id) => emit('group', 'take', id, '')"
        @rename="(id, name) => emit('group', 'rename', id, name)"
        @delete="(id) => emit('group', 'delete', id, '')"
      />
      <div v-show="!groupsShown" class="pieces">
        <div class="filters" data-test="filters">
          <div class="chips wide" data-test="kinds">
            <button type="button" class="chip-button" :class="{ picked: kind === '' }" :data-sound="SOUNDS.chipOff" data-test="kind" @click="kind = ''">
              {{ TEXTS.anyKind }}<span class="chip-count">{{ counts.anyKind.toLocaleString("en") }}</span>
            </button>
            <button
              v-for="each in kindChips"
              :key="each.id"
              type="button"
              class="chip-button"
              :class="{ picked: kind === each.id, none: each.none }"
              :disabled="each.none"
              :data-sound="SOUNDS.chipOn"
              :data-kind="each.id"
              data-test="kind"
              @click="kind = each.id"
            >
              {{ each.name }}<span class="chip-count">{{ each.count.toLocaleString("en") }}</span>
            </button>
          </div>
          <div class="chips">
            <button type="button" class="chip-button" :class="{ picked: size === '' }" :data-sound="SOUNDS.chipOff" data-test="size" @click="size = ''">{{ TEXTS.anySize }}</button>
            <button
              v-for="each in sizeChips"
              :key="each.id"
              type="button"
              class="chip-button"
              :class="{ picked: size === each.id, none: each.none }"
              :disabled="each.none"
              :data-sound="SOUNDS.chipOn"
              data-test="size"
              @click="size = each.id"
            >
              {{ each.name }}
            </button>
          </div>
          <div class="sort" data-test="sort">
            <span class="sort-label">{{ TEXTS.sort.label }}</span>
            <div class="sort-options" role="radiogroup" :aria-label="TEXTS.sort.label">
              <button
                v-for="each in sorts"
                :key="each"
                type="button"
                class="sort-option"
                :class="{ picked: order === each }"
                role="radio"
                :aria-checked="order === each"
                :data-sound="SOUNDS.chipOn"
                :data-sort="each"
                data-test="sort-option"
                @click="sort = each"
              >
                {{ effectsShown && each === SORTS[0] ? TEXTS.sort.byKind : TEXTS.sort.options[each] }}
              </button>
            </div>
          </div>
          <div v-if="pack === KITS_PACK" class="chips wide" data-test="kits">
            <button type="button" class="chip-button" :class="{ picked: kit === '' }" :data-sound="SOUNDS.chipOff" data-test="kit" @click="kit = ''">{{ TEXTS.everyKit }}</button>
            <button v-for="each in kits" :key="each" type="button" class="chip-button" :class="{ picked: kit === each }" :data-sound="SOUNDS.chipOn" data-test="kit" @click="kit = each">
              {{ each }}
            </button>
          </div>
        </div>

        <p v-if="full" class="full-line" data-test="favourites-full">{{ TEXTS.favouritesFull(MOST_FAVOURITES) }}</p>

        <div ref="scroller" class="grid-scroller" :class="{ 'with-from': fromShown }" @scroll.passive="onScroll" @mouseleave="hovered = null">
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
            <template v-else>
              <p>{{ TEXTS.nothingFound }}</p>
              <button v-if="pack !== ''" type="button" class="search-all" data-test="search-all" @click="showPack('')">{{ TEXTS.searchAll(total) }}</button>
            </template>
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
                <PieceThumb :piece="piece" :thumb-base="catalogue.thumbBase" :playing="hovered?.k === piece.k" />
                <span class="tile-words">
                  <span class="tile-name">{{ piece.name }}</span>
                  <span v-if="fromShown && fromOf(piece)" class="tile-from" data-test="tile-from">{{ fromOf(piece) }}</span>
                  <span v-if="measured(piece)" class="tile-size" data-test="tile-size">{{ formatSize(piece.s, { tight: true }) }}</span>
                </span>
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
        <template v-if="hovered">
          <strong>{{ hovered.name }}</strong>
          <span class="detail-from" data-test="detail-from">{{ fromLine(hovered) }}</span>
          <span class="detail-size">{{ formatSize(hovered.s) }}</span>
          <span class="detail-text">{{ hovered.d }}</span>
        </template>
        <KeyHints v-else class="plain" :groups="groupsShown ? TEXTS.groupCatalogueHints : TEXTS.catalogueHints" />
      </div>

      <div class="bar in-catalogue">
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
