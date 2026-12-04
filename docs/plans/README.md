# Plans

Seven features, planned on 2026-12-02 with Gemini Carbon (`gemini-4-carbon-high` through `agy`) in two rounds: a
first one from a bare brief, so its ideas were its own, and a second one in which it attacked a synthesis checked
against the code. Each plan is one feature. A plan that is built says so in a Status section at its top, with how
the build differs from it.

| Order | Plan | What |
|---|---|---|
| 1 | [Island loading](01-island-loading.md) | A big island rises over a few seconds at a steady frame rate, nearest first, instead of freezing the game and popping in whole |
| 2 | [Favourites and recent](02-favourites-and-recent.md) | Starred pieces and the last ones placed, in the Catalogue; with it the Catalogue's two tabs and the per-account data on the server |
| 3 | [Backups](03-backups.md) | Three saved states of an island; one brought back changes only what differs |
| 4 | [Saved groups](04-saved-groups.md) | A group of standing pieces saved under a name and stamped again |
| 5 | [Access](05-access.md) | Private, by invitation or public; send home, bar; the arrival spot |
| 6 | [Visiting and co-builders](06-visiting-and-co-builders.md) | Going to another player's island, and letting chosen players build on yours |
| 7 | [First steps](07-first-steps.md) | Two guide cards and a quiet checklist for a new builder |

Why this order: the loading is the platform's biggest risk and every later feature streams many pieces at once
(a backup brought back, a group stamped, a visit). Favourites bring the shared parts (the tabs, the account data).
Backups come before anything that lets another player change an island. Access comes before visiting, so no island
is ever open before its owner can close it. The guides come last, when the screens they explain stand still.

## Decided for all of them

- **The Catalogue window has two tabs**: Catalogue (packs, pieces, YOURS) and Islands (Your island or "<Name>'s
  island", Visit islands). A visitor who may not build sees only Islands. The left column of the Catalogue tab stays
  short enough for 1366x768.
- **Account data lives on the server** (SQLite, keyed by the ReadyM account id): favourites, recent pieces, saved
  groups, guides seen, the last nickname seen. It is sent once as the player joins and kept in memory; the page keeps
  no copy of it, since the game's browser storage is per machine, not per account. The bar of nine stays where it is.
- **No new keys outside the page's own windows.** Many keys are the game's (J is its journal). Inside the Catalogue
  and the precise tool the page owns the keyboard and may add keys there.
- **Sounds are the game's own** (`ISounds.PlayAt` with the game's UI events), or none. No stock sounds.
- **Icons are line SVGs** drawn in the page, as the weather's are. Pictures come from Recraft in one art direction,
  "the Imperial Architects' Guild", in two finishes only: sepia ink on parchment for the full-screen guide cards, and
  antique-gold line etchings on the panels' dark brown (`#181512`) for empty states. The weather tiles keep the
  catalog site's renders.
- **Copy** keeps the mode's plain voice ("pieces", "picked", "let go"); never "snapshot", "instance", "permission".

## Pictures to make in Recraft

Five, made as Cyrodiil Roleplay makes its own (`design/recraft/` there: original and cut-out kept, a page copy in
webp). Each plan says where its picture goes.

| Picture | Plan | Prompt |
|---|---|---|
| Welcome card | [First steps](07-first-steps.md) | Sepia bistre ink and graphite architectural sketch on aged warm parchment with dark vignette edges, a square stone island floating above calm sea and clouds, half-built Ayleid arches and wooden mason's scaffolding rising from its centre, hand-drawn guild journal style, no text, no letters, no frame |
| Precise card | [First steps](07-first-steps.md) | Sepia ink and graphite drafting study on aged warm parchment, an Imperial master mason's brass calipers, plumb bob and compass beside three carved stone column blocks aligned on ruled perspective guidelines, fine crosshatching, no text, no letters, no frame |
| No favourites yet | [Favourites and recent](02-favourites-and-recent.md) | Minimalist fine antique-gold ink line engraving isolated on a solid #181512 charcoal-brown background, a carved stone corbel beside a small brass drafting star on a mason's cloth, subtle crosshatching, centred, no text |
| No saved groups yet | [Saved groups](04-saved-groups.md) | Minimalist fine antique-gold ink line engraving isolated on a solid #181512 charcoal-brown background, an exploded assembly diagram of a medieval stone archway, a lantern and steps coming together along faint dotted lines, no text |
| No islands to visit | [Visiting and co-builders](06-visiting-and-co-builders.md) | Minimalist fine antique-gold ink line engraving isolated on a solid #181512 charcoal-brown background, three distant floating stone islands above tranquil sea waves under a crescent moon, quiet horizon vignette, no text |

The raw answers of both rounds were kept only in the session's scratchpad; what was taken from them, and what was
refused with the reason, is in each plan.
