// A button of the page held before it acts: for a step that changes the whole island at once, so that a slip of the hand
// does nothing. The button's rim fills meanwhile (.bring-back.holding in style.css, by --hold).
import { onBeforeUnmount, onMounted, ref } from "vue";
import { HOLD_MS } from "./backups.js";

// Held for the whole time, done is called once; let go sooner, nothing happens. The game takes the mouse from the page
// as a load begins: a hold ends there.
export function useHold(done) {
  const holding = ref(false);
  let timer = 0;

  function hold() {
    clearTimeout(timer);
    holding.value = true;
    timer = setTimeout(() => {
      holding.value = false;
      done();
    }, HOLD_MS);
  }

  function letGo() {
    clearTimeout(timer);
    holding.value = false;
  }

  onMounted(() => window.addEventListener("blur", letGo));
  onBeforeUnmount(() => {
    clearTimeout(timer);
    window.removeEventListener("blur", letGo);
  });

  return { holding, hold, letGo };
}
