// The island's backups as the page shows them. A slot as the game says it is {slot, saved, note, weather, age, pieces,
// changes}: age in seconds since it was saved, changes how many pieces bringing it back would change (BackupWire.cs).
import { TEXTS } from "./texts.js";

// As many slots as the server keeps, and as long a note as it takes (BackupWire.cs).
export const SLOTS = 3;
export const LONGEST_NOTE = 32;

// How long Bring back is held before it goes, in milliseconds: let go sooner, nothing happens.
export const HOLD_MS = 1200;

const NUMERALS = ["I", "II", "III"];

export function numeral(slot) {
  return NUMERALS[slot - 1] ?? String(slot);
}

// How long ago, in words, from the seconds since.
export function ago(seconds) {
  const minutes = Math.floor(seconds / 60);
  if (minutes < 1) return TEXTS.backups.justNow;
  if (minutes < 60) return TEXTS.backups.minutesAgo(minutes);
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return TEXTS.backups.hoursAgo(hours);
  const days = Math.floor(hours / 24);
  return days === 1 ? TEXTS.backups.yesterday : TEXTS.backups.daysAgo(days);
}

// A weather by its name, the game's own as changing.
export function weatherName(key) {
  return key ? (TEXTS.islandSettings.weathers.find((each) => each.key === key)?.name ?? key) : TEXTS.backups.gamesWeather;
}

// The note a save offers: the island now, as "1,420 pieces, Clear".
export function defaultNote(pieces, weather) {
  return `${TEXTS.backups.pieces(pieces)}, ${weatherName(weather)}`.slice(0, LONGEST_NOTE);
}

// How a saved slot differs from the island now: its pieces by the count where that differs, else by how many would
// change, and the weather where the pieces are the same.
export function difference(slot, piecesNow, weatherNow) {
  if (slot.changes === 0) return slot.weather === weatherNow ? TEXTS.backups.same : TEXTS.backups.samePieces;
  if (slot.pieces < piecesNow) return TEXTS.backups.fewer(piecesNow - slot.pieces);
  if (slot.pieces > piecesNow) return TEXTS.backups.more(slot.pieces - piecesNow);
  return TEXTS.backups.differ(slot.changes);
}

// The moment it was saved, for the mouse over its age.
export function exactTime(savedAt) {
  return new Date(savedAt).toLocaleString("en-GB", { day: "numeric", month: "long", year: "numeric", hour: "2-digit", minute: "2-digit" });
}
