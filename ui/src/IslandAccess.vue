<script setup>
import { computed, onMounted, ref, watch } from "vue";
import AccessIcon from "./AccessIcon.vue";
import { MODES, MOST_BARS, asksFirst, nameOf } from "./access.js";
import { SOUNDS } from "./sounds.js";
import { TEXTS } from "./texts.js";
import { INVITATION_MINUTES, MOST_CO_BUILDERS } from "./visits.js";

// Who may come to the island, a section of the island's panel for its owner, in one column: a line that says what the
// mode picked lets in, the three modes (private, by invitation, public), who else is on the island (each let build by
// a box that is ticked or not, kicked, or banned after a question in their row), the accounts banned and those who
// build there under two short lists with how many an island keeps, whom to invite of the players connected, a button
// each, a switch that says On or Off for whether co-builders build while the owner is away, and where arrivals stand.
// Each goes to the game, and the card shows what the server says: a mode picked shows once the server has it, as the
// weather does. Who is connected comes with the islands to visit, asked for as the card shows.
const props = defineProps({
  // {ready, access, arrival, coBuildersAlone, barred: [{account, name}], coBuilders: [{account, name, online}],
  // people: [{id, name, role}]} (access.js).
  access: { type: Object, required: true },
  // The islands to visit and the players connected (visits.js).
  visits: { type: Object, default: () => ({ ready: false, islands: [], players: [] }) },
});

// ask: who is connected, with the islands to visit.
const emit = defineEmits(["access", "ask"]);

// A question in place of what the card shows: "mode" before a mode that sends people home, "bar" in a guest's row
// before barring them. One at a time.
const asking = ref({ what: "", mode: "", id: 0 });
const barredOpen = ref(false);
const buildersOpen = ref(false);

// The players invited from this card while it shows: the server answers an invitation only with a refusal.
const invited = ref(new Set());

const note = computed(() => TEXTS.access.modes[props.access.access]?.line ?? "");
const barsFull = computed(() => props.access.barred.length >= MOST_BARS);
const coBuilders = computed(() => props.access.coBuilders ?? []);
const buildersFull = computed(() => coBuilders.value.length >= MOST_CO_BUILDERS);
// A game that does not say it has them build alone, as the server does for an island that never said otherwise.
const alone = computed(() => props.access.coBuildersAlone !== false);

// Whom to invite: the players connected who are not on the island already.
const invitable = computed(() => {
  const here = new Set(props.access.people.map((person) => person.id));
  return props.visits.players.filter((player) => !here.has(player.id));
});

function invite(id) {
  invited.value = new Set([...invited.value, id]);
  emit("access", "invite", String(id));
}

function toggleBuilder(person) {
  emit("access", person.role === "coBuilder" ? "co-builder-off" : "co-builder-on", String(person.id));
}

onMounted(() => emit("ask"));

function cancel() {
  asking.value = { what: "", mode: "", id: 0 };
}

// Esc: a question the card asks is let go, true where there was one.
function back() {
  if (asking.value.what === "") return false;
  cancel();
  return true;
}

defineExpose({ back });

function pick(mode) {
  if (mode === props.access.access) return;
  if (asksFirst(mode, props.access.access, props.access.people)) {
    asking.value = { what: "mode", mode, id: 0 };
    return;
  }

  cancel();
  emit("access", "access", mode);
}

function confirmMode() {
  emit("access", "access", asking.value.mode);
  cancel();
}

function sendHome(id) {
  cancel();
  emit("access", "send-home", String(id));
}

function bar(id) {
  cancel();
  emit("access", "bar", String(id));
}

// A question about a guest who has gone since goes with them. One before a mode goes once the mode would send nobody
// home: the server holds that mode already, or everyone has left, and then the mode picked again goes at once.
watch(
  () => [props.access.access, props.access.people],
  ([now, people]) => {
    if (asking.value.what === "bar" && !people.some((each) => each.id === asking.value.id)) cancel();
    if (asking.value.what === "mode" && !asksFirst(asking.value.mode, now, people)) cancel();
  },
);

watch(
  () => props.access.barred.length,
  (count) => {
    if (count === 0) barredOpen.value = false;
  },
);
</script>

