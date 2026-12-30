# Saved groups

## Status

The first implementation dates from 2 December 2026, before in-game testing.
See [Save a group](../building.md#save-a-group) for the current controls.

### Implementation notes

- The store's tables are as planned, its fourth migration (`SavedGroups`); `saved_group_pieces` is keyed by the group
  and the piece's place in it. The store gives a group its id (`IslandStore.TakeNextGroupId`) so the list shows it at
  once, and the table is AUTOINCREMENT all the same: SQLite keeps the highest id ever written, so a deleted group's id
  is never given again, after a restart either (a game may still hold its pieces under it).
- `SaveGroup(name, ids, shape, cover)`: the server still reads the pieces from the island, but it cannot measure a
  mesh, so the game sends what it measured of them: the group's bottom centre and its size (`GroupWire.WriteShape`),
  and the key of the piece with the largest box by the game's measure, not the catalogue's (the C# halves do not hold
  the page's sizes). The server keeps the pieces round that bottom centre and takes the cover only if it is one of the
  group's keys. A game that sends another bottom centre only moves its own group in its hand.
- The list goes to the game with the island every time it asks for it, not once a join, and after every save, renaming
  and deletion. The game counts its copy as unread after every new pawn (`GroupsCopy`, on `IslandWorld.AskedAnew`),
  so it has to come again. A group's pieces are read from the store when the game asks for them (`AskGroupPieces`), on
  the store's thread without the update thread waiting (`AccountGroups`), and kept by the game until its next pawn: a
  group's pieces never change. The list is read as the player joins, after their island and however that read ended
  (`IslandHost`): a store that gave up waiting for the island would otherwise leave the whole connection without it.
- A group taken from the catalogue whose pieces come after the builder chose something else for the hand (a slot, 0,
  the catalogue opened again, M, the middle mouse button, the right one, B) stays out of it (`BuildTool.HandChoices`,
  `WantedGroup`). One whose pieces the catalogue has all dropped since says so in a line (`GroupEmpty`).
- A save the store could not write stays in the list until the next join: the store only logs a failed write.
- Limits beyond the plan's: two saves of an account at least two seconds apart (`TooSoon`), as each writes up to 251
  rows on the store's thread; at most four reads of pieces waiting for one game (`TooFast`). Each ask spends of the
  builder's budget of changes. New refusals: `GroupsFull`, `NoSuchGroup`, `GroupsUnread`. A piece the catalogue has
  dropped since the save is left out of the pieces sent, or the whole stamp would be refused.
- In hand, the group's bottom centre rests where a piece would (`BuildAim`). On the grid it is the group's first
  piece (the one picked first when it was saved) that lands on a point of it, not the box's middle (two walls a tile
  long meet half a tile off it), so a group saved from pieces on the grid stands on it again (`GroupStamp.OnGrid`).
- Not faint: the platform has no see-through mesh, so the pieces hang as the piece in hand does, meshes without
  collision. No footprint on the ground: a box round the whole group, red where it may not stand, as the piece in hand
  has. Lights and fires are left out of the hand above 30 pieces, as planned; a light form is told by its asset.
- Each mesh moved is two calls into the engine, and the aim shifts by a hair every frame: the group follows it only
  once it moved more than half a centimetre or turned (`GroupHand.StillWithin`), and its meshes and its box move only
  then, their spots written over in place. The size the save card shows is measured only after what is picked or the
  island changed (`PickMeasure`).
- A press with nothing aimed (a frame the game had no view to trace, or the first after the group came into the hand)
  does nothing and says nothing, for a group as for a piece: nothing is outside the island then.
- Esc is the game's own menu and not the mode's to take: the group stays in hand under it. 1 to 9, 0, the right mouse
  button, Tab and B let it go; M and the middle mouse button take another piece into the hand in its place.
- P right after a stamp picks the stamp's pieces (once); leaving the precise tool, the group is in hand again.
- The save card closes at once, so a save the server made says so in a line: "Saved. Find it in the catalogue (Tab),
  under Yours: Saved groups." (`GroupSaved`). Its name is the first "Group N" no group has.
- When what is picked cannot be saved the button is dimmed and a line under the panel's actions says why, for a full
  list (50) and a list not read yet too.
- The catalogue's search finds groups by their names; the chips are for pieces and hide in Saved groups.
- A stamp is a placing: its pieces go to Recently used, as a duplicate's do.
- No sound: no stone-placing sound of the game's is known to fit.

None of "Done when" below has been tried in the game. Its server side runs in the tests (`AccountGroupsTests`: 2 and
250 pieces saved, 1 and 251 refused; a 12-piece group of turned, sized, tipped and walked-through pieces saved, its
pieces read back as the game gets them, and stamped as the game stamps it, stood by `GroupStamp` and sent as one
placing: it stands back as it stood, Ctrl+Z after two stamps takes the second whole and Ctrl+Y brings it back, and at
1,995 pieces it is refused whole). A 12-piece group turned 90 degrees runs in `GroupStampTests`, where each piece's own
axes, a tipped one's too, are the quarter turn of what they were. What the hand holds when a group's pieces come late
runs against the tool made in a stand-in of the game with no character (`BuildToolTests`), for a slot, 0, the
catalogue and B; nothing the tool does at the crosshair (M, the mouse buttons, a stamp) can run there.

A builder saves a group of standing pieces (a furnished corner, a gatehouse bay, a street lamp with its post) under
a name, and stamps it again anywhere, on this island and later.

## What the player sees

**Saving.** In the precise tool, with 2 to 250 pieces picked, the panel's actions get **Save as group** (and
Ctrl+G, the page owns the keys there). A small card opens beside the panel: a name (filled with "Group 4", selected
for typing, 40 characters), "14 pieces, 6.2 x 4.0 x 5.5 m", Save and Cancel. With 1 piece, or more than 250, the
button stays and says why: "Select 2 to 250 pieces" or "312 selected, a group holds 250".

