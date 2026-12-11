// The sets of the catalogue page's left column. A set says where a piece is from: a kind of ruin, a city, a class of
// home, a realm. What a piece is (a wall, a chair, a light) is its kind (kinds.mjs), and no set is named after one.
// Each set takes the pieces whose category (the folder of the game's 2006 model) starts with one of its prefixes. The
// longest prefix wins, so "architecture/ships" goes to Ships and not to a set that lists "architecture". A piece no
// set lists goes to General.
//
// A set may have parts, each a place inside it with folders of its own: Anvil among the towns, the Great Forest in
// the wilderness. A piece of a part says the part on its tile's second line, where a piece of none says its set.
export const PACKS = [
  {
    id: "fort",
    name: "Fort ruins",
    prefixes: ["dungeons/fortruins"],
    parts: [{ name: "Sancre Tor", prefixes: ["dungeons/fortruins/dungeon/sancretor"] }],
  },
  {
    id: "ayleid",
    name: "Ayleid ruins",
    prefixes: ["dungeons/ayleidruins"],
    parts: [{ name: "Camoran's Paradise", prefixes: ["dungeons/ayleidruins/exterior/cameronsparadise", "dungeons/ayleidruins/interior/cameronsparadise"] }],
  },
  {
    id: "castle",
    name: "Castles",
    prefixes: ["architecture/castle", "architecture/castleinterior", "architecture/stonewall", "battlehorncastle", "clutter/castleinterior"],
    parts: [
      { name: "Anvil", prefixes: ["architecture/castle/anvil", "clutter/castleinterior/anvilcastleinterior"] },
      { name: "Bravil", prefixes: ["architecture/castle/bravil", "architecture/stonewall/bravil", "clutter/castleinterior/bravilcastleinterior"] },
      { name: "Bruma", prefixes: ["architecture/castle/bruma", "clutter/castleinterior/brumacastleinterior"] },
      { name: "Cheydinhal", prefixes: ["architecture/castle/cheydinhal", "clutter/castleinterior/cheydinhalcastleinterior"] },
      { name: "Kvatch", prefixes: ["architecture/castle/kvatch", "architecture/stonewall/kvatchwall", "clutter/castleinterior/kvatchcastleinterior"] },
      { name: "Leyawiin", prefixes: ["architecture/castle/leyawiin", "clutter/castleinterior/leyawiincastleinterior"] },
      { name: "Skingrad", prefixes: ["architecture/castle/skingrad", "clutter/castleinterior/skingradcastleinterior"] },
      { name: "Battlehorn Castle", prefixes: ["battlehorncastle"] },
    ],
  },
  {
    id: "imperial",
    name: "Imperial City",
    prefixes: ["architecture/imperialcity", "architecture/sidewalk", "architecture/basementsections", "architecture/arena"],
  },
  {
    id: "towns",
    name: "Towns and farms",
    prefixes: [
      "architecture/anvil", "architecture/bravil", "architecture/bruma", "architecture/cheydinhal", "architecture/chorrol",
      "architecture/leyawiin", "architecture/skingrad", "architecture/kvatch", "architecture/lowerclass",
      "architecture/farmhouse", "architecture/farmfence", "architecture/tents", "architecture/priory",
      "architecture/magestower", "architecture/docks", "architecture/dunbarrow", "architecture/sidewalk/kvatch",
      "clutter/farm", "clutter/vinyard", "clutter/kvatch", "clutter/signs", "furniture/kvatch",
    ],
    parts: [
      { name: "Anvil", prefixes: ["architecture/anvil", "architecture/docks/anvil"] },
      { name: "Bravil", prefixes: ["architecture/bravil"] },
      { name: "Bruma", prefixes: ["architecture/bruma"] },
      { name: "Cheydinhal", prefixes: ["architecture/cheydinhal"] },
      { name: "Chorrol", prefixes: ["architecture/chorrol"] },
      { name: "Kvatch", prefixes: ["architecture/kvatch", "architecture/sidewalk/kvatch", "clutter/kvatch", "furniture/kvatch"] },
      { name: "Leyawiin", prefixes: ["architecture/leyawiin"] },
      { name: "Skingrad", prefixes: ["architecture/skingrad"] },
      { name: "Farms", prefixes: ["architecture/farmhouse", "architecture/farmfence", "clutter/farm", "clutter/vinyard"] },
      { name: "Frostcrag Spire", prefixes: ["architecture/magestower"] },
      { name: "Weynon Priory", prefixes: ["architecture/priory"] },
      { name: "Dunbarrow Cove", prefixes: ["architecture/dunbarrow"] },
    ],
  },
  // The parts of the game's town houses (kits.mjs): no folder of forms leads here, build.mjs puts them in. A kit is
  // no part of this set: the page tells the kits apart by a part's own folder, as it did.
  { id: "kits", name: "House kits", prefixes: [] },
  // What stands inside a home, by the three classes the game furnishes its houses in.
  { id: "upper", name: "Upper-class homes", prefixes: ["furniture/upperclass", "clutter/upperclass"] },
  { id: "middle", name: "Middle-class homes", prefixes: ["furniture/middleclass", "clutter/middleclass", "furniture/barset"] },
  { id: "lower", name: "Lower-class homes", prefixes: ["furniture/lowerclass", "clutter/lowerclass"] },
  {
    id: "sacred",
    name: "Temples and graves",
    prefixes: [
      "architecture/cathedral", "architecture/cemetery", "architecture/wayshrine", "architecture/cloudrulertemple",
      "architecture/daedricstatues", "architecture/godstatues", "architecture/statue", "architecture/nd", "architecture/doorstones",
      "architecture/orrery", "obelisk", "clutter/cloudrulertemple", "clutter/nd", "armor/ndarmorstatic", "weapons/ndsacred",
    ],
    parts: [
      { name: "Cloud Ruler Temple", prefixes: ["architecture/cloudrulertemple", "clutter/cloudrulertemple"] },
      { name: "Knights of the Nine", prefixes: ["architecture/nd", "clutter/nd", "armor/ndarmorstatic", "weapons/ndsacred"] },
    ],
  },
  {
    id: "caves",
    name: "Caves and mines",
    prefixes: ["dungeons/caves", "dungeons/misc", "vilelair"],
    parts: [{ name: "Mines", prefixes: ["dungeons/caves/mines"] }],
  },
  {
    id: "prison",
    name: "Prison and sewers",
    prefixes: ["dungeons/chargen", "dungeons/sewers"],
    parts: [{ name: "Sewers", prefixes: ["dungeons/sewers"] }],
  },
  { id: "oblivion", name: "Planes of Oblivion", prefixes: ["oblivion", "rocks/oblivionplane"] },
  {
    id: "isles",
    name: "Shivering Isles",
    // The palace, the city, its bridges, the settlements and the quests' own pieces are the Isles': every piece of
    // those folders is named after Mania, Dementia, the Gates of Madness or a quest of the Isles ("SE07").
    prefixes: [
      "dungeons/root", "dungeons/ruinexteriors", "dungeons/ruininteriors", "architecture/sestatues", "architecture/sestonewall",
      "architecture/palace", "architecture/city", "architecture/bridges", "architecture/settlements", "architecture/quests",
      "clutter/secemetary", "clutter/sefurniture", "clutter/sepaintings", "clutter/madnessrocks", "clutter/grummite clutter",
      "clutter/orderedchest", "plants/dementia", "plants/mania", "plants/fringe", "trees/dementia", "trees/mania", "trees/ordered",
      "rocks/dementia", "rocks/mania", "rocks/ordered", "rocks/seisland",
    ],
    parts: [
      { name: "Mania", prefixes: ["architecture/city/mania", "plants/mania", "trees/mania", "rocks/mania"] },
      { name: "Dementia", prefixes: ["architecture/city/dementia", "plants/dementia", "trees/dementia", "rocks/dementia"] },
    ],
  },
  { id: "ships", name: "Ships", prefixes: ["architecture/ships"] },
  {
    id: "wild",
    name: "Wilderness",
    prefixes: ["rocks", "trees", "plants", "landscape"],
    parts: [
      { name: "Great Forest", prefixes: ["rocks/greatforest"] },
      { name: "Colovian Highlands", prefixes: ["rocks/colovianhighlands"] },
      { name: "Jerall Mountains", prefixes: ["rocks/jeralmountains"] },
      { name: "West Weald", prefixes: ["rocks/westweald"] },
      { name: "Gold Coast", prefixes: ["rocks/goldcoast"] },
      { name: "Camoran's Paradise", prefixes: ["rocks/camoranparadise"] },
    ],
  },
];

