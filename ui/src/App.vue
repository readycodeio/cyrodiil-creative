<script setup>
import { computed, onBeforeUnmount, onMounted, provide, reactive, ref, shallowRef, watch } from "vue";
import { NO_ACCESS } from "./access.js";
import { NO_SLOT, SLOTS, findSlotFor, loadBar, saveBar, withSlot } from "./bar.js";
import Catalogue from "./Catalogue.vue";
import { watchGameCursor } from "./cursor.js";
import { USUAL_PACE, loadPace, savePace } from "./flight.js";
import GuideCard from "./GuideCard.vue";
import { aimedName, differsLine } from "./hand.js";
import { CHECKLIST_GLOW_MS, GUIDES, NO_GUIDES, WELCOME_AFTER_MS, checklistBegins, checklistSteps, locationNow, welcomeNow } from "./guides.js";
import Hud from "./Hud.vue";
import IslandPanel from "./IslandPanel.vue";
import LocationChooser from "./LocationChooser.vue";
import { MOVING_MS, SCRATCH } from "./locations.js";
import Overview from "./Overview.vue";
import { HELD_FROM_BEFORE_MS, PANEL_SIDE, takesWords } from "./panel.js";
import Photo from "./Photo.vue";
import { NO_PHOTO } from "./photo.js";
import { indexByKey, prepare } from "./pieces.js";
import Precise from "./Precise.vue";
import { SOUNDS, hearPage } from "./sounds.js";
import { TEXTS } from "./texts.js";
import { NO_VISITS } from "./visits.js";

const props = defineProps({ bridge: { type: Object, required: true } });

// How long a line for the builder stays, in milliseconds.
const TOAST_MS = 3500;

const hud = reactive({
  building: false,
  onIsland: false,
  mayBuild: false,
  // What the player is on the island: "owner", "guest" or "coBuilder", and the owner's nickname.
  role: "owner",
  owner: "",
  weather: "",
  // How many hours the island's sky is ahead of the world's clock, 0 for the world's own time.
  hourShift: 0,
  // The ground the island's slab is laid with, by the server's key, "" for the plain slab.
  ground: "",
  // The location the island stands at, by the server's key, "" for from scratch.
  location: SCRATCH,
  // How big the island is, by the server's key, "" for the usual size, and every size it can have: {key, side, outside}.
  size: "",
  sizes: [],
  flying: false,
  // The player is off the island they are on, their own or another's: travelled by the game's map, or flown away.
  off: false,
  // How fast the player flies, in percent of the flight's own speeds (flight.js).
  pace: USUAL_PACE,
  // The view from above is on: the page has the mouse and keys, and the cursor is the tool's aim.
  overview: false,
  slot: NO_SLOT,
  held: "",
  count: 0,
  standing: 0,
  rising: false,
  most: 0,
  grid: 1,
  // Whether the grid's lines are drawn in the world round the piece in hand.
  gridLines: true,
  // G is held past a moment: the grid's sizes show over the bar, and the wheel goes through them.
  gridPicker: false,
  axis: "Yaw",
  // How the piece in hand holds to the surface the aim is on: "Off", "StandOn" or "BackTo".
  surface: "Off",
  scale: 1,
  lift: 0,
  // Alt holds the height of what is in hand, and the height it is held at, over the island's ground, in centimetres.
  locked: false,
  level: 0,
  // The piece in hand leans, and the piece of the island the aim is on, by its key, "" for none.
  tipped: false,
  aimed: "",
  fits: true,
  moving: false,
  // The right mouse button is held on a piece to take it away: how long the hold takes, in seconds, 0 for none. And
  // how many such holds began: held on, the button takes one piece after another, each after a hold of its own.
  removing: 0,
  holds: 0,
  // Ctrl and Delete are held: how long until every piece of the island goes, in seconds, 0 while they are not.
  clearingIsland: 0,
  // The surroundings, the game's own things at the island's place: whether the aim is on one the hold would take
  // (world), whether the hold that runs is on one (clearing), and how many are removed there, of how many at most.
  world: false,
  clearing: false,
  cleared: 0,
  mostCleared: 0,
  group: "",
  groupPieces: 0,
  hidden: false,
  // For the guides: a menu of the game's own or the chat's line is up, and how many times the builder placed and
  // turned since the game started.
  menu: false,
  placings: 0,
  turns: 0,
});

