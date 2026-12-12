<script setup>
import { computed, nextTick, onBeforeUnmount, onMounted, ref, watch } from "vue";
import { HOLD_MS, LONGEST_NOTE, SLOTS, ago, defaultNote, difference, exactTime, numeral, weatherName } from "./backups.js";
import { TEXTS } from "./texts.js";

// The island's backups, a section of the island's panel for its owner: one line that says what a backup holds, and
// three slots one under another. An empty one saves the island now under a note; a saved one says what it holds and
// how it differs from the island now, is saved over or emptied after a question in the slot, and is brought back by
// holding its button until its rim fills. What a restore costs beside the pieces it changes (everyone's undo) is said
// once under the slots, while one is saved. Each goes to the game, and the card shows what the server says: a slot
// just saved stamps once.
const props = defineProps({
  // {ready, saved, pieces, received, slots: [{slot, saved, note, weather, pieces, changes, savedAt}]}: saved the slot
  // the last answer saved, pieces how many the island holds now, received a count of the answers, savedAt in ms.
  backups: { type: Object, required: true },
  // The weather the island is held in now, by its key.
  weather: { type: String, default: "" },
});

const emit = defineEmits(["save", "clear", "bring-back"]);

// How often the ages are said again while the card shows.
const CLOCK_MS = 15_000;

// A slot that asks something in place of what it shows: "note" for a save, "replace" before a save over, "empty"
// before emptying it. One slot at a time.
const asking = ref({ slot: 0, what: "" });
const note = ref("");
const noteBox = ref(null);
const holding = ref(0);
const stamped = ref(0);
const now = ref(Date.now());
let holdTimer = 0;
let clock = 0;

const slots = computed(() =>
  Array.from({ length: SLOTS }, (_, index) => props.backups.slots.find((each) => each.slot === index + 1) ?? { slot: index + 1, saved: false }),
);
const saved = computed(() => slots.value.filter((slot) => slot.saved).length);
const piecesNow = computed(() => props.backups.pieces);

function agoOf(slot) {
  return ago(Math.max(0, (now.value - slot.savedAt) / 1000));
}

function metaOf(slot) {
  return `${TEXTS.backups.pieces(slot.pieces)}, ${weatherName(slot.weather)}, ${agoOf(slot)}`;
}

function namedOf(slot) {
  return TEXTS.backups.named(slot.note, numeral(slot.slot));
}

function ask(slot, what) {
  letGo();
  asking.value = { slot, what };
  if (what === "empty") return;
  note.value = defaultNote(piecesNow.value, props.weather);
  // A ref in a v-for is a list: of the one box that shows
  nextTick(() => {
    const box = [noteBox.value].flat()[0];
    box?.focus();
    box?.select();
  });
}

function cancel() {
  asking.value = { slot: 0, what: "" };
}

// Esc: a question a slot asks is let go, true where there was one.
function back() {
  if (asking.value.slot === 0) return false;
  cancel();
  return true;
}

defineExpose({ back });

function save(slot) {
  emit("save", slot, note.value.trim().slice(0, LONGEST_NOTE));
  cancel();
}

function clear(slot) {
  emit("clear", slot);
  cancel();
}

// Held for the whole time, it goes; let go sooner, nothing happens.
function hold(slot) {
  clearTimeout(holdTimer);
  holding.value = slot;
  holdTimer = setTimeout(() => {
    holding.value = 0;
    emit("bring-back", slot);
  }, HOLD_MS);
}

function letGo() {
  clearTimeout(holdTimer);
  holding.value = 0;
}

watch(
  () => props.backups.received,
  () => {
    now.value = Date.now();
    if (props.backups.saved) stamped.value = props.backups.saved;
  },
);

onMounted(() => {
  clock = setInterval(() => (now.value = Date.now()), CLOCK_MS);
  // The game takes the mouse from the page as a load begins: a hold ends there.
  window.addEventListener("blur", letGo);
});

onBeforeUnmount(() => {
  clearInterval(clock);
  clearTimeout(holdTimer);
  window.removeEventListener("blur", letGo);
});
</script>

