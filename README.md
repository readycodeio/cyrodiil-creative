# Cyrodiil Creative

Build your own island in *The Elder Scrolls IV: Oblivion Remastered* with
[OblivionMP](https://docs.ready.mp/oblivion-mp/docs/what-is-oblivion-mp) on ReadyM.
Start on a flat platform over the sea or pick one of 301 locations in Cyrodiil.
Choose from over 9,000 pieces, including fort walls, furniture, trees and effects such as fog.
You can build alone, invite visitors or let friends build with you.

**Playtest status.** In an early playtest, one player reached the island, browsed the catalogue,
placed pieces and flew.
Multiplayer building and performance at the default limit of 2,000 pieces still need
[playtesting](docs/playtesting.md).

## Place your first piece

1. In the OblivionMP launcher, [join a server](https://docs.ready.mp/oblivion-mp/docs/joining-and-saving)
   running Cyrodiil Creative. Your island starts private.
2. After the welcome guide, choose **Start from scratch** or a location and select **Build here**.
3. Press **Tab** to open **Pieces**. Search for a wall and click its picture.
4. Aim at the ground. Press **Q** or **E** to rotate the wall, then left-click to place it.
5. Press **N** to extend the wall in a row. Press **Ctrl+Z** to undo the last change.

The server saves your changes as you build. Press **O** to open **Your island** and
[save a backup](docs/islands.md#save-and-restore-a-backup) before making a big change.

| To do this | Use |
| --- | --- |
| See the controls for your current view | **H** |
| Fly or land | Press **Space** twice |
| Switch between building and normal play | **B** |
| Move a piece | Aim at it, press **M**, then left-click to place it |
| Remove a piece | Press **0** to empty your hand, then hold the right mouse button on the piece for half a second |
| [Invite a friend](docs/islands.md#invite-a-friend) | **O** > **Your island** > **Access** |

See the [building controls](docs/building.md) for grid snapping, saved groups and camera modes.
The [island guide](docs/islands.md) covers locations, size, weather, backups and visits.

## Build the mod from source

Use PowerShell 7, Git LFS, [.NET SDK 10.0.303 or a compatible .NET 10 SDK](global.json) and Node.js 22 or later.
From the repository root, run the following commands to download the SDK packages, run the C# and UI
tests and build the mod.

```powershell
git lfs pull
./pack.ps1 -PackOnly -Test
```

The package goes into `out/mods/CyrodiilCreative`. To host a game, follow the
[server installation and configuration guide](docs/server.md). You need a compatible OblivionMP
server with `OblivionMP.Chat`.

## Work on the mod

- [Development guide](docs/development.md) covers the source tree, tests, UI preview and catalogue tools.
- [Playtest checklist](docs/playtesting.md) separates earlier observations from checks that still need a game session.
- [Feature plans](docs/plans/README.md) explain the original design decisions.
