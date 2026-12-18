// A stand-in for the game behind the page in a browser. The scenario is the address's hash:
//   (none)      building on foot, a wall in hand: the default view
//   #changed    a lamp post with a long name in hand, raised, at half its size and tipped forward on a finer grid, the
//               aim on one that stands: three chips lit, the values above the crosshair and the piece named under it
//   #moved      a piece of the island being moved, snapped with its back to a surface
//   #placed     a moment after a piece was placed: the row's key beside the bar
//   #crowded    all of it at once, to see that nothing overlaps: the chips lit, the aim on a piece, in flight, just
//               placed, G held and a line for the builder
//   #keys       the default view with the card of all keys up (H)
//   #overviewkeys  the view from above with the card of all keys up
//   #guestkeys  on Valen's island as a guest, with the card of all keys up
//   #flying     the same in flight, with the flight's keys beside the bar and how fast one flies
//   #overview   the view from above: the cursor is the aim
//   #removing   the right button held on a piece: the ring closes round the crosshair (slowly here, to be looked at)
//   #worldaim   at Kvatch with an empty hand, the aim on a rock of the game's own: the word under the crosshair says so
//   #clearing   the same, the right button held on it: its ring closes in another colour (slowly here)
//   #surroundings  the island's panel open at its surroundings: twelve things of the game's removed at Kvatch
//   #clearisland  the panel open at the removal of every piece
//   #clearingisland  building, Ctrl and Delete held: the ring closes and says how many pieces go (slowly here)
//   #nosurroundings  the same from scratch, with nothing removed
//   #arriving   a moment after a load: held where one arrived, the island still rising
//   #catalogue  the Pieces window open
//   #setkind    the same at a set and a kind: the castles' doors, each with its town
//   #searching  the same with words searched under Everything
//   #flatchips  the same at the Wilderness, whose chips of kinds it has none of lie flat
//   #nothing    the same with words that find nothing in a set, and the way to every piece
//   #sorted     the same at every piece of furniture, the smallest first
//   #effects    the same at the effects, their own place over the sets, with their own chips
//   #effectkind the same at one kind of effect and one size: the fires a hand would hold
//   #handpart   building with a rock of the Jerall Mountains in hand and the aim on one of the West Weald: each says
//               its part after its name
//   #idle       on the island, not building
//   #full       an island nearly full, a piece that may not stand, and a line for the builder
//   #gridpicker building with G held: the grid's sizes over the bar, half tiles lit
//   #gridpickeroff  the same with the grid off, no size lit, and a line for the builder over it
//   #empty      building with an empty hand
//   #precise    the precise tool, two pieces picked and the gizmo over them
//   #turning    the precise tool with the ring that turns
//   #island     the island's panel as O opens it the first time: every section a row with how it stands, none open
//   #weather    the panel open at the island's weather, held in clear weather
//   #hour       the panel open at the island's time of day, its sky nine hours ahead of the world's clock
//   #size       the panel open at the island's size, with pieces in the way of the smallest
//   #ground     the panel open at the island's ground, laid with snow
//   #location   the panel open at where the island stands: at Kvatch, with the way to another place
//   #locations  the panel wide over the game, the places an island can stand at: at Kvatch, with another place picked
//   #moving     the same, the question before a move that carries the island's pieces and three others along and
//               puts the arrival point back
//   #places     the same, "More places" opened: every place, narrowed to the Jerall Mountains, one of them picked
//   #elsewhere  the wide panel for an island that stands at a place behind "More places": its tile is marked
//   #beside     the panel open on a new island with the HUD's own parts round it: the island card over it, the first
//               steps and who came beside it, an invitation in the middle of what is left of the screen, and the card
//               of all keys asked for and not shown
//   #choose     a new owner on an island with no pieces, the welcome read: where to build is asked, over the game
//   #chooseall  the same, "More places" opened: every place there is, over the game
//   #arrived    a moment after a load onto Valen's island at Kvatch: the place is named over the game
//   #rising     the island still rising after a load
//   #favourites the Pieces window open at the account's Favourites, one of them just taken away
//   #recent     the Pieces window open at Recently used
//   #nofavourites  the Pieces window open at Favourites, of which the account has none yet
//   #backups    the panel open at the island's backups, two of its three saved
//   #saving     the same, a note being typed for a save in the empty slot
//   #replacing  the same, the question before a save over
//   #broughtback  building, a moment after a backup was brought back: the island card says so
//   #refused    the panel open at the backups, and a refusal at its foot (a save too soon after the last)
//   #groups     the Pieces window open at the account's Saved groups
//   #nogroups   the Pieces window open at Saved groups, of which the account has none yet
//   #stamping   building with a saved group in hand
//   #stampfull  a saved group in hand that the island has no room for
//   #savegroup  the precise tool, fourteen pieces picked and the card that saves them as a group open
//   #access     the panel open at who may come to the island: public, three others on it, two banned, and
//               arrivals where the owner set them
//   #makeprivate  the same, the question before making it private
//   #senthome   on the island, a moment after its owner was sent home from another's: the line says by whom, and the
//               island card has the gate of an island of their own that is public
//   #visit      the panel open at its Visit tab: an invitation, an island one builds on, and islands open to anyone
//   #novisit    the same, with no island open
//   #invite     the panel open at who may come, its co-builders listed and the players one may invite, one of them
//               just invited
//   #invited    on one's own island, not building, a moment after an invitation: its line at the top of the screen
//   #visitor    on Valen's island as a guest, a moment after another player came
//   #travelled  off one's own island after a travel by the game's map, not building: the chip and the row say so
//   #return     the same with the panel open: the way back first
//   #returnaway the same off Valen's island, as a guest: the way home, then the way back
//   #away       the panel open on Valen's island, as a guest: the way home first, who is there, the islands to visit
//   #awaybuilding  the same for a co-builder who builds there now: the way to the pieces at the panel's foot
//   #cobuilder  on Valen's island as a co-builder, a moment after coming: the line says one may build
//   #welcome    a new owner on their island, empty and standing: the welcome rises after a moment
//   #guideagain the Pieces window open, and the welcome shown again from its "?"
//   #preciseguide  the precise tool opened the first time: its card over it
//   #checklist  building on a new island just after the welcome: a piece placed and turned, the catalogue not opened
//   #cominghome building, as the game loads one's own island: the rise held at nought, nothing in hand to show
//   #longname   on the island of an owner with a long name, as a guest: the card keeps its count whole
//   #gamemenu   building, with a menu of the game's own open: the HUD is away
//   #photo      the photo mode over one's own island: Sepia picked, the arrows on the looks
//   #photofocus the photo mode on Valen's island as a guest, in flight: Portrait with darker corners, the arrows on
//               the focus
// B, Tab, O, U, H and the keys 1 to 9 work as in the game, so the page can be tried by hand. So does G at the crosshair:
// tapped, the grid goes off and on, and held, its sizes show and the wheel goes through them. So does the photo mode: F10
// goes in and out, the arrows up and down go through its rows, and left and right through the looks. So does a move of the island
// to another location: a moment later one arrives there. So do the backups: a save, an
// emptying and a bringing back are answered as the server would; the surroundings brought back; the saved groups: a save, a renaming, a deletion
// and a group taken in hand; the access card: a mode, sending home, a bar and its taking back, letting build,
// inviting, and the arrival; visiting: an island visited, and the way home; and the guides, each seen once closed.
import { BAR_SEPARATOR } from "../bridge.js";
import { GRID_SIZES } from "../buildGrid.js";
import { HOURS } from "../hours.js";

