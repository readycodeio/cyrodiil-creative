// A piece's name as a player reads it, made from its key (the game form's editor id) and its category (the folder of
// the game's model). The editor's ids lead with a code of the set a piece belongs to ("RF" for the fort ruins, "IC"
// for the Imperial City) and shorten words ("Rm", "Colm", "Crtyrd"). The name leads with what the piece is: the set's
// code goes, since the catalogue's left column and a tile's second line say the set, and a shortened word is written
// out. Nothing is guessed: a code is dropped only on pieces of the folders named beside it, where every piece that
// carries it lives, and a word is written out only where the catalog's own data shows what it stands for (a folder's
// name, a sibling piece that spells it out, the keywords of the pieces that carry it). A code whose pieces are known
// but whose meaning is not goes to the end of the name in brackets, as it is. The letters and numbers a name ends with
// ("03 B") stay: they are how a builder finds the next piece of a run.
//
// The key itself never changes: this is what a tile shows, and search still reads the key.

// The game's own slips of the shift key, which the split below would take for the end of a code.
const SLIPS = [
  [/INterior/g, "Interior"],
  [/aCTIVE/g, "Active"],
  [/LArge/g, "Large"],
  [/IMperial/g, "Imperial"],
  [/CHest/g, "Chest"],
  [/PLank/g, "Plank"],
  // The cave mouths of a region, as the regions' own rocks spell them (the folders under rocks).
  [/CHighland(?=LG|Sm)/g, "ColovianHighlands"],
  [/WestW(?=LG|Sm)/g, "WestWeald"],
  [/Greatforest/g, "GreatForest"],
  [/Ungrd(?=[a-z])/g, "Ungrd "],
  // Two words the editor ran together, each written apart by a sibling ("OBLargeBlock", "RuinsHallNxStraitNoFloor").
  [/Medblock/g, "MedBlock"],
  [/Largeblock/g, "LargeBlock"],
  [/Talonrock/g, "TalonRock"],
  [/NOfloor/g, "NoFloor"],
  [/FGfirst/g, "FGFirst"],
  [/MGfirst/g, "MGFirst"],
];

const startsWithAny = (category, folders) => folders.some((folder) => category === folder || category.startsWith(`${folder}/`));

// The towns whose name a folder carries ("architecture/castle/anvil", "clutter/castleinterior/anvilcastleinterior"):
// a piece of such a folder that leads with the town's name, or with its code, loses it. The catalogue says the town
// on the tile's second line (the pack's part, packs.mjs).
const TOWNS = [
  { name: "Anvil", codes: ["AN"] },
  { name: "Bravil", codes: [] },
  { name: "Bruma", codes: [] },
  { name: "Cheydinhal", codes: [] },
  { name: "Chorrol", codes: [] },
  { name: "Kvatch", codes: ["Kv"] },
  { name: "Leyawiin", codes: [] },
  { name: "Skingrad", codes: ["Sk", "SK"] },
];

// What an all-capitals code stands for once the set's code before it is gone.
const NARROW = "Narrow";
const WIDE = "Wide";

