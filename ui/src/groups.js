// The account's saved groups as the page shows them. A group as the game says it is {id, name, cover, pieces, size}:
// cover the key of the piece whose picture shows it, size [x, y, z] in centimetres (GroupWire.cs).
import { TEXTS } from "./texts.js";

// As few and as many pieces as a group holds, as many groups as an account keeps and as long a name as the server
// takes (GroupWire.cs; a group's most pieces is what one message carries, PieceWire.MostPerMessage).
export const LEAST_PIECES = 2;
export const MOST_PIECES = 250;
export const MOST_GROUPS = 50;
export const LONGEST_NAME = 40;

// The name a save offers: "Group 4", the first such number no group has.
export function defaultName(groups) {
  const taken = new Set(groups.map((group) => group.name));
  let number = groups.length + 1;
  while (taken.has(TEXTS.precise.defaultGroupName(number))) number++;
  return TEXTS.precise.defaultGroupName(number);
}

// Why what is picked cannot be saved as a group, in words, or "" when it can.
export function whyNotSave(picked, { ready, groups }) {
  if (picked < LEAST_PIECES) return TEXTS.precise.pickToSave(LEAST_PIECES, MOST_PIECES);
  if (picked > MOST_PIECES) return TEXTS.precise.tooManyToSave(picked, MOST_PIECES);
  if (!ready) return TEXTS.precise.groupsUnread;
  if (groups.length >= MOST_GROUPS) return TEXTS.precise.groupsFull(MOST_GROUPS);
  return "";
}

// The groups whose name holds every word of the query, in the list's order.
export function searchGroups(groups, query) {
  const words = query.toLowerCase().split(/\s+/).filter(Boolean);
  return groups.filter((group) => words.every((word) => group.name.toLowerCase().includes(word)));
}
