<script setup>
import { computed, onBeforeUnmount, ref, watch } from "vue";
import AccessIcon from "./AccessIcon.vue";
import { NO_ACCESS } from "./access.js";
import Checklist from "./Checklist.vue";
import HoldRing from "./HoldRing.vue";
import KeyGlyph from "./KeyGlyph.vue";
import KeyHints from "./KeyHints.vue";
import LocationBanner from "./LocationBanner.vue";
import { NO_PHOTO } from "./photo.js";
import PieceThumb from "./PieceThumb.vue";
import { findPiece } from "./pieces.js";
import { TEXTS } from "./texts.js";
import { INVITATION_LINE_SECONDS, cameSince, islandName } from "./visits.js";

// What the builder sees over the game: the crosshair's ring, what the tool is set to, the bar of nine pieces, how full
// the island is, and what the keys do. With a saved group in hand, its name and pieces over the bar, and on the island
// card how full the island would be with it. By the island card's name, a seal or an open gate while others may come,
// and before it the island's key, O, which opens the island's window.
// On another's island the card is named for its owner and the chip says what the player is there. Who comes onto the
// island is said under the card for a moment, and an invitation at the top of the screen for twenty seconds. As one
// arrives on an island that stands at a place of the game's world, the place is named over the game for a moment
// (LocationBanner.vue). A new
// builder's first steps stand under the card until all are done. In the view from above the crosshair's ring is gone
// (the mouse's cursor is the aim) and the keys said are that view's. While the right mouse button is held on a piece to
// take it away, a ring closes round the crosshair. The same hold takes a thing of the surroundings, the game's own at
// the island's place: the game outlines none of those, so while the aim is on one a word under the crosshair says so,
// and its ring has another colour than a piece's. In the photo mode (Photo.vue has its panel) the island card, the
// chips, the bar and the mode's column are gone, and the keys said at the foot of the screen are the photo mode's: a
// line for the player and an invitation still show. Nothing here takes the mouse.
const props = defineProps({
  // The key hints, which H hides and shows again.
  hintsShown: { type: Boolean, default: true },
  hud: { type: Object, required: true },
  bar: { type: Array, required: true },
  catalogue: { type: Object, required: true },
  toast: { type: String, default: "" },
  dimmed: { type: Boolean, default: false },
  // The precise tool is on: it shows its own panel and keys in place of the bar.
  precise: { type: Boolean, default: false },
  // How many times a backup was brought back on the island since the page loaded: each time, the card says so once.
  broughtBack: { type: Number, default: 0 },
  // Who may come to the island, for its owner (access.js): the card shows a sign by its name while others may. And who
  // else is on it, for anyone.
  access: { type: Object, default: () => NO_ACCESS },
  // The last invitation: the owner's nickname, and a count that changes with each.
  invitation: { type: Object, default: () => ({ name: "", count: 0 }) },
  // A new builder's first steps (Checklist.vue): { steps, finished }, or null for none.
  checklist: { type: Object, default: null },
  // The location the owner moved the island to, by its key, until the game loads there: null for none.
  moving: { type: String, default: null },
  // The photo mode as the game says it (photo.js).
  photo: { type: Object, default: () => NO_PHOTO },
});

const own = computed(() => (props.hud.role ?? "owner") === "owner");
const chipText = computed(() => {
  if (props.hud.mayBuild && props.hud.building) return props.precise ? TEXTS.precise.title : props.hud.overview ? TEXTS.overview.title : TEXTS.building;
  if (own.value) return props.hud.mayBuild ? TEXTS.island : TEXTS.visiting;
  return props.hud.role === "coBuilder" ? TEXTS.coBuilding : TEXTS.visiting;
});
const cardName = computed(() => (own.value ? TEXTS.island : islandName(props.hud.owner)));

// An invitation's line, and how to reach the islands from here: the island's key, then the Visit tab.
const invitedBy = ref(null);
let invitationTimer = 0;

watch(
  () => props.invitation.count,
  () => {
    invitedBy.value = props.invitation.name;
    clearTimeout(invitationTimer);
    invitationTimer = setTimeout(() => (invitedBy.value = null), INVITATION_LINE_SECONDS * 1000);
  },
);

// Who came onto the island, said under its card for a moment. Nobody for the first list of an island, after a load.
const CAME_MS = 4000;
const came = ref("");
let cameTimer = 0;
let peopleBefore = null;

