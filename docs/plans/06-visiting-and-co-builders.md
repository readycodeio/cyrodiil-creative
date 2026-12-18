# Visiting and co-builders

## Status

Built on 2026-12-02, run in no game, and never with two players. It differs from the plan below in these ways:

- Since 2026-12-10 the islands to visit, and away from home the way home and who is on the island, are in the island's
  panel (`IslandPanel.vue`), which O opens docked beside the game, and no longer in a tab of the window: what is said
  below of the Islands tab holds of that panel. The README says how the panel and the Pieces window stand now.
- **The Islands tab.** At home its left column lists Your island (Weather, Backups, Access) and Other islands (Visit
  islands). Away from home it has **Back to your island** at its top, then "Valen's island" with one section, On this
  island (who is on it, each one's role, and for a co-builder whether they build now), then Visit islands. A player who
  may not build where they are has no Catalogue tab and no bar in the window, and their search box searches islands.
- **No B for a visitor** is kept as: B builds nothing for one who may not build, and opens the window at the Islands tab
  instead. Nothing else would reach the way home: the game's Tab is its own menu while not building, and is the mode's
  only while building. The key hints say "B islands". The invitation's line names the keys that reach the list from
  where the player is: B, or Tab while building, or B then Tab.
- **Visit islands** lists as planned. A card has the weather's render as its banner, "Valen is here, 3 on the island", "Valen
  is away" (connected, on another island) or "Valen is offline", the pieces, a tag (Invited, or You build here) and Visit, or Full with 31 others on it. The catalogue's
  search box narrows the cards by the owner's name while the section shows, and Refresh (the plan's Look again) asks
  anew. The store reads
  every island that is not private, the most pieces first and at most 500, with its owner's last nickname, co-builders
  and bars (`IslandStore.LoadListed`), without the update thread waiting; one read answers everyone who asks within five
  seconds, and the islands in use lie over it as they are now (`IslandDirectory`). A private island, one that bars the
  player and their own are never listed; an invite-only one only for those invited and its co-builders. The read counts
  no piece: each island keeps its count (`islands.piece_count`, the seventh migration, `PieceCounts`, which counts the
  islands kept before it once), written with every change of its pieces in the same transaction, and the read's query
  is made as the store opens, so an island's read the update thread waits for never waits long behind it. On a file of
  200 public islands of 2,000 pieces and 300 private ones of 1,000, on a desktop with the file in the disk's cache, the
  read took 4 ms (6 ms the first time), where counting the pieces took 42 ms (114 ms the first time). Left as it is: an
  island made private, and left by its owner, within the five seconds of a read can still be listed from it; a visit to
  it is refused (`IslandClosed`).
- **Inviting** is a part of the access card, beside who is on the island, and not a view of its own: the connected
  players not on the island, each with Invite. Refused on a private island (`IslandPrivate`). The invitation waits five
  minutes in the invited player's list and lets their account on as long, while the owner is there
  (`IslandSession.Asked`, which holds only the invitations that wait); their line says it for twenty seconds at the top
  of the screen, and a second invitation within those seconds is not said again. At most 16 of one owner's wait; one
  more ends the oldest. Making the island private ends its invitations. One on the island as their invitation ends stays
  on it until they leave it (`IslandSession.LetStay`, a mark on the player, not the account): home, another island or a
  reconnect, and they come back only as anyone may.
- **An invitation takes back a bar** of that account: the owner named them. One let build is on the island already, so
  never barred.
- **The owner's leaving sends nobody home.** Invite only lets on only while the owner is there, as planned, but one on
  the island stays on it as the owner leaves, and their next load does not send them home (`IslandSession.Keeps`). A
  co-builder removed while on the island stays as one invited, until they leave it.
- **Co-builders** are let build by the Co-builder toggle in the row of someone on the island, and listed under
  "Co-builders (2)", greyed with "offline" while not connected, each with Remove. Letting build, or no longer, names a
  player on the island by their number, as a bar does (`NotOnIsland` for anyone else), so a game cannot name an account
  it made up; taking off names the account. Not from the invite list, which the plan offered as well: a player is let
  build once they came. Kept in `island_builders` (the sixth migration, `CoBuilders`), each by the nickname its account
  was last seen with, at most 16 (`CoBuildersFull`).