// What is of no one place: a candle, a sack, a guild's banner, the catalogue's own fires. The effects are of no set at
// all: they have a place of their own (EFFECTS_PACK in effects.mjs).
export const GENERAL_PACK = { id: "general", name: "General" };

// The sets a piece of the Shivering Isles is taken out of, for the Isles: they say a class of home or nothing, where
// the piece's own key says the realm ("SEChair01F", "SE39CupboardFoodLower").
const LESS_THAN_A_REALM = new Set(["upper", "middle", "lower", GENERAL_PACK.id]);
const ISLES = "isles";
const ISLES_KEY = /^(SE(?=[A-Za-z0-9])|Se(?=\d))/;

const matches = (category, prefix) => category === prefix || category.startsWith(`${prefix}/`);

function longest(entries, category) {
  let best = null;
  let bestLength = -1;
  for (const entry of entries) {
    for (const prefix of entry.prefixes) {
      if (matches(category, prefix) && prefix.length > bestLength) {
        best = entry;
        bestLength = prefix.length;
      }
    }
  }

  return best;
}

// The set a piece belongs to, by the longest prefix of its category that matches whole folders, and for a piece of
// the Shivering Isles in a folder of no place, by its key.
export function findPack(category, key = "") {
  const pack = (longest(PACKS, category) ?? GENERAL_PACK).id;
  return LESS_THAN_A_REALM.has(pack) && ISLES_KEY.test(key) ? ISLES : pack;
}

// The part of its set a piece is of, "" for none.
export function findPart(category, key = "") {
  const pack = PACKS.find((each) => each.id === findPack(category, key));
  return longest(pack?.parts ?? [], category)?.name ?? "";
}