const BASE = {
  building: true,
  onIsland: true,
  mayBuild: true,
  role: "owner",
  owner: "",
  weather: "",
  hourShift: 0,
  flying: false,
  arriving: false,
  pace: 100,
  overview: false,
  size: "",
  sizes: [
    { key: "small", side: 64, outside: 0 },
    { key: "", side: 128, outside: 0 },
    { key: "large", side: 192, outside: 0 },
  ],
  slot: 1,
  held: "StoneWall01",
  count: 312,
  standing: 312,
  rising: false,
  most: 2000,
  grid: 1,
  axis: "Yaw",
  scale: 1,
  lift: 0,
  locked: false,
  tipped: false,
  aimed: "",
  fits: true,
  menu: false,
  placings: 0,
  turns: 0,
  world: false,
  clearing: false,
  cleared: 0,
  mostCleared: 1000,
};

// A piece whose name is among the longest a builder meets on the bar.
const LONG_NAMED = "IronOutdoorLampPostYellow256";

// What a builder changed of the piece in hand, with the aim on one that stands: three chips lit.
const CHANGED = { slot: -1, held: LONG_NAMED, grid: 4, lift: 91, scale: 0.5, axis: "Pitch", tipped: true, aimed: LONG_NAMED };

// On Valen's island, away from home.
const AWAY = { owner: "Valen", count: 1420, weather: "fog", role: "guest" };