// The pictures the game drew of pieces the catalog has none of (the parts of the house kits), by key, and the keys
// asked for already: a picture is asked for once, when a tile first shows the piece.
const pictures = reactive(new Map());
const asked = new Set();
provide("pictures", {
  drawn: pictures,
  ask(key) {
    if (asked.has(key)) return;
    asked.add(key);
    props.bridge.askPicture(key);
  },
});

// What is done on the page and heard, by a sound's name (sounds.js): the game plays it.
const sound = (name) => props.bridge.sound(name);
provide("sound", sound);
let stopHearing = null;

// The account's piece lists as the game says them: the catalogue's Favourites and Recently used.
const account = reactive({ ready: false, favourites: [], recent: [] });

// The account's saved groups as the game says them, the newest first.
const groups = reactive({ ready: false, groups: [] });

// What the builder did with a saved group. Taken in hand, the catalogue closes, so the group hangs at the crosshair.
function group(action, id, name) {
  props.bridge.group(action, id, name);
  if (action === "take") props.bridge.closeCatalogue();
}

// The island's backups as the game says them, each slot's age turned into the moment it was saved; received counts
// the game's messages, so a slot just saved stamps once. And how many times a backup was brought back, for the island
// card's word.
const backups = reactive({ ready: false, saved: 0, pieces: 0, received: 0, slots: [] });
const broughtBack = ref(0);

function takeBackups(state) {
  const at = Date.now();
  Object.assign(backups, {
    ...state,
    received: backups.received + 1,
    slots: state.slots.map((slot) => ({ ...slot, savedAt: at - slot.age * 1000 })),
  });
}

// What the owner did on the card. Bringing a backup back closes the panel: the island rises anew over the whole
// screen, and its card says so.
function backup(action, slot, note) {
  props.bridge.backup(action, slot, note);
  if (action === "bring-back") props.bridge.closeCatalogue();
}

// The owner brings back everything of the game's own that was removed at the island's place: the panel closes, so
// they see all of the place stand again.
function surroundings(action) {
  props.bridge.surroundings(action);
  if (action === "bring-back") props.bridge.closeCatalogue();
}

// The owner takes every piece off the island: the panel closes on the island empty, and a line says how they come back.
function clearIsland() {
  props.bridge.clearIsland();
  props.bridge.closeCatalogue();
}

// Who may come to the island as the game says it, for its owner, and who else is on it for anyone (access.js).
const access = reactive({ ...NO_ACCESS });

// The islands the player may visit and the players connected (visits.js), and the last invitation: by whom, and a count
// so the same owner inviting again shows the line again.
const visits = reactive({ ...NO_VISITS });
const invitation = ref({ name: "", count: 0 });

// A visit, the way home and the way back onto the island one is on close the panel: the game loads there.
function visit(action, value) {
  props.bridge.visit(action, value);
  if (action !== "ask") props.bridge.closeCatalogue();
}

// The location the owner moved the island to, by its key, from the moment they did until the game shows the island
// there (it loads in between), null otherwise. Nothing else rises meanwhile, and the HUD says where the island goes.
// A move the server refused is said by its line, and the wait ends by itself.
const moving = ref(null);
let movingTimer = 0;

// The owner moves the island: the panel closes, and the game of everyone on the island loads at the place. The place
// the island stands at already moves nothing.
function moveIsland(location) {
  if (location === (hud.location ?? SCRATCH)) return;
  props.bridge.setLocation(location);
  if (catalogueOpen.value) props.bridge.closeCatalogue();
  moving.value = location;
  clearTimeout(movingTimer);
  movingTimer = setTimeout(() => (moving.value = null), MOVING_MS);
}

watch(
  () => hud.location,
  (location) => {
    if (moving.value === null || location !== moving.value) return;
    moving.value = null;
    clearTimeout(movingTimer);
  },
);