**Finding.** In the Catalogue tab, YOURS has **Saved groups** with its count. Its view is a grid of wider cards: the
catalog picture of the group's largest piece, its name, its size in metres and "14 pieces". Hover shows Rename and
Delete ("Delete "Gatehouse bay"? The pieces on your island stay.").

**Stamping.** A click on a card closes the Catalogue and puts the group in hand, without touching the nine slots.
The group hangs at the crosshair as the piece in hand does: every piece where it stands in the group, its bottom at
the aim, faint, with its footprint outlined on the ground. The readout over the bar says "Gatehouse bay, 14 pieces"
and the island card "312 + 14 / 2,000". Q and E turn it around the upright axis, F and V raise and lower it, Alt
holds the height, G changes the grid; size, tilt (R) and next in row (N) are dimmed. Left click places all of it at
once, and it stays in hand for the next one; 1 to 9, right click, Esc, Tab or B let it go. Right after placing, P
opens the precise tool with the whole group picked, for fine nudging.

**When it does not fit.** On an island with less room than the group, the footprint turns red, the readout says
"Needs 14, room for 9" and a click places nothing: never half a group. A piece of the group outside the island makes
the whole group refused the same way.

**Empty.** Its icon (below) and "Select 2 to 250 pieces in the precise tool (P) and save them as a group."

## Rules

- 2 to 250 pieces a group (one message), 50 groups an account, names of 1 to 40 characters.
- Kept on the server per account, for every island. A group holds each piece's key, place relative to the group's
  bottom centre, turn, size and whether it is walked through.
- Placing is one change: one Ctrl+Z takes the whole stamp back (the server already records a change of many pieces as
  one step). Saving, renaming and deleting are not undone by Ctrl+Z.
- Only a builder may stamp, and the island's room counts.

## How it works

- **Store:** `saved_groups (id, account, name, piece_count, size_x, size_y, size_z, cover_key, saved_at)` and
  `saved_group_pieces (group_id, key, x, y, z, pitch, yaw, roll, scale, collides)`.
- **Messages:** `SaveGroup(name, ids)` (the server reads the pieces from the island, so a client cannot invent one),
  `RenameGroup`, `DeleteGroup`, the list sent on join (`SavedGroups`, headers only) and a group's pieces when it is
  first taken in hand (`GroupPieces`). Placing reuses `PlacePieces`.
- **Client:** the group in hand is local meshes the line through the screen ignores (or it would aim at itself);
  lights and fires of the group are left out of the preview above 30 pieces. Turning a group turns every piece's
  place and turn around its bottom centre.
- **Cover:** the largest piece by its catalogue size. House-kit parts have no catalog picture and the game draws one
  in half a second; that is fine for one cover a card.

## Pictures and sounds

- Picture: none. An empty list shows its icon from the left column, drawn large (`EmptyIcon.vue`).
- Sound: the game's own stone-placing sound for a stamp, if one fits.

## Taken from the review, and refused

- Taken: 2 to 250, all or nothing, one undo step, stays in hand, P picks the stamp, a single cover picture, anchor at
  the bottom centre, the ghost ignored by the aim, Rename and Delete.
- Refused: three-picture collages and eight guild seals (grey on grey at a tile's size); turning a group on three axes
  in the first version (the precise tool already turns many pieces only around the upright one).

## Done when

- Save at 2 and 250 pieces works; 1 and 251 say why not.
- A 12-piece group with scaled, turned and walked-through pieces stamps back exactly, turned 90 degrees with Q.
- Two stamps, then Ctrl+Z: the second stamp's 12 pieces go at once; Ctrl+Y brings them back.
- At 1,995 pieces the 12-piece group is red and places nothing.
- P right after a stamp shows the 12 pieces picked.