const SCENARIOS = {
  "": {},
  changed: CHANGED,
  moved: { slot: -1, held: "CastleInt4way", moving: true, surface: "BackTo" },
  placed: {},
  crowded: { ...CHANGED, flying: true, pace: 25, gridPicker: true },
  keys: {},
  overviewkeys: { overview: true },
  guestkeys: { ...AWAY, building: false, mayBuild: false, slot: -1, held: "" },
  flying: { flying: true },
  overview: { overview: true },
  removing: { slot: -1, held: "", removing: 6 },
  worldaim: { slot: -1, held: "", location: "kvatch", world: true, cleared: 12 },
  clearing: { slot: -1, held: "", location: "kvatch", world: true, clearing: true, removing: 6, cleared: 12 },
  surroundings: { count: 1420, weather: "clear", ground: "grass", location: "kvatch", cleared: 12 },
  nosurroundings: { count: 86, ground: "grass" },
  clearisland: { count: 1420, weather: "clear", ground: "grass" },
  clearingisland: { count: 1420, clearingIsland: 6 },
  arriving: { building: false, slot: -1, held: "", arriving: true, count: 1842, standing: 310, rising: true },
  catalogue: {},
  setkind: {},
  searching: {},
  flatchips: {},
  nothing: {},
  sorted: {},
  effects: {},
  effectkind: {},
  handpart: { slot: -1, held: "JMRock01", aimed: "RockWestWeald01" },
  idle: { building: false, slot: -1, held: "" },
  full: { count: 1988, fits: false, scale: 2.5, lift: 46, locked: true, level: 366, grid: 0, axis: "Pitch" },
  gridpicker: { gridPicker: true, grid: 2 },
  gridpickeroff: { gridPicker: true, grid: 0 },
  empty: { slot: -1, held: "" },
  precise: {},
  turning: {},
  island: { count: 1420, weather: "clear", ground: "grass", location: "kvatch", cleared: 12 },
  weather: { weather: "clear", ground: "grass" },
  hour: { weather: "clear", hourShift: 9, ground: "grass" },
  ground: { weather: "clear", ground: "snow" },
  size: { count: 1420, weather: "clear", ground: "grass", sizes: [{ key: "small", side: 64, outside: 38 }, { key: "", side: 128, outside: 0 }, { key: "large", side: 192, outside: 0 }] },
  location: { count: 1420, weather: "clear", ground: "grass", location: "kvatch" },
  locations: { count: 1420, weather: "clear", ground: "grass", location: "kvatch" },
  moving: { count: 1420, weather: "clear", ground: "grass", location: "kvatch" },
  places: { count: 1420, weather: "clear", ground: "grass", location: "kvatch" },
  elsewhere: { count: 1420, weather: "clear", ground: "grass", location: "fortsutchmapmarker" },
  beside: { count: 0, standing: 0, weather: "", ground: "grass" },
  choose: { building: false, slot: -1, held: "", count: 0, standing: 0 },
  chooseall: { building: false, slot: -1, held: "", count: 0, standing: 0 },
  arrived: { ...AWAY, location: "kvatch", building: false, mayBuild: false, slot: -1, held: "", arriving: true, standing: 1420 },
  rising: { building: false, slot: -1, held: "", count: 1842, standing: 1140, rising: true },
  cominghome: { flying: false, arriving: true, fits: false, count: 394, standing: 0, rising: true },
  longname: { ...AWAY, owner: "ReadyM_JakuJ_the_Builder", count: 394, building: false, mayBuild: false, slot: -1, held: "" },
  gamemenu: { menu: true, gameMenu: true },
  favourites: {},
  recent: {},
  nofavourites: {},
  backups: { count: 1420, weather: "clear", ground: "grass" },
  saving: { count: 1420, weather: "clear", ground: "grass" },
  replacing: { count: 1420, weather: "clear", ground: "grass" },
  broughtback: { count: 940, weather: "clear" },
  refused: { count: 1420, weather: "clear", ground: "grass" },
  groups: {},
  nogroups: {},
  stamping: { slot: -1, held: "", group: "Gatehouse bay", groupPieces: 14 },
  stampfull: { slot: -1, held: "", group: "Gatehouse bay", groupPieces: 14, count: 1995, fits: false },
  savegroup: {},
  access: { count: 1420, weather: "clear", ground: "grass" },
  makeprivate: { count: 1420, weather: "clear", ground: "grass" },
  senthome: { building: false, slot: -1, held: "", count: 86 },
  visit: { count: 86, ground: "grass" },
  novisit: { count: 86, ground: "grass" },
  invite: { count: 1420, weather: "clear", ground: "grass" },
  invited: { building: false, slot: -1, held: "", count: 86 },
  visitor: { ...AWAY, building: false, mayBuild: false, role: "guest" },
  travelled: { building: false, slot: -1, held: "", off: true },
  return: { count: 1420, weather: "clear", ground: "grass", building: false, slot: -1, held: "", off: true },
  returnaway: { ...AWAY, location: "kvatch", building: false, mayBuild: false, slot: -1, held: "", off: true },
  away: { ...AWAY, location: "kvatch", building: false, mayBuild: false, slot: -1, held: "" },
  awaybuilding: { ...AWAY, location: "kvatch", role: "coBuilder" },
  cobuilder: { ...AWAY, role: "coBuilder", building: false, slot: -1, held: "" },
  welcome: { building: false, slot: -1, held: "", count: 0, standing: 0 },
  guideagain: {},
  preciseguide: {},
  checklist: { count: 0, standing: 0 },
  photo: {},
  photofocus: { ...AWAY, building: false, mayBuild: false, flying: true },
};

// The guides the account has seen, as the server would say them: all of them, but where a scenario shows one.
const SEEN = { welcome: [], preciseguide: ["welcome", "checklist", "location"], checklist: ["welcome", "location"], beside: ["welcome", "location"], choose: ["welcome"], chooseall: ["welcome"] };

// Who may come to the island as the server would tell its owner: public, three others on it, the last not named yet,
// one of them a co-builder, and another co-builder not connected.
const ACCESS = {
  ready: true,
  access: "public",
  arrival: true,
  coBuildersAlone: true,
  barred: [
    { account: "6f1d2c9e-3b7a-4e0f-9a51-1c2d3e4f5a6b", name: "Mehrunes Fan" },
    { account: "0a9b8c7d-6e5f-4a3b-8c2d-1e0f9a8b7c6d", name: "Griefer of Bravil" },
  ],
  coBuilders: [
    { account: "1d2c3b4a-5f6e-4d7c-8b9a-0f1e2d3c4b5a", name: "Jauffre of the Blades", online: true },
    { account: "2e3d4c5b-6a7f-4e8d-9cab-1a2f3e4d5c6b", name: "Baurus", online: false },
  ],
  peopleReady: true,
  people: [
    { id: 4, name: "Martin", role: "guest" },
    { id: 7, name: "Jauffre of the Blades", role: "coBuilder" },
    { id: 9, name: "", role: "guest" },
  ],
};

// The islands one may visit and the players connected, as the server would send them.
const ISLANDS = [
  { owner: "5b1f0c3e-7d2a-4c8e-9f60-1a2b3c4d5e6f", name: "Valen", weather: "fog", location: "kvatch", pieces: 1420, people: 3, ownerHere: true, ownerOnline: true, invited: true, coBuilder: false },
  { owner: "7c2e1d4f-8e3b-4d9f-a071-2b3c4d5e6f70", name: "Jauffre of the Blades", weather: "", location: "", pieces: 312, people: 0, ownerHere: false, ownerOnline: false, invited: false, coBuilder: true },
  { owner: "8d3f2e50-9f4c-4ea0-b182-3c4d5e6f7081", name: "Mazoga", weather: "snow", location: "bruma", pieces: 2000, people: 31, ownerHere: false, ownerOnline: true, invited: false, coBuilder: false },
  { owner: "9e403f61-a05d-4fb1-c293-4d5e6f708192", name: "Baurus", weather: "clear", location: "", pieces: 640, people: 2, ownerHere: true, ownerOnline: true, invited: false, coBuilder: false },
  { owner: "af514072-b16e-40c2-d3a4-5e6f708192a3", name: "Hieronymus Lex", weather: "rain", location: "lake-rumare", pieces: 58, people: 0, ownerHere: false, ownerOnline: true, invited: false, coBuilder: false },
];
const PLAYERS = [
  { id: 11, name: "Baurus" },
  { id: 12, name: "Hieronymus Lex" },
  { id: 13, name: "Mazoga" },
  { id: 14, name: "" },
];