// The codes a key leads with, each with the folders its pieces live in (counted over the whole catalogue: a code is
// listed with a folder only where the code's pieces are there). The first that matches is taken. "lead" is put where
// the code was, "tail" is the code kept as it is, at the name's end, and "elsewhere" is the code of a set so kept on
// the few pieces that carry it in another set's folder (a fort's railing among the caves' clutter).
const CODES = [
  // Fort ruins. "N" and "W" are the narrow and the wide halls: the folders are halls/agednarrow, halls/manmadenarrow
  // and halls/manmadewide. The "x" marks the pieces of the folder fortruins/castle.
  { code: /^RFHallN(?=[A-Z])/, under: ["dungeons/fortruins"], lead: `${NARROW} Hall` },
  { code: /^RFHallW(?=[A-Z])/, under: ["dungeons/fortruins"], lead: `${WIDE} Hall` },
  { code: /^RFN(?=[A-Z0-9])/, under: ["dungeons/fortruins"], lead: NARROW, hall: true },
  { code: /^RFW(?=[A-Z0-9])/, under: ["dungeons/fortruins"], lead: WIDE, hall: true },
  { code: /^(RFINTx|RF1x|RFx|FRx)(?=[A-Z])/, under: ["dungeons/fortruins/castle"] },
  { code: /^RFD(?=chest|bowl)/, under: ["dungeons/fortruins/dungeon"] },
  { code: /^RF(?=[A-Z0-9])/, under: ["dungeons/fortruins"], elsewhere: "RF" },
  // Sancre Tor's crypt, shrine and tombs: all 40 are in the folder sancretor.
  { code: /^ST(?=[A-Z])/, under: ["dungeons/fortruins/dungeon/sancretor"] },
  // Ayleid ruins, with the same narrow and wide halls (ARNHall, ARWHall).
  { code: /^ARN(?=[A-Z])/, under: ["dungeons/ayleidruins"], lead: NARROW },
  { code: /^ARW(?=[A-Z])/, under: ["dungeons/ayleidruins"], lead: WIDE },
  { code: /^AR(?=[A-Z0-9])/, under: ["dungeons/ayleidruins"], elsewhere: "AR" },
  // Camoran's Paradise: the folders cameronsparadise and rocks/camoranparadise.
  { code: /^CP(?=[A-Z])/, under: ["dungeons/ayleidruins/exterior/cameronsparadise", "dungeons/ayleidruins/interior/cameronsparadise", "rocks/camoranparadise"] },
  // Caves. "CN" and "CW" are the narrow and the wide tunnels, as in the forts. What the S of "CS" says is not known.
  { code: /^CN(?=[A-Z])/, under: ["dungeons/caves"], lead: NARROW },
  { code: /^CW(?=[A-Z])/, under: ["dungeons/caves"], lead: WIDE },
  { code: /^CS(?=[A-Z])/, under: ["dungeons/caves"], tail: "CS" },
  // "CP" and "CG" lead other things in the caves' folder (a quest's logs, the first dungeon's own doors).
  { code: /^C(?![PG][A-Z])(?=[A-Z][a-z])/, under: ["dungeons/caves"] },
  // Mines: the 15 are in the folder caves/mines.
  { code: /^M(?=[A-Z])/, under: ["dungeons/caves/mines"] },
  // The Imperial City. What "AU" says is not known.
  { code: /^ICAU(?=[A-Z])/, under: ["architecture/imperialcity"], tail: "AU" },
  { code: /^IC(?=[A-Z0-9])/, under: ["architecture/imperialcity", "architecture/arena", "architecture/basementsections", "architecture/sidewalk"], elsewhere: "IC" },
  // The Imperial prison and its tunnels: both codes are in the folder chargen alone. "ID" is its dressed stone, "DO"
  // the same pieces with a dirt floor, and what the letters say is not known, so it stays to tell the two apart.
  { code: /^ID(?=[A-Z0-9])/, under: ["dungeons/chargen"] },
  { code: /^DO(?=[A-Z])/, under: ["dungeons/chargen"], tail: "DO" },
  // The planes of Oblivion.
  { code: /^OB(?=[A-Za-z0-9])/, under: ["oblivion", "rocks/oblivionplane"], elsewhere: "OB" },
  // The Shivering Isles: "SED" and "SEM" are Dementia's and Mania's plants (the folders plants/dementia, plants/mania
  // and the trees'), "D" and "M" their trees, "Mani" and "DEM" their houses in the city.
  { code: /^SED(?=[A-Z])/, under: ["plants/dementia", "trees/dementia"] },
  { code: /^SEM(?=[A-Z])/, under: ["plants/mania", "trees/mania"] },
  { code: /^D(?=[A-Z])/, under: ["trees/dementia"] },
  { code: /^M(?=[A-Z])/, under: ["trees/mania"] },
  { code: /^Mani(?=[A-Z])/, under: ["architecture/city/mania"] },
  { code: /^DEM(?=[A-Za-z])/, under: ["architecture/city/dementia"] },
  { code: /^(Dementia|Mania)(?=[A-Z0-9])/, under: ["architecture/city/dementia", "architecture/city/mania", "rocks/dementia", "rocks/mania"] },
  { code: /^Ex(?=[A-Z])/, under: ["dungeons/ruinexteriors"] },
  // What lies in the folder landscape (logs, ferns, ivy) says the folder's name before its own.
  { code: /^Landscape(?=[A-Z])/, under: ["landscape"] },
  // The rocks of a region, by the region's folder.
  { code: /^JM(?=[A-Z])/, under: ["rocks/jeralmountains"] },
  { code: /^CH(?=[A-Z])/, under: ["rocks/colovianhighlands"] },
  // Furniture of the three classes of homes: the folders furniture/upperclass, middleclass and lowerclass.
  { code: /^UC(?=[A-Z])/, under: ["furniture/upperclass"] },
  { code: /^MC(?=[A-Z])/, under: ["furniture/middleclass"] },
  { code: /^LC(?=[A-Z])/, under: ["furniture/lowerclass"] },
  { code: /^Upper(Class)?(?=[A-Z])/, under: ["furniture/upperclass", "clutter/upperclass"] },
  { code: /^Middle(Class)?(?=[A-Za-z])/, under: ["furniture/middleclass", "clutter/middleclass", "furniture/barset"] },
  { code: /^Lower(Class)?(?=[A-Za-z])/, under: ["furniture/lowerclass", "clutter/lowerclass"] },
  // Ships' insides (the folder ships/interiorset), Cloud Ruler Temple, the sewers.
  { code: /^SI(?=[A-Z])/, under: ["architecture/ships/interiorset"] },
  { code: /^CRT(?=[A-Za-z])/, under: ["architecture/cloudrulertemple", "clutter/cloudrulertemple"] },
  { code: /^[Ss]ewer(?=[A-Z])/, under: ["dungeons/sewers"] },
];