// The page's two surfaces that take the mouse and keys, one at a time. The game says which as it opens one (Tab for
// the pieces, O for the island), and the page goes from one to the other itself: "pieces" is the Pieces window
// (Catalogue.vue), "island" and "visit" the two tabs of the island's panel (IslandPanel.vue). The panel's open section
// is kept while it is closed, "" for none, as every row is the first time: the rows then say how the island stands.
const catalogueOpen = ref(false);
const catalogueTab = ref("pieces");
const islandSection = ref("");

// The Pieces window is there for one who builds now. Asked for without that, the island's panel shows.
const piecesOffered = computed(() => Boolean(hud.mayBuild && hud.building));
const surface = computed(() => {
  if (!catalogueOpen.value) return "";
  return catalogueTab.value === "pieces" && piecesOffered.value ? "pieces" : "panel";
});
const piecesOpen = computed(() => surface.value === "pieces");
const panelOpen = computed(() => surface.value === "panel");
const panelTab = computed({
  get: () => (catalogueTab.value === "visit" ? "visit" : "island"),
  set: (tab) => (catalogueTab.value = tab),
});

// The panel shows the places an island can stand at, wide over the game: the HUD goes under it, as under the pieces.
const panelWide = ref(false);
const panel = ref(null);

// What the Pieces window showed as it last closed (the pack, the words searched, the chips, how far the grid was
// scrolled), null before the first time: the window is made anew at each opening, and opens as it was left.
const piecesKept = shallowRef(null);

// The keys heard down since a surface opened and not up yet: the game's browser says a held key down again and again,
// never as a repeat, and a key acts once a press. And the keys held from before the game opened the surface: one
// first heard down in the surface's first moment (panel.js) that was not heard to come up since.
const keysDown = new Set();
const keysReleased = new Set();
const heldFromBefore = new Set();
let keysArmed = false;
let armTimer = 0;

function openCatalogue(open, tab) {
  if (open && tab) catalogueTab.value = tab;
  if (open !== catalogueOpen.value) {
    keysDown.clear();
    keysReleased.clear();
    heldFromBefore.clear();
    keysArmed = false;
    clearTimeout(armTimer);
    if (open) armTimer = setTimeout(() => (keysArmed = true), HELD_FROM_BEFORE_MS);
  }

  if (!open) panelWide.value = false;
  catalogueOpen.value = open;
}

// The card of all keys, which H brings up and puts away: down as the page starts. The precise tool and the photo mode
// show their own keys, so H does nothing there, and the card goes as either comes on. The page once kept whether its
// hints were hidden on this machine: that word is cleared.
const keysOpen = ref(false);
localStorage.removeItem("creative.hintsHidden");

function toggleKeys() {
  if (precise.value.on || photo.value.on) return;
  keysOpen.value = !keysOpen.value;
  sound(keysOpen.value ? SOUNDS.chipOn : SOUNDS.chipOff);
}

// The precise tool as the game says it, whole anew with every message, and the island's pieces for its list.
const precise = shallowRef({ on: false });
const islandPieces = shallowRef([]);

// The photo mode as the game says it, whole anew with every message, and its looks, said once (photo.js).
const photo = shallowRef(NO_PHOTO);
const photoLooks = shallowRef([]);

watch(
  () => Boolean(precise.value.on) || Boolean(photo.value.on),
  (own) => own && (keysOpen.value = false),
);

const bar = ref(loadBar());

// The pace of the flight as it was last left, said to the game as the page loads, and kept again whenever the player
// changes it. The first the game says is what it had before it heard, and no change.
const keptPace = loadPace();
let paceHeard = null;

function takePace(pace) {
  if (pace === undefined || pace === paceHeard) return;
  if (paceHeard !== null) savePace(pace);
  paceHeard = pace;
}

// The guides the account has seen as the game says them (guides.js), and those seen here since the page loaded: a guide
// is only ever seen, so the game's word on its way as a card closed does not show the card again.
const guides = reactive({ ...NO_GUIDES });
const seenHere = reactive(new Set());
const seen = computed(() => [...new Set([...guides.seen, ...seenHere])]);

