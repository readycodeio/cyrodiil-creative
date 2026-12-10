<script setup>
import KeyGlyph from "./KeyGlyph.vue";
import KeyHint from "./KeyHint.vue";
import { TEXTS } from "./texts.js";

// The card of all keys, which H brings up and puts away: at the right of the screen, under the island card, with the
// game going on under it (nothing here takes the mouse or a key). Every key that does something now, grouped by what
// one is doing; each row the keys, what they do, and a quieter note where a press is not all of it. With many
// sections they stand in two columns.
defineProps({
  // [{ title, rows: [{ keys, does, note }] }]: keys.js puts them together for what the player does now.
  sections: { type: Array, required: true },
});
</script>

<template>
  <div class="keys-card" :class="{ wide: sections.length > 2 }" data-test="keys-card">
    <div class="keys-head">
      <h2>{{ TEXTS.keyCard.title }}</h2>
      <KeyHint :hint="TEXTS.keyCard.close" />
    </div>
    <div class="keys-sections">
      <section v-for="section in sections" :key="section.title" class="keys-section">
        <h3>{{ section.title }}</h3>
        <div v-for="row in section.rows" :key="row.does + row.keys.join()" class="keys-row">
          <span class="keys-row-keys"><KeyGlyph v-for="(key, index) in row.keys" :key="index" :name="key" /></span>
          <span class="keys-row-words">
            <span class="keys-row-does">{{ row.does }}</span>
            <span v-if="row.note" class="keys-row-note">{{ row.note }}</span>
          </span>
        </div>
      </section>
    </div>
  </div>
</template>
