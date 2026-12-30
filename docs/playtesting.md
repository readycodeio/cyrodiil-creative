# Playtest checklist

Use this checklist to test the mod in game after the
[server smoke test](server.md#check-that-the-server-starts) passes.
Start with [reported problems](#recheck-reported-problems). For the
[multiplayer checks](#test-with-two-players), you need two players on the same server.

## Set up a session

Use matching game and server builds. Record the mod revision, ReadyM SDK version,
resolution, player count, location and number of pieces. Keep the game and server logs
for any failed check. Use a test island for any steps that delete or replace a build.

## Recheck reported problems

- [ ] **Dragging in the precise tool.** Press **P**, select a piece and drag an arrow a short distance.
  With the default grid, both the piece and the handle should move a quarter of a tile. Try the rotation
  ring and keyboard controls. Players reported that dragging had no effect with the older, larger step.
- [ ] **Kvatch.** Visit twice. The gate, walls and invisible barriers should be gone. Check whether the sky stays red.
  Earlier builds left the storm active even after hiding the gate. The distant city and scorched
  ground are expected to remain.
- [ ] **Raised floors.** Pick a floor piece. Hold **Alt** and middle-click a raised floor.
  Aim past the edge from above and below. The preview should stay level with the floor.
  Scroll to raise the piece, then release **Alt**.
  Repeat in overview. Use **Ctrl** + mouse wheel to rotate a piece. Check that your character
  stays at the same height in flight and the interface stays at the same zoom level in overview.

## Try a new account

- [ ] Join the server and wait for the ground to load. Walk across the platform, take off and land.
  Check that you stay on the surface when walking and landing.
- [ ] Close the welcome guide with **Space**, **Esc** and a click on separate runs. Check for unintended
  jumps, menu openings or placements. Try **Back** and reopen the guide with **?**.
- [ ] Choose a location and complete the in-game checklist. Open **Pieces**, rotate a piece and place it.
  Reconnect and verify that completed guides stay dismissed.
- [ ] Press **H**, **Tab** and **O** in turn while building and while visiting. Check that text entry in chat and
  search fields does not trigger tools. Check the prompts at 1366x768 and on an ultrawide display.

## Build and edit

- [ ] Search and filter **Pieces**, choose a house kit part and preview an effect. Reopen the window
  and check its scroll position and filters. Check favourites, recent pieces and saved groups after
  reconnecting from another machine.
- [ ] Place a lamp, a campfire, a fog effect and a plant. Check lighting, animation, sound and collision.
  Select a shrub or cobweb with the crosshair, then with the cursor. Aim through an arch at a piece behind it.
- [ ] Test all grid sizes, both tilt axes, surface attachment and reset. Copy a tilted piece, move it
  with **M** and extend a row with **N**. Check that **0** highlights the empty slot.
- [ ] Remove a piece, then scenery. Check the red and amber timers, cancellation, undo and redo.
  A continuous hold should never switch from a piece to the scenery behind it.
- [ ] In overview, pan, zoom and drag to turn. Check that the character stays still and that releasing
  a camera drag leaves nearby pieces intact.
- [ ] Save and place a group. Check its orientation, boundary preview and single-step undo.
  Move or remove a copy immediately. If the server rejects an edit, check that the client undoes it.
- [ ] Change flight speed, land and reconnect. Try photo filters, focus and **F1**.
  Exit photo mode or travel to another island. Check that the filter disappears and you can build where permitted.

## Change the island

- [ ] Move between a platform, a hillside and a map marker near water. Check arrival height, ground
  collision and alignment after returning. Enlarge the island and place a piece near the edge.
  Check that you cannot shrink the island if that would leave the piece outside its boundary.
- [ ] Change ground, weather and time. Check that time keeps passing and **World time** restores the
  shared clock. With default settings, check for unwanted creatures, NPCs or quest messages.
- [ ] Remove scenery, move away and return. Check which objects remain hidden after a restart.
  Restore the surroundings and undo. Try map travel and return with **O**.
- [ ] Save a backup. Clear the island, undo, then restore the backup. Check pieces, weather, ground
  and undo history. Try restoring a build that no longer fits, then enlarge the island and retry.

## Test with two players

- [ ] Build at the same location on separate islands. Check that neither player sees the other's
  changes. Visit one island together and check that both players see edits, weather and daylight.
- [ ] Test private, invite-only and public access. Check invitation expiry, custom arrival points,
  **Go home**, **Kick**, **Ban** and **Unban**. Try to place a piece during travel.
- [ ] Grant co-builder access. Try simultaneous edits and separate undo histories.
  Have the owner disconnect with **Co-builders build while you are away** on, then repeat with it off.
  Check that the visitor never sees owner settings.
- [ ] Restore a backup while a guest stands on a floor it will remove. Check that the guest enters
  flight before losing the floor and that both players lose their undo histories.

## Measure a large build

Test with a few pieces, several hundred and the default limit of 2,000. On both clients, record
how long it takes to join the island, restore a backup, remove all pieces and undo that removal.
Record the longest frame time for each action.

- [ ] Check that nearby pieces appear first, the progress counter updates and walls block movement after loading.
  Compare the longest frame with the [loading plan](plans/01-island-loading.md) target of 33 ms.
- [ ] Move a 250-piece group. Try placing it near the limit and check that the server rejects the
  whole group if it cannot fit.
- [ ] With enough players, fill all 31 guest places. Check that the owner can still enter and that
  another guest cannot.

[Cyrodiil Creative](../README.md) · [Building controls](building.md) · [Island guide](islands.md)
