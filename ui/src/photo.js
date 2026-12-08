// The photo mode as the game says it (PhotoMode.cs): its panel is drawn from this, and the page decides nothing of it.
// The looks come once as the page loads, each with the numbers the game's filter is given (PhotoLooks.cs), so a look's
// picture is drawn from what the game shows. Their names are in texts.js.
import { TEXTS } from "./texts.js";

export const NO_PHOTO = { on: false };

// The settings under the looks, by the names the game says the picked row by, in the panel's order.
export const SETTINGS = ["vignette", "grain", "focus", "aperture"];

// How bright each of red, green and blue reads, for a picture with less colour or none.
const LUMA = [0.2126, 0.7152, 0.0722];

// A look's colours as the twenty numbers of a colour matrix (an SVG feColorMatrix): the saturation first, then the
// contrast round the middle grey, then the tint, which so colours a picture with no colour left, as the game's filter
// does. The game's own arithmetic differs in the detail: this is a picture of the look, not the look.
export function lookMatrix({ saturation = 1, contrast = 1, tint = [1, 1, 1] }) {
  const rows = tint.map((share, row) => [
    ...LUMA.map((luma, column) => share * contrast * (luma * (1 - saturation) + (row === column ? saturation : 0))),
    0,
    share * 0.5 * (1 - contrast),
  ]);
  return [...rows, [0, 0, 0, 1, 0]].flat().map((value) => Number(value.toFixed(4))).join(" ");
}

// How far along its track a setting is, from 0 to 1.
export function settingShare(key, state) {
  const shares = { vignette: state.vignette, grain: state.grain, focus: state.focusAt, aperture: state.apertureAt };
  return Math.min(1, Math.max(0, shares[key] ?? 0));
}

// A setting in words: a vignette or a grain left to the game, or its share; where the picture is sharp, in metres; the
// lens's f-number.
export function settingText(key, state) {
  if (key === "focus") return state.focus > 0 ? TEXTS.photo.metres(state.focus / 100) : TEXTS.photo.off;
  if (key === "aperture") return TEXTS.photo.aperture(state.aperture ?? 0);
  const share = state[key] ?? 0;
  return share > 0 ? TEXTS.photo.share(Math.round(share * 100)) : TEXTS.photo.gamesOwn;
}
