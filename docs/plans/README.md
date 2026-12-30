# Feature plans

These eight plans record the original designs and the changes made during implementation.
For current controls, see [Building controls](../building.md) and [Manage your island](../islands.md).
For test coverage, see the [playtest checklist](../playtesting.md).

| Plan | Design question |
| --- | --- |
| [Island loading](01-island-loading.md) | How can a large island load without freezing the game? |
| [Favourites and recent pieces](02-favourites-and-recent.md) | Which pieces should follow a player across devices? |
| [Backups](03-backups.md) | How can a restore avoid reloading unchanged pieces? |
| [Saved groups](04-saved-groups.md) | How can players reuse a set of pieces and keep the layout intact? |
| [Access](05-access.md) | Who can enter an island and where do they arrive? |
| [Visiting and co-builders](06-visiting-and-co-builders.md) | How can players visit, build together and return home? |
| [First steps](07-first-steps.md) | When should a new player see a guide? |
| [Time of day](08-time-of-day.md) | How can each island have its own daylight cycle on a shared server clock? |

## How the designs fit together

Loading came first because visits, group placement and backup restores can all add many
pieces at once. Favourites introduced account storage, which saved groups and guides also use.
Backups and access controls came before shared building so owners could protect their work.

The original plans put island settings and pieces in two tabs of one window.
Since 10 December 2026, **O** opens the island panel and **Tab** opens **Pieces** while building.

[Cyrodiil Creative](../../README.md) · [Development guide](../development.md)
