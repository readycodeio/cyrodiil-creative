// The island's panel (IslandPanel.vue), the page's one docked surface.

// The edge of the screen it is docked at, "right" or "left": the one word that says so. The panel takes it as a class
// (at-right, at-left) and so does the HUD while the panel is open (panel-right, panel-left), which keeps its own parts
// out from under it; style.css has both. At the right the panel hangs under the island card, whose key opens it.
export const PANEL_SIDE = "right";

// The owner's sections, in the order their rows stand.
export const SECTIONS = ["location", "size", "weather", "hour", "ground", "surroundings", "backups", "access", "clear"];

// How long after the panel opens a key heard down counts as held from before: the O that opened it is the game's to
// hear, and the game's browser says a held key down again and again, never as a repeat, so without this the press
// that opened the panel would close it. Longer than a keyboard's usual wait before it repeats.
export const HELD_FROM_BEFORE_MS = 600;

// Whether an element takes words: with the keyboard in one, a letter is a letter and no key of the panel's.
export function takesWords(element) {
  return Boolean(element?.matches?.("input, textarea, [contenteditable]"));
}