watch(
  () => [props.access.peopleReady, props.access.people],
  ([ready, people]) => {
    if (!ready) {
      peopleBefore = null;
      return;
    }

    const arrived = cameSince(peopleBefore, people);
    peopleBefore = people;
    if (arrived.length === 0) return;
    came.value = TEXTS.came(arrived[arrived.length - 1].name);
    clearTimeout(cameTimer);
    cameTimer = setTimeout(() => (came.value = ""), CAME_MS);
  },
);

const openTo = computed(() => (props.access.ready && props.access.access !== "private" ? props.access.access : ""));

// How full the island has to be for the meter to warn, and to alarm.
const WARN_SHARE = 0.85;
const ALARM_SHARE = 0.98;

// After a load the island rises a few pieces a frame. The meter says so only after a moment, so a small island that
// stands at once never flickers, and glints once as the last piece stands, until the glint's animation ends.
const RISING_SHOWN_AFTER_MS = 300;
const risingShown = ref(false);
const risen = ref(false);
let risingTimer = 0;

// A backup brought back: the card says so while the island rises with it and for a while after the last piece stands.
const BROUGHT_BACK_MS = 4000;
const broughtBackShown = ref(false);
let broughtBackTimer = 0;

function keepBroughtBack() {
  clearTimeout(broughtBackTimer);
  broughtBackTimer = setTimeout(() => {
    if (!props.hud.rising) broughtBackShown.value = false;
  }, BROUGHT_BACK_MS);
}

watch(
  () => props.broughtBack,
  () => {
    broughtBackShown.value = true;
    keepBroughtBack();
  },
);

watch(
  () => props.hud.rising,
  (rising) => {
    clearTimeout(risingTimer);
    if (rising) {
      risen.value = false;
      risingTimer = setTimeout(() => (risingShown.value = true), RISING_SHOWN_AFTER_MS);
      return;
    }
    risen.value = risingShown.value;
    risingShown.value = false;
    if (broughtBackShown.value) keepBroughtBack();
  },
  { immediate: true },
);

onBeforeUnmount(() => {
  clearTimeout(risingTimer);
  clearTimeout(broughtBackTimer);
  clearTimeout(invitationTimer);
  clearTimeout(cameTimer);
});

const slots = computed(() => props.bar.map((key) => (key ? findPiece(props.catalogue, key) : null)));

const held = computed(() => (props.hud.held ? findPiece(props.catalogue, props.hud.held) : null));

// A saved group in hand: its pieces, and why it may not stand where it hangs, for want of room or else.
const group = computed(() => (props.hud.group ? { name: props.hud.group, pieces: props.hud.groupPieces ?? 0 } : null));
const room = computed(() => props.hud.most - props.hud.count);
const unfitLine = computed(() =>
  group.value && group.value.pieces > room.value ? TEXTS.needsRoom(group.value.pieces, room.value) : TEXTS.cannotStand,
);

const share = computed(() => (props.hud.most > 0 ? Math.min(1, props.hud.count / props.hud.most) : 0));

// While the island rises: how much of it stands.
const risenShare = computed(() => (props.hud.count > 0 ? Math.min(1, props.hud.standing / props.hud.count) : 1));

const meterLevel = computed(() => (share.value >= ALARM_SHARE ? "alarm" : share.value >= WARN_SHARE ? "warn" : "fine"));

// A group turns round the upright line alone and keeps its pieces' sizes: neither the axis nor a size says anything.
const settings = computed(() => {
  const lines = [];
  if (!held.value && !group.value) return lines;
  lines.push(props.hud.grid > 0 ? TEXTS.grid[props.hud.grid] + (props.hud.gridLines === false ? TEXTS.gridLinesHidden : "") : TEXTS.gridOff);
  if (group.value) {
    if (props.hud.lift !== 0) lines.push(TEXTS.lift(props.hud.lift));
    if (props.hud.locked) lines.push(TEXTS.heightHeld);
    return lines;
  }
  lines.push(TEXTS.axis[props.hud.axis] ?? props.hud.axis);
  if (TEXTS.surface[props.hud.surface]) lines.push(TEXTS.surface[props.hud.surface]);
  if (props.hud.scale !== 1) lines.push(TEXTS.size(props.hud.scale));
  if (props.hud.lift !== 0) lines.push(TEXTS.lift(props.hud.lift));
  if (props.hud.locked) lines.push(TEXTS.heightHeld);
  return lines;
});