// Who is on Valen's island, as the server would tell a guest on it.
const ON_VALENS = [
  { id: 1, name: "Valen", role: "owner" },
  { id: 4, name: "Martin", role: "guest" },
];

// The account's saved groups as the server would send them, the newest first.
const GROUPS = [
  { id: 12, name: "Gatehouse bay", cover: "CastleInt4way", pieces: 14, size: [620, 400, 550] },
  { id: 9, name: "Street lamp with its post", cover: "Brazier02", pieces: 2, size: [60, 60, 310] },
  { id: 7, name: "Ayleid stair", cover: "ARColumn01", pieces: 31, size: [1280, 640, 900] },
  { id: 4, name: "Furnished corner", cover: "KvatchIntStairs01", pieces: 23, size: [512, 512, 380] },
  { id: 2, name: "Orchard row", cover: "TreeDogwoodSU", pieces: 8, size: [2400, 380, 720] },
];

// The island's backups as the server would tell its owner: two saved, one of them the island as it stands.
const DAY = 86_400;
const BACKUP_SLOTS = [
  { slot: 1, saved: true, note: "Walls finished", weather: "clear", age: 2 * DAY + 3_600, pieces: 940, changes: 612 },
  { slot: 2, saved: true, note: "Before the roof", weather: "", age: 40, pieces: 1420, changes: 0 },
  { slot: 3, saved: false, note: "", weather: "", age: 0, pieces: 0, changes: 0 },
];

// The photo mode's looks as the game says them (PhotoLooks.cs: a test holds these to its numbers), and the mode as a
// scenario opens on it.
export const LOOKS = [
  { key: "natural", saturation: 1, contrast: 1, tint: [1, 1, 1], vignette: 0, grain: 0, focus: 0 },
  { key: "vivid", saturation: 1.3, contrast: 1.1, tint: [1, 1, 1], vignette: 0, grain: 0, focus: 0 },
  { key: "warm", saturation: 1, contrast: 1, tint: [1.1, 1, 0.9], vignette: 0, grain: 0, focus: 0 },
  { key: "cold", saturation: 1, contrast: 1, tint: [0.9, 1, 1.1], vignette: 0, grain: 0, focus: 0 },
  { key: "soft", saturation: 0.85, contrast: 0.8, tint: [1, 1, 1], vignette: 0, grain: 0, focus: 0 },
  { key: "golden", saturation: 1.1, contrast: 1, tint: [1.2, 1, 0.75], vignette: 0.3, grain: 0, focus: 0 },
  { key: "sepia", saturation: 0, contrast: 1, tint: [1.2, 1, 0.8], vignette: 0.4, grain: 0, focus: 0 },
  { key: "mono", saturation: 0, contrast: 1.2, tint: [1, 1, 1], vignette: 0, grain: 0, focus: 0 },
  { key: "noir", saturation: 0, contrast: 1.5, tint: [1, 1, 1], vignette: 0.6, grain: 0.3, focus: 0 },
  { key: "oldfilm", saturation: 0.3, contrast: 1, tint: [1, 1, 1], vignette: 0.7, grain: 0.6, focus: 0 },
  { key: "moonlight", saturation: 0.45, contrast: 1.15, tint: [0.6, 0.8, 1.15], vignette: 0.5, grain: 0, focus: 0 },
  { key: "portrait", saturation: 1, contrast: 1, tint: [1, 1, 1], vignette: 0.3, grain: 0, focus: 300 },
];
const PHOTO_ROWS = ["look", "vignette", "grain", "focus", "aperture"];
const PHOTOS = {
  photo: { row: "look", look: "sepia", vignette: 0.4, grain: 0, focus: 0, aperture: 2.8, focusAt: 0, apertureAt: 0.3, changed: false },
  photofocus: { row: "focus", look: "portrait", vignette: 0.5, grain: 0, focus: 300, aperture: 1.4, focusAt: 0.4, apertureAt: 0.1, changed: true },
};

// A scenario's steps, one after another, each once what it acts on is in the page and may be used: the catalogue's
// data comes a moment after the window, and a chip lies flat until then.
const STEP_MS = 100;
const STEP_TRIES = 40;
async function play(steps) {
  const wait = () => new Promise((resolve) => setTimeout(resolve, STEP_MS));
  for (const step of steps) {
    const selector = typeof step === "string" ? step : '[data-test="search"]';
    let element = null;
    for (let tries = 0; tries < STEP_TRIES; tries += 1) {
      await wait();
      element = document.querySelector(selector);
      if (element && !element.disabled) break;
    }

    if (!element) continue;
    if (typeof step === "string") {
      element.click();
    } else {
      element.value = step.search;
      element.dispatchEvent(new Event("input", { bubbles: true }));
    }
  }
}

// The account's piece lists as the server would send them.
const FAVOURITES = ["ARColumn01", "Brazier02", "CastleInt4way", "KvatchIntStairs01", "StoneWall01", "TreeDogwoodSU", "LandscapeIvy01"];
const RECENT = ["StoneWall01", "fire.campfire", "Brazier02", "ARColumn01"];