- **Building as a co-builder.** `IslandSession.MayBuild` is the owner, or a co-builder while the owner is on the island.
  Undo was each builder's own already; an undo or a redo takes a piece away or moves it only where it stands as the
  change left it, so a co-builder's Ctrl+Z leaves a wall the owner moved since, and the owner's undo of the move still
  works. A co-builder moves or removes at most 20 pieces in one change, held by the server too (`TooMany`), so their
  precise tool picks 20 and has no Select all; placing is not held to it, so a saved group of theirs stands whole.
  Weather, backups and access stay the owner's (`NotYours`, "You may not change that here."). The game knows its role
  from the island's beginning (`IslandBegin` carries it), so a co-builder's is never taken for the owner's. As the owner
  leaves or drops, each co-builder's game hears it (`RoleOnIsland`, compared every tick) and ends building: a group or a
  moved piece in hand is let go, the precise tool closes, and the line says "Valen left: building waits until they
  return.", and "Valen lets you build here: press B." once they are back. One who arrives while the owner is away hears
  "Valen is away: you build here once they are back."
- **Nothing is built on the way.** The server puts a player on the other island at once, and their game shows the one
  they leave until its load, and a piece is placed in an island's own measures. So the game ends building as it asks
  for a visit or the way home, and the server refuses every change of pieces, undo, redo and stamp of a player on their
  way to another island, sent home too, until their game asks for it with a new pawn (`OnTheWay`, by
  `Visitor.ChangedIsland`). Arriving never builds.
- **At most 32 on an island**, the owner and 31 others (`VisitWire.MostOnIsland`), checked as anyone comes; the
  owner always gets on. The plan's 8 held until 2026-12-18: nothing of the platform's asked for it, and it was fewer
  than the 16 co-builders an island keeps.
- **Messages,** as the plan names them but: `AskIslands` and its answers `IslandList` and `OnlinePlayers` (whom to
  invite); `Visit(owner)`, `GoHome`, `Invite(player)`, `Invited(owner, name)`; `SetCoBuilder(player, on)` and
  `RemoveCoBuilder(account)` in place of `SetCoBuilder(account, on)`, split as a bar and its taking back are;
  `IslandCoBuilders` to the owner; `RoleOnIsland(island, owner, role, mayBuild)` to everyone on the island; and
  `IslandPeople`, which now carries each one's role and goes to everyone on the island (it was the owner's alone).
  `IslandBegin` carries the player's role as well. New refusals: `IslandClosed`, `IslandCrowded`, `NoSuchIsland`,
  `IslandUnread`, `IslandsUnread`, `IslandPrivate`, `NotOnline`, `CoBuildersFull`, `OnTheWay`.
- **Limits.** A visit and the way home read an island the update thread waits for, and have the game load: two at
  once, then one in five seconds (`TooSoon`). A read that fails leaves the player where they are (`IslandUnread`). A
  visit to an island nobody is on reads what its gate asks (its owner, access, bars and co-builders) first and its
  pieces only for one it lets on, in the one wait (`IslandStore.Load`). The list: three asks at once, then one a second
  (`TooFast`), and the store read once in five seconds for everyone.
- **"Martin joined"** shows under the island card for four seconds, for everyone on the island; nothing for the first
  list after a load. The HUD's card is "Valen's island" by the nickname the server knows: "An island" until it does.
- **Not built:** the sounds (no chime of the game's was tried).

Of "Done when" below, in the server's tests: a private island is never listed, and a public one with ten pieces is
while its owner is offline (`IslandDirectory`, on the store's read too); a visit puts the player on the island and in
its world, marked to be put where its arrivals stand at their next pawn (the host does that, as it did for one sent
home), and one refused or unread leaves them where they were (`IslandGate`);
with the island full of others, one more is refused and the owner still gets on; owner and co-builder build at once, and each
one's undo takes back only their own, and leaves a piece the other moved since (`IslandBuilds`); nothing is built, undone
or redone on the way to another island; as the owner leaves, the co-builder is told they may not build; one who stayed
past their invitation, or past being let build, is refused once they left; only a player on the island is let build;
the list reads each island's kept count, which the migration fills; a refused island's pieces are not read. In the game
half's tests: building ends with the group in hand let go as the owner leaves and as a visit is asked (`BuildTool`), the
role is the server's from the island's beginning (`IslandModel`), and what a co-builder hears (`RoleWatch`). In the
page's tests and pictures: the list, the way home, the access card's co-builders and invitations, the invitation's line,
the chip and card, and who came. The server's glue (`IslandHost`, which marks a player on the way and sends the role
with the island), the page's Visit ending building (`BuildOverlay`), a game loading into another island, and two
players seeing each other run in no test.

A player goes to another player's island to look at it, and an owner lets chosen players build on theirs.

## Today (read in the code)

The server can put a player in any island's world (`IslandSessions.Enter` takes the owner, `IslandWorlds.Enter`
moves the player), and every change of an island already goes to everyone on it. `IslandHost` always passes the
player's own account, and only the owner may build (`IslandSession.MayBuild`). The server knows a player's nickname
while they are online (`Player.Nickname`). Going to another island is a change of dimension, which the platform
follows with a reload of the player's game.