<template>
  <div class="access" data-test="access">
    <p class="section-line" data-test="access-note">{{ note }}</p>
    <div class="access-modes">
      <button
        v-for="mode in MODES"
        :key="mode"
        type="button"
        class="weather-tile access-tile"
        :class="{ picked: access.access === mode }"
        :data-access="mode"
        data-test="access-mode"
        @click="pick(mode)"
      >
        <AccessIcon :access="mode" />
        <span>{{ TEXTS.access.modes[mode].name }}</span>
      </button>
    </div>
    <div v-if="asking.what === 'mode'" class="access-question" data-test="access-question">
      <p>{{ TEXTS.access.modeQuestion[asking.mode](access.people.length) }}</p>
      <div class="backup-actions">
        <button type="button" class="backup-button danger" data-test="access-confirm" @click="confirmMode">{{ TEXTS.access.modeConfirm[asking.mode] }}</button>
        <button type="button" class="backup-button" data-test="access-cancel" @click="cancel">{{ TEXTS.access.cancel }}</button>
      </div>
    </div>

    <div class="access-part">
      <h3>{{ TEXTS.access.here }} <span class="access-count" data-test="access-count">{{ access.people.length }}</span></h3>
      <ul v-if="access.people.length" class="access-people">
        <li v-for="person in access.people" :key="person.id" class="access-person" :data-player="person.id" data-test="access-person">
          <template v-if="asking.what === 'bar' && asking.id === person.id">
            <span class="access-line" data-test="access-bar-question">{{ TEXTS.access.barQuestion(nameOf(person.name)) }}</span>
            <span class="access-buttons">
              <button type="button" class="backup-button danger" data-test="access-bar-confirm" @click="bar(person.id)">{{ TEXTS.access.bar }}</button>
              <button type="button" class="backup-button" data-test="access-cancel" @click="cancel">{{ TEXTS.access.cancel }}</button>
            </span>
          </template>
          <template v-else>
            <span class="access-name" :class="{ quiet: !person.name }">{{ nameOf(person.name) }}</span>
            <span class="access-buttons">
              <button
                type="button"
                class="backup-button toggle"
                :class="{ on: person.role === 'coBuilder' }"
                role="checkbox"
                :aria-checked="person.role === 'coBuilder'"
                :disabled="person.role !== 'coBuilder' && buildersFull"
                :title="person.role !== 'coBuilder' && buildersFull ? TEXTS.access.coBuildersFull(MOST_CO_BUILDERS) : TEXTS.access.coBuilderNote"
                data-test="access-co-builder"
                @click="toggleBuilder(person)"
              >
                <svg class="toggle-box" viewBox="0 0 16 16" aria-hidden="true">
                  <rect x="1.5" y="1.5" width="13" height="13" rx="2.5" />
                  <path v-if="person.role === 'coBuilder'" d="M4.5 8.5l2.5 2.5 4.5-5.5" />
                </svg>
                {{ TEXTS.access.coBuilder }}
              </button>
              <button type="button" class="backup-button" data-test="access-send-home" @click="sendHome(person.id)">{{ TEXTS.access.sendHome }}</button>
              <button
                type="button"
                class="backup-button"
                :disabled="barsFull"
                :title="barsFull ? TEXTS.access.barsFull(MOST_BARS) : ''"
                data-test="access-bar"
                @click="asking = { what: 'bar', mode: '', id: person.id }"
              >
                {{ TEXTS.access.bar }}
              </button>
            </span>
          </template>
        </li>
      </ul>
      <p v-else class="access-nobody" data-test="access-nobody">{{ TEXTS.access.nobody }}</p>

      <template v-if="access.barred.length">
        <button type="button" class="access-barred-toggle" :class="{ open: barredOpen }" data-test="access-barred" @click="barredOpen = !barredOpen">
          <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9 6l6 6-6 6" /></svg>
          {{ TEXTS.access.barred(access.barred.length, MOST_BARS) }}
        </button>
        <ul v-if="barredOpen" class="access-people barred">
          <li v-for="each in access.barred" :key="each.account" class="access-person" data-test="access-bar-row">
            <span class="access-name" :class="{ quiet: !each.name }">{{ nameOf(each.name) }}</span>
            <span class="access-buttons">
              <button type="button" class="backup-button" data-test="access-unbar" @click="emit('access', 'unbar', each.account)">{{ TEXTS.access.unbar }}</button>
            </span>
          </li>
        </ul>
      </template>

      <template v-if="coBuilders.length">
        <button type="button" class="access-barred-toggle" :class="{ open: buildersOpen }" data-test="access-co-builders" @click="buildersOpen = !buildersOpen">
          <svg viewBox="0 0 24 24" aria-hidden="true"><path d="M9 6l6 6-6 6" /></svg>
          {{ TEXTS.access.coBuilders(coBuilders.length, MOST_CO_BUILDERS) }}
        </button>
        <ul v-if="buildersOpen" class="access-people barred">
          <li v-for="each in coBuilders" :key="each.account" class="access-person" :class="{ offline: !each.online }" data-test="access-co-builder-row">
            <span class="access-name" :class="{ quiet: !each.name || !each.online }">
              {{ nameOf(each.name) }}<span v-if="!each.online" class="access-offline">{{ TEXTS.access.offline }}</span>
            </span>
            <span class="access-buttons">
              <button type="button" class="backup-button" data-test="access-take-off" @click="emit('access', 'co-builder-remove', each.account)">
                {{ TEXTS.access.takeOff }}
              </button>
            </span>
          </li>
        </ul>
      </template>
    </div>

    <div class="access-part" data-test="access-invite-part">
      <h3>{{ TEXTS.access.invite }}</h3>
      <p v-if="!visits.ready" class="access-nobody" data-test="access-players-unread">{{ TEXTS.access.playersUnread }}</p>
      <p v-else-if="invitable.length === 0" class="access-nobody" data-test="access-nobody-online">{{ TEXTS.access.nobodyOnline }}</p>
      <template v-else>
        <p v-if="access.access === 'private'" class="access-line" data-test="access-invite-private">{{ TEXTS.access.invitePrivate }}</p>
        <ul class="access-people invite-list">
          <li v-for="player in invitable" :key="player.id" class="access-person" :data-player="player.id" data-test="access-invite-row">
            <span class="access-name" :class="{ quiet: !player.name }">{{ nameOf(player.name) }}</span>
            <span class="access-buttons">
              <button
                type="button"
                class="backup-button"
                :disabled="access.access === 'private' || invited.has(player.id)"
                data-test="access-invite"
                @click="invite(player.id)"
              >
                {{ invited.has(player.id) ? TEXTS.access.invited(INVITATION_MINUTES) : TEXTS.access.invite }}
              </button>
            </span>
          </li>
        </ul>
      </template>
    </div>

    <div class="access-part access-switch" data-test="access-alone-part">
      <span class="access-switch-name" data-test="access-alone-name">{{ TEXTS.access.alone }}</span>
      <button
        type="button"
        class="switch"
        :class="{ on: alone }"
        role="switch"
        :aria-checked="alone"
        :aria-label="TEXTS.access.alone"
        :data-sound="alone ? SOUNDS.chipOff : SOUNDS.chipOn"
        data-test="access-alone"
        @click="emit('access', 'co-builders-alone', alone ? 'off' : 'on')"
      >
        <span class="switch-track"><span class="switch-knob" /></span>
        <span class="switch-word" data-test="access-alone-word">{{ alone ? TEXTS.access.on : TEXTS.access.off }}</span>
      </button>
    </div>

    <div class="access-part access-arrival">
      <h3>{{ TEXTS.access.arrival }} <span class="access-where" data-test="arrival-line">{{ access.arrival ? TEXTS.access.arrivalSet : TEXTS.access.arrivalMiddle }}</span></h3>
      <div class="backup-actions">
        <button type="button" class="backup-button main" data-test="arrival-set" @click="emit('access', 'arrival', '')">{{ TEXTS.access.arriveHere }}</button>
        <button v-if="access.arrival" type="button" class="backup-button" data-test="arrival-reset" @click="emit('access', 'reset-arrival', '')">
          {{ TEXTS.access.reset }}
        </button>
      </div>
    </div>
  </div>
</template>