// The Shivering Isles' pieces lead with "SE" wherever their folder is: in the Isles' own set the code goes, and in
// another set (a fort's switch a quest of the Isles uses) it stays at the end. Before a quest's number the code is
// that quest's (below).
const ISLES_CODE = /^SE(?=[A-Za-z])/;
const ISLES = "isles";

// Knights of the Nine: every piece that leads with "ND" is of that plugin (Knights.esp). Among the Knights' own
// folders the code goes, elsewhere it stays at the end.
const KNIGHTS_CODE = /^ND(?=[A-Z])/;
const KNIGHTS = ["architecture/nd", "clutter/nd", "armor/ndarmorstatic", "weapons/ndsacred"];

// A quest's own piece leads with the quest's id, as the catalog's list of quests has it ("MS12", "Dark18", "TG11c",
// "SE11b"), or with the id of the quests' line ("TG", "MQ", "DA"). A builder has no use for it: it goes to the end.
const QUEST_CODE = /^((?:MS|MQ|TG|MG|FG|FGC|FGD|Dark|SE|Se|ND|SQ|DLC|DL|ms)\d+(?:[a-z](?=[A-Z]))?)(?=[A-Za-z])/;
const QUEST_LINE = /^(MS|MQ|TG|MG|FG|SQ|DA|CG|PC|XP)(?=[A-Z])/;

// Words the editor writes in capitals inside an id ("RFPitBASECorner", "HangingCorpse01NOFIRECONTAINER").
const CAPITALS = [
  "AUTOCLOSE", "AUTOFIRE", "CONTAINER", "DUPLICATE", "DELETEME", "DISABLED", "PREOPEN", "SMASHER", "ACTIVATOR", "STRAIGHT",
  "DOONCE", "NOFIRE", "OPENED", "RAISED", "RANDOM", "SEALED", "TOPCAP", "UNIQUE", "KVATCH", "CLOSED", "FANCY", "PLANT", "RESET",
  "SPLIT", "BASE", "BACK", "DECO", "DOOR", "FAKE", "FAST", "GATE", "LOAD", "MESH", "ONCE", "OPEN", "ROOM", "SLOW", "TEMP", "TEST",
  "TRAP", "ANIM", "ADD", "CAP", "FAR", "FIX", "INT", "MID", "OFF", "TOP",
];
const CAPITAL_WORD = new RegExp(`(?<![A-Z])(${CAPITALS.join("|")})(?=(?:${CAPITALS.join("|")})|[A-Z][a-z]|[a-z0-9]|$)`, "g");

