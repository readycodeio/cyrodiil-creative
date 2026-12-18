<script setup>
import { computed, onBeforeUnmount, ref, watch } from "vue";
import AccessIcon from "./AccessIcon.vue";
import { NO_ACCESS } from "./access.js";
import AimPlates from "./AimPlates.vue";
import { GRID_SIZES, stepMetres } from "./buildGrid.js";
import Checklist from "./Checklist.vue";
import { aimedName, differsLine, handChips, pieceDiffers } from "./hand.js";
import { paceHint } from "./flight.js";
import HandIcon from "./HandIcon.vue";
import HoldRing from "./HoldRing.vue";
import KeyGlyph from "./KeyGlyph.vue";
import KeyHint from "./KeyHint.vue";
import KeyHints from "./KeyHints.vue";
import { keyCard, keyCardMode } from "./keys.js";
import KeysCard from "./KeysCard.vue";
import LocationBanner from "./LocationBanner.vue";
import { NO_PHOTO } from "./photo.js";
import PieceThumb from "./PieceThumb.vue";
import { findPiece } from "./pieces.js";
import { TEXTS } from "./texts.js";
import { INVITATION_LINE_SECONDS, cameSince, islandName } from "./visits.js";

// What the builder sees over the game. The rule of it: the default view shows what a builder does every minute and
// whatever differs from plain, and everything else is one key away, on the card of all keys (H, KeysCard.vue).
//
// At the bottom, the dock. Over the bar of nine, what the hand holds: its name on a line of its own, which never
// moves sideways, and under it a chip for each setting (hand.js), the key that changes it, its name and its value,
// lit where it differs from plain. Before the nine, a slot of the empty hand under its key, 0, lit while the hand
// holds nothing: with an empty hand the aim picks out the piece it is on, and players asked for that mode while it
// was a note on the card of all keys. Under the bar, the few acts of every minute in a row that keeps its place, and H.
// Beside the bar, Tab for the pieces, and at its other side the row's key for a few seconds after a piece is placed
// and the flight's keys while flying. With a saved group in hand, its name and pieces over the bar, and on the island
// card how full the island would be with it.
//
// At the crosshair (AimPlates.vue): a ring round the game's own, just above it the values of the piece in hand that
// differ from plain, and under it what the aim is on when the buttons would act on it, a piece that stands or a thing
// of the surroundings. While the right mouse button is held on a piece to take it away, a ring closes round the
// crosshair, in another colour on a thing of the surroundings. While Ctrl and Delete are held the same ring closes, and
// the plate says how many pieces go, every one of the island. In the view from above the crosshair's ring is gone
// (the mouse's cursor is the aim, and Overview.vue draws the plates at it). While G is held past a moment (the game
// says so, gridPicker) the grid's five sizes stand side by side over the hand, the one in force lit, and none with
// the grid off: the wheel then goes through them, and the plate goes as the key comes up.
//
// At the top right, the island card in one row: the island's key, O, its name, a seal or an open gate while others
// may come, and its pieces against its most, with a bar under them that is a quiet line until the island is nearly
// full. On another's island the card is named for its owner, and a guest, who cannot build, is shown no count. Who
// comes onto the island is said under the card for a moment, a new builder's first steps stand under it until all are
// done, and the card of all keys comes under those. At the top left, nothing in the usual state: one chip for a state
// that is not (flying, arriving, the precise tool, the view from above, off the island, another's island). An invitation stands at
// the top of the screen for twenty seconds, and as one arrives on an island that stands at a place of the game's
// world, the place is named over the game for a moment (LocationBanner.vue).
//
// While the island's panel is open (IslandPanel.vue, O) the page has the mouse and keys, and the game stands beside
// the panel: the island card stays over the panel, as wide as it, as the head it hangs from; who came and the first
// steps stand beside the panel, not under it; what is hung in the middle of the screen (an invitation, a place's name)
// is hung in the middle of what is left of it; and the dock, the crosshair's ring and plates and the card of all keys
// are away, since none of their keys does anything then. The line for the builder shows in the panel.
//
// Not building, one short row at the foot of the screen: the way into building and the island's panel for one who
// may build, the panel (where the way home is) and the photo mode for a guest. In the photo mode (Photo.vue has its
// panel) the island card, the chip and the bar are gone, and the keys at the foot of the screen are the photo mode's:
// a line for the player and an invitation still show. In the precise tool (Precise.vue) the dock is the tool's own.
// While the player arrives (the game is loading the island's place and has not found the ground yet) the hand, the
// bar and every key are away: nothing can be built then, and over a black screen they read as a game that hangs.
// Under a menu of the game's own (its pause menu) all of it is away but a line for the player: the page is drawn over
// the game, and stood across the menu. Nothing here takes the mouse.
const props = defineProps({
  // The card of all keys is up (H).
  keysOpen: { type: Boolean, default: false },
  hud: { type: Object, required: true },
  bar: { type: Array, required: true },
  catalogue: { type: Object, required: true },
  toast: { type: String, default: "" },
  dimmed: { type: Boolean, default: false },
  // The island's panel is open, at this edge of the screen ("right" or "left"), "" while it is not.
  panel: { type: String, default: "" },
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

// A guest cannot build: the island's count against its most is nothing they decide by.
const guest = computed(() => props.hud.role === "guest");

// The one chip at the top left, null in the usual state: building or not, on foot, on one's own island. Of several
// states at once, the one that changes most what the keys do.
const state = computed(() => {
  const hud = props.hud;
  if (hud.arriving) return { text: TEXTS.arriving, look: "quiet" };
  if (hud.mayBuild && hud.building && props.precise) return { text: TEXTS.precise.title, look: "on" };
  if (hud.mayBuild && hud.building && hud.overview) return { text: TEXTS.overview.title, look: "on" };
  if (hud.off) return { text: TEXTS.offIsland, look: "away" };
  if (!own.value) return { text: hud.role === "coBuilder" ? TEXTS.coBuilding : TEXTS.visiting, look: "away" };
  return hud.flying ? { text: TEXTS.flying, look: "quiet" } : null;
});
const cardName = computed(() => (own.value ? TEXTS.island : islandName(props.hud.owner)));

// An invitation's line, and how to reach the islands from here: the island's key, then Visit in its panel.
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
// stands at once never flickers, and glints once as the last piece stands, until the glint's animation ends. The game
// holds the rise until the character has arrived, and says no piece stands meanwhile: a count that stood at nought
// for seconds read as a hang, so the meter waits for the first piece.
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
  () => props.hud.rising && props.hud.standing > 0,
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

// The chips of what the hand holds, the words just above the crosshair, and the piece the aim is on (hand.js).
const chips = computed(() => handChips(props.hud));
const differs = computed(() => differsLine(props.hud));
const aimed = computed(() => aimedName(props.catalogue, props.hud));

// Something of the piece in hand differs from plain: R held sets all of it plain again, and the chips end with so.
const resets = computed(() => pieceDiffers(props.hud));

// Under the bar, the acts of every minute and H. With a saved group in hand or a piece being moved, what the same
// buttons do then; with an empty hand placing and rotating wait. In the view from above the precise tool is not at
// hand, and the way back down stands before H.
const acts = computed(() => {
  const all = TEXTS.acts;
  const last = props.hud.overview ? [all.backDown, all.allKeys] : [all.allKeys];
  if (group.value) return [[all.placeGroup, all.letGo, all.rotate, ...(props.hud.overview ? [] : [all.pickPlaced]), all.undo], last];
  if (props.hud.moving) return [[all.putDown, all.putBack, all.rotate, all.undo], last];
  const empty = !held.value;
  return [[{ ...all.place, dim: empty }, all.remove, { ...all.rotate, dim: empty }, all.undo], last];
});

// How fast one flies, with the keys that change it: a plate of its own over the flight's keys, which end at the edge
// of a narrow screen.
const flightPace = computed(() => paceHint(props.hud.pace));

// Not building: the way into building and the island's panel for one who may build, and for one who may not (a
// guest, a co-builder while the owner is away) the panel, where the way home is, and the photo mode. The flight's
// keys while flying, and H.
const idleActs = computed(() => {
  const all = TEXTS.acts;
  const island = props.hud.off ? all.islandBack : own.value ? all.island : all.islandAway;
  const groups = [props.hud.mayBuild ? [all.build, island] : [island, all.photo]];
  if (props.hud.flying) groups.push([...TEXTS.flightHints, flightPace.value]);
  groups.push([all.allKeys]);
  return groups;
});

// The row's key, beside the bar for a few seconds after each placing: the row is the mode's best trick, and nobody
// finds a key that is only on a card. The game counts the placings (placings); the count a page meets as it loads
// is no placing.
const NEXT_IN_ROW_MS = 6000;
const justPlaced = ref(false);
let placedTimer = 0;
let placingsKnown = null;

watch(
  () => [props.hud.onIsland, props.hud.placings ?? 0],
  ([onIsland, placings]) => {
    if (!onIsland) {
      placingsKnown = null;
      return;
    }

    const placed = placingsKnown !== null && placings > placingsKnown;
    placingsKnown = placings;
    if (!placed) return;
    justPlaced.value = true;
    clearTimeout(placedTimer);
    placedTimer = setTimeout(() => (justPlaced.value = false), NEXT_IN_ROW_MS);
  },
  { immediate: true },
);
onBeforeUnmount(() => clearTimeout(placedTimer));

// A row goes on from a piece of the bar alone: not from a group, nor from a piece being moved.
const rowHint = computed(() => justPlaced.value && Boolean(held.value) && !group.value && !props.hud.moving);

// The card of all keys, for what the player does now. The precise tool and the photo mode have their keys on the
// screen themselves, and nothing is pressed while one arrives.
const keySections = computed(() => keyCard(keyCardMode(props.hud), own.value));
const keysShown = computed(() => props.keysOpen && !props.precise && !props.hud.arriving && !props.panel);

// The photo mode's keys, at the foot of the screen: the arrows and the way back to the look's own (which waits while
// nothing was changed), how the picture is framed, and what hides the page and leaves.
const photoHints = computed(() => [
  [...TEXTS.photo.pickHints, { ...TEXTS.photo.reset, dim: !props.photo.changed }],
  [TEXTS.photo.camera, { keys: TEXTS.flightKeys, does: props.hud.flying ? TEXTS.switchToWalk : TEXTS.switchToFly }],
  [TEXTS.hidePage, TEXTS.photo.leave],
]);
</script>

<template>
  <div v-if="hud.hidden" class="hud" data-test="hidden" />
  <div v-else class="hud" :class="[{ dimmed }, panel ? `with-panel panel-${panel}` : '']">
    <div v-if="hud.onIsland && !photo.on && !hud.gameMenu && state" class="corner corner-left">
      <span class="chip" :class="state.look" data-test="chip">{{ state.text }}</span>
    </div>

    <div v-if="hud.onIsland && !photo.on && !hud.gameMenu" class="corner corner-right">
      <div
        v-if="hud.most > 0"
        class="meter"
        :class="[risingShown ? 'rising' : meterLevel, { risen, 'brought-back': broughtBackShown && !risingShown, guest }]"
        data-test="meter"
        @animationend.self="risen = false"
      >
        <div class="meter-label">
          <span class="meter-title">
            <KeyGlyph v-if="!risingShown && !broughtBackShown" class="meter-key" :name="TEXTS.islandKey" />
            <span class="meter-name">
              <span class="meter-words">{{ risingShown ? TEXTS.rising : broughtBackShown ? TEXTS.broughtBack : cardName }}</span>
              <AccessIcon v-if="openTo" class="meter-access" :access="openTo" data-test="island-open" />
            </span>
          </span>
          <span v-if="risingShown" class="meter-count">{{ hud.standing.toLocaleString("en") }} / {{ hud.count.toLocaleString("en") }}</span>
          <template v-else-if="!broughtBackShown && !guest">
            <span v-if="group && hud.building" class="meter-count" :class="{ over: group.pieces > room }">
              {{ hud.count.toLocaleString("en") }} + {{ group.pieces.toLocaleString("en") }} / {{ hud.most.toLocaleString("en") }}
            </span>
            <span v-else class="meter-count">{{ hud.count.toLocaleString("en") }} / {{ hud.most.toLocaleString("en") }}</span>
          </template>
        </div>
        <div v-if="risingShown || !guest" class="meter-track"><div class="meter-fill" :style="{ width: `${(risingShown ? risenShare : share) * 100}%` }" /></div>
      </div>
      <p v-if="came" class="came" data-test="came">{{ came }}</p>
      <Checklist v-if="checklist" :steps="checklist.steps" :finished="checklist.finished" />
      <KeysCard v-if="keysShown" :sections="keySections" />
    </div>

    <LocationBanner :hud="hud" :moving="moving" />

    <div v-if="invitedBy !== null" class="invitation" data-test="invitation">
      <span class="invitation-line">{{ TEXTS.invitation(invitedBy) }}</span>
      <span class="invitation-how">
        <KeyGlyph :name="TEXTS.islandKey" />
        {{ TEXTS.invitationHow }}
      </span>
    </div>

    <div v-if="hud.gameMenu" class="dock"><div v-if="toast" class="toast" data-test="toast">{{ toast }}</div></div>

    <template v-else-if="panel" />

    <div v-else-if="photo.on" class="dock">
      <div v-if="toast" class="toast" data-test="toast">{{ toast }}</div>
      <KeyHints :groups="photoHints" data-test="hints" />
    </div>

    <div v-else-if="hud.building && precise" class="dock">
      <div v-if="toast" class="toast" data-test="toast">{{ toast }}</div>
    </div>

    <template v-else-if="hud.building && !hud.arriving">
      <template v-if="!hud.overview">
        <div class="reticle" :class="{ unfit: (held || group) && !hud.fits }" />
        <template v-if="hud.clearingIsland > 0">
          <HoldRing class="at-reticle" :seconds="hud.clearingIsland" />
          <div class="aim-plate below at-reticle clearing-island" data-test="clearing-island"><span class="aim-name">{{ TEXTS.clearIsland.holding(hud.count) }}</span></div>
        </template>
        <template v-else>
          <HoldRing v-if="hud.removing > 0" :key="hud.holds" class="at-reticle" :class="{ world: hud.clearing }" :seconds="hud.removing" />
          <AimPlates :differs="differs" :piece="aimed" :world="hud.world" :clearing="hud.clearing" :locked="Boolean(hud.locked)" />
        </template>
      </template>

      <div class="dock">
        <div v-if="toast" class="toast" data-test="toast">{{ toast }}</div>

        <div v-if="hud.gridPicker" class="grid-picker" data-test="grid-picker">
          <span class="grid-picker-title">{{ hud.grid > 0 ? TEXTS.gridPicker.title : TEXTS.gridOff }}</span>
          <span v-for="size in GRID_SIZES" :key="size" class="grid-size" :class="{ picked: size === hud.grid }" :data-size="size">
            <span class="grid-size-step">{{ TEXTS.gridPicker.metres(stepMetres(size)) }}</span>
            <span class="grid-size-name">{{ TEXTS.gridPicker.sizes[size] }}</span>
          </span>
          <span class="grid-picker-how"><KeyGlyph name="scroll" />{{ TEXTS.gridPicker.how }}<KeyGlyph name="G" /></span>
        </div>

        <div class="hand" data-test="hand">
          <div class="hand-name">
            <span class="hand-before"><span v-if="held && hud.moving && !group" class="hand-moving">{{ TEXTS.moving }}</span></span>
            <span v-if="group" class="hand-title" data-test="group-in-hand">{{ TEXTS.groupInHand(group.name, group.pieces) }}</span>
            <span v-else-if="held" class="hand-title" data-test="hand-name">{{ held.name }}<span v-if="held.o" class="hand-from" data-test="hand-from">{{ held.o }}</span></span>
            <span v-else class="hand-title quiet" data-test="hand-name">{{ TEXTS.emptyHand }}</span>
            <span class="hand-after">
              <span v-if="(held || group) && !hud.fits" class="hand-unfit" data-test="unfit">{{ group ? unfitLine : TEXTS.cannotStand }}</span>
            </span>
          </div>
          <div class="hand-chips" data-test="chips">
            <template v-for="chip in chips" :key="chip.id">
              <span class="hand-chip" :class="{ lit: chip.lit, plain: chip.plain }" :data-chip="chip.id">
                <span class="hint-keys"><KeyGlyph v-for="key in chip.keys" :key="key" :name="key" /></span>
                <span class="hand-chip-name">{{ chip.name }}</span>
                <span v-if="chip.value" class="hand-chip-value">{{ chip.value }}</span>
              </span>
              <span v-if="chip.plain && chips.length > 1" class="hand-rule" />
            </template>
            <KeyHint v-if="resets" class="hand-reset" :hint="TEXTS.acts.reset" data-test="reset-piece" />
          </div>
        </div>

        <div class="bar-row" data-test="bar-row">
          <div class="bar-side before"><KeyHint class="key-plate" :hint="TEXTS.acts.pieces" data-test="pieces-key" /></div>
          <div class="bar" data-test="bar">
            <div class="slot empty-hand" :class="{ picked: !held && !group }" data-test="empty-slot">
              <HandIcon />
              <span class="slot-key">0</span>
            </div>
            <div v-for="(piece, slot) in slots" :key="slot" class="slot" :class="{ picked: slot === hud.slot }">
              <PieceThumb :piece="piece" :thumb-base="catalogue.thumbBase" />
              <span class="slot-key">{{ slot + 1 }}</span>
            </div>
          </div>
          <div class="bar-side after">
            <span class="key-plates">
              <KeyHint v-if="hud.flying" class="key-plate" :hint="flightPace" data-test="flight-pace" />
              <KeyHint v-if="rowHint" class="key-plate quiet" :hint="TEXTS.acts.nextInRow" data-test="next-in-row" />
            </span>
            <span v-if="hud.flying" class="key-plate" data-test="flight-keys">
              <KeyHint v-for="hint in TEXTS.flightHints" :key="hint.does" :hint="hint" />
            </span>
          </div>
        </div>

        <KeyHints :groups="acts" data-test="hints" />
      </div>
    </template>

    <div v-else-if="hud.onIsland && !hud.building && !hud.arriving" class="dock">
      <div v-if="toast" class="toast" data-test="toast">{{ toast }}</div>
      <KeyHints :groups="idleActs" data-test="hints" />
    </div>

    <div v-else-if="toast" class="dock"><div class="toast" data-test="toast">{{ toast }}</div></div>
  </div>
</template>
