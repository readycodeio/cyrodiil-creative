<script setup>
import { computed } from "vue";
import { nameOf } from "./access.js";
import { TEXTS } from "./texts.js";

// The island the player is on, away from home, at the top of the island's panel under the way home: one line that says
// what the player is on it (a guest, or a co-builder, who reads there whether its owner is here, so whether they build
// now), and under whose island it is, who else is on it and what each is there.
const props = defineProps({
  // The HUD's state: role, owner, mayBuild.
  hud: { type: Object, required: true },
  // Who else is on the island (access.js).
  people: { type: Array, default: () => [] },
});

const line = computed(() => {
  if (props.hud.role !== "coBuilder") return TEXTS.here.guest;
  return props.hud.mayBuild ? TEXTS.here.building(props.hud.owner) : TEXTS.here.waiting(props.hud.owner);
});
</script>

<template>
  <div class="here" data-test="here">
    <p class="section-line" :class="{ building: hud.role === 'coBuilder' && hud.mayBuild }" data-test="here-line">{{ line }}</p>
    <div class="access-part here-people">
      <h3><span data-test="here-whose">{{ TEXTS.here.people(hud.owner) }}</span> <span class="access-count" data-test="island-here">{{ people.length }}</span></h3>
      <ul v-if="people.length" class="access-people">
        <li v-for="person in people" :key="person.id" class="access-person" :data-player="person.id" data-test="here-person">
          <span class="access-name" :class="{ quiet: !person.name }">{{ nameOf(person.name) }}</span>
          <span v-if="TEXTS.here.roles[person.role]" class="person-role" :class="person.role">{{ TEXTS.here.roles[person.role] }}</span>
        </li>
      </ul>
      <p v-else class="access-nobody">{{ TEXTS.here.nobody }}</p>
    </div>
  </div>
</template>