// A variant's letter stuck to the word after it: "RFxRuinsWallAendcap", "RFHubStairsLowerArails".
const STUCK_LETTER = /([a-z])([A-Z])(endcap|rails|stairs)\b/g;

// A word the editor shortened or misspelt, and what it is. Each is shown by the catalog's own data:
//   Rm          the fort ruins' "RFRm" pieces are all in the folder rooms
//   Col, Colm   "IDColBrokenCrown01" beside "IDColumnShort01", "RFRmColmThin01" beside "RFRmColumnFree01",
//               "MCeilingNoCol01" beside "MCeilingColumn01"
//   Trans       "CastleIntTransistion2way01" spells it out; the pieces join a narrow hall to a wide one
//   Med, Sm, Lrg, Lg, LG   the sizes of one run: "RuneStoneExtRockLrg01" and "RuneStoneExtRockSm01"
//   Int, Ext    the folders interior and exterior
//   Flr         72 of its 73 pieces carry the keyword "floor"
//   Cstm, Cust  "IDPitFlr3WayLCol01DCustom" in the same run
//   Mshrm       all 20 carry the keyword "mushroom"
//   Dung, DUN, Dun   the dungeons' chests, coffins and crates, in the folders under dungeons
//   Cas         all 13 are in a castle's folder
//   Walkw       "RFPitWalkway01L" in the same folder
//   Ungrd       the tunnels of the folder basementsections; no other word shortens to it
//   Trig        the folders triggers
//   Endcap      "ARNHallEndCap01" writes it as two words
// and the rest are a word with its vowels out or a slip of spelling, which read as one word only.
const WORDS = new Map(Object.entries({
  Rm: "Room", Col: "Column", Cols: "Columns", Colm: "Column", Colms: "Columns", Clms: "Columns",
  Crtyrd: "Courtyard", Trans: "Transition", Tran: "Transition", Div: "Divider", Trig: "Trigger", Endcap: "End Cap",
  Med: "Medium", Sm: "Small", SM: "Small", Lrg: "Large", Lg: "Large", LG: "Large",
  Int: "Interior", Ext: "Exterior", Cntr: "Center", Crnr: "Corner", Supt: "Support", Flr: "Floor",
  Cstm: "Custom", Cust: "Custom", Walkw: "Walkway", Mshrm: "Mushroom", Mtn: "Mountain", Xtra: "Extra",
  Dung: "Dungeon", DUN: "Dungeon", Dun: "Dungeon", Cas: "Castle", Ungrd: "Underground", Fght: "Fighters", Gld: "Guild",
  Pedistal: "Pedestal", Pedastal: "Pedestal", Ballcony: "Balcony", Transistion: "Transition", Strait: "Straight", Brasier: "Brazier",
  Braiser: "Brazier", Deadra: "Daedra", Alyied: "Ayleid", Vinyard: "Vineyard", Seige: "Siege", Dinning: "Dining",
  Celler: "Cellar", Gaint: "Giant", Dumby: "Dummy", Maddness: "Madness", Guilld: "Guild", Alter: "Altar", Smity: "Smithy",
  Smitty: "Smithy", Topcap: "Top Cap", Nofire: "No Fire", Doonce: "Do Once", Deleteme: "Delete Me",
  Autoclose: "Auto Close", Autofire: "Auto Fire",
  // A town's houses by the class of home: "AnvilUpperClass01" stands beside "AnvilUC02FirstFloor01", and the three
  // codes lead the furniture of the folders upperclass, middleclass and lowerclass.
  UC: "Upper Class", MC: "Middle Class", LC: "Lower Class",
}));

