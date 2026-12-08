// The style packs of the catalogue page: each takes the pieces whose category (the folder of the game's 2006 model)
// starts with one of its prefixes. The longest prefix wins, so "architecture/ships" goes to Ships and not to a pack that
// lists "architecture". A piece no pack lists goes to Other.
export const PACKS = [
  { id: "fort", name: "Fort ruins", prefixes: ["dungeons/fortruins"] },
  { id: "ayleid", name: "Ayleid ruins", prefixes: ["dungeons/ayleidruins"] },
  {
    id: "castle",
    name: "Castles",
    prefixes: ["architecture/castle", "architecture/castleinterior", "architecture/palace", "architecture/stonewall", "battlehorncastle"],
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
      "architecture/leyawiin", "architecture/skingrad", "architecture/kvatch", "architecture/city", "architecture/lowerclass",
      "architecture/farmhouse", "architecture/farmfence", "architecture/settlements", "architecture/tents", "architecture/priory",
      "architecture/magestower", "architecture/docks", "architecture/bridges", "architecture/dunbarrow", "architecture/quests",
    ],
  },
  // The parts of the game's town houses (kits.mjs): no folder of forms leads here, build.mjs puts them in.
  { id: "kits", name: "House kits", prefixes: [] },
  {
    id: "sacred",
    name: "Temples and graves",
    prefixes: [
      "architecture/cathedral", "architecture/cemetery", "architecture/wayshrine", "architecture/cloudrulertemple",
      "architecture/daedricstatues", "architecture/godstatues", "architecture/statue", "architecture/nd", "architecture/doorstones",
      "architecture/orrery", "obelisk",
    ],
  },
  { id: "caves", name: "Caves and mines", prefixes: ["dungeons/caves", "dungeons/misc", "vilelair"] },
  { id: "prison", name: "Prison and sewers", prefixes: ["dungeons/chargen", "dungeons/sewers"] },
  { id: "oblivion", name: "Planes of Oblivion", prefixes: ["oblivion"] },
  {
    id: "isles",
    name: "Shivering Isles",
    prefixes: [
      "dungeons/root", "dungeons/ruinexteriors", "dungeons/ruininteriors", "architecture/sestatues", "architecture/sestonewall",
      "clutter/secemetary", "clutter/sefurniture", "clutter/sepaintings", "clutter/madnessrocks", "clutter/grummite clutter",
      "clutter/orderedchest", "plants/dementia", "plants/mania", "plants/fringe", "trees/dementia", "trees/mania", "trees/ordered",
      "rocks/dementia", "rocks/mania", "rocks/ordered", "rocks/seisland",
    ],
  },
  { id: "ships", name: "Ships", prefixes: ["architecture/ships"] },
  { id: "furniture", name: "Furniture", prefixes: ["furniture"] },
  // Every light form and the catalogue's own fires go here whatever their folder (build.mjs), and so does what the
  // game keeps in its folders of lights and fires.
  { id: "lights", name: "Lights and fire", prefixes: ["lights", "fire"] },
  // The game's effects that keep playing (effects.mjs): no folder of forms leads here, build.mjs puts them in.
  { id: "effects", name: "Effects", prefixes: [] },
  { id: "decoration", name: "Decoration", prefixes: ["clutter", "weapons", "armor"] },
  { id: "nature", name: "Nature", prefixes: ["rocks", "trees", "plants", "landscape"] },
];

export const OTHER_PACK = { id: "other", name: "Other" };

// The pack a category path belongs to, by the longest prefix that matches whole folders.
export function findPack(category) {
  let best = null;
  let bestLength = -1;
  for (const pack of PACKS) {
    for (const prefix of pack.prefixes) {
      const matches = category === prefix || category.startsWith(`${prefix}/`);
      if (matches && prefix.length > bestLength) {
        best = pack;
        bestLength = prefix.length;
      }
    }
  }

  return (best ?? OTHER_PACK).id;
}