// A guide seen already, by the game's word or here, is not said again.
function markSeen(guide) {
  if (seen.value.includes(guide)) return;
  seenHere.add(guide);
  props.bridge.seeGuide(guide);
}

// The guide's card that is up: its guide, and whether it was asked for again from a "?". The game holds the mouse and
// keys for the page while one is up, and the welcome rises with a sound the first time only. Closed, a card the player
// has read is seen for good, one from a "?" too if it was not seen yet: the welcome read there would rise again.
const card = ref(null);

function raiseCard(guide, again) {
  if (card.value) return;
  card.value = { guide, again };
  props.bridge.card(guide, true, again);
}

function closeCard() {
  const shown = card.value;
  if (!shown) return;
  card.value = null;
  props.bridge.card(shown.guide, false, shown.again);
  markSeen(shown.guide);
  // The checklist is a new island's first steps: one who read the welcome over an island they built on has taken them.
  if (shown.guide === GUIDES.welcome && hud.count > 0) markSeen(GUIDES.checklist);
}

// A card whose tool closed under it goes unseen: it rises again when it is due again. One that came over a menu of the
// game's own goes the same way, but the game never held the input for it (CardAway), so nothing is said back.
function dropCard() {
  const shown = card.value;
  if (!shown) return;
  card.value = null;
  props.bridge.card(shown.guide, false, shown.again);
}

// What else the page shows now, which a card waits for.
const busy = computed(() => ({
  catalogueOpen: catalogueOpen.value,
  preciseOn: Boolean(precise.value.on),
  cardUp: card.value !== null,
  moving: moving.value !== null,
  photoOn: Boolean(photo.value.on),
}));

// The welcome, after a moment of open sky on the owner's own island as it stands, the first time for the account,
// whether the island is new or built on. It is the first thing a new owner meets.
const welcome = computed(() => welcomeNow({ ready: guides.ready, seen: seen.value, hud, ...busy.value }));
let welcomeTimer = 0;
watch(
  welcome,
  (now) => {
    clearTimeout(welcomeTimer);
    if (now === "show") welcomeTimer = setTimeout(() => welcome.value === "show" && raiseCard(GUIDES.welcome, false), WELCOME_AFTER_MS);
  },
  { immediate: true },
);

// Where to build, asked of an owner on an island with no pieces once the account has seen the welcome: a moment after
// the welcome is closed, as long as the welcome itself waits for open sky, and never in the frame it closes in. An
// account that saw the welcome earlier is asked a moment after the island stands. From scratch, or Esc, leaves the
// island where it stands; a place chosen moves it there, through a load of the game.
const locationCard = computed(() => locationNow({ ready: guides.ready, seen: seen.value, hud, ...busy.value }));
let locationTimer = 0;
watch(
  locationCard,
  (now) => {
    clearTimeout(locationTimer);
    if (now === "show") locationTimer = setTimeout(() => locationCard.value === "show" && raiseCard(GUIDES.location, false), WELCOME_AFTER_MS);
  },
  { immediate: true },
);

// The card closes and the island sets out in one step, so the checklist never sees the choice made and the island
// not yet on its way.
function chooseLocation(location) {
  closeCard();
  moveIsland(location);
}

// The precise tool's card, as the tool first opens with the page holding the mouse.
const preciseCardDue = computed(
  () => guides.ready && !seen.value.includes(GUIDES.precise) && Boolean(precise.value.on) && !precise.value.looking && card.value === null,
);
watch(preciseCardDue, (due) => due && raiseCard(GUIDES.precise, false));
watch(
  () => precise.value.on,
  (on) => !on && card.value?.guide === GUIDES.precise && dropCard(),
);

