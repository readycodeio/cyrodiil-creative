# Develop Cyrodiil Creative

For prerequisites and a complete build, see [Build the mod from source](../README.md#build-the-mod-from-source).
Run each example from the repository root in PowerShell.

## Run tests

To run the C# tests, first make sure Git LFS has downloaded the ReadyM packages in
[`.sdk/`](../.sdk/). [nuget.config](../nuget.config) directs NuGet to this local feed.

```powershell
dotnet test tests/CyrodiilCreative.Tests
```

To install the UI dependencies and run the Vitest suite, use the lockfile in `ui/`.

```powershell
npm --prefix ui ci
npm --prefix ui test
```

Use the [server smoke test](server.md#check-that-the-server-starts) to check packaging,
native SQLite libraries and startup. Use the [playtest checklist](playtesting.md) for
input, rendering and multiplayer behaviour.

## Preview the UI

After installing the UI dependencies, start the development server.

```powershell
npm --prefix ui run dev
```

Open `http://127.0.0.1:5183/` in a browser. The preview simulates the game.
Append a scenario such as `#catalogue`, `#backups`, `#visit` or `#photo` to the URL.
The [screenshot script](../ui/scripts/shots.mjs) lists the available scenarios and screen sizes.

Stop the development server before taking screenshots. The script starts its own server on
the same port and writes images to `ui/test-results/shots/`. Install Playwright's Chromium
once if it is missing.

```powershell
Push-Location ui
npx playwright install chromium
npm run shots -- photo photofocus
Pop-Location
```

Use `npm --prefix ui run shots` for all scenarios at 1920x1080.
Add `-- 1366x768` to choose a resolution or `-- all` to cover every supported test size.

## Find the code

| Project | Start here for |
| --- | --- |
| [Common](../src/CyrodiilCreative.Common/) | Client and server messages in `CreativeContracts.cs`, island coordinates, building rules and catalogue keys |
| [Server](../src/CyrodiilCreative.Server/) | Island sessions, visits, access checks, backups and storage |
| [Data](../src/CyrodiilCreative.Data/) | SQLite tables and EF Core migrations |
| [Client](../src/CyrodiilCreative.Client/) | Player input, placement previews, flight, camera controls and local rendering |
| [UI](../ui/src/) | Vue components for the heads-up display, catalogue, island panel and guides |
| [Tests](../tests/CyrodiilCreative.Tests/) | C# tests for shared rules, client behaviour and server state |

## Follow an island from storage to the screen

1. **Load the island.** The server reads the island from SQLite when the first visitor arrives.
   [IslandWorlds](../src/CyrodiilCreative.Server/Islands/IslandWorlds.cs) gives each active island
   a separate world, so two owners can build in the same location without seeing each other's changes.
   The platform discards the world when the last visitor leaves.
2. **Prepare the location.** The server sets the arrival point and hides both the objects excluded
   for that location and the scenery that builders removed there. The client waits for the ground
   before letting the player walk. A marker can sit above or below the terrain.
3. **Draw the pieces.** The server sends the full island after a load, then sends changes.
   [IslandModel](../src/CyrodiilCreative.Client/Islands/IslandModel.cs) renders each piece locally.
   Positions use centimetres from the island centre. Moving the island changes that origin.
4. **Apply edits.** [IslandDraft](../src/CyrodiilCreative.Client/Islands/IslandDraft.cs) shows local
   edits while the server checks them. The server saves accepted changes and sends them to visitors.
   A rejected edit reverts to the server's state.

Weather belongs to the island's area. [IslandHours](../src/CyrodiilCreative.Common/Islands/IslandHours.cs)
calculates a time offset for the sky. Each client applies that offset while the server clock,
date and schedules continue as usual.

## Regenerate pieces and locations

The repository includes the generated data. You only need the
[OB:MP asset catalog](https://catalog.obmp.readym.io) bundle when updating it.
Replace the example path with the folder containing `catalog.json`, `effects.json` and `places.json`.

```powershell
$bundle = 'D:\Assets\bundle'
node tools/catalogue/build.mjs $bundle
node tools/locations/build.mjs $bundle --check-pictures
```

**Saved islands refer to pieces and locations by key.** Both tools stop before writing if a key
would disappear or change meaning. Review each reported key. The `--allow-drop` and `--allow-remap`
overrides can cause existing islands to lose pieces, display different assets or move.

### Pieces

[The catalogue generator](../tools/catalogue/build.mjs) writes two files.

- [pieces.tsv](../src/CyrodiilCreative.Common/Pieces/pieces.tsv) maps each key to an asset.
  Optional fields describe passable pieces (`walk`), lights (`light`), visual effects (`effect`)
  and meshes the cursor ray cannot hit (`nohit`). The client uses bounding boxes for these
  hard-to-select meshes. [nohit.tsv](../tools/catalogue/nohit.tsv) lists them.
- [catalogue.json](../ui/src/data/catalogue.json) supplies names, sets, categories, sizes and
  preview links. The UI loads pictures and effect previews from the catalog site.
  If a picture is unavailable, you can still find the piece by name.

### Locations

[The location generator](../tools/locations/build.mjs) combines eight fixed locations with
map markers. It writes coordinates and facing directions to
[locations.tsv](../src/CyrodiilCreative.Common/Islands/locations.tsv) and display details to
[locations.json](../ui/src/data/locations.json). The `--check-pictures` option checks the deployed
images before writing. If the bundle is newer than the site, the check can fail.

[without.tsv](../src/CyrodiilCreative.Common/Islands/without.tsv) is maintained separately.
Each row names a location, an eight-digit hexadecimal reference ID and the object to hide.
For example, the Kvatch list hides the Oblivion gate. Unknown locations, duplicate references
and malformed rows prevent startup.

[Cyrodiil Creative](../README.md) · [Feature plans](plans/README.md)