// The hand's own keys, under the bar: for a saved group, for a piece being moved, or for a piece of the bar. In the
// view from above the wheel is the camera's and the precise tool is not at hand, so those two are not said.
const handHints = computed(() => {
  if (group.value) {
    const hints = TEXTS.groupHints;
    return props.hud.overview ? hints.map((each) => each.filter((hint) => hint.keys[0] !== "P")) : hints;
  }
  if (props.hud.moving) return TEXTS.movingHints;
  return props.hud.overview ? TEXTS.overview.hints : TEXTS.hints;
});

// The keys of the whole mode, in a column at the right, a group for each kind: building on and off with flying and
// walking, how to fly, the windows (the pieces and the tools while building), and what one sees. Under the bar, the hand's own keys alone. One who may not
// build here has no use for B but the island's window, which O says, with the way home while away.
const sideHints = computed(() => {
  // In the view from above: the way back down, the camera's keys, and the two windows.
  if (props.hud.building && props.hud.overview) {
    return [
      [{ keys: ["U"], does: TEXTS.overview.leave }],
      TEXTS.overview.cameraHints,
      [TEXTS.toolHints[0], { keys: [TEXTS.islandKey], does: TEXTS.openIsland }],
      [TEXTS.hideHints],
    ];
  }

  const mode = [];
  if (props.hud.mayBuild) mode.push({ keys: ["B"], does: props.hud.building ? TEXTS.stopBuilding : TEXTS.startBuilding });
  // Space twice, as in Minecraft. Walking waits while the island rises: a floor not yet standing is air
  mode.push({ keys: TEXTS.flightKeys, does: props.hud.flying ? TEXTS.switchToWalk : TEXTS.switchToFly, dim: props.hud.flying && props.hud.rising });
  const groups = [mode];
  if (props.hud.flying) groups.push(TEXTS.flightHints);
  const island = { keys: [TEXTS.islandKey], does: own.value ? TEXTS.openIsland : TEXTS.openIslandAway };
  // The windows in the order of their use: the pieces, the island, the precise tool
  groups.push(props.hud.building ? [TEXTS.toolHints[0], island, ...TEXTS.toolHints.slice(1)] : [island]);
  groups.push(props.hud.building ? [...TEXTS.viewHints, TEXTS.photo.enter, TEXTS.hidePage, TEXTS.hideHints] : [TEXTS.photo.enter, TEXTS.hideHints]);
  return groups;
});

// The photo mode's keys, at the foot of the screen: the arrows and the way back to the look's own (which waits while
// nothing was changed), how the picture is framed, and what hides the page and leaves.
const photoHints = computed(() => [
  [...TEXTS.photo.pickHints, { ...TEXTS.photo.reset, dim: !props.photo.changed }],
  [TEXTS.photo.camera, { keys: TEXTS.flightKeys, does: props.hud.flying ? TEXTS.switchToWalk : TEXTS.switchToFly }],
  [TEXTS.hidePage, TEXTS.hideHints, TEXTS.photo.leave],
]);
</script>

