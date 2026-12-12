# Backups

## Status

Built on 2026-12-02, run in no game. It differs from the plan below in these ways:

- Since 2026-12-10 the backups are a section in the island's panel (`IslandPanel.vue`), which O opens docked beside
  the game, and no longer in a tab of the window: what is said below of the Islands tab holds of that panel. The
  README says how the panel and the Pieces window stand now.
- The store's tables are as planned, its third migration (`IslandBackups`), but `island_backups` keeps no
  `piece_count`: the count the owner is shown is of the pieces read. A save copies the island's rows with one
  `INSERT ... SELECT` in a transaction, after every change asked before it, so the copy is the island as the server
  holds it.
- Piece ids are never given twice across a restart either: the store starts above the highest id of the islands' pieces
  and of the backups' (`IslandStore`), since a backup keeps the ids of pieces removed after it was saved.
- An island's backups, their pieces with them, are read as the island comes into use, on the store's thread, without
  the update thread waiting (`IslandStore.LoadBackups`, `BackupShelf`), and kept while the island is in use. Until they
  are read nothing saves, empties or brings back a slot (`BackupsUnread`). A read that fails is logged once and the
  slots stay as they are on disk.
- How a slot differs from the island: the server counts the pieces bringing it back would take away, stand again or
  move (`IslandBackup.ChangeFrom`, the same work a bringing back does) and sends it with each slot (`BackupWire`). The
  page says "480 fewer pieces than now" or "35 more pieces than now" where the counts differ, "12 pieces differ from
  now" where they do not, "The same as now", or "The same pieces as now, different weather". The game asks for the
  backups again each time the catalogue opens (`AskBackups`), so the words are as of then; the server sends them
  otherwise with the island and after a save, an emptying or a bringing back.
- An age goes as seconds since the save, from the server's clock: the page says "Just now", "5 minutes ago", "Yesterday",
  "2 days ago", and the exact time on hover by the machine's clock.
- Messages: `AskBackups`, `SaveBackup(slot, note)`, `ClearBackup(slot)` and `BringBackBackup(slot)` to the server;
  `IslandBackups(island, saved, pieces, notes, weathers, numbers)` to the owner and `IslandBroughtBack(island)` to
  everyone on the island after the change. New refusals: `NothingToSave`, `NoSuchBackup`, `BackupsUnread`, `TooSoon`.
  The ten seconds between two are an island's, on the server's clock. The owner alone, by account (not by who may
  build, which co-builders will widen).
- Two saves (a save over too) are five seconds apart at least, an island's, refused with `TooSoon` as well: each copies
  up to all the island's pieces on the store's thread, which the read of an island as its first visitor comes waits
  behind.
- A backup's weather this build does not know is taken for the game's own (`IslandBackup`), both on the slot and when
  it is brought back: the owner could not pick such a key either.
- A refusal that comes while the island's panel is open shows at its foot (`IslandPanel.vue`), and one that comes
  while the Pieces window is open over its content (`Catalogue.vue`), whatever it refuses: the HUD's dock, with its
  line, is away under both.
- After every new pawn (a load, a reconnect) the game's copy of the backups counts as unread until the server has sent
  them again with the island (`BackupsCopy`, on `IslandWorld.AskedAnew`), so the card never shows the slots of another
  connection.
- After a bringing back the game counts the island as rising again (`IslandModel.RiseAgain`), so building waits and
  the island card says RAISING ISLAND while it takes long, and "Island restored" until 4 s after the last piece
  stands. Walking waits too, in the game (H refuses while the island rises); the server's own rule, which lets a pawn
  walk once its game said the ground stands, is not set back.
