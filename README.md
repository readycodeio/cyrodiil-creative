# Cyrodiil Creative

Cyrodiil Creative is a building mod for [OblivionMP](https://docs.ready.mp/oblivion-mp/docs/what-is-oblivion-mp),
ReadyM's multiplayer platform for *The Elder Scrolls IV: Oblivion Remastered*.

You get a private building area called an **island**. Start with a flat platform over the sea
or build on the existing terrain at one of 301 locations in Cyrodiil. You can use more than
9,000 pieces from the game to build anything from a lakeside cottage to a hilltop fortress.

## Place your first piece

1. In the OblivionMP launcher, [join a server](https://docs.ready.mp/oblivion-mp/docs/joining-and-saving)
   that runs Cyrodiil Creative.
2. Choose **Start from scratch** for a flat platform or pick a location in Cyrodiil.
   Select **Build here**.
3. Press **Tab** to open the **Pieces** catalogue. Search for `wall` and click a wall section.
4. Aim where you want the wall to go. Press **Q** or **E** to rotate it, then left-click to place it.
5. Press **N** to add another section beside the first. Press **Ctrl+Z** to undo the last change.

The server saves your work automatically. To keep a copy of your current design,
[save a backup](docs/islands.md#save-and-restore-a-backup) before making major changes.

## Building controls

| Action | Control |
| --- | --- |
| Show the controls for your current view | **H** |
| Fly or land | Press **Space** twice |
| Turn building on or off | **B** |
| Move a piece | Aim at the piece, press **M**, then left-click at the new location |
| Remove a piece | Press **0** to empty your hand. Aim at the piece and hold the right mouse button for half a second |
| Open the island panel | **O** |

The [building guide](docs/building.md) shows how to line up pieces, save groups and build from above.

## Build with friends

1. Ask your friend to join the same server.
2. Press **O**, open **Your island** > **Access** and choose **Invite only**.
3. Select **Invite** beside your friend's name. They have five minutes to press **O**,
   open **Visit** and select your island.
4. Once they arrive, select **Co-builder** to let them build with you.

By default, co-builders can keep building while you're away. You can
[change this setting](docs/islands.md#let-a-visitor-build) under **Access**.

## Build the mod from source

Install PowerShell 7, Git LFS, Node.js 22 or later and the [.NET 10 SDK specified in global.json](global.json).
Run these commands from the repository root in PowerShell.

```powershell
git lfs pull
./pack.ps1 -PackOnly -Test
```

The first command downloads the ReadyM SDK packages. The second runs the C# and UI tests
and builds the mod in `out/mods/CyrodiilCreative`.

To host a game, follow the [server setup guide](docs/server.md). You'll need a compatible
OblivionMP server with `OblivionMP.Chat` enabled.

## Development and testing

In-game tests have yet to confirm that players see each other's edits as they build together
or that islands load smoothly at the default limit of 2,000 pieces.

- [Test the mod in game](docs/playtesting.md)
- [Run tests, preview the interface and update the catalogue](docs/development.md)
- [Read the original feature plans](docs/plans/README.md)
