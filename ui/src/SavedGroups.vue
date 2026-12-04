<script setup>
import { computed, nextTick, ref } from "vue";
import emptyPicture from "./assets/saved-groups-empty.webp";
import { LONGEST_NAME, searchGroups } from "./groups.js";
import PieceThumb from "./PieceThumb.vue";
import { findPiece, formatSize } from "./pieces.js";
import { TEXTS } from "./texts.js";

// The account's saved groups, in the catalogue's Catalogue tab under YOURS: a card each, with the picture of its
// largest piece, its name, its size and how many pieces it holds. A click takes the group in hand. Over a card, Rename
// and Delete, each asked in the card: a new name typed, or a question before the group goes.
const props = defineProps({
  // The groups as the game says them, the newest first (groups.js).
  groups: { type: Array, required: true },
  // The catalogue's search: a group's name holds every word.
  query: { type: String, default: "" },
  catalogue: { type: Object, required: true },
});

const emit = defineEmits(["take", "rename", "delete"]);

// A card that asks something in place of what it shows: "rename" or "delete". One card at a time.
const asking = ref({ id: 0, what: "" });
const name = ref("");
const nameBox = ref(null);

const shown = computed(() => searchGroups(props.groups, props.query));

function ask(group, what) {
  asking.value = { id: group.id, what };
  if (what !== "rename") return;
  name.value = group.name;
  // A ref in a v-for is a list: of the one box that shows
  nextTick(() => {
    const box = [nameBox.value].flat()[0];
    box?.focus();
    box?.select();
  });
}

function cancel() {
  asking.value = { id: 0, what: "" };
}

function rename(group) {
  const tidy = name.value.trim().slice(0, LONGEST_NAME);
  if (tidy && tidy !== group.name) emit("rename", group.id, tidy);
  cancel();
}

function remove(group) {
  emit("delete", group.id);
  cancel();
}

// A click on a card takes its group, unless the card asks something.
function take(group) {
  if (asking.value.id !== group.id) emit("take", group.id);
}
</script>

<template>
  <div class="group-scroller" data-test="saved-groups">
    <div v-if="groups.length === 0" class="nothing" data-test="nothing">
      <img class="empty-picture" :src="emptyPicture" alt="">
      <p>{{ TEXTS.groups.empty }}</p>
    </div>
    <div v-else-if="shown.length === 0" class="nothing" data-test="nothing">
      <p>{{ TEXTS.groups.nothingFound }}</p>
    </div>
    <div v-else class="group-grid">
      <div
        v-for="group in shown"
        :key="group.id"
        class="group-card"
        :class="{ asking: asking.id === group.id }"
        :title="asking.id === group.id ? '' : TEXTS.groups.take"
        :data-group="group.id"
        data-test="group"
        @click="take(group)"
      >
        <PieceThumb :piece="findPiece(catalogue, group.cover)" :thumb-base="catalogue.thumbBase" />

        <div v-if="asking.id === group.id && asking.what === 'rename'" class="group-body">
          <input
            ref="nameBox"
            v-model="name"
            class="search small"
            type="text"
            spellcheck="false"
            autocomplete="off"
            :maxlength="LONGEST_NAME"
            data-test="group-name-box"
            @keydown.enter.prevent="rename(group)"
            @keydown.esc.stop.prevent="cancel"
          >
          <div class="group-actions">
            <button type="button" class="backup-button main" data-test="group-confirm" @click.stop="rename(group)">{{ TEXTS.groups.save }}</button>
            <button type="button" class="backup-button" data-test="group-keep" @click.stop="cancel">{{ TEXTS.groups.keep }}</button>
          </div>
        </div>

        <div v-else-if="asking.id === group.id" class="group-body">
          <p class="group-question" data-test="group-question">{{ TEXTS.groups.deleteQuestion(group.name) }}</p>
          <div class="group-actions">
            <button type="button" class="backup-button danger" data-test="group-confirm" @click.stop="remove(group)">{{ TEXTS.groups.delete }}</button>
            <button type="button" class="backup-button" data-test="group-keep" @click.stop="cancel">{{ TEXTS.groups.keep }}</button>
          </div>
        </div>

        <div v-else class="group-body">
          <span class="group-name" data-test="group-name">{{ group.name }}</span>
          <span class="group-meta" data-test="group-meta">{{ formatSize(group.size) }}</span>
          <span class="group-meta">{{ TEXTS.groups.pieces(group.pieces) }}</span>
          <div class="group-tools">
            <button type="button" class="chip-button" data-test="group-rename" @click.stop="ask(group, 'rename')">{{ TEXTS.groups.rename }}</button>
            <button type="button" class="chip-button danger" data-test="group-delete" @click.stop="ask(group, 'delete')">{{ TEXTS.groups.delete }}</button>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