// What a scenario does once the Pieces window is open (Tab), a step after another: a click on what a selector finds
// (the list it shows, a set, a chip), or words typed into the search box ({ search }).
const SET_OF = (id) => `.pack-list [data-test="pack"]:nth-child(${["", "fort", "ayleid", "castle", "imperial", "towns", "kits", "upper", "middle", "lower", "sacred", "caves", "prison", "oblivion", "isles", "ships", "wild", "general"].indexOf(id) + 1})`;
const PIECES_AT = {
  catalogue: [],
  setkind: [SET_OF("castle"), '[data-kind="doors"]'],
  searching: [{ search: "courtyard" }],
  flatchips: [SET_OF("wild")],
  nothing: [SET_OF("ships"), { search: "chandelier" }],
  sorted: ['[data-kind="furniture"]', '[data-sort="small"]'],
  effects: ['[data-test="effects"]'],
  effectkind: ['[data-test="effects"]', '[data-kind="fire"]', '[data-test="size"]:nth-child(2)'],
  guideagain: ['[data-test="catalogue-guide"]'],
  favourites: ['[data-test="favourites"]', '[data-test="tile"]:nth-child(2) [data-test="star"]'],
  recent: ['[data-test="recent"]'],
  nofavourites: ['[data-test="favourites"]'],
  groups: ['[data-test="groups"]'],
  nogroups: ['[data-test="groups"]'],
};

// What a scenario clicks once the island's panel is open (O): the section it opens or the Visit tab, and then anything
// after. The places open wide from the Location section.
const SECTION = (section) => [`[data-section="${section}"]`];
const PLACES = [...SECTION("location"), '[data-test="location-change"]'];
const PANEL_AT = {
  island: [],
  weather: SECTION("weather"),
  hour: SECTION("hour"),
  ground: SECTION("ground"),
  size: SECTION("size"),
  surroundings: SECTION("surroundings"),
  nosurroundings: SECTION("surroundings"),
  clearisland: SECTION("clear"),
  location: SECTION("location"),
  locations: [...PLACES, '[data-location="lake-rumare"]'],
  moving: [...PLACES, '[data-test="location-more"]', '[data-location="bruma"]', '[data-test="location-move"]'],
  places: [...PLACES, '[data-test="location-more"]', '[data-region="The Jerall Mountains"]', '[data-location="dragonclawrockmapmarker"]'],
  elsewhere: PLACES,
  beside: SECTION("weather"),
  backups: SECTION("backups"),
  saving: [...SECTION("backups"), '[data-slot="3"] [data-test="backup-save"]'],
  replacing: [...SECTION("backups"), '[data-slot="1"] [data-test="backup-save-over"]'],
  refused: SECTION("backups"),
  access: [...SECTION("access"), '[data-test="access-barred"]'],
  makeprivate: [...SECTION("access"), '[data-access="private"]'],
  invite: [...SECTION("access"), '[data-test="access-co-builders"]', '[data-player="12"] [data-test="access-invite"]'],
  visit: ['[data-test="tab-visit"]'],
  novisit: ['[data-test="tab-visit"]'],
  away: [],
  return: [],
  returnaway: [],
  awaybuilding: [],
};

// How long after the page is ready a scenario's refusal comes: within the time a picture waits for, and the line's own.
const REFUSED_AFTER_MS = 1500;

// How long after the page is ready the choice of where to build is up, and its ninth tile there to click.
const CHOOSER_UP_MS = 1800;

// The precise tool as the game would say it, for a look at it in a browser.
const RING = Array.from({ length: 32 }, (_, index) => {
  const angle = (index / 32) * Math.PI * 2;
  return [0.56 + Math.cos(angle) * 0.07, 0.52 + Math.sin(angle) * 0.045];
});
const PRECISE = {
  on: true,
  looking: false,
  picked: [3, 7],
  primary: "StoneWall01",
  collides: true,
  gizmo: "move",
  along: false,
  grid: 1,
  turn: 15,
  lift: 25,
  shape: { c: [0.56, 0.52], x: [0.63, 0.55], y: [0.52, 0.57], z: [0.56, 0.4], ring: [] },
};
const ISLAND_PIECES = [
  [1, "ARColumn01"], [2, "Brazier02"], [3, "StoneWall01"], [4, "StoneWall01"], [5, "CastleInt4way"], [6, "KvatchIntStairs01"],
  [7, "StoneWall01"], [8, "TreeDogwoodSU"], [9, "fire.campfire"], [10, "LandscapeIvy01"],
];