// The checklist: where the game's counts stood as it began, whether the catalogue opened since, whether all of it is
// done (seen for good then), and whether it glows on its way out. It begins once where to build is settled: at once
// on Esc or from scratch, and for a place chosen once the game shows the island there, after its load. The game half
// makes the page once (BuildOverlay), so the page is the same after a load, and a checklist begun before a later
// move of the island stays as it was.
const checklist = reactive({ begun: null, catalogue: false, finished: false, glowing: false });
let checklistTimer = 0;
const checklistDue = computed(() =>
  checklistBegins({ ready: guides.ready, seen: seen.value, hud, cardUp: card.value !== null, moving: moving.value !== null }),
);
watch(
  checklistDue,
  (due) => {
    if (!due || checklist.begun) return;
    Object.assign(checklist, { begun: { placings: hud.placings ?? 0, turns: hud.turns ?? 0 }, catalogue: false, finished: false, glowing: false });
  },
  { immediate: true },
);
watch(piecesOpen, (open) => {
  if (open && checklist.begun && hud.role === "owner") checklist.catalogue = true;
});
const checklistDone = computed(() => (checklist.begun ? checklistSteps(checklist.begun, hud, checklist.catalogue) : []));
watch(
  () => checklistDone.value.length > 0 && checklistDone.value.every((step) => step.done),
  (all) => {
    if (!all || checklist.finished) return;
    checklist.finished = true;
    markSeen(GUIDES.checklist);
  },
);
// On the owner's own island, over the building view: the precise tool has a panel of its own there.
const checklistOn = computed(() => Boolean(checklist.begun) && hud.onIsland && hud.role === "owner" && !precise.value.on);
// It glows where it is seen: done under the open catalogue, L, a menu or a card, or in the precise tool or the photo
// mode, it glows once the HUD shows it again, and goes after.
watch(
  () => checklist.finished && checklistOn.value && !catalogueOpen.value && !hud.hidden && !hud.menu && !photo.value.on && card.value === null,
  (seenNow) => {
    if (!seenNow || checklist.glowing) return;
    checklist.glowing = true;
    checklistTimer = setTimeout(() => Object.assign(checklist, { begun: null, finished: false, glowing: false }), CHECKLIST_GLOW_MS);
  },
);
const checklistShown = computed(() => (checklistOn.value ? { steps: checklistDone.value, finished: checklist.glowing } : null));

const toast = ref("");
// The catalogue's data: about 9,000 pieces, read once and never changed, so nothing of it needs to be reactive.
const catalogue = shallowRef({ pieces: [], packs: [], effects: null, thumbBase: "", index: new Map() });

let toastTimer = 0;

// A line by its code, and of a code that names a player (the owner who sent the player home), with their name.
function showToast(code, name) {
  const text = TEXTS.toasts[code];
  toast.value = typeof text === "function" ? text(name ?? "") : (text ?? code);
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => (toast.value = ""), TOAST_MS);
}

function setBar(keys) {
  bar.value = keys;
  saveBar(keys);
  props.bridge.setBar(keys);
}

// A piece out of the catalogue goes to the picked slot and into the hand. Kept open, the next slot is picked, so a
// bar is filled with one click a piece.
function pick(key, keepOpen) {
  const slot = findSlotFor(bar.value, hud.slot);
  setBar(withSlot(bar.value, slot, key));
  if (keepOpen) {
    props.bridge.selectSlot((slot + 1) % SLOTS);
    return;
  }

  props.bridge.selectSlot(slot);
  props.bridge.closeCatalogue();
}

function clearSlot(slot) {
  setBar(withSlot(bar.value, slot, ""));
}

// The keys of the open surface. Each acts once a press, however often the game's browser says it down.
// Esc closes the top layer: what the panel has open first (a question, the places), then the surface, never the game.
// Tab is the pieces' key: it closes their window, and from the island's panel it goes to them, or closes the panel
// where there are none to go to (not building, a guest: there Tab opened it).
// O is the island's key: it closes the panel it opened. Not from a text field, where it is a letter, and not the
// press that opened the panel, still held: the game heard that one, and the page hears it said down again.
let pressedAgain = false;

function onKeyDownFirst(event) {
  pressedAgain = false;
  if (!catalogueOpen.value) return;
  const key = event.key.toLowerCase();
  pressedAgain = keysDown.has(key) || event.repeat;
  keysDown.add(key);
  if (!keysArmed && !pressedAgain && !keysReleased.has(key)) heldFromBefore.add(key);
}

