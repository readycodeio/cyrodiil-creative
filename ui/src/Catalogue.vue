<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from "vue";
import KeyGlyph from "./KeyGlyph.vue";
import KeyHints from "./KeyHints.vue";
import PieceThumb from "./PieceThumb.vue";
import { columnsThatFit, rowsInView } from "./grid.js";
import { KINDS, SIZES, formatSize, search } from "./pieces.js";
import { TEXTS } from "./texts.js";

// The catalogue: every piece the builder may stand, by style pack and by words. Only the tiles in view are in the page,
// since there are thousands. A click takes a piece into the picked slot of the bar and into the hand.
const props = defineProps({
  catalogue: { type: Object, required: true },
  bar: { type: Array, required: true },
  pickedSlot: { type: Number, required: true },
});

const emit = defineEmits(["pick", "select-slot", "clear-slot", "close"]);

// The rows kept ready above and below the view. How far apart tiles and rows are is style.css's to say (--tile-pitch
// and --row-pitch on the scroller), and is read from there.
const SPARE_ROWS = 2;

// Where the page cannot be measured (a test without a layout): a grid of this many columns and rows.
const FALLBACK_COLUMNS = 6;
const FALLBACK_ROWS = 6;

const pack = ref("");
const query = ref("");
// What the chips narrow the pieces to, "" for any, and whether the pieces the game places most come first.
const kind = ref("");
const size = ref("");
const mostUsedFirst = ref(false);
// The house kit whose parts show, in the pack of the kits: "" for every kit. A part is made for its own kit's house.
const kit = ref("");
const KITS_PACK = "kits";
const KIT_FOLDER = "kits/";

const kits = computed(() => [...new Set(props.catalogue.pieces.filter((piece) => piece.p === KITS_PACK).map((piece) => piece.c.slice(KIT_FOLDER.length)))]);
const hovered = ref(null);
const scroller = ref(null);
const searchBox = ref(null);
const columns = ref(FALLBACK_COLUMNS);
const viewRows = ref(FALLBACK_ROWS);
const scrollTop = ref(0);
const rowPx = ref(0);

const found = computed(() => {
  const pieces = search(props.catalogue.pieces, pack.value, query.value, { kind: kind.value, size: size.value, mostUsedFirst: mostUsedFirst.value });
  return pack.value === KITS_PACK && kit.value ? pieces.filter((piece) => piece.c === KIT_FOLDER + kit.value) : pieces;
});

const rowCount = computed(() => Math.ceil(found.value.length / columns.value));

const shown = computed(() => {
  const { from, to } = rowsInView({ scrollTop: scrollTop.value, rowPx: rowPx.value, viewRows: viewRows.value, rowCount: rowCount.value, spare: SPARE_ROWS });
  return { from, pieces: found.value.slice(from * columns.value, to * columns.value) };
});

const slots = computed(() => props.bar.map((key) => (key ? (props.catalogue.index.get(key.toLowerCase()) ?? { k: key, name: key, t: "" }) : null)));

const total = computed(() => props.catalogue.pieces.length);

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
  if (event.target.closest("button")) event.preventDefault();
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
  <div class="catalogue" data-test="catalogue" @contextmenu.prevent @mousedown="keepSearchFocused">
    <header class="catalogue-head">
      <h1>{{ TEXTS.catalogueTitle }}</h1>
      <input
        ref="searchBox"
        v-model="query"
        class="search"
        type="text"
        spellcheck="false"
        autocomplete="off"
        :placeholder="TEXTS.searchPlaceholder"
        data-test="search"
      >
      <span class="found" data-test="found">{{ TEXTS.pieces(found.length) }}</span>
      <button class="close" type="button" @click="emit('close')">{{ TEXTS.close }} <KeyGlyph name="Tab" /></button>
    </header>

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

    <div class="catalogue-body">
      <nav class="packs">
        <button type="button" class="pack" :class="{ picked: pack === '' }" data-test="pack" @click="pack = ''">
          <span>{{ TEXTS.everyPack }}</span><span class="pack-count">{{ total.toLocaleString("en") }}</span>
        </button>
        <button
          v-for="each in catalogue.packs"
          :key="each.id"
          type="button"
          class="pack"
          :class="{ picked: pack === each.id }"
          data-test="pack"
          @click="pack = each.id"
        >
          <span>{{ each.name }}</span><span class="pack-count">{{ each.count.toLocaleString("en") }}</span>
        </button>
      </nav>

      <div ref="scroller" class="grid-scroller" @scroll.passive="onScroll" @mouseleave="hovered = null">
        <p v-if="found.length === 0 && total > 0" class="nothing">{{ TEXTS.nothingFound }}</p>
        <div class="grid-space" :style="{ '--rows': rowCount }">
          <div class="grid" :style="{ '--columns': columns, '--from': shown.from }">
            <button
              v-for="piece in shown.pieces"
              :key="piece.k"
              type="button"
              class="tile"
              data-test="tile"
              @click="emit('pick', piece.k, $event.shiftKey)"
              @mouseenter="hovered = piece"
            >
              <PieceThumb :piece="piece" :thumb-base="catalogue.thumbBase" />
              <span class="tile-name">{{ piece.name }}</span>
            </button>
          </div>
        </div>
      </div>
    </div>

    <footer class="catalogue-foot">
      <div class="detail" data-test="detail">
        <template v-if="hovered">
          <strong>{{ hovered.name }}</strong>
          <span class="detail-size">{{ formatSize(hovered.s) }}</span>
          <span class="detail-text">{{ hovered.d }}</span>
        </template>
        <KeyHints v-else class="plain" :groups="TEXTS.catalogueHints" />
      </div>

      <div class="bar in-catalogue">
        <button
          v-for="(piece, index) in slots"
          :key="index"
          type="button"
          class="slot"
          :class="{ picked: index === pickedSlot, empty: !piece }"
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
