// How fast the player flies: a share, in percent, of the flight's own speeds. The game has the steps (FlightPace.cs) and
// the keys, Shift and the wheel in flight. The page shows the pace and keeps it in the browser's own storage, as it does
// the bar, and says it to the game as it loads.
import { TEXTS } from "./texts.js";

export const USUAL_PACE = 100;

const STORAGE_KEY = "creative.flightPace.v1";

// The pace as it was last left, or the usual one. What is kept is only a number here: the game takes the step nearest
// to it.
export function loadPace(storage = globalThis.localStorage) {
  try {
    const kept = Number(storage?.getItem(STORAGE_KEY) ?? USUAL_PACE);
    return Number.isInteger(kept) && kept > 0 && kept <= 1000 ? kept : USUAL_PACE;
  } catch {
    return USUAL_PACE;
  }
}

export function savePace(pace, storage = globalThis.localStorage) {
  try {
    storage?.setItem(STORAGE_KEY, String(pace));
  } catch {
    // The pace then lasts for this session only.
  }
}

// The keys that change the pace, with how fast one flies now.
export function paceHint(pace = USUAL_PACE) {
  return { ...TEXTS.flightPace, does: TEXTS.flightPace.does(pace / 100) };
}