<template>
  <div v-if="hud.hidden" class="hud" data-test="hidden" />
  <div v-else class="hud" :class="{ dimmed }">
    <div v-if="hud.onIsland && !photo.on" class="corner corner-left">
      <span class="chip" :class="{ on: hud.building && hud.mayBuild, away: !own }" data-test="chip">{{ chipText }}</span>
      <span class="chip quiet" data-test="moving-chip">{{ hud.flying ? TEXTS.flying : hud.arriving ? TEXTS.arriving : TEXTS.walking }}</span>
    </div>

    <div v-if="hud.onIsland && hud.most > 0 && !photo.on" class="corner corner-right">
      <div
        class="meter"
        :class="[risingShown ? 'rising' : meterLevel, { risen, 'brought-back': broughtBackShown && !risingShown }]"
        data-test="meter"
        @animationend.self="risen = false"
      >
        <div class="meter-label">
          <span class="meter-title">
            <KeyGlyph v-if="hintsShown && !risingShown && !broughtBackShown" class="meter-key" :name="TEXTS.islandKey" />
            <span class="meter-name">
              {{ risingShown ? TEXTS.rising : broughtBackShown ? TEXTS.broughtBack : cardName }}
              <AccessIcon v-if="openTo" class="meter-access" :access="openTo" data-test="island-open" />
            </span>
          </span>
          <span v-if="risingShown" class="meter-count">{{ hud.standing.toLocaleString("en") }} / {{ hud.count.toLocaleString("en") }}</span>
          <span v-else-if="!broughtBackShown && group && hud.building" class="meter-count" :class="{ over: group.pieces > room }">
            {{ hud.count.toLocaleString("en") }} + {{ group.pieces.toLocaleString("en") }} / {{ hud.most.toLocaleString("en") }}
          </span>
          <span v-else-if="!broughtBackShown" class="meter-count">{{ hud.count.toLocaleString("en") }} / {{ hud.most.toLocaleString("en") }}</span>
        </div>
        <div class="meter-track"><div class="meter-fill" :style="{ width: `${(risingShown ? risenShare : share) * 100}%` }" /></div>
      </div>
      <p v-if="came" class="came" data-test="came">{{ came }}</p>
      <Checklist v-if="checklist" :steps="checklist.steps" :finished="checklist.finished" />
    </div>

    <LocationBanner :hud="hud" :moving="moving" />

    <div v-if="invitedBy !== null" class="invitation" data-test="invitation">
      <span class="invitation-line">{{ TEXTS.invitation(invitedBy) }}</span>
      <span class="invitation-how">
        <KeyGlyph :name="TEXTS.islandKey" />
        {{ TEXTS.invitationHow }}
      </span>
    </div>

    <div v-if="photo.on" class="dock">
      <div v-if="toast" class="toast" data-test="toast">{{ toast }}</div>
      <KeyHints v-if="hintsShown" :groups="photoHints" data-test="hints" />
    </div>

    <div v-else-if="hud.building && precise" class="dock">
      <div v-if="toast" class="toast" data-test="toast">{{ toast }}</div>
    </div>

    <template v-else-if="hud.building">
      <div v-if="!hud.overview" class="reticle" :class="{ unfit: (held || group) && !hud.fits }" />
      <HoldRing v-if="!hud.overview && hud.removing > 0" :key="hud.holds" class="at-reticle" :class="{ world: hud.clearing }" :seconds="hud.removing" />
      <div v-if="!hud.overview && hud.world" class="aimed-world at-reticle" :class="{ clearing: hud.clearing }" data-test="aimed-world">
        <span class="aimed-world-name">{{ TEXTS.surroundings.aimed }}</span>
        <span v-if="!hud.clearing" class="aimed-world-how"><KeyGlyph name="rmb" />{{ TEXTS.surroundings.aimedHow }}</span>
      </div>

      <div class="dock">
        <div v-if="toast" class="toast" data-test="toast">{{ toast }}</div>

        <div class="readout" data-test="readout">
          <template v-if="group">
            <span class="readout-name" data-test="group-in-hand">{{ TEXTS.groupInHand(group.name, group.pieces) }}</span>
            <span v-if="!hud.fits" class="readout-unfit">{{ unfitLine }}</span>
            <span v-for="line in settings" :key="line" class="readout-setting">{{ line }}</span>
          </template>
          <template v-else-if="held">
            <span v-if="hud.moving" class="readout-moving">{{ TEXTS.moving }}</span>
            <span class="readout-name">{{ held.name }}</span>
            <span v-if="!hud.fits" class="readout-unfit">{{ TEXTS.cannotStand }}</span>
            <span v-for="line in settings" :key="line" class="readout-setting">{{ line }}</span>
          </template>
          <span v-else class="readout-name quiet">{{ TEXTS.emptyHand }}</span>
        </div>

        <div class="bar" data-test="bar">
          <div v-for="(piece, slot) in slots" :key="slot" class="slot" :class="{ picked: slot === hud.slot }">
            <PieceThumb :piece="piece" :thumb-base="catalogue.thumbBase" />
            <span class="slot-key">{{ slot + 1 }}</span>
          </div>
        </div>

        <KeyHints v-if="hintsShown" :groups="handHints" data-test="hints" />
      </div>
    </template>

    <div v-else-if="toast" class="dock"><div class="toast" data-test="toast">{{ toast }}</div></div>

    <div v-if="hud.onIsland && !precise && !photo.on && hintsShown" class="side-hints">
      <KeyHints class="column" :groups="sideHints" data-test="side-hints" />
    </div>
  </div>
</template>
