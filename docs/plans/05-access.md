# Access

## Status

Built on 2026-12-02, run in no game. It differs from the plan below in these ways:

- Since 2026-12-10 who may come is a section in the island's panel (`IslandPanel.vue`), which O opens docked beside
  the game, and no longer in a tab of the window: what is said below of the Islands tab holds of that panel. The
  README says how the panel and the Pieces window stand now.
- Visiting was the next plan's, so in this build nobody but its owner was on an island: sending home, barring and the
  question before Private ran only in the tests and in the stand-in game (`#access`, `#makeprivate`, `#senthome`), and
  the card said so in a quiet line until [visiting](06-visiting-and-co-builders.md) was built; the line is gone with
  it. What visiting needed was there: `Visitor.Island`, the owner of the island a player is to be on, their own until a
  visit changes it; `IslandGate`, which puts a player on an island and sends one home, and `IslandSessions.TryEnter`
  under it, which asks `IslandSession.Admits` at both ways onto an island the server has (as a player connects, and as
  their game asks for its island); each visitor's account in their session; `IslandSession.Asked`, the accounts asked
  onto an island by invitation, which invitations fill; and `IslandPeople`, which this build sent to the owner alone and
  visiting sends to everyone on the island. `TryEnter` reads another's island without making it
  (`IslandStore.Load` in place of `LoadOrCreate`, still the one read the update thread waits for): the island of an
  account that never played is refused with nothing made, and a refused island is not taken into use nor its backups
  read. A
  player refused by the island they were on, as their game asks for it, goes home told why as one sent there: barred,
  "sent you home"; else by the island's access (an account with no island counts as private).
- The store is as planned, its fifth migration (`IslandAccess`), with the `accounts` table the favourites plan left for
  the feature that shows names: account, nickname and last seen, written as the server learns a connected player's
  nickname (`Player.Nickname`, which their game sets a moment after it connects; the server asks the platform once a
  second until it has one). The barred list names each account by the nickname it was last seen with, else the one it
  had when it was barred, while the island is in use too: a nickname the server learns is put on that account's bars
  at once (`IslandAccess.Named`), and a bar made before its player's nickname was known takes the account's last one
  from the store, read without the update thread waiting. A nickname is cleaned before it is kept or sent
  (`Nicknames.Clean`): control, zero-width and direction characters and the Hangul fillers out, spaces made one, at most
  32 characters with an ellipsis last. Access, the arrival spot and the bars are read with the island (`LoadOrCreate`,
  or `Load` for another's), the one read the update thread waits for, since every way onto an island asks them before
  anyone stands on it.
- `Bar(player)` names a player on the island by their number, as `SendHome` does, not an account: the server takes the
  account and the nickname from the connection, so a game cannot bar an account it made up. It sends home every
  connection of that account on the island (the platform gives an account one: a guard), and is written in one
  transaction. `Unbar(account)` takes the account's text as `IslandAccess` said it. `SetArrival(yaw)`: the server reads
  where the owner's character stands, which has to be over the slab, from its top up to the building room's height
  (`ArrivalOutside`, `IslandShape.IsArrivalSpot`): not in the slab nor over the water past its edge, though the building
  room holds both, since every arrival is put on the spot and counts as arrived there. A spot the island's shape no
  longer takes (the config changed it) is passed over as players arrive. The yaw is from the game's view: the facing of
  a frozen flying character may not follow the view, and any yaw is a choice the owner may make. Besides the planned
  messages, `IslandPeople` to the owner, with the island and whenever someone comes, goes or is first named (the server
  compares every tick, and sends it only when it changed; visiting added each one's role and sends it to everyone on
  the island), and `SentHome(owner, reason)` to the guest. New refusals: `ArrivalOutside`, `BarsFull`, `NotOnIsland`.
- A guest sent home hears "Valen sent you home." for Send home and for a bar alike (a bar "does the same"), and "Valen
  made their island private, so you are home." or "... by invitation, so you are home." for a change of access. The
  server holds the line until the guest's game has a new pawn on their own island, and the game holds it until the
  page shows over it, so it is not lost in the load.
- A player put in another island's world (sent home now, visiting later) arrives where that island's arrivals stand,
  moved there even where their character stands on the island already (`Arrival(moveFirst)`): islands at one location
  stand in the same place, so where they stood on the island they left is on this one too.
- Sending home reads the guest's own island before they leave the one they are on (`IslandGate.SendHome`,
  `IslandSessions.Enter`). A read that fails (the store gave up waiting for it, or has not answered an earlier one)
  leaves them on the owner's island and its list, and they are kicked, as one the platform will not put in their
  island's world already was; the others a change of access sends home still go, and the owner is told the access.
- The arrival spot is where everyone arrives who comes from elsewhere, the owner too: one rule, and one a single
  player can try in the game. The button, the plan's "Guests arrive here", is named "Set arrival point here" since
  2026-12-10, and its line says so of the owner.
