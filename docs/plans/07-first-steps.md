# First steps

## Status

Built on 2026-12-02, run in no game. The mode the guides name is the one plans 2 to 6 built: the catalogue's two tabs,
the key hints in a column at the right (F1 hides them). It differs from the plan below in these ways:

- **The store** is as planned, its eighth migration (`AccountGuides`): `account_guides (account, guide, seen_at)`, by
  the names of `Guides` in Common (`welcome`, `precise`, `checklist`). The migration marks the welcome and the
  checklist seen for every owner whose island has pieces as the file is migrated: those are the accounts that "already
  have pieces when this ships". After that, an owner whose island has pieces by the time the welcome would rise (one
  who pressed B and placed within the first moment) found the mode alone: the page marks the welcome and the checklist
  seen without showing either, so the checklist never begins, not on the island undone to no pieces nor on one cleared
  later. Changed on 2026-12-04 at the user's word: the welcome is the account's to have seen, not a guess from the
  island's pieces. A migration (`WelcomeAnew`) takes every account's mark for it back, the page shows it once to an
  owner whatever their island holds, and one who reads it over an island they built on is marked for the checklist
  too, which stays a new island's.
- **A fourth guide, `location`** (2026-12-08): where to build, asked of an owner the first time they stand on their
  island with no pieces on it (`LocationChooser.vue`, `guides.js` `locationNow`). It needs no
  migration: an account that never saw it and has an island with pieces is never asked, and finds the locations in the
  island's panel.
- **The order: the welcome, then where to build, then the checklist.** As built on 2026-12-08 the choice of where to
  build came before the welcome. Changed on 2026-12-11 at the owner's word, after playing it as a new player: the
  welcome rises first and waits for nothing of the choice (`welcomeNow`). The choice rises only once the account has
  seen the welcome, a moment (`WELCOME_AFTER_MS`) after the welcome is closed and never in the same frame, under the
  conditions it had: the owner's own island as it stands, no pieces, from scratch, nothing else up, not asked yet. An
  account that saw the welcome earlier and stands on an empty island is asked a moment after the island stands, as
  before. The checklist begins only once the choice is made or let go (Esc, or from scratch), and not while the
  island is on its way to a place chosen (`checklistBegins`): it begins at the place, once the game has loaded and
  shows the island there, or on the island from scratch if the move never comes and the page's wait for it ends
  (`MOVING_MS`). The page is the same one after that load (the game half makes it once), so a checklist begun earlier
  stays through a later move. One who places a piece in the moment between the welcome and the choice is not asked
  and gets no checklist while the piece stands: both come once the island is undone to no pieces.
- **Messages.** `GuidesSeen(guides)` goes to the game every time it asks for its island, once the server has read them,
  not once a join: the game counts what it was told as unread after every new pawn (`GuidesCopy`), as it does the saved
  groups. `SeenGuide(guide)` as planned. The guides are read as the player joins without the update thread waiting
  (`AccountGuides`, `IslandStore.LoadGuides`), joined in the same `finally` as the piece lists and the saved groups. A
  guide is only ever seen: one marked before the read came is written at once and joins what is read, and the game and
  the page keep what they marked whatever answer comes after, so an answer on its way as a card closed never shows the
  card again. `SeenGuide` spends nothing of the budget of changes (a player closing a card is never told "Too fast"):
  each guide is written once a connection at most, and a name not of `Guides` is passed over.
- **When the welcome rises:** on the owner's own island once it stands, with nothing else up (the Pieces window or
  the island's panel, the precise tool, the photo mode, another card, the page hidden with F1, a move of the island
  under way, a menu of the game's own or the chat's line, which the HUD says as `menu`), after a second of that
  (`WELCOME_AFTER_MS`, `welcomeNow` in `guides.js`). Building or not, and whatever the island holds: since 2026-12-04
  pieces on it do not keep the welcome away. A visitor or a co-builder on another's island waits until they are home.