## What the player sees

**Visit islands** (Islands tab) lists, in this order: invitations to you; islands where you are a co-builder whose
owner is online; public islands (those of offline owners only with at least 10 pieces, at most 50 shown, the ones
with people on them first). Each is a card: "Valen's island", "Valen is here, 3 on the island" or "Valen is away", "1,420
pieces", the island's weather as its banner (the catalog site's render) and **Visit**. A search by name narrows it.
Empty: its icon (below) and "No islands are open right now. Invite someone to yours from Your island."

**Inviting.** On Your island, **Invite** lists online players. The invited player sees a line at the top of their
screen for 20 seconds, "Valen invites you to their island", and the invitation waits in Visit islands for 5 minutes.
No new key: they accept from Visit islands (the line says "Tab, Islands").

**Arriving.** Visit closes the window; the game reloads into the other island; the visitor arrives at the owner's
arrival spot, in flight. The HUD's chip says **VISITING** (or **CO-BUILDER**) and the island card **VALEN'S
ISLAND 1,420 / 2,000**. Those already on the island see "Martin joined" under the island card for a moment.
**Back to your island** sits at the top of the Islands tab whenever one is away from home.

**Co-builders.** The owner turns **Co-builder** on for someone in ON YOUR ISLAND (or for an online player from the
invite list); the list keeps up to 16, offline ones greyed with their last nickname. A co-builder on the island while
the owner is there sees "Valen lets you build here: press B", builds with their own bar, favourites and saved groups,
and every change is everyone's at once. When the owner leaves or drops, building pauses for co-builders at once (what
they held is let go, the precise tool closes) with "Valen left: building waits until they return."

## Rules

- At most 8 on an island: 7 others and the owner's place, which is always kept.
- A co-builder builds only while the owner is on the island; cannot open the owner's settings (weather, access,
  backups, co-builders); picks at most 20 pieces in the precise tool (so no Select all); is held to the server's pace of
  changes. Their undo is their own; the owner's Ctrl+Z does not take a co-builder's change back, which is why backups
  come first.
- Access decides who may come ([Access](05-access.md)); a bar overrides everything.
- A visitor who may not build has no Catalogue tab and no B.

## How it works

- **Server:** a visitor's target island (`Visitor.Island`, the owner's account) replaces the player's own account in
  `IslandHost`; `MayBuild` becomes "the owner, or a co-builder while the owner is on the island". Store:
  `island_builders (island_id, account, nickname, added_at)` and the `accounts` nickname cache of the favourites plan.
  The directory is built from the islands in use, the public ones in the store and the invitations held in memory.
- **Messages:** `ListIslands()` and its answer, `Invite(player)`, `Visit(owner)`, `GoHome()`, `SetCoBuilder(account,
  on)`; `Invited(owner, nickname)` and `IslandPeople` (who is on, who builds) to everyone on the island.
- **Client and page:** the Islands tab's Visit view, the HUD's chip and card, the line for invitations.

## Pictures and sounds

- Picture: none. An empty list shows a slab on the water, drawn large (`EmptyIcon.vue`). Island cards use the
  weather renders.
- Sounds: the game's own for an invitation (a soft chime) and for someone arriving, if they fit.

## Taken from the review, and refused

- Taken: the directory that never lists a private island; co-building only with the owner present; 20 picked at most
  for co-builders; the owner's place kept; no new global keys; the arrival spot.
- Refused: J and K to answer an invitation (J is the game's journal); per-piece locks in the first version (the
  server already refuses a change made stale by another builder's); offline building.

## Done when

- A private island never appears in another's list; a public one with 10 pieces does while its owner is offline.
- An invitation accepted from Visit islands brings the player to the arrival spot, in flight, with the island whole.
- With 7 guests on, an eighth is refused, and the owner still gets back in.
- Owner and co-builder build at once; each one's Ctrl+Z takes back only their own.
- The owner drops while a co-builder holds a group: the co-builder is in flight with nothing in hand and nothing lost.
