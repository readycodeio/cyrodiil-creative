---
name: game-ui
description: How Cyrodiil Creative shows anything to a player, and how a page is judged before it counts as done. Use before writing or changing anything under ui/, any text a player reads (ui/src/texts.js), a sound or a picture of the page, and when reviewing one.
---

# Game UI

The page (`ui/`, Vue 3 in the game's own browser) stands over the game: the HUD, the window, the precise tool, the
photo mode and the guide cards. The middle of the screen is the game's, where the builder aims.

The look is the user's. It lives in the tokens of `ui/src/style.css` (brown and gold, flat panels, hairlines, one
accent, Spectral and Alegreya Sans) and changes only when the user says so. No frames with cut corners, diamonds,
glows, noise or gradients that imitate a material: they read as made by an AI. A question of looks is shown as two or
three variants in pictures, for the user to pick.

## Where things go

| What | Where | Made by |
|---|---|---|
| A state that is not the usual one: flying, arriving, the precise tool, the view from above, another's island | one chip at the top left, and nothing there in the usual state | `state` in `Hud.vue` |
| The island's name, its pieces against its most, who just came | the island card at the top right, in one row: its bar is a quiet line until the island is 85% full, and a guest is shown no count | `Hud.vue` (`meter`, `came`) |
| What the hand holds, the bar of nine | the dock at the bottom: the hand's name on a line of its own over the bar | `hand` in `Hud.vue` |
| How what the hand holds is set (grid, snap, height, size, tilt) | a chip a setting under the hand's name: its keys, its name, its value, lit where it differs from plain | `handChips` in `hand.js`, `TEXTS.chips` |
| What a builder does every minute | one row under the bar that keeps its place, Tab on a plate beside the bar | `acts` in `Hud.vue`, `TEXTS.acts` |
| A key that is wanted only now (the row's after a placing, the flight's while flying) | a plate at the bar's right end, for as long as it is wanted | `Hud.vue` |
| The grid's sizes, while G is held | the dock, over the hand's name | `grid-picker` in `Hud.vue`, its numbers in `buildGrid.js` |
| A refusal, or a short word on what just happened | the toast over the dock, for 3.5 s (`TOAST_MS`) | a code of the game half (`BuildRefusal`, `BuildNotice`), its words in `TEXTS.toasts` |
| What differs from plain of the piece in hand, what the crosshair is on, a hold under way | a small plate above the crosshair, one under it, and a ring round it | `AimPlates.vue`, `HoldRing.vue` |
| The pieces | the Pieces window (Tab), over the dimmed game. Its left column says where a piece is from (the sets), its chips what it is (the kinds) and how big, and no word stands in both. The order is a control of its own. What is from no place and is no kind of piece (the effects) has a row of its own in the left column, between the account's lists and the sets, and its own chips there | `Catalogue.vue`, `pieces.js`; the sets, kinds and names come with the catalogue's file (`tools/catalogue`) |
| The island's sections, the islands to visit, the way home | the island's panel (O), docked at the right edge under the island card, a third of the screen and solid, the game in sight beside it. The places open wide from its Location section | `IslandPanel.vue`, `Island*.vue`, `panel.js` (`PANEL_SIDE`) |
| Exact work | the precise tool (P), never the default view | `Precise.vue` |
| Where the player has arrived | the location banner | `LocationBanner.vue` |
| What the mode is, the first time | a guide card, the checklist | `GuideCard.vue`, `Checklist.vue`, `guides.js` |
| Every other key | the card of all keys (H), true to what the player does now | `KeysCard.vue`, `keys.js`, `TEXTS.keyCard` |

- The default view shows what a builder does every minute, and whatever differs from plain. Everything else is one
  key away, on the card of all keys, and no key is taken out of the game. A new key gets its row on that card
  (a test of `ui/tests/data.test.js` holds the card to the keys the game half takes), not a hint on the default
  view.
- A new thing goes into one of these. A new kind of place on the screen is the user's decision.
- What a player needs for a decision stays on screen until they act. A toast only confirms. One thing asks for the
  eye at a time.
- No new keys outside the page's own windows: many keys are the game's. In the Pieces window, the island's panel and
  the precise tool the page owns the keyboard and may add keys.
