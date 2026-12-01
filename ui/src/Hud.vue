<script setup>
import { computed } from "vue";
import KeyHints from "./KeyHints.vue";
import PieceThumb from "./PieceThumb.vue";
import { TEXTS } from "./texts.js";

// What the builder sees over the game: the crosshair's ring, what the tool is set to, the bar of nine pieces, how full
// the island is, and what the keys do. Nothing here takes the mouse.
const props = defineProps({
  hud: { type: Object, required: true },
  bar: { type: Array, required: true },
  catalogue: { type: Object, required: true },
  toast: { type: String, default: "" },
  dimmed: { type: Boolean, default: false },
  // The precise tool is on: it shows its own panel and keys in place of the bar.
  precise: { type: Boolean, default: false },
});

// How full the island has to be for the meter to warn, and to alarm.
const WARN_SHARE = 0.85;
const ALARM_SHARE = 0.98;

const slots = computed(() => props.bar.map((key) => (key ? (props.catalogue.index.get(key.toLowerCase()) ?? { k: key, name: key, t: "" }) : null)));

const held = computed(() => (props.hud.held ? (props.catalogue.index.get(props.hud.held.toLowerCase()) ?? { k: props.hud.held, name: props.hud.held }) : null));

const share = computed(() => (props.hud.most > 0 ? Math.min(1, props.hud.count / props.hud.most) : 0));

const meterLevel = computed(() => (share.value >= ALARM_SHARE ? "alarm" : share.value >= WARN_SHARE ? "warn" : "fine"));

const settings = computed(() => {
  const lines = [];
  if (!held.value) return lines;
  lines.push(props.hud.grid > 0 ? TEXTS.grid[props.hud.grid] : TEXTS.gridOff);
  lines.push(TEXTS.axis[props.hud.axis] ?? props.hud.axis);
  if (props.hud.scale !== 1) lines.push(TEXTS.size(props.hud.scale));
  if (props.hud.lift !== 0) lines.push(TEXTS.lift(props.hud.lift));
  if (props.hud.locked) lines.push(TEXTS.heightHeld);
  return lines;
});

// Out of building: how to start, and how to change between flying and walking.
const idleHints = computed(() => {
  const hints = [];
  if (props.hud.mayBuild) hints.push({ keys: ["B"], does: TEXTS.startBuilding });
  hints.push({ keys: ["H"], does: props.hud.flying ? TEXTS.switchToWalk : TEXTS.switchToFly });
  return [hints];
});
</script>

<template>
  <div v-if="hud.hidden" class="hud" data-test="hidden" />
  <div v-else class="hud" :class="{ dimmed }">
    <div v-if="hud.onIsland" class="corner corner-left">
      <span class="chip" :class="{ on: hud.building }">{{ hud.mayBuild ? (hud.building ? (precise ? TEXTS.precise.title : TEXTS.building) : TEXTS.island) : TEXTS.visiting }}</span>
      <span class="chip quiet">{{ hud.flying ? TEXTS.flying : TEXTS.walking }}</span>
    </div>

    <div v-if="hud.onIsland && hud.most > 0" class="corner corner-right">
      <div class="meter" :class="meterLevel" data-test="meter">
        <div class="meter-label">
          <span>{{ TEXTS.island }}</span>
          <span class="meter-count">{{ hud.count.toLocaleString("en") }} / {{ hud.most.toLocaleString("en") }}</span>
        </div>
        <div class="meter-track"><div class="meter-fill" :style="{ width: `${share * 100}%` }" /></div>
        <div v-if="hud.waiting > 0" class="meter-note">{{ TEXTS.standing(hud.waiting) }}</div>
      </div>
    </div>

    <div v-if="hud.building && precise" class="dock">
      <div v-if="toast" class="toast" data-test="toast">{{ toast }}</div>
    </div>

    <template v-else-if="hud.building">
      <div class="reticle" :class="{ unfit: held && !hud.fits }" />

      <div class="dock">
        <div v-if="toast" class="toast" data-test="toast">{{ toast }}</div>

        <div class="readout" data-test="readout">
          <template v-if="held">
            <span v-if="hud.moving" class="readout-moving">{{ TEXTS.moving }}</span>
            <span class="readout-name">{{ held.name }}</span>
            <span v-if="!hud.fits" class="readout-unfit">{{ TEXTS.cannotStand }}</span>
            <span v-for="line in settings" :key="line" class="readout-setting">{{ line }}</span>
          </template>
          <span v-else class="readout-name quiet">{{ TEXTS.emptyHand }}</span>
        </div>

        <div class="bar" data-test="bar">
          <div v-for="(piece, slot) in slots" :key="slot" class="slot" :class="{ picked: slot === hud.slot, empty: !piece }">
            <PieceThumb :piece="piece" :thumb-base="catalogue.thumbBase" />
            <span class="slot-key">{{ slot + 1 }}</span>
          </div>
        </div>

        <KeyHints :groups="hud.moving ? TEXTS.movingHints : TEXTS.hints" data-test="hints" />
      </div>
    </template>

    <div v-else-if="hud.onIsland" class="dock">
      <div v-if="toast" class="toast" data-test="toast">{{ toast }}</div>
      <KeyHints class="idle" :groups="idleHints" data-test="hints" />
    </div>

    <div v-else-if="toast" class="dock"><div class="toast" data-test="toast">{{ toast }}</div></div>
  </div>
</template>
