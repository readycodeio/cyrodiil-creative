# Install Cyrodiil Creative on a server

## Check the prerequisites

- Install PowerShell 7, Git LFS, Node.js 22 or later and the .NET 10 SDK.
  [global.json](../global.json) specifies the SDK version and roll-forward policy.
- Follow the [OblivionMP installation guide](https://docs.ready.mp/oblivion-mp/docs/Server/installation)
  to set up a Windows x64 or Linux x64 server. The server host needs the .NET 10 runtime.
- Keep the bundled `OblivionMP.Chat` mod enabled. Cyrodiil Creative uses it to detect when a player is typing.
- Match the server and game builds to the ReadyM SDK in [`.sdk/`](../.sdk/).
  The packaging script checks the version if it finds the SDK in the server's `sdk/` directory.
  If that directory is missing, verify compatibility yourself before installing.

Run the commands below in PowerShell from the repository root.
Replace the example path with the folder that contains `server.exe` or `server`.

```powershell
$server = 'D:\Servers\oblivion-server'
git lfs pull
./pack.ps1 -PackOnly -Test
```

The script installs UI dependencies as needed, runs the UI and C# tests and builds
`out/mods/CyrodiilCreative`. If NuGet reports invalid SDK packages, check that Git LFS
downloaded all six `.nupkg` files into `.sdk/`.

## Check that the server starts

This optional smoke test runs the package on a temporary copy of your server.
It uses Docker for a Linux server and runs a Windows server directly.

```powershell
./tools/smoke/run.ps1 -ServerDir $server
```

The test checks the startup log for errors, the mod's startup message and creation of
`creative/islands.sqlite`. It does not connect a player.

## Install or update the mod

**Stop the server first.** The installer replaces `mods/CyrodiilCreative/`, including
`server/config.json`. Keep your database outside that directory. Back up the database
and any custom settings before updating.

```powershell
./pack.ps1 -ServerDir $server
```

1. If your old config differs from the packaged one, the installer saves it as
   `CyrodiilCreative.config.previous.json` in the server root. A later install can overwrite this copy.
2. Transfer your custom values to the new `mods/CyrodiilCreative/server/config.json`.
   Check `database.path` before starting the server. Unknown configuration keys can prevent startup.
3. Start the server and look for `[CyrodiilCreative] Server half up` in the log.
   Join with a compatible game client and [place a piece](../README.md#place-your-first-piece).

If you omit `-ServerDir` during installation, the script uses `OBLIVIONMP_SERVER` or looks for
the newest `oblivion-server-*` folder in the repository root. Use `-PackOnly` to build without installing.

## Configure the server

The [shipped configuration](../src/CyrodiilCreative.Server/config.json) uses centimetres for distances.
A dot in the table indicates a nested key. For example, `path` is inside `database`.

| Key | Default | Effect |
| --- | --- | --- |
| `database.path` | `creative/islands.sqlite` | SQLite file for all islands and accounts. Relative paths start at the server root |
| `island.area` | `L_Tamriel` | World area for a flat platform. Named locations use their own area |
| `island.originX`, `island.originY`, `island.originZ` | `-294400`, `68200`, `250` | Centre of the platform's top surface |
| `island.side` | `12800` | Width of a medium island. Small uses half this width and large uses 1.5 times the width |
| `island.height`, `island.depth` | `12800`, `1600` | Build limits above and below the origin |
| `island.mostPieces` | `2000` | Piece limit per island, regardless of size |
| `island.arrivalHeight` | `15` | Initial height above the platform. Named locations use their own arrival height |
| `noHarm` | `true` | Prevents damage to players |
| `noNpcs` | `true` | Hides the game's people and creatures on islands |
| `noQuests` | `true` | Disables quest scripts across the server |
| `hideFlyers` | `false` | Set to `true` to hide flying characters from everyone, including themselves |

The server applies EF Core migrations when it opens the database. It refuses databases
with a nonzero SQLite `user_version` or migrations it does not recognise. Preserve the old file before
choosing a new path. A new database starts with empty islands.

[Cyrodiil Creative](../README.md) · [Development guide](development.md) · [Playtest checklist](playtesting.md)
