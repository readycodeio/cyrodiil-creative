<script setup>
import { computed } from "vue";
import { nameOf } from "./access.js";
import { TEXTS } from "./texts.js";
import { islandName } from "./visits.js";

// The island the player is on, away from home, a section of the Islands tab: whose it is, who else is on it and what
// each is there, and what the player may do on it. A co-builder reads whether its owner is here, so whether they build.
const props = defineProps({
  // The HUD's state: role, owner, mayBuild.
  hud: { type: Object, required: true },
  // Who else is on the island (access.js).
  people: { type: Array, default: () => [] },
});

const line = computed(() => {
  if (props.hud.role !== "coBuilder") return TEXTS.here.note.guest;
  return props.hud.mayBuild ? TEXTS.here.building(props.hud.owner) : TEXTS.here.waiting(props.hud.owner);
});
</script>

<template>
  <section class="setting here" data-test="here">
    <h2>{{ islandName(hud.owner) }}</h2>
    <p class="setting-note" :class="{ building: hud.role === 'coBuilder' && hud.mayBuild }" data-test="here-line">{{ line }}</p>
    <div class="access-part here-people">
      <h3>{{ TEXTS.here.people }} <span class="access-count">{{ people.length }}</span></h3>
      <ul v-if="people.length" class="access-people">
        <li v-for="person in people" :key="person.id" class="access-person" :data-player="person.id" data-test="here-person">
          <span class="access-name" :class="{ quiet: !person.name }">{{ nameOf(person.name) }}</span>
          <span v-if="TEXTS.here.roles[person.role]" class="person-role" :class="person.role">{{ TEXTS.here.roles[person.role] }}</span>
        </li>
      </ul>
      <p v-else class="access-nobody">{{ TEXTS.here.nobody }}</p>
    </div>
  </section>
</template>
