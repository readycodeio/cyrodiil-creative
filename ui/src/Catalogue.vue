<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from "vue";
import KeyGlyph from "./KeyGlyph.vue";
import KeyHints from "./KeyHints.vue";
import PieceThumb from "./PieceThumb.vue";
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

// A tile's width and height, in rem, as style.css draws it, and the rows kept ready above and below the view.
const TILE_REM = 8.75;
const ROW_REM = 9.5;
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
const firstRow = ref(0);
const rowPx = ref(0);

const found = computed(() => {
  const pieces = search(props.catalogue.pieces, pack.value, query.value, { kind: kind.value, size: size.value, mostUsedFirst: mostUsedFirst.value });
  return pack.value === KITS_PACK && kit.value ? pieces.filter((piece) => piece.c === KIT_FOLDER + kit.value) : pieces;
});

const rowCount = computed(() => Math.ceil(found.value.length / columns.value));

const shown = computed(() => {
  const from = Math.max(0, firstRow.value - SPARE_ROWS);
  const to = Math.min(rowCount.value, firstRow.value + viewRows.value + SPARE_ROWS);
  return { from, pieces: found.value.slice(from * columns.value, to * columns.value) };
});

const slots = computed(() => props.bar.map((key) => (key ? (props.catalogue.index.get(key.toLowerCase()) ?? { k: key, name: key, t: "" }) : null)));

const total = computed(() => props.catalogue.pieces.length);

function measure() {
  const element = scroller.value;
  const rem = parseFloat(getComputedStyle(document.documentElement).fontSize) || 16;
  if (!element || element.clientWidth === 0) return;
  columns.value = Math.max(1, Math.floor(element.clientWidth / (TILE_REM * rem)));
  rowPx.value = ROW_REM * rem;
  viewRows.value = Math.ceil(element.clientHeight / rowPx.value);
  onScroll();
}

function onScroll() {
  if (rowPx.value > 0) firstRow.value = Math.floor(scroller.value.scrollTop / rowPx.value);
}

// A new search starts at its top.
watch([pack, query, kind, size, mostUsedFirst, kit], () => {
  firstRow.value = 0;
  if (scroller.value) scroller.value.scrollTop = 0;
});

let observer = null;

onMounted(async () => {
  await nextTick();
  measure();
  if (typeof ResizeObserver !== "undefined" && scroller.value) {
    observer = new ResizeObserver(measure);
    observer.observe(scroller.value);
  }

  searchBox.value?.focus();
});

onBeforeUnmount(() => observer?.disconnect());
</script>

<template>
  <div class="catalogue" data-test="catalogue" @contextmenu.prevent>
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

      <div ref="scroller" class="grid-scroller" @scroll.passive="onScroll">
        <p v-if="found.length === 0 && total > 0" class="nothing">{{ TEXTS.nothingFound }}</p>
        <div class="grid-space" :style="{ height: `${rowCount * ROW_REM}rem` }">
          <div class="grid" :style="{ transform: `translateY(${shown.from * ROW_REM}rem)`, gridTemplateColumns: `repeat(${columns}, ${TILE_REM}rem)` }">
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