- By invitation lets on those asked only while the owner is on the island, as its line says; one asked is not sent home
  as the owner leaves, and visiting kept it so (`IslandSession.Keeps`). A bar takes the account off those asked.
- The question in the card comes before By invitation as well as before Private, whenever anyone else is on the island:
  the page cannot tell an invited guest from another.
- Not built here: the Co-builder toggle in ON YOUR ISLAND, which came with visiting.
- Limits: an island keeps at most 100 bars (`AccessWire.MostBars`, `BarsFull`); each ask spends of the builder's budget
  of changes and writes one row. Only the owner, by account, changes any of it (`NotYours`).
- The card stands under the backups, not right under the weather: at 1366x768 it would push the backups' slots out of
  sight for a card that, until visiting, never lists anyone. Visiting may move it up.
- Icons: a lock, a letter under a seal, a gate standing open; the island card shows the seal or the gate by ISLAND while
  the island is not private. No sound: no latch or door of the game's was tried.
- A backup never touches the access, the bars or the arrival spot (a test brings one back over all three).

None of "Done when" below has been tried in the game. In the server's tests: a new account's island is private; public,
then private with two guests on it, both are home with the line saying why; with one guest's own island unreadable,
that guest is kicked and stays on the owner's list, the other is home and the owner is told; a barred account cannot
come on after the island is let go and read again from the store, and can after the bar is taken back; the arrival
spot is kept across a restart, and refused in the slab, over the water and over the building room; an island kept in
the file of the build before is private once the file is migrated. Sending home and entering run in the tests on the
real sessions, store and worlds (`IslandGate`), the platform's dimensions and kick stood in for; the host's own glue
(`IslandHost`) runs in no test.

The owner decides who may come to their island, can send a guest home, and can bar one who should not come back. The
owner also sets where guests arrive.

## What the player sees

In the Islands tab, Your island gets an **ACCESS** card under the weather, three tiles like the weather's, each with
a line icon:

- **Private** ("Only you."): listed nowhere, nobody comes, co-builders neither.
- **By invitation** ("Co-builders, and those you invite, while you are here."): listed only for co-builders and the
  invited.
- **Public** ("Anyone may come and look around, also while you are away."): listed in Visit islands.

A new island is Private. The card's line changes with the choice. Choosing Private while guests are on the island asks
first, in the card: "3 people are on your island. Making it private sends them home." with "Make private" and
"Cancel".

Under it, **ON YOUR ISLAND** lists who is here, each with **Co-builder** (a toggle), **Send home** and **Bar**. Send
home sends them back to their own island with "Valen sent you home." and nothing else; Bar does the same and keeps
them out until the owner takes the bar back from a short list ("Barred (2)"). Barring asks once in the row.

**Arrival spot.** "Guests arrive here" sets the spot where the owner stands and the way they look as where visitors
arrive, instead of over the slab's middle. "Reset" puts it back.

The owner sees the island's access at a glance: a small gate glyph by ISLAND on the island card when it is not
private.

## Rules

- Only the owner changes access, sends home, bars and sets the arrival spot.
- Private sends everyone else home. By invitation sends home those who came while it was public, unless they are
  co-builders or invited.
- A barred player cannot come by any way: public, invitation or a stale card in the list.
- A backup never changes access, bars or the arrival spot.

## How it works

- **Store:** `islands.access` ('private', 'invited', 'public'), `islands.arrival_x, arrival_y, arrival_z,
  arrival_yaw` (null: the slab's middle, as today), `island_bars (island_id, account, nickname, barred_at)`.
- **Server:** the check sits where a player is put in an island's world (`IslandWorlds.Enter` through `IslandHost`):
  every way in asks it. Sending home is putting the player back in their own island's world, which the platform
  follows with a reload of their game.
- **Messages:** `SetAccess(mode)`, `SendHome(player)`, `Bar(account)`, `Unbar(account)`, `SetArrival()`,
  `ResetArrival()`; `IslandAccess` to the owner with the island and after a change.

## Pictures and sounds

No pictures: three line icons (a lock, a seal, an open gate) in the tiles. Sounds: the game's own latch or door, if
one fits.

## Taken from the review, and refused

- Taken: Private by default; send home and bar kept apart; the roster with one-click actions; the arrival spot;
  backups never touching access.
- Refused: knocking to ask for a visit in the first version (an invitation covers it, and a knock needs a cooldown and
  a banner of its own); painted tile art (line icons match the panel).

## Done when

- A new account's island is private and not in another player's Visit islands.
- Public, then private while two guests are on it: both are home, with the line saying why.
- A barred player cannot come back after reconnecting, and can after the bar is taken back.
- Guests arrive at the spot set, looking the way the owner looked.
