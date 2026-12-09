# Cyrodiil Creative: notes for agents

Read [README.md](README.md) first: what the mod is, its layout, how to build and test it, and what has not been checked
in the game.

@docs/agent-conduct.md

- **Never an em-dash**, anywhere: code, comments, texts, docs, commit messages. Lines end with LF. A test checks both
  (`tests/CyrodiilCreative.Tests/Rules/RepoRulesTests.cs`).
- **No tuples and no anonymous types** in the C#: a record or a class with a name, beside its use, says what the values
  are. A `readonly record struct` for a small value, which costs the update thread no more than a tuple did. EF Core's
  migrations are left as it makes them. A test checks it (`RepoRulesTests`).
- **Verify before handing back:** `dotnet test tests/CyrodiilCreative.Tests`, `cd ui; npx vitest run`, and after a change
  of the server half or the packaging `./pack.ps1 -PackOnly` then `./tools/smoke/run.ps1 -ServerDir <server>`. After a
  change of the page, `npm run shots` in `ui/` and look at the pictures.
- **The game cannot be started from here.** A description in a doc or a passing unit test does not show that something
  works in the game. Say what was checked and what was not.
- **The platform's API and its quirks** are in the sibling checkouts, when they are there: the SDK's source in
  `oblivion-mod` (branch `rp-framework`), and a mod that uses the same APIs in `cyrodiil-roleplay`, whose
  `.claude/skills/oblivionmp-platform/SKILL.md` lists what was learned the hard way. Check a claim about the platform
  against the native code (`OblivionMp/src/Control/PropControl.cpp`) before relying on it.
- **A piece's key is forever.** Saved islands hold catalogue keys: `tools/catalogue/build.mjs` may add and drop pieces,
  never change what a key means.
- **One update thread** runs every server mod at 10 ms a tick. Nothing on it waits for the disk except the read of an
  island as its first visitor comes (`IslandStore.LoadOrCreate`).
- Do not commit or deploy unless asked. The rest of how to commit is `commit` in
  [docs/agent-conduct.md](docs/agent-conduct.md).
