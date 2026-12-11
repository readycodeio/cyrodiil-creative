# Time of day

## Status

Built on 2026-12-11. The mod starts on a server of the platform's build that has `ILocalSky` (`tools/smoke`), and
nothing of it was seen in the game.

It was first built as a held hour: the island stood at one time of day, through a clock held in each game.
That is gone. Read against the game's code, a game's clock cannot be held or written for this (a
cell is reset by the total clock), and a sky held at one hour stops the game's weather from fading in (see "Why
this way"). What is built sets the island's time of day and lets its day go on.

## What

The island's owner sets the island's time of day for everyone on it, or gives it the world's time again. Picked in
the island's panel, under Time of day, beside the weather. It is that time on the island at once, and the island's
day goes on from there at the world's pace: an island set to noon has its dusk seven game hours later, which is
fourteen minutes.

Six times of day and the world's own, by key (`IslandHours` in Common):

| Key | The island's sky shows |
|---|---|
| empty | the world's time |
| `dawn` | 6:00 |
| `morning` | 9:00 |
| `noon` | 12:00 |
| `afternoon` | 15:00 |
| `dusk` | 19:00 |
| `night` | 0:00 |

A key is what the page asks for and is kept nowhere. What is kept with the island is its **shift**: how many hours
its sky is ahead of the world's clock, from 0, the world's own time, up to 24. The hour of a key may be set a little
earlier or later once the light of each is seen in the game: the hours of dawn and dusk are guesses from the 2006
game's sunrise and sunset.

## Why this way

The platform has one clock a server (`GameTime` on the one `World` entity, advanced by `WorldClock`), and every game
pulls its own clock to it. That clock is left alone:

- **The platform** (`oblivion-mod`, branch `rp-framework`): `ILocalSky` in the client SDK,
  `ShiftHour(hours)`. The sky of this player's game shows the clock's hour moved on by the shift: the sun, the moons,
  the stars and the light. The game reads the clock for all of that at one place, and the shift goes in there.
  Schedules, scripts, the date and the reset of cells stay on the clock, and whether lamps and lit windows go with
  the sky or with the clock is not known. A game with no shift is as before.
- **The mod**: as the owner picks a time, the server works out the shift that makes it that time now
  (`IslandHours.ShiftTo`, from the world's clock), keeps it with the island and says it to every game on the island
  (`IslandHour`), as it says the ground. Each game shifts its own sky (`IslandModel.SetHourShift`) and gives it back
  with the island it was shifted for. The games' clocks follow the server's, so their skies agree.

Why the island is not held at one time of day, which a builder would like better: the game and its atmosphere count
how far a change of weather has got from the change of the hour the sky reads. At an hour that stands, a weather
that comes does not fade in. A sky that runs, only shifted, is given what the game gives it by itself. A held time
could be built on the same part of the platform later, once it is seen in the game what the weather needs for it
(the platform's `docs/features/local-sky/design.md`).

## The questions

1. **A new player, with no help?** Yes: a row of the island's panel with its name and whose time the island goes by,
   one line that says the day goes on, tiles with a picture of the sun, a name and the hour. No key is added.
2. **Which pleasure?** Expression first, the island's own light, and the game's own sensation shown off: a builder
   who works in the dark picks noon and sees what they place, a hall built for candlelight is shown at night. Guests
   see what the owner set.
3. **Which need?** Competence: the light to build by, when it is wanted. Autonomy a little: a free choice with no
   best answer. It is less than a held time would give: a night scene lasts as long as the night does.
4. **How is it abused?** The owner's alone, as the weather: a co-builder and a guest are refused (`NotYours`), and a
   key the server does not know is refused (`Malformed`). Nothing is counted or kept beyond one number an island.
5. **What does it take from islands that exist?** Nothing. The migration (`IslandHourShift`) adds a column that is 0
   for every island there is, which is the world's own time: each looks as it did.

## Not in

- **A time of day that stays.** See "Why this way".
- **A backup does not hold it.** A backup holds the pieces, the weather and the ground. The time of day is one click
  to set again, and a backup brought back leaves it as it is.
- **The panel does not say what time it is on the island.** The sky beside the panel does.
- **The Visit tab does not say it.**

## What only the game can show

- that the sky and the light go to the time picked at once, for the owner and for a guest;
- that the island's time shows from the first moment after a load onto the island, and what the sky shows in the
  moment before the island's shift has come from the server;
- that two games on one island show the same sky;
- whether lamps and lit windows go with the island's sky or with the world's clock;
- what a weather that is changing does as a time is picked: by the game's code it may fade in again;
- that "The world's time" brings the world's sky back at once;
- the light of each of the six: whether 6:00 is a dawn and 19:00 a dusk at the places islands stand.