- The x (Delete this backup) asks in the slot before it empties it ("Delete "Walls finished" (940 pieces)? It will
  be gone for good.", with Delete and Cancel): the plan gave it no question, and an emptied slot cannot be had back.
- Overwrite's question holds the note, filled with the island now as for a new save, so it is one step.
- The button is named Restore since 2026-12-10 (the plan's Bring back), and the line under it begins "Hold to
  restore.": a click alone does nothing.
- Sound: a save the server made plays the game's own `ui_itm_pickup_book_down` (a book put down, which Cyrodiil
  Roleplay plays in the game) at the camera. Bringing back plays none: no stone sound of the game's is known to fit.
- No picture, as planned.

None of "Done when" below has been tried in the game.

Three saved states of an island. The owner saves before a risky change and brings a state back when it goes wrong.
Bringing one back changes only what differs, so pieces that did not change never blink.

## What the player sees

In the Islands tab, Your island gets a **BACKUPS** card under the weather, with three slots side by side, I, II and
III, and "2 of 3 saved" in its header.

- **An empty slot** reads "Nothing saved here" with **Save here**. A click opens a note in the slot, filled with
  "1,420 pieces, Clear" and editable (32 characters); Enter saves. The slot stamps (a short scale-down and the game's
  own sound of a book closing, if one fits) and shows the note, the pieces, the weather and "Just now" (the exact time
  on hover).
- **A saved slot** shows its note, "940 pieces, Clear, 2 days ago" and how it differs from the island now: "480 fewer
  pieces than now" or "The same as now". Its buttons: **Bring back** (the main one), **Overwrite** and a small x to
  empty it.
- **Overwrite** asks in the slot: "Overwrite "Walls finished" (940 pieces, 2 days ago) with the island as it is now
  (1,420 pieces)?" with Overwrite and Cancel.
- **Bring back** is held for 1.2 s; a gold rim fills while it is held, and letting go early does nothing. Under it one
  line: "Changes the island for everyone on it and clears everyone's undo." When it fills, the Catalogue closes, so
  the owner sees the island change: pieces that differ come down or rise through the island loading's budget, the
  weather changes, and the island card says "Island brought back" once.
- An island with no pieces cannot be saved ("Place a piece first"), but any slot can still be brought back: the way
  back after clearing an island by mistake.

## Rules

- Three slots an island, the owner alone, only on their own island. Co-builders and visitors never see the card; the
  server refuses anyone else.
- A backup holds the pieces and the weather. Never the access, the co-builders, the bars or the arrival spot:
  bringing back an old backup must never open a private island.
- Bringing back: everyone on the island is put in flight first; building waits until the pieces stand; every
  builder's undo and redo are cleared (their steps point at a state that is gone). Ten seconds between two.

## How it works

- **Store:** `island_backups (island_id, slot, note, weather, piece_count, saved_at)` and `island_backup_pieces
  (island_id, slot, id, key, x, y, z, pitch, yaw, roll, scale, collides)`, slot 1 to 3. A save copies the island's
  rows in one transaction.
- **Bringing back keeps ids.** Piece ids are never reused, so a backup's piece is either still standing as itself
  (perhaps moved) or gone. The server: removes the pieces the backup does not hold, stands again those it holds that
  are gone, and moves back those that moved; a piece the same in both is left alone. It sends that as one change to
  everyone on the island in parts of 250 (a worst case of 2,000 out and 2,000 in is 16 messages), and the client's
  draft applies it as any change. It is not recorded in anyone's history, which is cleared.
- **Messages:** `SaveBackup(slot, note)`, `ClearBackup(slot)`, `BringBackBackup(slot)`; the island's backups go to the
  owner with the island (`IslandBackups`) and after each change.

## Pictures and sounds

No picture: the slots are plain cards with a roman numeral. Sounds: the game's own, if they fit (a book closing on a
save; a deep stone sound on bringing back).

## Taken from the review, and refused

- Taken: three named slots; hold to bring back; the difference shown before; never touching access; flight first;
  undo cleared for all; a ten second wait; an empty island cannot be saved but can be brought back to.
- Refused: "Save the island now in a free slot and bring back" in one button (the free slot is next to it, and the
  hold cannot branch cleanly); slot art (cards are clearer without it).

## Done when

- 2,000 pieces in a thunderstorm saved in I; 1,500 removed, the weather made clear; I brought back: every piece
  (place, turn, size, walked through) and the thunderstorm return, and stay after the server restarts.
- Pieces untouched since the save do not blink while the island changes around them.
- Owner and co-builder both placed pieces; after bringing back, Ctrl+Z does nothing for either.
- A private island stays private after bringing back a backup saved while it was public.
- A visitor walking on a floor that the backup does not hold is in flight before it goes, and does not fall.
