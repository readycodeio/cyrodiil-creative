# Island loading

Load nearby pieces first so the player can see the area around them while the rest of the
island loads. Spread the work over several frames, leaving lights and plants until last.

## Status

The first implementation dates from 2 December 2026. The platform changes were in
`oblivion-mod` commit `b1839d42` on `rp-framework` (`PropControl::Tick`, `CollectWaiting`,
`SpawnWaiting`, `SpawnAgain` and `PropSpawnOrder.h`). The mod tracks progress in
`IslandModel.CheckRising` and displays it on the island card.
[Large-island performance](../playtesting.md#measure-a-large-build) still needs in-game testing.

### Implementation notes

- The mode counts what stands itself (`ILocalProps.TryLocate` on each piece not yet seen standing, four times a second
  while the island rises) instead of reading a new count from the platform. `TryLocate` now says false for a piece
  that waits to stand again after a load, as its contract already said for one that waits for the pawn, so the count
  sees the re-stand. The count is trusted only once the pawn has settled (6 s); until then the island rises.
- Rings follow the pawn where it is now, not where it stood as the island began to arrive.
- Placing only records a prop and the tick alone spawns it, within the budget, so an island that arrives after the pawn
  settled does not stand in one frame either. Outlines and boxes of the tools still stand at once. A prop keeps its
  outline (`Highlight`) for the actor it gets later.
- A prop held by a character is not held back with the island's plants and lights.
- A spawn that fails without naming no mesh waits half a second before it is tried again, so it never holds the front
  of the line; the stand-again flag goes only once the new actor stands.
- The per-prop log line is left out while a wave runs; the wave's line is timed from its first prop.
- A piece that never stands holds the island 3 s after the last one rose, counted from the pawn settling.
- Not built: the in-place collision rebuild and spawning Static at once (both need the game to try), and the slab
  first (it is a solid prop at the island's middle, ranked by its ring like any other).

## Today (read in the platform's code)

`PropControl` in oblivion-mod (`OblivionMp/src/Control/PropControl.cpp`) keeps the mod's local props in a
`std::map` by handle, so in the order they were added. A prop that collides is held back until the player's pawn has
been the same for 5 seconds (`PawnSettle`): one stood sooner blocks nothing, which was seen in the game. Then, in one
tick, `Tick` destroys every solid prop that already stood (`_restandPending`) and `TrySpawn` spawns every prop that
has no actor: no budget per tick. Props that do not collide stand at once. A prop unmoved for 1 second is made
Static, at most 16 a tick (`MostSettledPerTick`). An island of 2,000 pieces is 2,000 `StaticMeshActor`s in one frame.

On the mode's side, the server already puts an arriving player in flight and refuses walking until the game reports
that the island's ground stands (`IslandWorld`, `GroundSettleSeconds`), and the island's weather is on its world
before the player's game joins it.

## What the player sees

1. The game's own loading screen, as today (a join, a reload into another island).
2. The slab and the weather at once. The player flies; the island card at the top right reads
   **RAISING ISLAND 1,140 / 1,842**, its bar filling. On an island of a few hundred pieces this lasts under half a
   second, so the card shows the word only after 300 ms: a small island never flickers.
3. Pieces rise around the player first, floor before wall before roof (lowest first near the player), then outward
   in rings, then what does not collide: fires and lights catch last, on the walls and tables that hold them.
4. The card settles into **ISLAND 1,842 / 2,000** with a short glint along its border, and walking (H) and building
   unlock. Flying, looking, the Catalogue and the bar work all along.

While it rises, H shows dimmed with "a moment: the island is still rising", and placing, removing, copying, moving
and the precise tool wait: a click could hit the wall behind a bookcase that has not risen yet.

## How it works

**Platform (oblivion-mod, `PropControl`)**
- A spawn budget per tick: a time cap (about 2 ms, measured) and a count cap (about 20 solid actors), at least one.
- Order: the slab; then colliding props in rings of 16 m around where the pawn stood when the island began to arrive,
  lowest first within a ring; then props that do not collide. No per-tick re-sorting, and no "big before small": the
  platform has no mesh bounds at that point, and scale alone ranks a doubled candle over a tower.
- The 5-second re-stand: first try to rebuild a prop's collision in place (its collision profile set again, or its
  physics state recreated) without destroying the actor. Only if that does not make it block: a make-before-break
  swap, one prop at a time inside the same budget, never for props that do not collide (no doubled lights).
- Props that arrive with an island spawn Static at once, if the engine takes it (to be tried): it saves the second
  pass a second later. Otherwise the Static pass shares the same budget.
- `ILocalProps` gains a count of the mod's props still waiting, so the mode can show the progress.
- A log line at the end: pieces, total time, the longest frame, frames over 33 ms.

**Mode**
- Client: the island card reads the waiting count; building and walking wait for zero (the server's walking rule
  stays). The page's card shows RAISING ISLAND with the count.
- Server: nothing new. The order of the pieces in the messages does not matter once the platform orders spawns.

## Pictures and sounds

None. The island card is the feedback. No curtain over the game: the player watches the island rise.

## Taken from the review, and refused

- Taken: budget in time and count, rings from the arrival point, lights last, card morph with a 300 ms delay,
  waiting to unlock walking until the nearby solid pieces have their collision.
- Refused: a "Setting the stone" curtain and a slow-load picture (the game's own loading screen is there already);
  shortening the 5 seconds by a physics probe (the wait is about collision that does not block, not physics
  readiness); a flight speed cap; predictive spawning ahead of the flight (rings are enough for a 128 m slab at the
  budget's speed; revisit if testers outfly it).

## Done when

- A 2,000-piece island: no frame over 33 ms from the first spawn until 2 s after the last; the whole island stands
  within 4 s of the pawn settling.
- 300 pieces: standing within 0.5 s of the pawn settling. The card shows RAISING on every join, for the 5 s the
  platform holds solid pieces: the island does not stand then.
- Walking on an upper floor, leaving, joining again: the floor stands under the player before walking unlocks; no
  fall.
- Pieces placed by the owner while a visitor's island is still rising reach the visitor once, in place.
- The 5-second re-stand on a standing island: no piece vanishes for a frame, and walls block afterwards.

## Open

- Whether a prop's collision can be made to block without respawning it (the first thing to try in the game).
- Whether a StaticMeshActor can be spawned Static and keep its mesh's collision.