function onKeyDown(event) {
  if (!catalogueOpen.value) return;
  const key = event.key.toLowerCase();
  if (key === "escape") {
    event.preventDefault();
    if (pressedAgain) return;
    if (panelOpen.value && panel.value?.back()) return;
    props.bridge.closeCatalogue();
  } else if (key === "tab") {
    event.preventDefault();
    if (pressedAgain) return;
    if (panelOpen.value && piecesOffered.value) showPieces();
    else props.bridge.closeCatalogue();
  } else if (key === "o" && panelOpen.value && !event.ctrlKey && !event.altKey && !event.metaKey) {
    if (takesWords(document.activeElement)) return;
    event.preventDefault();
    if (pressedAgain || heldFromBefore.has(key)) return;
    props.bridge.closeCatalogue();
  }
}

function onKeyUp(event) {
  const key = event.key.toLowerCase();
  keysDown.delete(key);
  heldFromBefore.delete(key);
  if (catalogueOpen.value) keysReleased.add(key);
}

// The game took the keyboard from the page (a load, another program in front): a key that was down comes up unheard.
function onBlur() {
  keysDown.clear();
}

// From the island's panel to the Pieces window and back, by the page itself: the game has the surface open already.
function showPieces() {
  panelWide.value = false;
  catalogueTab.value = "pieces";
}

function showIsland() {
  catalogueTab.value = "island";
}

onMounted(async () => {
  props.bridge.onHud((state) => {
    Object.assign(hud, state);
    takePace(state.pace);
  });
  props.bridge.onCatalogue(openCatalogue);
  props.bridge.onToast(showToast);
  props.bridge.onPrecise((state) => (precise.value = state));
  props.bridge.onPrecisePieces((pieces) => (islandPieces.value = pieces));
  props.bridge.onAccount((lists) => Object.assign(account, lists));
  props.bridge.onBackups(takeBackups);
  props.bridge.onBroughtBack(() => broughtBack.value++);
  props.bridge.onGroups((state) => Object.assign(groups, state));
  props.bridge.onAccess((state) => Object.assign(access, state));
  props.bridge.onIslands((state) => Object.assign(visits, state));
  props.bridge.onInvited((name) => (invitation.value = { name: name ?? "", count: invitation.value.count + 1 }));
  props.bridge.onPicture((key, picture) => pictures.set(key, picture));
  props.bridge.onToggleKeys(toggleKeys);
  props.bridge.onGuides((state) => Object.assign(guides, state));
  props.bridge.onCardAway(() => (card.value = null));
  props.bridge.onPhoto((state) => (photo.value = state));
  props.bridge.onPhotoLooks((looks) => (photoLooks.value = looks));
  watchGameCursor(props.bridge.reportCursor);
  stopHearing = hearPage(document, sound);
  // The first listener hears every key as it goes down the page, before whatever takes it (a note's box, the places).
  window.addEventListener("keydown", onKeyDownFirst, true);
  window.addEventListener("keydown", onKeyDown);
  window.addEventListener("keyup", onKeyUp, true);
  window.addEventListener("blur", onBlur);
  props.bridge.signalReady();
  props.bridge.setBar(bar.value);
  props.bridge.setPace(keptPace);

  // The catalogue is a file of the page's own: one that does not load leaves the page without pieces, and says why
  // where a page's errors are read.
  try {
    const data = (await import("./data/catalogue.json")).default;
    // An effect says where it is from as a piece of a set does: by the name of its own place.
    const pieces = prepare(data.pieces, [...data.packs, data.effects]);
    catalogue.value = { pieces, packs: data.packs, effects: data.effects, thumbBase: data.thumbBase, index: indexByKey(pieces) };
  } catch (error) {
    console.error("The catalogue did not load.", error);
  }
});

onBeforeUnmount(() => {
  window.removeEventListener("keydown", onKeyDownFirst, true);
  window.removeEventListener("keydown", onKeyDown);
  window.removeEventListener("keyup", onKeyUp, true);
  window.removeEventListener("blur", onBlur);
  stopHearing?.();
  clearTimeout(armTimer);
  clearTimeout(toastTimer);
  clearTimeout(welcomeTimer);
  clearTimeout(locationTimer);
  clearTimeout(movingTimer);
  clearTimeout(checklistTimer);
});
</script>