const spaced = (word) => ` ${word.charAt(0)}${word.slice(1).toLowerCase()} `;

// The capital that starts a word, where the editor wrote none ("sewerChannel", "Kvatchcorner").
const capitalise = (word) => (/^[a-z]/.test(word) ? word.charAt(0).toUpperCase() + word.slice(1) : word);

// "StoneWallBend01LR" reads "Stone Wall Bend 01 LR": a space where the case or the kind of character changes.
function split(text) {
  return text
    .replace(STUCK_LETTER, "$1 $2 $3")
    // Twice: the second of two such words in a row is found once the first stands apart.
    .replace(CAPITAL_WORD, spaced)
    .replace(CAPITAL_WORD, spaced)
    .replace(/([a-z])([A-Z])/g, "$1 $2")
    .replace(/([A-Z]+)([A-Z][a-z])/g, "$1 $2")
    .replace(/([A-Za-z])(\d)/g, "$1 $2")
    .replace(/(\d)([A-Za-z])/g, "$1 $2")
    // "2x" and "3way" are one thing said: a piece two doors wide, a crossing of three ways.
    .replace(/(\d) (x)\b/g, "$1$2")
    // "2nd" and "3rd" are one word.
    .replace(/(\d) (st|nd|rd|th)\b/g, "$1$2")
    .replace(/_/g, " ")
    .split(/\s+/)
    .filter(Boolean);
}

// The name of the piece a key names, in a folder of the game's models and a set of the catalogue (packs.mjs).
export function pieceName(key, category, pack = "") {
  let rest = SLIPS.reduce((text, [slip, meant]) => text.replace(slip, meant), key);
  const lead = [];
  const tail = [];

  // A quest's id first, whatever set the piece is of: "MS27ARTrapEvilStone02" is the Ayleid trap of the quest MS27.
  // Not where the whole key leads with a code of its own folder ("SEDMshrm" among Dementia's plants).
  const whole = CODES.some((each) => each.code.test(rest) && startsWithAny(category, each.under));
  const quest = whole ? null : rest.match(QUEST_CODE);
  if (whole) {
    // The code is taken below.
  } else if (quest) {
    tail.push(quest[1]);
    rest = rest.slice(quest[1].length);
  } else if (KNIGHTS_CODE.test(rest)) {
    if (!startsWithAny(category, KNIGHTS)) tail.push("ND");
    rest = rest.slice(2);
  } else if (ISLES_CODE.test(rest)) {
    if (pack !== ISLES) tail.push("SE");
    rest = rest.slice(2);
  } else {
    const line = rest.match(QUEST_LINE);
    if (line) {
      tail.push(line[1]);
      rest = rest.slice(line[1].length);
    }
  }

  for (const each of HALLS) {
    if (startsWithAny(category, each.under)) rest = rest.replace(each.find, each.put);
  }

  let hall = false;
  const rule = CODES.find((each) => each.code.test(rest) && startsWithAny(category, each.under));
  const away = rule ? null : CODES.find((each) => each.elsewhere && each.code.test(rest));
  if (rule) {
    rest = rest.replace(rule.code, "");
    if (rule.lead) lead.push(rule.lead);
    if (rule.tail) tail.unshift(rule.tail);
    hall = Boolean(rule.hall);
  } else if (away) {
    rest = rest.replace(away.code, "");
    tail.push(away.elsewhere);
  } else {
    const folders = category.toLowerCase();
    for (const town of TOWNS) {
      if (!folders.includes(town.name.toLowerCase())) continue;
      const named = town.codes.find((code) => rest.startsWith(code) && /^[A-Z0-9]/.test(rest.slice(code.length)))
        ?? (rest.toLowerCase().startsWith(town.name.toLowerCase()) && rest.length > town.name.length ? rest.slice(0, town.name.length) : null);
      if (!named) continue;
      rest = rest.slice(named.length);
      break;
    }

    // A town's code on a piece of another folder (eight walls of "AN" in Skingrad's castle) stays, at the end.
    const stray = rest === key ? TOWNS.flatMap((town) => town.codes).find((code) => rest.startsWith(code) && /^[A-Z0-9]/.test(rest.slice(code.length))) : null;
    if (stray && !TOWNS.some((town) => town.codes.includes(stray) && folders.includes(town.name.toLowerCase()))) {
      rest = rest.slice(stray.length);
      tail.push(stray);
    }
  }

  // The region inside a rock's id, where the folder is the region's: "RockGreatForest560" in rocks/greatforest.
  const region = REGIONS.find((each) => startsWithAny(category, each.under));
  if (region) rest = rest.replace(region.word, "");

  let words = split(rest).map(capitalise).map((word) => (WORDS.has(word) ? WORDS.get(word) : word));
  // A narrow or a wide piece of the halls says so, unless its own words already do.
  if (hall && !words.includes("Hall")) lead.push("Hall");
  words = [...lead, ...words];
  // Nothing but a number is left of a key that was a code and a number: the code stays.
  if (words.length === 0 || words.every((word) => /^\d/.test(word))) return split(key).map(capitalise).join(" ");

  const name = words.join(" ");
  return tail.length > 0 ? `${name} (${tail.join(", ")})` : name;
}

