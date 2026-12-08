# Favourites and recent

## Status

Built on 2026-12-02, run in no game. It differs from the plan below in these ways:

- The store moved to EF Core first (`src/CyrodiilCreative.Data`, with migrations), at the user's word: the account
  tables are its second migration, `AccountPieceLists`. A list is kept as its keys at their places
  (`account_favourites` and `account_recent`: account, position, key), written whole when it changes. No `accounts`
  table yet: the last nickname waits for the feature that shows it.
- The lists are read as the player joins without the update thread waiting for the disk (`AccountLists`, the
  store's `LoadAccount`), and go to the game once a join, as it first asks for its island: `AccountFavourites` and
  `AccountRecent`, the latter again after every placing of the player's own that changes it. The game keeps its copy
  through every load. A piece the catalogue no longer has leaves the lists as they are read. The server sends the favourites again only when it refuses
  a star (`FavouritesFull`, an unknown key, or `TooFast`: a star spends of the builder's budget of changes), so the
  game's star is at once and does not flicker.
- The rules of both lists are one class both halves share (`PieceLists`).
- The game hands the lists to the page in a message of their own (`Account`), sent when they change, not in the HUD's
  state, which is written every frame.
- Not built: a sound on starring (the plan allowed none).

Nine thousand pieces with names like "R Fx Stone Med Q" and nine slots: a builder loses minutes finding again the trim
they had. Favourites are a palette the builder keeps; Recently used is the tray of what they last placed.

This plan also brings what the later ones stand on: the Catalogue window's two tabs and the account data on the
server.

## The Catalogue window's two tabs

The header gets two tabs: **Catalogue** and **Islands**. Catalogue holds YOURS (Favourites, Recently used, Saved
groups) above PACKS, the chips, the search and the grid. Islands holds Your island (or "<Name>'s island" for a
visitor) and Visit islands. "Your island" moves from the top of the packs to the Islands tab. A visitor who may not
build sees only Islands. Tab opens the window on the tab it was last on.

## What the player sees

- **Starring.** Hovering a tile shows a hollow star in its top-right corner; a click on it fills it gold with a short
  pop, and the Favourites count beside YOURS ticks up. The star stays on that piece wherever it shows. A click on the
  gold star takes it away. Right click on a tile does nothing new: on a slot it empties the slot, and in the world it
  removes, so it is never a "keep" gesture.
- **Inside Favourites**, a piece taken away dims in place and leaves only when the view changes, so a slip is undone
  by clicking the same spot again.
- **Recently used** fills by itself: a piece enters at the top when it is placed in the world (left click, a row with
  N, a duplicate in the precise tool), not when it is taken into a slot or held. The same piece placed thirty times is
  one entry. Undo leaves it in the list.
- The search, the kind and size chips work inside both, and "Most used in the game first" too. A search that finds
  nothing in Favourites offers "Search all 9,033 pieces".
- Empty: Favourites shows its icon (below) and "Click a piece's star to keep it here." Recently used shows one line,
  "Pieces you place show up here, the last first."
- Full: Recently used drops its oldest silently. A 201st favourite is refused with a line over the grid:
  "Favourites are full (200). Take one away to make room."

## Rules

- 200 favourites, 50 recent, per ReadyM account, on every island and every machine.
- Only placing counts as use; nothing a builder does on another's island changes the owner's lists.

## How it works

- **Server:** the store gets account tables: `account_favourites (account, key, added_at)`,
  `account_recent (account, key, used_at)`, `accounts (account, last_nickname, last_seen)`. A schema step from 2 to 3.
  As a player joins, their favourites and recent list are sent (`AccountFavourites`, `AccountRecent`). Starring sends `SetFavourite(key,
  on)`; the server checks the key against the catalogue. Placing already reaches the server, which records recent use
  itself from the pieces it placed, so the client sends nothing extra for it.
- **Client:** keeps the lists and hands them to the page in the HUD's state.
- **Page:** the tabs, YOURS, the star on tiles, the two views. Keys stay catalogue keys: a key's meaning never
  changes, so a list never points at another piece.

## Pictures and sounds

- Picture: none. An empty Favourites shows its star from the left column, drawn large (`EmptyIcon.vue`). Recently
  used gets none: its line is enough.
- Sounds: the game's own UI click on starring, if one fits; else none.

## Taken from the review, and refused

- Taken: no right click to star; dim in place; filters inside the lists; record only on placing; 200 and 50.
- Refused: a local storage mirror of the lists (per machine, may show another account's data first); a render cache
  for pictures (pictures come from the catalog site, except the house kits' parts, which the game draws already).

## Done when

- Starring two pieces in a pack shows both starred under Everything, in a search and in Favourites, and both are there
  after the game is restarted on another machine with the same account.
- Taking one away inside Favourites does not move the grid until another pack is opened.
- Taking pieces into slots and pressing N without placing leaves Recently used as it was; placing a wall ten times and
  a brazier once lists the brazier first and the wall second, each once.
- At 1366x768 the left column of the Catalogue tab shows YOURS and every pack without scrolling, or scrolls only the
  packs.
