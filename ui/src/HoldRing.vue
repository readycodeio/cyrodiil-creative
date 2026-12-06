<script setup>
// The ring of a hold: it closes round the aim over the time the hold takes, and what is held on happens as it meets
// its start. The game times the hold and says only how long it takes: the ring is drawn by its own clock from the
// moment it shows, so the two agree to within a frame.
defineProps({
  // How long the hold takes, in seconds.
  seconds: { type: Number, required: true },
});
</script>

<template>
  <svg class="hold-ring" viewBox="0 0 48 48" :style="{ '--hold': `${seconds}s` }" aria-hidden="true" data-test="hold-ring">
    <circle class="hold-ring-track" cx="24" cy="24" r="20" />
    <circle class="hold-ring-fill" cx="24" cy="24" r="20" pathLength="100" />
  </svg>
</template>
