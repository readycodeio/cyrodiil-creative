// The guides a new builder meets, once for each account (docs/plans/07-first-steps.md): the welcome as an owner first
// arrives on their own island, after it the choice of where to build, on an island with no pieces
// (LocationChooser.vue), then the checklist under the island card, and the precise tool's card as the tool first
// opens. The names are the server's (Common's Guides.cs). The game says which the account has seen; the page decides
// when each shows, and says when one is seen.
export const GUIDES = { welcome: "welcome", precise: "precise", checklist: "checklist", location: "location" };

export const NO_GUIDES = { ready: false, seen: [] };

// The moment of open sky between the island standing and the welcome rising, in milliseconds.
export const WELCOME_AFTER_MS = 1000;

// How long the checklist glows once all of it is done, before it goes for good.
export const CHECKLIST_GLOW_MS = 1600;

// The checklist's steps, in their order.
export const CHECKLIST_STEPS = ["place", "turn", "catalogue"];

// The owner on their own island as it stands.
function onOwnIsland(hud) {
  return Boolean(hud.onIsland) && !hud.rising && (hud.role ?? "owner") === "owner" && Boolean(hud.mayBuild);
}

// What the welcome does now: "show" once this has held for a moment of open sky, "wait" while something else is up or
// the island is not there yet, and "" once seen or before the game has said which guides were seen. It is a guide to
// what the mode is, and every account sees it once, on an island it has built on too: whether it was seen is the
// account's (the server's account_guides), not a guess from the pieces. It is the first of the guides and waits for
// none of them.
//   seen:  the guides the account has seen, ready: whether the game has said them since its last load
//   hud:   the HUD's state; catalogueOpen, preciseOn, cardUp: what else the page shows now
//   moving: the island is on its way to another location, and the game about to load
//   photoOn: the photo mode is on, whose keys are the game's to hear: no card rises over it
export function welcomeNow({ ready, seen, hud, catalogueOpen = false, preciseOn = false, cardUp = false, moving = false, photoOn = false }) {
  if (!ready || seen.includes(GUIDES.welcome)) return "";
  if (!onOwnIsland(hud)) return "wait";
  if (catalogueOpen || preciseOn || cardUp || moving || photoOn || hud.menu || hud.hidden) return "wait";
  return "show";
}

// What the choice of where to build does now, as welcomeNow says of the welcome: "show" on the owner's own island as
// it stands, with no pieces on it, "wait" until the account has seen the welcome, which comes first, and while
// something else is up, and "" once seen, before the game has said the guides, and on an island with pieces: one who
// has built finds the locations in the island's panel, and is never asked over what they built. An island that
// stands somewhere already was given its place: nothing is asked either. An account that saw the welcome earlier
// and stands on an empty island of its own is asked with no welcome before it.
export function locationNow({ ready, seen, hud, catalogueOpen = false, preciseOn = false, cardUp = false, moving = false, photoOn = false }) {
  if (!ready || seen.includes(GUIDES.location)) return "";
  if (!onOwnIsland(hud)) return "wait";
  if (hud.count !== 0 || (hud.location ?? "") !== "") return "";
  if (!seen.includes(GUIDES.welcome)) return "wait";
  if (catalogueOpen || preciseOn || cardUp || moving || photoOn || hud.menu || hud.hidden) return "wait";
  return "show";
}

// Whether the checklist begins now: after the welcome and the choice of where to build, on the owner's own island
// with no pieces, never on one with pieces: it is a new island's first steps, and the page marks it seen for one who
// read the welcome over an island they had built on. It waits while the choice is still to be made and while the
// island is on its way to the place chosen, so it begins where the builder then stands, after the game's load. Once
// begun it stays until it is done.
export function checklistBegins({ ready, seen, hud, cardUp = false, moving = false }) {
  return (
    ready &&
    seen.includes(GUIDES.welcome) &&
    !seen.includes(GUIDES.checklist) &&
    !cardUp &&
    !moving &&
    onOwnIsland(hud) &&
    hud.count === 0 &&
    locationNow({ ready, seen, hud }) === ""
  );
}

// The checklist's steps, each done or not: a piece placed and a turn since it began (the game counts both since it
// started), and the catalogue opened since it began. Undoing a piece takes nothing back.
export function checklistSteps(begun, hud, catalogueOpened) {
  const done = {
    place: (hud.placings ?? 0) > begun.placings,
    turn: (hud.turns ?? 0) > begun.turns,
    catalogue: catalogueOpened,
  };
  return CHECKLIST_STEPS.map((id) => ({ id, done: done[id] }));
}