- **Closing never leaks.** While a card is up the game holds the mouse and keys for the page (`CreativeCard`), as for
  the catalogue, so B, H, the tool's keys, the flight and the mouse buttons do nothing. The card takes every key before
  anything else of the page hears it (the catalogue's Esc and Tab, the precise tool's keys) and closes on the release of
  Space, Enter or Esc pressed after its first 0.6 s. A key it hears down in those 0.6 s is the hand still on it from
  before the card, and does nothing until it comes up, however many times it is said down after: the game's browser
  says a held key down again and again and never as a repeat (the platform does not pass Slate's `IsRepeat` on). A key
  held from before whose first repeat comes later than that (Windows' repeat delay set past its default half second,
  the key pressed just before the card) is still taken for a new press. A click anywhere on it closes it too. A card
  that rose over a menu of the game's own, which the page sees a frame late, is sent back by the game (`CardAway`) and
  rises again once the menu is closed, unseen till then.
- **The checklist's progress is the page's,** from the moment it begins until it is done; only its being done is kept
  (`checklist`). Kept per account it would show again on an island that has pieces by then, which the plan rules out. A
  player who leaves with it half done sees it again only on an island with no pieces. Its ticks come from two counts the
  HUD now carries, since the game started: `placings` (every placing of the builder's own, `IslandModel.Placings`: a
  click, N, a stamp, a duplicate) and `turns` (Q and E on what is in hand, `BuildTool.Turns`, and the precise tool's
  turns); and from the catalogue opening as the page sees it. A turn with an empty hand turns nothing and ticks nothing.
  It has a title, "First steps", the keys of each step drawn beside it, and is hidden while the precise tool is on (its
  panel stands at the left, but the tool is a step of its own) and under the open catalogue, as the rest of the HUD is.
  Done where it is not seen (under the catalogue, in the precise tool, with L, a menu or a card up), it is marked done
  at once and glows and goes only once the HUD shows it again.
- **The precise tool's card** rises once the tool has the cursor (not while looking round), for a co-builder too: it is
  the account's own first use of the tool, not the owner's card. If the tool closes under it, it goes unseen.
- **The "?"** in the catalogue's header is there on one's own island only; the precise panel's always. A card shown again
  says Back on its button, and closing it marks nothing, unless its guide was not seen yet: a welcome read from the "?"
  before it rose is seen, and does not rise once the catalogue closes. A card shown the first time says in its lower
  band where its "?" is.
- **The welcome is four pages** since 2026-12-04, and not one card of three lines: the user asked, after playing, for
  a guide to what the mode is. The island, building, getting around, and what else there is, three steps each. Space,
  Enter, the right arrow or a click turns to the next page and closes the guide after the last, the left arrow or
  Backspace turns back, Esc closes it from any page, and a diamond a page shows where one is. The keys act as they come
  up, as before. Its steps name the keys of that day: Delete removes (the right mouse button no longer does), and Space
  twice is written "2x Space". Later the same day the user had its picture taken out and its words rewritten: the page
  stands in the middle of the screen in large letters, with no picture for now (the precise tool's card likewise), and
  says what the mode is in plain words, with no measures and none of the mode's own names for its parts.
- **Sound:** the welcome rises with the game's `ui_hud_area_new` (the HUD's sound of a new place found, which Cyrodiil
  Roleplay's fishing plays at a rare catch) the first time; shown again from the "?" it rises with none (`CreativeCard`
  says whether a card is shown again), and the precise tool's card always with none.
- **Pictures** as planned, shown 32.5 rem wide (520 px at 1080p) in a dark frame turned by a degree. What of the page is
  under a card is darkened and blurred, so no word of the catalogue stands behind the steps.

None of "Done when" below has been tried in the game. The server's side runs in the tests (`AccountGuidesTests`: sent
with every island once read, kept once on disk for the next join, a guide marked before the read, one said over and
over before the read written once, an unknown name, a player who left; `IslandStoreTests`: kept across a restart, the
migration's marks for an owner who built), the game half's in `ClientPartsTests` (`GuidesCopy`, the welcome's sound
the first time only), `IslandModelTests` (placings) and `BuildToolTests` (turns), the page in its tests (when each card
rises and waits, closing on a key's release with no key reaching the page under it, a key held from before the card said
down again and again with no repeat flag, the "?" and a welcome read there before it rose, `CardAway`, an owner who
built first undoing to no pieces, the checklist's ticks, its end, and its glow waiting for the catalogue and the precise
tool to close, the welcome before the choice of where to build, the choice a moment after the welcome closes, and
the checklist waiting for the choice and for the island's move) and pictures (`#welcome`, `#guideagain`,
`#preciseguide`, `#checklist`, `#choose`). Not run anywhere: the game holding the mouse and keys for a card, a key's
release not reaching the game, the sound, the game's menu sending a card back, and the order of 2026-12-11 across a
real load of the game.

What a new builder meets: one welcome, one card for the precise tool, and a quiet checklist that ticks itself off.
Five full-screen cards in the first minute (welcome, building, catalogue, precise tool, Your island) were cut: nobody
reads five interruptions in a minute, and the bar, the Catalogue and Your island explain themselves.

## What the player sees

**Welcome**, the first time an owner arrives on their own island: after a moment of open sky, bands slide in at the top
and bottom, the game darkens, and a card rises: its picture on the left (below), "YOUR ISLAND" over three lines with
the keys drawn as the HUD draws them:

1. A slab of your own over the sea: 128 by 128 metres, room for 2,000 pieces.
2. Fly, or press H to walk on what you build.
3. Press B to build: left click places, right click removes, Tab opens the Catalogue.

"Begin" (Space, Enter, Esc or a click) lifts the bands. The bar is already filled with the starter set, so the first
piece is one click away.

**The checklist**, after the welcome on an island with no pieces, small under the island card: "Place a piece",
"Turn it (Q, E)", "Open the Catalogue (Tab)". Each ticks gold as it is done; when all three are done it glows and
goes for good. Undoing a placed piece does not untick it.

**The precise tool's card**, the first time P is pressed: its picture, "THE PRECISE TOOL" and three lines: click or
drag a box to pick, pull the gizmo or use W A S D to move, Ctrl+D duplicates and Save as group keeps them.

**Again later:** a "?" in the header of the Catalogue window and of the precise tool's panel opens that card again.
No key outside the page's windows.

## Rules

- Each card once per account, on the server (the `account_guides` way of Cyrodiil Roleplay); an account that already
  has pieces on its island when this ships never sees the welcome or the checklist.
- Visitors see none of the owner's cards. The Islands tab gets a card of its own when visiting ships, if testers need
  one.
- Closing a card never leaks to the game: the key's release is taken too, so Esc does not open the game's menu and
  Space does not lift the flyer.

## How it works

- **Store:** `account_guides (account, guide, seen_at)`.
- **Server:** sends the guides seen with the account's data on join; `SeenGuide(guide)` marks one.
- **Page:** the card (bands, darkened game, picture, steps, keys), the checklist from the HUD's state (a piece placed,
  a turn, the Catalogue opened), the "?" buttons.

## Pictures and sounds

- Pictures: none. The cards' pictures were taken out on 2026-12-07, and the AI-made pictures themselves deleted on
  2026-12-08.
- Sound: a soft game sound as the card rises, if one fits.

## Taken from the review, and refused

- Taken: two cards instead of five, the checklist, no global key, closing that never leaks.
- Refused: pre-filling the bar (it is filled already); a "Skip all guides" link (two cards are not worth one).

## Done when

- A new account sees the welcome once, and never again on another machine.
- Closing it with Space neither lifts the flyer nor places a piece; with Esc, the game's menu does not open.
- The checklist ticks on a placement, a turn and Tab, then goes; it never shows on an island with pieces.
- The precise tool's card shows on the first P only, and "?" brings it back.
- A visitor on another's island sees no card.
