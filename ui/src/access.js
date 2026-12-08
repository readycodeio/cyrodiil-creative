// Who may come to the island, as the page shows it. The game says it as {ready, access, arrival, coBuildersAlone,
// barred: [{account, name}], coBuilders: [{account, name, online}], peopleReady, people: [{id, name, role}]}
// (AccessCopy.cs): for the island's owner access an AccessWire key, arrival whether the owner set where arrivals stand,
// coBuildersAlone whether co-builders build while the owner is away, barred the accounts barred the newest first,
// coBuilders those who build there; for everyone on the island people, everyone else on it, each "owner", "guest" or
// "coBuilder".
import { TEXTS } from "./texts.js";

// The server's keys (AccessWire.cs), in the order the tiles stand.
export const MODES = ["private", "invited", "public"];

// As many bars as an island keeps (AccessWire.cs): past them a bar is not offered.
export const MOST_BARS = 100;

export const NO_ACCESS = { ready: false, access: "private", arrival: false, coBuildersAlone: true, barred: [], coBuilders: [], peopleReady: false, people: [] };

// A player by their nickname, or as somebody while the server does not know it.
export function nameOf(name) {
  return name || TEXTS.access.someone;
}

// Whether choosing a mode would send someone home, and so asks first: every guest goes with Private, and with By
// invitation those not invited, which the page cannot tell apart, so it asks whenever anyone is there.
export function asksFirst(mode, now, people) {
  return mode !== now && mode !== "public" && people.length > 0;
}
