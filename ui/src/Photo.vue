<script setup>
import { computed } from "vue";
import LookPicture from "./LookPicture.vue";
import { SETTINGS, settingShare, settingText } from "./photo.js";
import { TEXTS } from "./texts.js";

// The photo mode's panel, at the left of the screen: the looks as pictures, the one over the game framed and named,
// and under them the vignette, the grain, the focus and the aperture, each a row with a track. The row the arrows
// change is lit, with a mark at either end of what it holds. All of it is a picture of what the game says (photo.js):
// the game has the mouse and the keys, hears the arrows itself and shows the look behind the panel. The mode's keys
// are said by the HUD, at the foot of the screen.
const props = defineProps({
  // {on, row, look, vignette, grain, focus, aperture, focusAt, apertureAt, changed} as the game says the mode.
  state: { type: Object, required: true },
  // The looks as the game says them, in the order their pictures stand.
  looks: { type: Array, default: () => [] },
  // Any address on the catalog site, "" for no pictures.
  site: { type: String, default: "" },
});

// A look the page has no name for is said by its key.
const nameOf = (key) => TEXTS.photo.looks[key] ?? key;

// The aperture says nothing while the focus is off: its row waits.
const settings = computed(() =>
  SETTINGS.map((key) => ({
    key,
    share: settingShare(key, props.state),
    text: settingText(key, props.state),
    idle: key === "aperture" && !(props.state.focus > 0),
  })),
);
</script>

<template>
  <aside class="photo" data-test="photo">
    <header class="photo-head">
      <h2>{{ TEXTS.photo.title }}</h2>
      <p>{{ TEXTS.photo.note }}</p>
    </header>

    <div class="photo-row" :class="{ picked: state.row === 'look' }" data-row="look" data-test="photo-row">
      <span class="photo-label">{{ TEXTS.photo.look }}</span>
      <span class="photo-choice">
        <svg class="photo-mark" viewBox="0 0 8 12" aria-hidden="true"><path d="M6.5 1.5L2 6l4.5 4.5" /></svg>
        <span class="photo-look-now" data-test="photo-look-now">{{ nameOf(state.look) }}</span>
        <svg class="photo-mark" viewBox="0 0 8 12" aria-hidden="true"><path d="M1.5 1.5L6 6l-4.5 4.5" /></svg>
      </span>
    </div>

    <div class="photo-looks">
      <span v-for="look in looks" :key="look.key" class="photo-look" :class="{ picked: look.key === state.look }" :data-look="look.key" data-test="photo-look">
        <LookPicture :look="look" :site="site" />
        <span class="photo-look-name">{{ nameOf(look.key) }}</span>
      </span>
    </div>

    <div
      v-for="setting in settings"
      :key="setting.key"
      class="photo-row"
      :class="{ picked: state.row === setting.key, idle: setting.idle }"
      :data-row="setting.key"
      data-test="photo-row"
    >
      <span class="photo-label">{{ TEXTS.photo.settings[setting.key] }}</span>
      <span class="photo-choice">
        <svg class="photo-mark" viewBox="0 0 8 12" aria-hidden="true"><path d="M6.5 1.5L2 6l4.5 4.5" /></svg>
        <span class="photo-track"><span class="photo-fill" :style="{ width: `${setting.share * 100}%` }" /></span>
        <svg class="photo-mark" viewBox="0 0 8 12" aria-hidden="true"><path d="M1.5 1.5L6 6l-4.5 4.5" /></svg>
      </span>
      <span class="photo-value">{{ setting.text }}</span>
    </div>
  </aside>
</template>
