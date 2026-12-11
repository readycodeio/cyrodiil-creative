// Going to other islands, as the page shows it. The game says the islands the player may visit as {ready, islands:
// [{owner, name, weather, location, pieces, people, ownerHere, ownerOnline, invited, coBuilder}], players: [{id, name}]} (VisitsCopy.cs): owner
// the owner's account, name their nickname, location where the island stands by its key (locations.js), people how many are on the island, the owner too; players everyone else
// connected, whom the owner may invite.
import { TEXTS } from "./texts.js";

// As the server holds them (VisitWire.cs): the owner and seven others on an island, as many co-builders, as many pieces
// picked by a co-builder in the precise tool, how long an invitation's line stays, and for how many minutes an
// invitation waits for the one invited.
export const MOST_ON_ISLAND = 8;
export const MOST_CO_BUILDERS = 16;
export const MOST_PICKED_BY_CO_BUILDER = 20;
export const INVITATION_LINE_SECONDS = 20;
export const INVITATION_MINUTES = 5;

export const NO_VISITS = { ready: false, islands: [], players: [] };

// An island by its owner's name, or as an island while the server does not know it.
export function islandName(owner) {
  return owner ? TEXTS.visits.islandOf(owner) : TEXTS.visits.someIsland;
}

// Who is on an island, as its card says it: the owner here, away (connected, on another island) or offline, and how
// many others are on it.
export function whoIsThere(card) {
  const name = card.name || TEXTS.visits.theOwner;
  const others = card.people - (card.ownerHere ? 1 : 0);
  if (card.ownerHere) return others > 0 ? TEXTS.visits.hereWith(name, card.people) : TEXTS.visits.here(name);
  if (card.ownerOnline) return others > 0 ? TEXTS.visits.awayWith(name, others) : TEXTS.visits.away(name);
  return others > 0 ? TEXTS.visits.offlineWith(name, others) : TEXTS.visits.offline(name);
}

// The owner's place is always kept: an island with seven others on it takes nobody else.
export function isFull(card) {
  return card.people - (card.ownerHere ? 1 : 0) >= MOST_ON_ISLAND - 1;
}

// The islands whose owner's name holds every word of the search.
export function searchIslands(islands, query) {
  const words = query.toLowerCase().split(/\s+/).filter(Boolean);
  if (words.length === 0) return islands;
  return islands.filter((island) => words.every((word) => island.name.toLowerCase().includes(word)));
}

// Those who came onto the island since the list before, by name, for the line that says so. Nobody for the first list
// of an island: everyone on it was there before the player.
export function cameSince(before, now) {
  if (!before) return [];
  const known = new Set(before.map((person) => person.id));
  return now.filter((person) => !known.has(person.id));
}