<template>
  <Hud
    :hud="hud"
    :bar="bar"
    :catalogue="catalogue"
    :toast="toast"
    :dimmed="piecesOpen || panelWide"
    :panel="panelOpen ? PANEL_SIDE : ''"
    :precise="precise.on"
    :keys-open="keysOpen && card === null"
    :brought-back="broughtBack"
    :access="access"
    :invitation="invitation"
    :checklist="checklistShown"
    :moving="moving"
    :photo="photo"
  />
  <Photo v-if="photo.on && !hud.hidden" :state="photo" :looks="photoLooks" :site="catalogue.thumbBase" />
  <Overview
    v-if="hud.overview && hud.building && !precise.on"
    :covered="catalogueOpen || card !== null"
    :removing="hud.removing ?? 0"
    :holds="hud.holds ?? 0"
    :world="hud.world ?? false"
    :clearing="hud.clearing ?? false"
    :locked="Boolean(hud.locked)"
    :differs="differsLine(hud)"
    :aimed="aimedName(catalogue, hud)"
    @do="(action, numbers) => bridge.overview(action, numbers)"
    @slot="(slot) => bridge.selectSlot(slot)"
    @keys="toggleKeys"
  />
  <Precise
    v-if="precise.on"
    :state="precise"
    :pieces="islandPieces"
    :catalogue="catalogue"
    :groups="groups"
    @do="(action, numbers) => bridge.precise(action, numbers)"
    @save-group="(name) => bridge.group('save', 0, name)"
    @guide="raiseCard(GUIDES.precise, true)"
  />
  <Catalogue
    v-if="piecesOpen"
    :catalogue="catalogue"
    :bar="bar"
    :picked-slot="hud.slot"
    :away="hud.role !== 'owner'"
    :account="account"
    :groups="groups"
    :toast="toast"
    :kept="piecesKept"
    @keep="(state) => (piecesKept = state)"
    @pick="pick"
    @select-slot="(slot) => bridge.selectSlot(slot)"
    @clear-slot="clearSlot"
    @close="bridge.closeCatalogue()"
    @favourite="(key, on) => bridge.setFavourite(key, on)"
    @group="group"
    @island="showIsland"
    @guide="raiseCard(GUIDES.welcome, true)"
  />
  <IslandPanel
    v-if="panelOpen"
    ref="panel"
    :role="hud.role"
    :owner="hud.owner"
    :may-build="hud.mayBuild"
    :off="hud.off ?? false"
    :pieces-offered="piecesOffered"
    :weather="hud.weather"
    :hour-shift="hud.hourShift ?? 0"
    :ground="hud.ground ?? ''"
    :location="hud.location ?? ''"
    :pieces="hud.count ?? 0"
    :most="hud.most ?? 0"
    :size="hud.size ?? ''"
    :sizes="hud.sizes ?? []"
    :cleared="hud.cleared ?? 0"
    :most-cleared="hud.mostCleared ?? 0"
    :picture-site="catalogue.thumbBase"
    :backups="backups"
    :access="access"
    :visits="visits"
    :toast="toast"
    v-model:tab="panelTab"
    v-model:section="islandSection"
    @update:wide="(shown) => (panelWide = shown)"
    @close="bridge.closeCatalogue()"
    @pieces="showPieces"
    @weather="(weather) => bridge.setWeather(weather)"
    @hour="(hour) => bridge.setHour(hour)"
    @ground="(ground) => bridge.setGround(ground)"
    @location="moveIsland"
    @surroundings="surroundings"
    @clear="clearIsland"
    @size="(size) => bridge.setSize(size)"
    @backup="backup"
    @access="(action, value) => bridge.access(action, value)"
    @visit="visit"
    @guide="raiseCard(GUIDES.welcome, true)"
  />
  <Transition name="guide">
    <LocationChooser v-if="card && card.guide === GUIDES.location" key="location" :location="hud.location ?? ''" :site="catalogue.thumbBase" @choose="chooseLocation" />
    <GuideCard v-else-if="card" :key="card.guide" :guide="card.guide" :again="card.again" @close="closeCard" />
  </Transition>
</template>