// The regions whose rocks carry the region's name in the middle of their id.
const REGIONS = [
  { under: ["rocks/greatforest"], word: /Great[Ff]orest/ },
  { under: ["rocks/westweald"], word: /WestWeald/ },
  { under: ["rocks/goldcoast"], word: /GoldCoast/ },
  { under: ["rocks/dementia"], word: /Dementia/ },
  { under: ["rocks/mania"], word: /Mania(?=Waterfall)/ },
  { under: ["rocks/ordered"], word: /Ordered/ },
  { under: ["rocks/oblivionplane"], word: /^Oblivion/ },
];

// The narrow and the wide halls of the Isles' ruins say so after the word "Hall": their folders are hallsnarrow and
// hallswide.
const HALLS = [
  { under: ["dungeons/ruininteriors"], find: /^RuinsHallNx(?=[A-Z0-9])/, put: `Ruins${NARROW}Hall` },
  { under: ["dungeons/ruininteriors"], find: /^RuinsHallW(?=[A-Z0-9])/, put: `Ruins${WIDE}Hall` },
];

// The pieces of one set and one part that came out under one name, told apart: each says, in brackets, what of its
// key the others do not have and its name lost ("Pit Floor 2 Way Column 01 A" twice, of "IDPitFloor..." and
// "IDPitFlr...": the second says "(Flr)"). The catalogue's own pieces, whose key holds a dot, keep the names they
// were given, but for an effect named like a piece of the game's, which says that it is one.
// pieces: each with its key k, its name m, its set p and its part o. The names are changed in place.
// setOf: the set a piece is told apart in, its own unless the caller says another.
export function tellApart(pieces, setOf = (piece) => piece.p) {
  const groups = new Map();
  for (const piece of pieces) {
    const id = `${setOf(piece)}\n${piece.o ?? ""}\n${piece.m.toLowerCase()}`;
    groups.set(id, [...(groups.get(id) ?? []), piece]);
  }

  for (const group of groups.values()) {
    const forms = group.filter((piece) => !piece.k.includes("."));
    if (group.length < 2 || forms.length === 0) continue;
    const tokens = forms.map((piece) => split(piece.k));
    const shared = tokens.reduce((common, each) => common.filter((token) => each.includes(token)));
    forms.forEach((piece, index) => {
      const said = new Set(piece.m.toLowerCase().split(/[^a-z0-9]+/));
      const own = tokens[index].filter((token) => !shared.includes(token) && !said.has(token.toLowerCase()));
      if (own.length > 0) piece.m = piece.m.endsWith(")") ? `${piece.m.slice(0, -1)}, ${own.join(" ")})` : `${piece.m} (${own.join(" ")})`;
    });
    for (const piece of group) {
      if (piece.k.startsWith("fx.")) piece.m = `${piece.m} (effect)`;
    }
  }
}