<template>
  <div class="backups" data-test="backups">
    <p class="section-line" data-test="backups-line">{{ TEXTS.backups.line }}</p>
    <div class="backup-slots">
      <div
        v-for="slot in slots"
        :key="slot.slot"
        class="backup-slot"
        :class="{ saved: slot.saved, stamp: stamped === slot.slot }"
        :data-slot="slot.slot"
        data-test="backup-slot"
        @animationend.self="stamped = 0"
      >
        <span class="backup-numeral">{{ numeral(slot.slot) }}</span>

        <div class="backup-slot-body">
          <template v-if="asking.slot === slot.slot && asking.what !== 'empty'">
            <p v-if="asking.what === 'replace'" class="backup-question" data-test="backup-question">
              {{ TEXTS.backups.replace(namedOf(slot), TEXTS.backups.pieces(slot.pieces), agoOf(slot), TEXTS.backups.pieces(piecesNow)) }}
            </p>
            <input
              ref="noteBox"
              v-model="note"
              class="search small backup-note-box"
              type="text"
              spellcheck="false"
              autocomplete="off"
              :maxlength="LONGEST_NOTE"
              data-test="backup-note-box"
              @keydown.enter.prevent="save(slot.slot)"
              @keydown.esc.stop.prevent="cancel"
            >
            <div class="backup-actions">
              <button type="button" class="backup-button main" data-test="backup-confirm" @click="save(slot.slot)">
                {{ asking.what === "replace" ? TEXTS.backups.replaceButton : TEXTS.backups.save }}
              </button>
              <button type="button" class="backup-button" data-test="backup-keep" @click="cancel">{{ TEXTS.backups.cancel }}</button>
            </div>
          </template>

          <template v-else-if="asking.slot === slot.slot">
            <p class="backup-question" data-test="backup-question">{{ TEXTS.backups.deleteQuestion(namedOf(slot), TEXTS.backups.pieces(slot.pieces)) }}</p>
            <div class="backup-actions">
              <button type="button" class="backup-button danger" data-test="backup-confirm" @click="clear(slot.slot)">{{ TEXTS.backups.deleteButton }}</button>
              <button type="button" class="backup-button" data-test="backup-keep" @click="cancel">{{ TEXTS.backups.cancel }}</button>
            </div>
          </template>

          <template v-else-if="slot.saved">
            <p class="backup-note" :class="{ quiet: !slot.note }" data-test="backup-note">{{ slot.note || TEXTS.backups.noNote }}</p>
            <p class="backup-meta" :title="exactTime(slot.savedAt)" data-test="backup-meta">{{ metaOf(slot) }}</p>
            <p class="backup-difference" :class="{ same: slot.changes === 0 }" data-test="backup-difference">{{ difference(slot, piecesNow, weather) }}</p>
            <div class="backup-actions">
              <button
                type="button"
                class="backup-button main bring-back"
                :class="{ holding: holding === slot.slot }"
                :style="{ '--hold': `${HOLD_MS}ms` }"
                data-test="backup-bring-back"
                @mousedown.left="hold(slot.slot)"
                @mouseup="letGo"
                @mouseleave="letGo"
              >
                <span>{{ TEXTS.backups.bringBack }}</span>
              </button>
              <button type="button" class="backup-button" :disabled="piecesNow === 0" data-test="backup-save-over" @click="ask(slot.slot, 'replace')">
                {{ TEXTS.backups.saveOver }}
              </button>
            </div>
          </template>

          <template v-else>
            <p class="backup-nothing">{{ TEXTS.backups.nothing }}</p>
            <div class="backup-actions">
              <button type="button" class="backup-button main" :disabled="piecesNow === 0" data-test="backup-save" @click="ask(slot.slot, 'note')">
                {{ TEXTS.backups.saveHere }}
              </button>
              <span v-if="piecesNow === 0" class="backup-line" data-test="backup-place-first">{{ TEXTS.backups.placeFirst }}</span>
            </div>
          </template>
        </div>

        <button
          v-if="slot.saved && asking.slot !== slot.slot"
          type="button"
          class="backup-clear"
          :title="TEXTS.backups.delete"
          :aria-label="TEXTS.backups.delete"
          data-test="backup-clear"
          @click="ask(slot.slot, 'empty')"
        >
          <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6L6 18" /></svg>
        </button>
      </div>
    </div>
    <p v-if="saved > 0" class="section-note" data-test="backups-undo">{{ TEXTS.backups.undoNote }}</p>
  </div>
</template>