- What changes the world (a weather, a ground) is picked in the island's panel, where the world shows beside it as
  it changes. A full-screen window is for what needs the room and shows nothing of the world: the pieces, the places.
- While the panel is open the HUD keeps out from under it by one class (`.hud.panel-right`, `.hud.panel-left`): the
  island card over the panel, what hangs under the card beside it, what hangs in the middle of the screen in the
  middle of what is left, and the dock and the card of all keys away, none of their keys doing anything then.

## Texts

- Every word is in `ui/src/texts.js`, in English and plain. The mode's own things keep the mode's words ("pieces",
  "island", "guests", "co-builders", "saved groups", "surroundings"), and nothing takes a word of the machine's
  ("snapshot", "instance", "permission").
- An act players know by a name from other games takes that name: "rotate", "snap to surface", "Refresh", "Restore".
  A word of the mode's own for such an act ("hold to surface", "Look again") has to be worked out, and a hint is read
  at a glance. The name is taken only where it is true of what the control does: an island's card says its owner "is
  away", because the page knows they are off their island and cannot tell whether they are offline.
- Say what happened to the player's thing and what to do next, in two short sentences at most: "The island is full.
  Remove something first." Not what a machine did or found, no office words, no rule read out whole.
- A section of the island's panel has one line under its name that says what it changes, upright and plain. No intro
  in italics, no list of rules, no footer: a rule lives in the control (a count beside its most, a switch that says
  On or Off) and in the question that stands where an act takes something away.
- A button says what it does in the plainest word, the same word in every window. A question's buttons name the act
  ("Make private", "Cancel"), never a bare Yes and No.
- A new or changed text goes through the `humanizer` skill before it is handed back. Say in the report what it
  changed.
- A number that shapes play is shown, with its unit where it has one ("1,240 / 2,000", "128 m"), written by
  `toLocaleString("en")`. A limit the page knows or writes in a text is tied to its constant in the C# by a test in
  `ui/tests/data.test.js` ("the page beside the server"): a new one gets its line there.

## Reading it at a glance

The page is drawn in rem and scales with the window (`html` in `style.css`): a rem is 16 px at 1920x1080, 11.4 px at
1366x768 (0.71 of it), 22.4 px at 3440x1440.

- No text under 0.875rem (14 px at 1080p, 10 px at 1366x768): a test of `ui/tests/data.test.js` refuses a smaller
  `font-size` in `style.css`. What a player decides by (a count, a name, a limit): 1rem or more.
- Contrast 4.5:1 or more for every text a player reads. Quiet text takes a colour (`--ink-quiet`, `--ink-dim`, both
  4.5:1 or more on the panels, wells and chips), never `opacity`, which takes the contrast down with it. A picture, an
  icon or a bar may fade, its words may not. A control that may not be used now lies flat (no fill of its own) with
  its word in `--ink-dim`. A chip that narrows a list says how many it would show, and lies flat at none.
- Text over the game stands on a plate or a dark shade of its own. A text shadow alone is lost on sunlit ground.
- A state shows in colour, icon and word together: the amber ring and "Surroundings, hold Remove", a lock and its
  line. A setting that differs from plain shows where the builder looks: lit on its chip, and in a word above the
  crosshair.
- The crosshair's plates stand in the ink's own colour on a dark plate: gold is lost on the game's sunlit ground.
- Every 16:9 window shows the same layout. A media query counts real pixels, not the scaled page.

## Questions and holds

