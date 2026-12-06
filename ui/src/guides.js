// The guides a new builder meets, once for each account (docs/plans/07-first-steps.md): the welcome as an owner first
// arrives on their own island, the precise tool's card as it first opens, and the checklist under the island card. The
// names are the server's (Common's Guides.cs). The game says which the account has seen; the page decides when each
// shows, and says when one is seen.
export const GUIDES = { welcome: "welcome", precise: "precise", checklist: "checklist" };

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
// account's (the server's account_guides), not a guess from the pieces.
//   seen:  the guides the account has seen, ready: whether the game has said them since its last load
//   hud:   the HUD's state; catalogueOpen, preciseOn, cardUp: what else the page shows now
export function welcomeNow({ ready, seen, hud, catalogueOpen = false, preciseOn = false, cardUp = false }) {
  if (!ready || seen.includes(GUIDES.welcome)) return "";
  if (!onOwnIsland(hud)) return "wait";
  if (catalogueOpen || preciseOn || cardUp || hud.menu || hud.hidden) return "wait";
  return "show";
}

// Whether the checklist begins now: after the welcome, on the owner's own island with no pieces, never on one with
// pieces: it is a new island's first steps, and the page marks it seen for one who read the welcome over an island
// they had built on. Once begun it stays until it is done.
export function checklistBegins({ ready, seen, hud, cardUp = false }) {
  return (
    ready &&
    seen.includes(GUIDES.welcome) &&
    !seen.includes(GUIDES.checklist) &&
    !cardUp &&
    onOwnIsland(hud) &&
    hud.count === 0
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
