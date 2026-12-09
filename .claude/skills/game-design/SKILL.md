---
name: game-design
description: The bar for designing anything a builder does in Cyrodiil Creative (a feature, a tool, a limit, a number, what one player may do on another's island, what a change takes from islands that exist). Use before designing or changing a mechanic, a limit or a flow, and before writing a plan in docs/plans/.
---

# Game design

Cyrodiil Creative is a creative mode: every player has an island of their own, builds on it with the game's own
pieces, and has others over. Players come for the building and for showing it. A feature serves one of the two, with
the finish of the game it stands in. On 2026-11-30 the user put "life and community" off: building comes first, with
what serves it (visiting, co-builders, access, photos).

There are no measures of players yet. A claim about what players do is a guess until a server has some: say so.

## The questions a feature answers

Answer them in the plan and in the report to the user. A "no" is fine when it is said with its reason.

1. **Can a new player use it with no help?** In their second hour, alone on their island, nobody to ask. What a new
   builder meets first stays simple ("noob friendly", the user's rule): building from the crosshair. Exact work goes
   into the precise tool (P) or a window, never into the default view. What they cannot do yet says on screen how to
   get to it.
2. **Which pleasure is it for?** Say what builders end up doing with it and with whom, then name one or two of the
   eight kinds of fun of MDA (Hunicke, LeBlanc, Zubek) and the moment each is felt. "Gives more pieces" names a
   feature, not a pleasure.
   - **Expression** comes first: an island that is one's own, a place picked for it, its look, its weather.
   - **Discovery** is of the game's world and its pieces (about 9,000 pieces, 301 places), never of the rules: limits,
     costs and the way in are on screen.
   - **Fellowship:** building together, having guests over, showing an island off.
   - **Submission:** the calm, repeated placing, a task for the hands while one talks or listens.
   - **Challenge** only where the builder picks it. The tool is never the hard part.
   - **Sensation** is the game's own (its world, light, weather and views): show it off, do not build a second one.
3. **Which need does it feed?** Self-determination theory (Deci and Ryan; in games the PENS studies of Ryan, Rigby and
   Przybylski): people come back unpaid to what makes them feel able, free and connected.
   - **Competence:** the builder gets better and sees it. A try answers at once and shows why it failed, the next step
     is small and in sight.
   - **Autonomy:** a free choice, not a count of options. One best way kills the rest. A thing done only so as not to
     lose something (a streak, a timer that takes an island away) is a duty: say so to the user.
   - **Relatedness:** someone else sees, uses or builds on what one made (a visit, a co-builder, a photo).
4. **How is it abused?** A co-builder who tears down, a guest who will not leave, a second account, a flood of changes
   or invitations, an offensive build listed under Visit, a game that lies to the server (the server takes the game's
   word for where the crosshair hit). Every faucet has a limit an account or an island, kept by the server, and the
   owner has an answer to it (undo, kick, ban, private).
5. **What does it take from islands that exist?** See "A change to islands that exist".

In a creative mode the tool's friction is never part of the game: take it away. Convenience costs only where it spares
a meeting between players, and that question waits for "life and community".

## Feel

- **Every act answers at once:** the piece stands, the ring closes, a toast says why not. Nothing counts silently.
- **Nobody waits idle.** A wait the mode sets is seconds, says what it waits for ("Arriving", "Raising island" with
  its count) and leaves the player something to do.
- **Numbers are shown and true:** the island's pieces against its most, what is removed against 1,000, the saved
  groups against 50. The builder can always say why something was refused. A number that is a guess is said to the
  user as one.
- **One next step on screen** for a new builder: the welcome, the checklist, then out of the way.
- **The game's own parts:** its pieces, places, sounds, weathers and views. The page's look is the `game-ui` skill's.

## A change to islands that exist

Every island holds hours of someone's building.

- A piece's key and a location's key are forever: islands hold them (`CLAUDE.md`, and the catalogue and location
  tools refuse otherwise).
- Say to the user who loses what they already had: a piece gone from the catalogue, a limit lowered under what
  islands hold (`island.mostPieces`, `WorldRefs.MostCleared`, `GroupWire.MostGroups`), a place dropped, a right taken
  from co-builders. Count the islands where a store can be read. Offer the version that leaves an island what it has:
  an island over a new limit keeps its pieces and takes no more.
- Say what replaces what is taken, in the same change.
- A change to what is saved comes with its migration, and an island saved before it still loads.

## Process

- **The game and the platform first.** The asset catalog's bundle (`oblivion-catalog`, beside this repo) for pieces,
  effects, places and pictures. The platform's code (`oblivion-mod`, branch `rp-framework`) for what the game can do:
  the user develops the platform, so a missing feature there can be added.
- **A feature gets a plan** in `docs/plans/`, one feature a plan, with a Status section at its top once it is built
  and how the build differs. Audits, handoffs and review lists do not go into the repo.
- **A second opinion** on a design comes from Gemini through `agy`: a first round from a bare brief, so its ideas are
  its own, then a second in which it attacks a synthesis checked against the code. Its claims about the engine are
  guesses until the code shows them. The final call on a design is Claude's, a choice that changes how the game plays
  is the user's.
- **Ask the user** when a choice changes how the game plays, with a recommendation. A player's idea or another game's
  feature is a source, not an approved change.
- **A question of looks or feel** is shown as two or three variants in pictures for the user to pick (`game-ui`).
- **The game cannot be started from here.** A plan says what only a session in the game can show, and the report
  says it was not seen there.

## Sources

- Hunicke, LeBlanc, Zubek, "MDA: A Formal Approach to Game Design and Game Research": the eight kinds of fun.
- Ryan, Rigby, Przybylski, "The Motivational Pull of Video Games: A Self-Determination Theory Approach": PENS.
- For when "life and community" comes back: Raph Koster on Star Wars Galaxies (socialising needs downtime,
  convenience removes the crossroads where strangers meet, ownership keeps a player), Daniel Cook and Project
  Horseshoe, "Game design patterns for building friendships" (meetings repeated in the same places, a lasting
  identity, exchanges where both gain, cheap first steps).

See also the `game-ui` skill.