- A step that cannot be taken back asks first, in place: the question stands where the act was (a backup's slot, a
  guest's row, the access card), says the numbers and what is lost ("2 people are on your island. Making it private
  sends them home."), and Cancel or Esc leaves all as it was. In the island's panel its two answers stand at the two
  ends of their row.
- A step that changes the whole island at once (a backup brought back, every removal brought back) is a button held
  until its rim fills, so a slip does nothing.
- What Ctrl+Z takes back asks nothing: it acts at once, and its toast says how to undo it where that is not plain.
- The key that opens a window never does a step on it that cannot be taken back.

## Keys

- The game's browser says a held key down again and again, never as a repeat. A page's own key acts once a press,
  and a key held as a card or a window rose does nothing until it comes up (`GuideCard.vue` keeps them).
- Esc closes the top layer, one a press: a question first, then what is open over a surface (every place, the wide
  view of the places), then the window or the panel, never the game.
- A key that opens a surface in the game and closes it on the page (O and the island's panel) is taken for held from
  before when the page first hears it down in the surface's first moment (`HELD_FROM_BEFORE_MS`), and the game half
  leaves the press that closed the surface alone until the key is up (`PanelKey`). A close button shows the key that
  closes: Tab on the pieces, O on the panel, Esc while a text field has the keyboard.
- A setting that is on or off is a switch that looks like one and says On or Off, or a box that is ticked or not. A
  button with a lit rim reads as a button under the mouse.
- What can be clicked shows the mouse on it at once, is 2rem across or more and stands 0.75rem from its neighbour. A
  button that destroys never stands right beside a safe one.

## Sounds

The page plays nothing itself: it says a sound's name (`ui/src/sounds.js`) and the game half plays one of the game's
own interface sounds at the game's volume (`BuildSounds.cs`). A press is heard as "press" and the mouse coming onto a
button as "hover" with no word of the element's; another name, or none, goes in `data-sound`. No act is silent, and no
sound comes from outside the game.

## Pictures

- Icons are line SVGs drawn by the page, as the weather's are (`EmptyIcon.vue`, `AccessIcon.vue`, `PackIcon.vue`).
- A picture is the game's own art (the catalog site's renders, stills and map) or one made with Recraft. A made one
  must look like the base game's own art and not like AI slop: glossy, over-detailed, glowing, painterly fantasy,
  letters that are not letters. Players write off a mod whose pictures look AI-made. The first five were taken out
  on 2026-12-08 for that look.
- The user judges every made picture before it stays. Make two or three variants, show each in its place on the page
  (a scene of the dev page and its shot) beside a still of the game's own, and let the user pick.
- With Recraft, only its own models (`recraftv4_1_*`, `recraftv3_*`, `recraftv2_*`), never the outside models it
  offers too (`nano_banana*`, `gpt_image*`, `flux*` and the rest) and never `image_edit`, which runs on them alone:
  they cost up to 20 credits a picture (the user's rule in their KCD RP project). Look at `get_user`'s credits before
  a series. Creative has no saved style of its own yet.

## Understood, then wanted

Judge a screen, a prompt or a message twice and report the two apart (Celia Hodent, *The Gamer's Brain*: a game's UX
is usability and engage-ability). A screen can pass the first and fail the second.

- **Understood: does the player get it with no help?** What is this, what can I do, what just happened, what does it
  cost. Every act answers at once. A control looks like what it does, one key does one act in every window. The act
  stands next to what it changes, the rest behind a toggle. Nothing to carry over from another window, no field for
  what the server knows. What the game already shows stays in the game's own place.
- **Wanted: will they open it again?** The screen shows what the builder gets and what comes next (the needs in
  `game-design`). An act answers in sound and motion, and a moment that matters (a group saved, an island brought
  back, a place arrived at) has its moment. The screen is a screen of the game, not a web form, and never the hard
  part. Building is the game: a window is short (open, act, close) and gives the middle of the screen back.
- In the report: "understood: the limit was missing, now it is on the card; wanted: the save had no moment, it has a
  sound now."

## Looking at it

A green test run says nothing about looks. In `ui/`:

```powershell
npm run shots                       # every scenario at 1920x1080, into ui/test-results/shots
npm run shots -- all                # at 1920x1080, 1366x768, 1280x1024, 2560x1080 and 3440x1440
npm run shots -- 1366x768           # at the sizes named alone
npm run shots -- catalogue island   # the scenarios named alone ("building" for the one with no name)
```

- Open the pictures and look. A changed page: its scenarios at every size. The smallest text is judged at 1366x768, a
  laptop's screen. Nothing is cut or scrolls sideways, and the middle of the screen stays the game's.
- Before and after a change of looks, keep the first run's pictures aside and show the user the two side by side.
- The stand-in for the game behind the page is an evening sky over a grey slab (`ui/src/dev/preview.css`), darker
  than a sunlit day in the game: text over the game needs its plate whatever the stand-in shows.
- A picture costs context by its size: read the 1366x768 ones whole and crop where small text is in doubt.
- A picture of the page in a browser shows the page, not the page in the game. Say which scenarios and sizes were
  looked at, and that the game was not.

See also the `game-design` skill.
