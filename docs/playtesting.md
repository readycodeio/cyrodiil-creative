# Playtest checklist

## What earlier sessions covered

A single player reached the flat platform, placed pieces, opened the catalogue with pictures
and flew with a steady camera at 3440x1440. A session on 11 December 2026 also covered
time of day and photo mode. Those observations cover only part of the current build.

Previous C# and UI test runs passed. A Linux [smoke test](server.md#check-that-the-server-starts)
loaded the packaged mod and its configuration and created the SQLite database.
Multiplayer editing, full islands and the latest changes to placement still need in-game testing.

## Set up a session

Use matching game and server builds. Record the mod revision, ReadyM SDK version,
resolution, player count, location and number of pieces. Keep the game and server logs
for any failed check. Use a disposable island for clears and restores.

Start with these reported problems.

- [ ] **Dragging in the precise tool.** Press **P**, select a piece and drag an arrow a short distance.
  Check that the piece and handle move one quarter tile at the initial setting. Try the rotation
  ring and keyboard controls. Players reported that dragging had no effect with the older, larger step.
- [ ] **Kvatch.** Visit twice. Check for the gate, walls, invisible barriers and a persistent red sky.
  Earlier builds left the storm active even after hiding the gate. The distant city and scorched
  ground are expected to remain.
- [ ] **Raised floors.** From above and below, hold **Alt**, middle-click an elevated floor and extend
  it past the edge. Check that the preview stays level. Raise it with the wheel and release **Alt**.
  Repeat in overview. **Ctrl** + wheel should rotate without lowering a flying player or zooming the UI.

## Try a new account

- [ ] Join on foot. Movement should unlock once the ground is ready. Check that the player can walk
  without falling through the platform and can land after flying.
- [ ] Close the welcome guide with **Space**, **Esc** and a click on separate runs. Check for unintended
  jumps, menu openings or placements. Try **Back** and reopen the guide with **?**.
- [ ] Choose a location and complete the checklist by placing, turning and opening **Pieces**.
  Reconnect and verify that completed guides stay dismissed.
- [ ] Open **H**, **Tab** and **O** while building and while visiting. Check that text entry in chat and
  search fields does not trigger tools. Check the prompts at 1366x768 and on an ultrawide display.

## Build and edit

- [ ] Search and filter **Pieces**, choose a house kit part and preview an effect. Reopen the window
  and check its scroll position and filters. Check favourites, recent pieces and saved groups after
  reconnecting from another machine.
- [ ] Place a lamp, fire, effect and plant. Check light, animation, sound and collision. Try selecting
  a shrub or cobweb through both the crosshair and cursor. Aim through an arch at a piece behind it.
- [ ] Test all grid sizes, both tilt axes, surface attachment and reset. Copy a tilted piece, move it
  with **M** and extend a row with **N**. Check **0** highlights the empty slot.
- [ ] Remove a piece, then scenery. Check the red and amber timers, cancellation, undo and redo.
  A continuous hold should never switch from a piece to the scenery behind it.
- [ ] In overview, pan, zoom and drag to turn. Check that the character stays still and that releasing
  a camera drag leaves nearby pieces intact.
- [ ] Save and place a group. Check its orientation, boundary preview and single-step undo.
  Move or remove a copy immediately and check that a refused edit returns to the server's state.
- [ ] Change flight speed, land and reconnect. Try photo filters, focus and **F1**.
  Leave photo mode or trigger a load and check that the filter clears and building resumes when allowed.

## Change the island

- [ ] Move between a platform, a hillside and a map marker near water. Check arrival height, ground
  collision and alignment after returning. Resize in both directions. Try shrinking past a piece.
- [ ] Change ground, weather and time. Check that daylight continues and **World time** restores the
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
  Disconnect the owner with offline building enabled, then repeat with it disabled.
  Check that the visitor never sees owner settings.
- [ ] Restore a backup while a guest stands on a floor it will remove. Check that the guest enters
  flight before losing the floor and that both players lose their undo histories.

## Measure a large build

Test with a few pieces, several hundred and the default limit of 2,000. Record load time and
the longest frame for arrival, restoring, clearing and undoing a clear on both clients.

- [ ] Check that nearby pieces appear first, progress updates and walls block movement after loading.
  Compare the longest frame with the [loading plan](plans/01-island-loading.md) target of 33 ms.
- [ ] Move a 250-piece group. Try placing it near the limit and check that the server rejects the
  whole group if it cannot fit.
- [ ] With enough players, fill all 31 guest places. Check that the owner can still enter and that
  another guest cannot.

[Cyrodiil Creative](../README.md) · [Building controls](building.md) · [Island guide](islands.md)