export function pretendGame(readym) {
  const scenario = window.location.hash.slice(1);
  const state = { ...BASE, ...(SCENARIOS[scenario] ?? {}) };
  let bar = [];
  let open = false;
  const account = { ready: true, favourites: scenario === "nofavourites" ? [] : [...FAVOURITES], recent: [...RECENT] };
  let backups = BACKUP_SLOTS.map((slot) => ({ ...slot }));
  let groups = scenario === "nogroups" ? [] : GROUPS.map((group) => ({ ...group }));
  const picked = scenario === "savegroup" ? Array.from({ length: 14 }, (_, index) => index + 1) : PRECISE.picked;
  const opened = scenario === "access" || scenario === "makeprivate" || scenario === "invite" || scenario === "moving" || scenario === "island";
  let access = opened
    ? { ...ACCESS, barred: [...ACCESS.barred], people: ACCESS.people.map((each) => ({ ...each })) }
    : { ready: true, access: scenario === "senthome" ? "public" : "private", arrival: false, barred: [], coBuilders: [], peopleReady: true, people: [] };
  if (state.role !== "owner") access = { ready: false, access: "private", arrival: false, barred: [], coBuilders: [], peopleReady: true, people: ON_VALENS.slice(0, 1) };
  if (scenario === "away" || scenario === "awaybuilding") access.people = ON_VALENS;
  const visits = { ready: true, islands: scenario === "novisit" ? [] : ISLANDS, players: PLAYERS };
  const home = { ...state };
  const guides = { ready: true, seen: [...(SEEN[scenario] ?? ["welcome", "precise", "checklist", "location"])] };

  const sendHud = () => readym.emit("Hud", JSON.stringify(state));
  const sendAccount = () => readym.emit("Account", JSON.stringify(account));
  const sendBackups = (saved = 0) => readym.emit("Backups", JSON.stringify({ ready: true, saved, pieces: state.count, slots: backups }));
  const sendGroups = () => readym.emit("Groups", JSON.stringify({ ready: true, groups }));
  const sendAccess = () => readym.emit("Access", JSON.stringify(access));
  const sendIslands = () => readym.emit("Islands", JSON.stringify(visits));
  const sendGuides = () => readym.emit("Guides", JSON.stringify(guides));

  // The photo mode as the game would say it: off, or on with the row and the look picked. The settings here are each
  // look's own: the game's steps through them are not played.
  let photo = PHOTOS[scenario] ? { on: true, ...PHOTOS[scenario] } : { on: false };
  // The look's colours go over the stand-in's sky as they would over the game, through the filter the look's own
  // picture is drawn with (LookPicture.vue).
  const sendPhoto = () => {
    document.body.style.setProperty("--preview-look", photo.on ? `url(#look-colours-${photo.look})` : "none");
    readym.emit("Photo", JSON.stringify(photo));
  };

  function onPhotoKey(key) {
    if (key === "F10") {
      const look = LOOKS[0];
      photo = photo.on ? { on: false } : { on: true, row: "look", look: look.key, vignette: 0, grain: 0, focus: 0, aperture: 2.8, focusAt: 0, apertureAt: 0.3, changed: false };
    } else if (!photo.on) {
      return false;
    } else if (key === "ArrowUp" || key === "ArrowDown") {
      const rows = photo.focus > 0 ? PHOTO_ROWS : PHOTO_ROWS.slice(0, -1);
      photo = { ...photo, row: rows[(rows.indexOf(photo.row) + (key === "ArrowDown" ? 1 : rows.length - 1)) % rows.length] };
    } else if ((key === "ArrowLeft" || key === "ArrowRight") && photo.row === "look") {
      const at = LOOKS.findIndex((each) => each.key === photo.look);
      const look = LOOKS[(at + (key === "ArrowRight" ? 1 : LOOKS.length - 1)) % LOOKS.length];
      photo = { ...photo, look: look.key, vignette: look.vignette, grain: look.grain, focus: look.focus, focusAt: look.focus > 0 ? 0.4 : 0, changed: false };
    }
    sendPhoto();
    return true;
  }

  // As the server answers a visit and the way home: the game loads into the other island, as a guest there or as its
  // owner again.
  function onVisit(action, value) {
    if (action === "ask") {
      sendIslands();
    } else if (action === "visit") {
      const card = visits.islands.find((each) => each.owner === value);
      const role = card?.coBuilder ? "coBuilder" : "guest";
      Object.assign(state, { building: false, mayBuild: role === "coBuilder" && card.ownerHere, role, owner: card?.name ?? "", count: card?.pieces ?? 0, weather: card?.weather ?? "" });
      access = { ready: false, access: "private", arrival: false, barred: [], coBuilders: [], peopleReady: true, people: [] };
      sendAccess();
      sendHud();
    } else if (action === "home") {
      Object.assign(state, { ...home, building: false });
      sendHud();
    } else if (action === "return") {
      state.off = false;
      sendHud();
    }
  }

  // As the server answers what the owner does on the access card. Nobody here is invited, so Invite only sends
  // everyone home as Private does.
  function onAccess(action, value) {
    const id = Number(value);
    if (action === "access") {
      access.access = value;
      if (value !== "public") access.people = access.people.filter((each) => value === "invited" && each.role === "coBuilder");
    } else if (action === "send-home") {
      access.people = access.people.filter((each) => each.id !== id);
    } else if (action === "bar") {
      const barred = access.people.find((each) => each.id === id);
      access.people = access.people.filter((each) => each.id !== id);
      if (barred) access.barred = [{ account: `barred-${id}`, name: barred.name }, ...access.barred];
    } else if (action === "unbar") {
      access.barred = access.barred.filter((each) => each.account !== value);
    } else if (action === "arrival" || action === "reset-arrival") {
      access.arrival = action === "arrival";
    } else if (action === "co-builder-on" || action === "co-builder-off") {
      const builder = access.people.find((each) => each.id === id);
      if (builder) builder.role = action === "co-builder-on" ? "coBuilder" : "guest";
      access.coBuilders = access.coBuilders.filter((each) => each.account !== `player-${id}`);
      if (builder && action === "co-builder-on") access.coBuilders = [...access.coBuilders, { account: `player-${id}`, name: builder.name, online: true }];
    } else if (action === "co-builder-remove") {
      access.coBuilders = access.coBuilders.filter((each) => each.account !== value);
    } else if (action === "co-builders-alone") {
      access.coBuildersAlone = value === "on";
    }
    sendAccess();
  }

  // As the server answers what the builder does with a saved group, and as the game takes one in hand.
  function onGroup(action, id, name) {
    if (action === "save") {
      groups = [{ id: Math.max(0, ...groups.map((each) => each.id)) + 1, name, cover: "CastleInt4way", pieces: picked.length, size: [620, 400, 550] }, ...groups];
      readym.emit("Toast", "GroupSaved");
    } else if (action === "rename") {
      groups = groups.map((each) => (each.id === id ? { ...each, name } : each));
    } else if (action === "delete") {
      groups = groups.filter((each) => each.id !== id);
    } else if (action === "take") {
      const taken = groups.find((each) => each.id === id);
      Object.assign(state, { slot: -1, held: "", group: taken?.name ?? "", groupPieces: taken?.pieces ?? 0 });
      sendHud();
      return;
    }
    sendGroups();
  }

  // As the server answers what the owner does with a backup.
  function onBackup(action, slot, note) {
    const at = backups.findIndex((each) => each.slot === slot);
    if (action === "save") {
      backups[at] = { slot, saved: true, note, weather: state.weather, age: 0, pieces: state.count, changes: 0 };
      sendBackups(slot);
    } else if (action === "clear") {
      backups[at] = { slot, saved: false, note: "", weather: "", age: 0, pieces: 0, changes: 0 };
      sendBackups();
    } else if (action === "bring-back") {
      const brought = backups[at];
      state.count = brought.pieces;
      state.weather = brought.weather;
      backups = backups.map((each) => ({ ...each, changes: each.slot === slot ? 0 : each.changes }));
      sendHud();
      readym.emit("BroughtBack");
      sendBackups();
    }
  }
  // As the game opens a surface: the Pieces window for Tab, the island's panel for O and for B where one may not build.
  const setOpen = (value, tab = "pieces") => {
    open = value;
    readym.emit("Catalogue", open, tab);
  };

  function selectSlot(slot) {
    state.slot = slot;
    state.held = slot >= 0 ? (bar[slot] ?? "") : "";
    state.group = "";
    state.groupPieces = 0;
    sendHud();
  }

  readym.onSend((name, args) => {
    switch (name) {
      case "CreativeReady":
        sendHud();
        sendAccount();
        sendBackups();
        sendGroups();
        sendAccess();
        sendIslands();
        sendGuides();
        readym.emit("PhotoLooks", JSON.stringify(LOOKS));
        sendPhoto();
        if (scenario === "broughtback") readym.emit("BroughtBack");
        if (scenario === "checklist") {
          setTimeout(() => {
            Object.assign(state, { count: 1, standing: 1, placings: 1 });
            sendHud();
          }, REFUSED_AFTER_MS);
          setTimeout(() => {
            state.turns = 2;
            sendHud();
          }, REFUSED_AFTER_MS + 300);
        }
        if (scenario === "placed" || scenario === "crowded") {
          setTimeout(() => {
            Object.assign(state, { count: state.count + 1, standing: state.standing + 1, placings: 1 });
            sendHud();
          }, REFUSED_AFTER_MS);
        }
        if (scenario === "crowded") setTimeout(() => readym.emit("Toast", "IslandFull"), REFUSED_AFTER_MS);
        if (scenario === "keys" || scenario === "overviewkeys" || scenario === "guestkeys") readym.emit("ToggleKeys");
        if (scenario === "invited") setTimeout(() => readym.emit("Invited", "Valen"), REFUSED_AFTER_MS);
        if (scenario === "cobuilder") setTimeout(() => readym.emit("Toast", "MayBuildHere", "Valen"), REFUSED_AFTER_MS);
        if (scenario === "visitor") {
          setTimeout(() => {
            access.people = ON_VALENS;
            sendAccess();
          }, REFUSED_AFTER_MS);
        }
        if (scenario === "senthome") readym.emit("Toast", "SentHome", "Valen");
        if (PIECES_AT[scenario]) setOpen(true);
        if (PANEL_AT[scenario]) setOpen(true, "island");
        play(PIECES_AT[scenario] ?? PANEL_AT[scenario] ?? []);
        if (scenario === "beside") {
          readym.emit("ToggleKeys");
          setTimeout(() => {
            access.people = [{ id: 4, name: "Martin", role: "guest" }];
            sendAccess();
            readym.emit("Invited", "Valen");
          }, REFUSED_AFTER_MS);
        }
        if (scenario === "full") readym.emit("Toast", "IslandFull");
        if (scenario === "gridpickeroff") readym.emit("Toast", "NothingToUndo");
        if (scenario === "refused") setTimeout(() => readym.emit("Toast", "TooSoon"), REFUSED_AFTER_MS);
        if (scenario === "precise" || scenario === "turning" || scenario === "savegroup" || scenario === "preciseguide") {
          const turning = scenario === "turning";
          const size = picked.length > 1 ? { size: [620, 400, 550] } : {};
          readym.emit("Precise", JSON.stringify({ ...PRECISE, picked, ...size, gizmo: turning ? "turn" : "move", shape: { ...PRECISE.shape, ring: turning ? RING : [] } }));
          readym.emit("PrecisePieces", JSON.stringify(ISLAND_PIECES));
        }
        if (scenario === "savegroup") setTimeout(() => document.querySelector('[data-test="precise-save-group"]')?.click(), 100);
        if (scenario === "chooseall") setTimeout(() => document.querySelector('[data-test="location-more"]')?.click(), CHOOSER_UP_MS);
        break;
      case "CreativeBar":
        bar = args[0].split(BAR_SEPARATOR);
        if (state.slot >= 0) selectSlot(state.slot);
        break;
      case "CreativePace":
        // A scenario that opens on a pace of its own keeps it
        if (!SCENARIOS[scenario]?.pace) state.pace = args[0];
        sendHud();
        break;
      case "CreativeSlot":
        selectSlot(args[0]);
        break;
      case "CreativeCloseCatalogue":
        setOpen(false);
        break;
      case "CreativeWeather":
        state.weather = args[0];
        sendHud();
        break;
      case "CreativeHour": {
        // As the server does: the shift that makes it the time picked now, by a world's clock that says ten
        const picked = HOURS.find((each) => each.key === args[0]);
        state.hourShift = picked?.hour == null ? 0 : (picked.hour - 10 + 24) % 24;
        sendHud();
        break;
      }
      case "CreativeSize":
        state.size = args[0];
        sendHud();
        break;
      case "CreativeGround":
        state.ground = args[0];
        sendHud();
        break;
      case "CreativeLocation":
        // As the server moves the island: the game loads, and a moment later one arrives at the place.
        setTimeout(() => {
          Object.assign(state, { location: args[0], building: false, arriving: true });
          sendHud();
        }, REFUSED_AFTER_MS);
        setTimeout(() => {
          state.arriving = false;
          sendHud();
        }, REFUSED_AFTER_MS * 4);
        break;
      case "CreativeSurroundings":
        // As the server brings everything back: nothing of the game's is removed here any more.
        state.cleared = 0;
        sendHud();
        break;
      case "CreativeClearIsland":
        // As the server does: every piece gone, and the game says how they come back
        Object.assign(state, { count: 0, standing: 0 });
        sendHud();
        readym.emit("Toast", "IslandCleared");
        break;
      case "CreativeFavourite":
        account.favourites = account.favourites.filter((key) => key !== args[0]);
        if (args[1]) account.favourites.unshift(args[0]);
        sendAccount();
        break;
      case "CreativeBackup":
        onBackup(...args);
        break;
      case "CreativeGroup":
        onGroup(...args);
        break;
      case "CreativeAccess":
        onAccess(...args);
        break;
      case "CreativeVisit":
        onVisit(...args);
        break;
      case "OverviewDo":
        if (args[0] === "leave") {
          state.overview = false;
          sendHud();
        } else if (args[0] === "pieces") setOpen(true);
        else if (args[0] === "island") setOpen(true, "island");
        break;
      case "CreativeGuide":
        if (!guides.seen.includes(args[0])) guides.seen.push(args[0]);
        sendGuides();
        break;
      default:
        break;
    }
  });

  window.addEventListener("keydown", (event) => {
    if (open) return;
    // In the photo mode the keys are the mode's own.
    if (!state.overview && onPhotoKey(event.key)) {
      event.preventDefault();
      return;
    }
    if (photo.on) return;
    if (event.key === "Tab") {
      event.preventDefault();
      if (event.repeat) return;
      if (state.building) setTimeout(() => setOpen(true));
      else if (!state.mayBuild) setTimeout(() => setOpen(true, "island"));
    } else if (event.key.toLowerCase() === "o" || (event.key.toLowerCase() === "b" && !state.mayBuild)) {
      // After the press: in the game the page never hears the key that opens the panel, only the key held on.
      if (!event.repeat) setTimeout(() => setOpen(true, "island"));
    } else if (event.key.toLowerCase() === "b") {
      state.building = !state.building;
      sendHud();
    } else if (event.key.toLowerCase() === "u" && state.building && !state.overview) {
      state.overview = true;
      sendHud();
    } else if (state.overview) {
      // In the view from above the page hears its keys itself.
    } else if (event.key.toLowerCase() === "h") {
      readym.emit("ToggleKeys");
    } else if (/^[1-9]$/.test(event.key) && state.building) {
      selectSlot(Number(event.key) - 1);
    } else if (event.key === "0" && state.building) {
      selectSlot(-1);
    } else if (event.key.toLowerCase() === "g" && state.building && !gridKeyDown) {
      gridKeyDown = true;
      gridTimer = setTimeout(() => {
        state.gridPicker = true;
        sendHud();
      }, PICK_GRID_AFTER_MS);
    }
  });

  // G at the crosshair, as the game times it (GridKey.cs): up within a moment, the grid goes off, or on at the size it
  // had; held on, its sizes show until the key comes up, and the wheel goes through them and stops at the ends.
  const PICK_GRID_AFTER_MS = 300;
  let gridKeyDown = false;
  let gridTimer = 0;
  let gridSize = state.grid > 0 ? state.grid : 1;

  window.addEventListener("keyup", (event) => {
    if (event.key.toLowerCase() !== "g" || !gridKeyDown) return;
    gridKeyDown = false;
    clearTimeout(gridTimer);
    if (state.gridPicker) state.gridPicker = false;
    else state.grid = state.grid > 0 ? 0 : gridSize;
    sendHud();
  });

  // Shift and the wheel in flight, as the game steps it (FlightPace.cs). A browser turns the wheel sideways with Shift.
  const PACES = [25, 50, 75, 100, 150, 200];
  window.addEventListener("wheel", (event) => {
    const turned = event.deltaY || event.deltaX;
    if (!event.shiftKey || !state.flying || state.gridPicker || turned === 0) return;
    const at = PACES.indexOf(state.pace) - Math.sign(turned);
    state.pace = PACES[Math.min(Math.max(at, 0), PACES.length - 1)];
    sendHud();
  });

  window.addEventListener("wheel", (event) => {
    if (!state.gridPicker || state.overview || event.deltaY === 0) return;
    const at = GRID_SIZES.indexOf(gridSize);
    if (state.grid > 0) gridSize = GRID_SIZES[Math.min(Math.max(at + Math.sign(event.deltaY), 0), GRID_SIZES.length - 1)];
    state.grid = gridSize;
    sendHud();
  });
}
