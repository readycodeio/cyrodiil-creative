// What is heard on the page. The page plays nothing itself: it says a sound's name to the game (BuildSounds.cs), which
// plays one of the game's own interface sounds, so the page sounds as the game's menus do and follows the game's
// volume. The names are the game half's (BuildSound).
//
// Most of the page needs no word of its own: a press of any button is heard as "press", and the mouse coming onto one
// as "hover". An element says otherwise with data-sound: another name, or nothing ("") where the game half sounds
// already (a piece taken, the catalogue closed, a change in the precise tool) or where a press does nothing to hear.
// One inside another that is heard (a tile's star) says data-hover="" so the mouse on it is still the mouse on the
// tile.
export const SOUNDS = {
  hover: "hover",
  press: "press",
  tab: "tab",
  section: "section",
  chipOn: "chip-on",
  chipOff: "chip-off",
  starOn: "star-on",
  starOff: "star-off",
};

// What a press or the mouse may be heard on.
const HEARD = "button, [role='button'], [data-sound]";

function heardAt(target) {
  const element = target instanceof Element ? target.closest(HEARD) : null;
  return element && !element.disabled ? element : null;
}

// Hears the presses and the mouse of everything under the root, and says each sound's name to play. Returns what
// stops it.
export function hearPage(root, play) {
  let over = null;

  function onClick(event) {
    const element = heardAt(event.target);
    if (!element) return;
    const name = element.dataset.sound ?? SOUNDS.press;
    if (name) play(name);
  }

  // The mouse onto something heard, once until it leaves: moving over what is inside it says nothing again.
  function onOver(event) {
    let element = heardAt(event.target);
    while (element && element.dataset.hover === "") element = heardAt(element.parentElement);
    if (element === over) return;
    over = element;
    if (element) play(SOUNDS.hover);
  }

  root.addEventListener("click", onClick, true);
  root.addEventListener("mouseover", onOver, true);
  return () => {
    root.removeEventListener("click", onClick, true);
    root.removeEventListener("mouseover", onOver, true);
  };
}
