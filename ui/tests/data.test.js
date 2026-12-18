// @vitest-environment node
import { readFileSync } from "node:fs";
import { transformWithEsbuild } from "vite";
import { describe, expect, it } from "vitest";
import * as access from "../src/access.js";
import * as backups from "../src/backups.js";
import * as groups from "../src/groups.js";
import * as guides from "../src/guides.js";
import { aimedName, differsLine, handChips, handKind, pieceDiffers } from "../src/hand.js";
import { USUAL_PACE, loadPace, paceHint, savePace } from "../src/flight.js";
import { keyCard, keyCardMode } from "../src/keys.js";
import { SLOTS, STARTER_BAR, findSlotFor, loadBar, saveBar, withSlot } from "../src/bar.js";
import { GRID_SIZES, TILE_CENTIMETRES, stepMetres } from "../src/buildGrid.js";
import { columnsThatFit, rowsInView } from "../src/grid.js";
import { GROUNDS } from "../src/grounds.js";
import { clockOf, HOURS } from "../src/hours.js";
import * as locations from "../src/locations.js";
import * as photo from "../src/photo.js";
import { LOOKS } from "../src/dev/pretend.js";
import { EFFECTS, EFFECT_KINDS, KINDS, MOST_FAVOURITES, SIZES, SORTS, countChips, formatSize, isEffect, nameWithPart, prepare, readableName, search, sizeOf } from "../src/pieces.js";
import { EFFECTS_PACK, EFFECT_KINDS as TOOL_EFFECT_KINDS, effectKind } from "../../tools/catalogue/effects.mjs";
import { KINDS as TOOL_KINDS, findKind } from "../../tools/catalogue/kinds.mjs";
import { pieceName, tellApart } from "../../tools/catalogue/names.mjs";
import { GENERAL_PACK, PACKS, findPack, findPart } from "../../tools/catalogue/packs.mjs";
import { TEXTS } from "../src/texts.js";
import * as visits from "../src/visits.js";

const catalogue = JSON.parse(readFileSync(new URL("../src/data/catalogue.json", import.meta.url), "utf8"));
const tsv = readFileSync(new URL("../../src/CyrodiilCreative.Common/Pieces/pieces.tsv", import.meta.url), "utf8");
const refusals = readFileSync(new URL("../../src/CyrodiilCreative.Common/Building/BuildRefusal.cs", import.meta.url), "utf8");
const notices = readFileSync(new URL("../../src/CyrodiilCreative.Client/Building/BuildNotice.cs", import.meta.url), "utf8");
const weathers = readFileSync(new URL("../../src/CyrodiilCreative.Server/Islands/IslandWeathers.cs", import.meta.url), "utf8");
const grounds = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/IslandGrounds.cs", import.meta.url), "utf8");
const hours = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/IslandHours.cs", import.meta.url), "utf8");
const locationsTsv = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/locations.tsv", import.meta.url), "utf8");
const pieceLists = readFileSync(new URL("../../src/CyrodiilCreative.Common/Pieces/PieceLists.cs", import.meta.url), "utf8");
const backupWire = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/BackupWire.cs", import.meta.url), "utf8");
const groupWire = readFileSync(new URL("../../src/CyrodiilCreative.Common/Pieces/GroupWire.cs", import.meta.url), "utf8");
const pieceWire = readFileSync(new URL("../../src/CyrodiilCreative.Common/Pieces/PieceWire.cs", import.meta.url), "utf8");
const accessWire = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/AccessWire.cs", import.meta.url), "utf8");
const visitWire = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/VisitWire.cs", import.meta.url), "utf8");
const buildKeys = readFileSync(new URL("../../src/CyrodiilCreative.Client/Building/BuildKeys.cs", import.meta.url), "utf8");
const overviewPage = readFileSync(new URL("../src/Overview.vue", import.meta.url), "utf8");
const buildGrid = readFileSync(new URL("../../src/CyrodiilCreative.Common/Building/BuildGrid.cs", import.meta.url), "utf8");
const worldRefs = readFileSync(new URL("../../src/CyrodiilCreative.Common/Building/WorldRefs.cs", import.meta.url), "utf8");
const guideNames = readFileSync(new URL("../../src/CyrodiilCreative.Common/Players/Guides.cs", import.meta.url), "utf8");
const photoLooks = readFileSync(new URL("../../src/CyrodiilCreative.Common/Players/PhotoLooks.cs", import.meta.url), "utf8");
const photoShot = readFileSync(new URL("../../src/CyrodiilCreative.Common/Players/PhotoShot.cs", import.meta.url), "utf8");

function fakeStorage(initial = {}) {
  const kept = new Map(Object.entries(initial));
  return { getItem: (key) => kept.get(key) ?? null, setItem: (key, value) => kept.set(key, value) };
}

describe("the page's words", () => {
  // A key written twice in one object is the last one's alone: a word the page shows would become an object.
  // The bundler's parser warns of it.
  it("name each thing once in each object of texts.js", async () => {
    const source = readFileSync(new URL("../src/texts.js", import.meta.url), "utf8");

    const { warnings } = await transformWithEsbuild(source, "texts.js");

    expect(warnings.map((warning) => warning.text)).toEqual([]);
  });

  it("give the HUD's labels as words", () => {
    for (const label of ["flying", "arriving", "visiting", "coBuilding", "island", "emptyHand", "moving"]) expect(typeof TEXTS[label]).toBe("string");
  });

  // A rem is 11.4 px at 1366x768, a laptop's screen: a word under 0.875rem reads under 10 px there.
  it("stand no smaller than 0.875rem", () => {
    const style = readFileSync(new URL("../src/style.css", import.meta.url), "utf8");
    const sizes = [...style.matchAll(/font-size: *([0-9.]+)rem/g)].map((match) => Number(match[1]));

    expect(sizes.length).toBeGreaterThan(50);
    expect(sizes.filter((size) => size < 0.875)).toEqual([]);
  });
});

describe("the catalogue's two files", () => {
  it("name the same pieces", () => {
    const keys = tsv.split("\n").filter(Boolean).map((line) => line.split("\t")[0]);

    expect(catalogue.pieces.map((piece) => piece.k).sort()).toEqual([...keys].sort());
  });

  it("show the packs one after another in the page's file, and the effects after them", () => {
    const order = [...catalogue.packs.map((pack) => pack.id), catalogue.effects.id];
    const seen = catalogue.pieces.map((piece) => order.indexOf(piece.p));

    expect(seen).toEqual([...seen].sort((one, other) => one - other));
  });

  it("give every piece a pack that exists or the effects' own place, and each of those its count", () => {
    const places = [...catalogue.packs, catalogue.effects];
    const ids = new Set(places.map((pack) => pack.id));

    expect(catalogue.pieces.every((piece) => ids.has(piece.p))).toBe(true);
    for (const pack of places)
      expect(catalogue.pieces.filter((piece) => piece.p === pack.id)).toHaveLength(pack.count);
  });

  it("hold the game's effects in a place of their own, each with a picture and a film from the catalog's site", () => {
    const effects = catalogue.pieces.filter((piece) => piece.r === "FX");
    expect(effects.length).toBeGreaterThan(100);
    expect(catalogue.effects).toEqual({ ...EFFECTS_PACK, count: effects.length });
    expect(catalogue.effects.id).toBe(EFFECTS);
    // No set is the effects' place, and no effect is of a set.
    expect(catalogue.packs.some((pack) => pack.id === EFFECTS)).toBe(false);
    expect(catalogue.pieces.filter(isEffect)).toEqual(effects);
    for (const piece of effects) {
      expect(piece.k.startsWith("fx.")).toBe(true);
      expect(EFFECT_KINDS).toContain(piece.g);
      expect(SIZES.map((size) => size.id)).toContain(piece.z);
      for (const [path, kind] of [[piece.t, "webp"], [piece.v, "webm"]]) {
        expect(path).toMatch(new RegExp(`^/media/effects/.+\\.${kind}$`));
        expect(new URL(path, catalogue.thumbBase).href.startsWith("https://catalog.obmp.readym.io/media/effects/")).toBe(true);
      }
    }
    // Kind after kind as the chips stand, and in a kind by name.
    const order = effects.map((piece) => [EFFECT_KINDS.indexOf(piece.g), piece.m]);
    expect(order).toEqual([...order].sort((one, other) => one[0] - other[0] || one[1].localeCompare(other[1], "en", { numeric: true })));
    const lines = tsv.split("\n").filter((line) => line.startsWith("fx."));
    expect(lines.length).toBe(effects.length);
    for (const line of lines) expect(line.split("\t").slice(2)).toEqual(["walk", "effect"]);
  });

  it("hold every piece of the starter bar", () => {
    const keys = new Set(catalogue.pieces.map((piece) => piece.k));

    expect(STARTER_BAR).toHaveLength(SLOTS);
    expect(STARTER_BAR.filter((key) => !keys.has(key))).toEqual([]);
  });
});

// The left column says where a piece is from and the chips what it is: two questions, each asked once.
describe("the catalogue's sets and kinds", () => {
  const prepared = prepare(catalogue.pieces, catalogue.packs);
  const count = (pack, kind) => search(prepared, pack, "", { kind }).length;

  it("give every piece a kind the page has a chip for, and every chip its pieces", () => {
    expect(KINDS).toEqual(TOOL_KINDS);
    expect(Object.keys(TEXTS.kinds)).toEqual(KINDS);
    expect(prepared.every((piece) => isEffect(piece) || KINDS.includes(piece.kind))).toBe(true);
    for (const kind of KINDS) expect(count("", kind)).toBeGreaterThan(100);
    // The commonest kind goes unsaid in the file.
    expect(catalogue.pieces.some((piece) => piece.g === "structures")).toBe(false);
  });

  // The effects are no kind of piece: they have kinds of their own, by what they show, and sizes said in words.
  it("give every effect a kind its own place has a chip for, and every such chip its effects", () => {
    expect(EFFECT_KINDS).toEqual(TOOL_EFFECT_KINDS);
    expect(Object.keys(TEXTS.effectKinds)).toEqual(EFFECT_KINDS);
    expect(Object.keys(TEXTS.effectSizes)).toEqual(SIZES.map((size) => size.id));
    expect(EFFECT_KINDS.filter((kind) => KINDS.includes(kind))).toEqual([]);
    expect(prepared.filter(isEffect).every((piece) => EFFECT_KINDS.includes(piece.kind))).toBe(true);
    for (const kind of EFFECT_KINDS) expect(count(EFFECTS, kind)).toBeGreaterThan(3);
    expect(EFFECT_KINDS.reduce((sum, kind) => sum + count(EFFECTS, kind), 0)).toBe(catalogue.effects.count);
    // The word of their place is on no chip, theirs or the pieces'.
    const chips = [...Object.values(TEXTS.kinds), ...Object.values(TEXTS.effectKinds)].map((word) => word.toLowerCase());
    expect(chips).not.toContain(catalogue.effects.name.toLowerCase());
  });

  it("tell an effect's kind by the first of the catalog's words for it that is a kind, and a glow of magic where none is", () => {
    expect(effectKind("static-fireflies-01", ["insects"])).toBe("wildlife");
    expect(effectKind("static-campfire-smoke-01", ["smoke", "fire"])).toBe("smoke");
    // Frost and shadow say a colour: a frost mist is a mist, black smoke is smoke.
    expect(effectKind("frostatronach-body", ["frost", "smoke", "snow"])).toBe("smoke");
    expect(effectKind("shadowmere", ["shadow", "smoke"])).toBe("smoke");
    expect(effectKind("spell-frostshield-projectile", ["frost"])).toBe("magic");
    expect(effectKind("an-effect-of-no-words", undefined)).toBe("magic");
    // The catalog calls a school of fish "other".
    expect(effectKind("static-smallfishes-01", ["other"])).toBe("wildlife");
    const kindOf = (key) => prepared.find((piece) => piece.k === key).kind;
    expect(["fx.static-fireflies-01", "fx.static-waterfall-01", "fx.static-mistfog-01", "fx.static-fireplace1", "fx.static-fallingdust-01"].map(kindOf)).toEqual(["wildlife", "water", "smoke", "fire", "dust"]);
  });

  it("find the effects by what a builder would call them", () => {
    const found = (words) => search(prepared, "", words);

    for (const words of ["vfx", "effects", "particles"]) expect(found(words).filter(isEffect)).toHaveLength(catalogue.effects.count);
    expect(found("vfx").every(isEffect)).toBe(true);
    // The word of the search box's hint finds some.
    expect(TEXTS.searchPlaceholder).toContain("fog");
    expect(found("fog").filter(isEffect).length).toBeGreaterThan(10);
    expect(found("fireflies").filter(isEffect).length).toBeGreaterThan(2);
  });

  it("name no set after a kind, and no kind after a set", () => {
    const words = (text) => text.toLowerCase().split(/[^a-z]+/).filter((word) => word.length > 3);
    const ofSets = new Set(catalogue.packs.flatMap((pack) => words(pack.name)));

    expect(Object.values(TEXTS.kinds).flatMap(words).filter((word) => ofSets.has(word))).toEqual([]);
    expect(Object.values(TEXTS.effectKinds).flatMap(words).filter((word) => ofSets.has(word))).toEqual([]);
    expect(catalogue.packs.map((pack) => pack.id)).toEqual([...PACKS, GENERAL_PACK].map((pack) => pack.id));
    for (const gone of ["furniture", "lights", "effects", "decoration", "nature", "other"]) expect(catalogue.packs.some((pack) => pack.id === gone)).toBe(false);
  });

  it("find a chair as furniture whatever its record, a lantern as a light, a rock as a rock", () => {
    const kindOf = (key) => prepared.find((piece) => piece.k === key).kind;

    // A static, a furniture record and a container: all furniture.
    expect(["UpperChair01", "UCChair01F", "LowerClassTable04", "CupboardClutterLower", "prisonCellTable01"].map(kindOf)).toEqual(Array(5).fill("furniture"));
    expect(["Lantern01", "CandleFat01", "RFHallWTorchHolder01", "fire.campfire", "MineLamp500"].map(kindOf)).toEqual(Array(5).fill("lights"));
    expect(["RockGreatForest560", "JMRock01", "RFxStoneMedA", "ARRubblePile01"].map(kindOf)).toEqual(Array(4).fill("rocks"));
    expect(["TreeBlackLocust", "Fern01", "ShrubBoxwood", "CaveRoot01"].map(kindOf)).toEqual(Array(4).fill("plants"));
    expect(["ChestClutterLower01", "BarrelClutterMiddle01", "SackFood"].map(kindOf)).toEqual(Array(3).fill("containers"));
    expect(["RFTrapDarts01", "RFSwitchLever01", "ARTrigPressurePlate01"].map(kindOf)).toEqual(Array(3).fill("traps"));
    expect(["UpperTapestry07", "SignFightersGuild", "DaedricStatueAzura01"].map(kindOf)).toEqual(Array(3).fill("decoration"));
    expect(["RF1xCrtyrdWall", "RootHall01", "CRmWall03B", "kit.brumahouselower01_wall_a"].map(kindOf)).toEqual(Array(4).fill("structures"));
    expect(kindOf("NDRF1xDoorLeft")).toBe("doors");
    expect(kindOf("fx.obliviongate")).toBe("portals");
  });

  it("show every chair under Everything and a kind, and a set's own under the set", () => {
    // One place to look for furniture: the homes hold most of it, and a castle's throne is found there too.
    expect(count("", "furniture")).toBe(["upper", "middle", "lower", "castle", "isles", "towns", "caves", "general", "ayleid", "imperial", "sacred", "ships", "prison", "oblivion", "fort", "wild", "kits"].reduce((sum, pack) => sum + count(pack, "furniture"), 0));
    expect(count("upper", "furniture")).toBeGreaterThan(100);
    expect(count("castle", "doors")).toBeGreaterThan(40);
    expect(count("kits", "structures")).toBe(catalogue.packs.find((pack) => pack.id === "kits").count);
    expect(count("wild", "structures")).toBe(0);
  });

  it("file a piece under where it is from: a class of home, a region, the Isles by their code", () => {
    const where = (key) => {
      const piece = prepared.find((each) => each.k === key);
      return [piece.p, piece.o ?? ""];
    };

    expect(where("UpperChair01")).toEqual(["upper", ""]);
    expect(where("MiddleBarSet01")).toEqual(["middle", ""]);
    expect(where("LowerClassBed01")).toEqual(["lower", ""]);
    expect(where("JMRock01")).toEqual(["wild", "Jerall Mountains"]);
    expect(where("RockGreatForest560")).toEqual(["wild", "Great Forest"]);
    expect(where("OblivionRockWall01")).toEqual(["oblivion", ""]);
    expect(where("SEChair01F")).toEqual(["isles", ""]);
    expect(where("PalaceMania01")).toEqual(["isles", ""]);
    expect(where("ANCastleCourtArc01")).toEqual(["castle", "Anvil"]);
    expect(where("AnvilMagesGuild01")).toEqual(["towns", "Anvil"]);
    expect(where("STCryptCoffin01")).toEqual(["fort", "Sancre Tor"]);
    expect(where("sewerTunnel05")).toEqual(["prison", "Sewers"]);
    expect(where("CandleFat01")).toEqual(["general", ""]);
    expect(where("fire.campfire")).toEqual(["general", ""]);
    // A kit is told by its folder, as before: it is no part of the set.
    expect(where("kit.brumahouselower01_wall_a")).toEqual(["kits", ""]);
    expect(findPack("clutter/lowerclass", "SE39CupboardFoodLower")).toBe("isles");
    expect(findPack("dungeons/sewers", "SewerExitGate02")).toBe("prison");
    expect(findPart("architecture/castle/kvatch")).toBe("Kvatch");
  });

  it("say a part only of a set that has it", () => {
    const parts = new Map([...PACKS, GENERAL_PACK].map((pack) => [pack.id, new Set((pack.parts ?? []).map((part) => part.name))]));

    expect(catalogue.pieces.filter((piece) => piece.o && !parts.get(piece.p).has(piece.o))).toEqual([]);
  });

  it("tell the kind of a piece from its record, its folder and its last word", () => {
    expect(findKind({ record: "STAT", category: "architecture/castle", name: "Castle Wall 01" })).toBe("structures");
    expect(findKind({ record: "STAT", category: "dungeons/root/interior", name: "Root Hall 01" })).toBe("structures");
    expect(findKind({ record: "STAT", category: "dungeons/misc", name: "Cave Root 02" })).toBe("plants");
    expect(findKind({ record: "CONT", category: "furniture/upperclass", name: "Cupboard 01" })).toBe("furniture");
    expect(findKind({ record: "CONT", category: "clutter/upperclass", name: "Chest 02" })).toBe("containers");
    expect(findKind({ record: "STAT", category: "clutter/castleinterior", name: "Table Chunk 01" })).toBe("decoration");
    expect(findKind({ record: "ACTI", category: "dungeons/caves", name: "Brazier 02 (MS05)" })).toBe("lights");
  });
});

// A tile's name leads with what the piece is. The names are made by tools/catalogue/names.mjs and come with the file.
describe("the catalogue's names", () => {
  const prepared = prepare(catalogue.pieces, catalogue.packs);
  const byKey = new Map(prepared.map((piece) => [piece.k, piece]));
  const found = (query, pack = "") => search(prepared, pack, query).map((piece) => piece.k);

  // Real keys of each big family of codes, and what a tile says of each.
  const NAMES = {
    // Fort ruins: the set's code goes, the narrow and the wide halls say so, a shortened word is written out.
    RF1xCrtyrdWall: "Courtyard Wall",
    RF1xCrtyrdStonesFloor: "Courtyard Stones Floor",
    RFxRuinsWallAendcap: "Ruins Wall A End Cap",
    RFxRuinsWallDivA: "Ruins Wall Divider A",
    RFxStoneMedA: "Stone Medium A",
    RFINTxWoodFloor01: "Wood Floor 01",
    FRxIvyX: "Ivy X",
    RFN01: "Narrow Hall 01",
    RFNAged3Way01: "Narrow Hall Aged 3 Way 01",
    RFNAgedHallDoor01Base: "Narrow Aged Hall Door 01 Base",
    RFW3WayOpen01: "Wide Hall 3 Way Open 01",
    RFHallNAgedDoor01: "Narrow Hall Aged Door 01",
    RFRmWallWithColmL01: "Room Wall With Column L 01",
    RFRmBalconyStairsLrgXtra: "Room Balcony Stairs Large Extra",
    RFPitBASECornerDoor2x: "Pit Base Corner Door 2x",
    RFPitMIDpedistalCorner: "Pit Mid Pedestal Corner",
    RFCastleWallsBaseTOPCAP01: "Castle Walls Base Top Cap 01",
    RFHubColmLCntr01: "Hub Column L Center 01",
    STCryptBurialArchA: "Crypt Burial Arch A",
    // Ayleid ruins and the caves.
    ARArchColumn01: "Arch Column 01",
    ARWHall3way01: "Wide Hall 3 Way 01",
    ARNEntrance01: "Narrow Entrance 01",
    ARSmallColBase01: "Small Column Base 01",
    CRmWall03B: "Room Wall 03 B",
    CChasmBridgeEnd01A: "Chasm Bridge End 01 A",
    CNHall01A: "Narrow Hall 01 A",
    CWHall01A: "Wide Hall 01 A",
    CEntranceCHighlandLG01: "Entrance Colovian Highlands Large 01",
    MCeilingNoCol01: "Ceiling No Column 01",
    // The Imperial City and its prison.
    ICBasement3WayCrypt01: "Basement 3 Way Crypt 01",
    ICElvenBlock01House01: "Elven Block 01 House 01",
    ICArcaneBrasier01: "Arcane Brazier 01",
    IDPitFloor2WayCol01C: "Pit Floor 2 Way Column 01 C",
    IDCstmCeiling01: "Custom Ceiling 01",
    sewerChannelBridge01: "Channel Bridge 01",
    prisonCellTable01: "Prison Cell Table 01",
    // Towns and castles: the town's name or code goes to the tile's second line.
    SkCastleRoof02EndR02: "Castle Roof 02 End R 02",
    ANCastleCourtArc01: "Castle Court Arc 01",
    AnvilCastleDoor01: "Castle Door 01",
    KvCourtPlanter01: "Court Planter 01",
    Kvatchcorner01: "Corner 01",
    LeyawiinTower01: "Tower 01",
    BravilMagesGuildInt3rdFloor: "Mages Guild Interior 3rd Floor",
    CastleIntTransistion2way01: "Castle Interior Transition 2 Way 01",
    Ungrd3way: "Underground 3 Way",
    // Homes.
    UCChair01F: "Chair 01 F",
    MCBench01BR: "Bench 01 BR",
    LCBed01LR: "Bed 01 LR",
    UpperChair01: "Chair 01",
    LowerClassBarrel01: "Barrel 01",
    MiddleBarSet01: "Bar Set 01",
    // The planes of Oblivion and the Shivering Isles.
    OBRmCornerIn01LavaB: "Room Corner In 01 Lava B",
    OBMedblock01: "Medium Block 01",
    CitadelBallconyStandard02: "Citadel Balcony Standard 02",
    SEChair01F: "Chair 01 F",
    SEtombstoneFrown: "Tombstone Frown",
    SEDMshrmPutridGigantea01: "Mushroom Putrid Gigantea 01",
    MThinMushroomTree05: "Thin Mushroom Tree 05",
    ManiBlissInn01: "Bliss Inn 01",
    AnvilLCHouse01: "Lower Class House 01",
    RuinsHallNx3WayA01: "Ruins Narrow Hall 3 Way A 01",
    ExRuinArchway01: "Ruin Archway 01",
    // The wilderness: a rock says its region on the second line.
    RockGreatForest1125FMGD: "Rock 1125 FMGD",
    JMRock01: "Rock 01",
    CHRock045: "Rock 045",
    RockWestWeald01: "Rock 01",
    MshrmBogBeacon01: "Mushroom Bog Beacon 01",
    DungConjurerBossChestAlyied01: "Dungeon Conjurer Boss Chest Ayleid 01",
    // What already read as words stays as it was.
    StoneWall01: "Stone Wall 01",
    Brazier02: "Brazier 02",
    TreeBlackLocust: "Tree Black Locust",
    "fire.campfire": "Campfire Flames",
    "kit.brumahouselower01_wall_a": "Wall A 01",
  };

  // A code whose pieces are known and whose meaning is not is kept as it is, at the name's end.
  const KEPT = {
    NDRF1xDoorLeft: "Door Left (ND)",
    MS12SerpentsTrailDoorIn: "Serpents Trail Door In (MS12)",
    SE11bStandingStone: "Standing Stone (SE11b)",
    Dark18ChestLarge1: "Chest Large 1 (Dark18)",
    TG11cPressurePlate: "Pressure Plate (TG11c)",
    MS27ARTrapEvilStone02: "Trap Evil Stone 02 (MS27)",
    DAMolagGrave: "Molag Grave (DA)",
    CSRmWall01D: "Room Wall 01 D (CS)",
    DOWall01A: "Wall 01 A (DO)",
    ICAUGateWall01: "Gate Wall 01 (AU)",
    PCChestClutterLower01: "Chest Clutter Lower 01 (PC)",
    RFIronRailing01: "Iron Railing 01 (RF)",
    // Two keys that came to one name: each says what of its key the other has not.
    IDPitFlr2WayCol01A: "Pit Floor 2 Way Column 01 A (Flr)",
    IDPitFloor2WayCol01A: "Pit Floor 2 Way Column 01 A",
    "fx.static-lantern-01": "Lantern 01 (effect)",
    // A code in a folder it was not shown for is kept too: "AN" is Anvil's, and this is Skingrad's folder.
    ANCastleWallFlat01: "Castle Wall Flat 01 (AN)",
    // A word whose meaning nothing shows stays as it is.
    IDShalPitCol01: "Shal Pit Column 01",
  };

  it("lead with what the piece is, for real keys of each family", () => {
    const names = (table) => Object.fromEntries(Object.keys(table).map((key) => [key, byKey.get(key)?.name]));

    expect(names(NAMES)).toEqual(NAMES);
    expect(names(KEPT)).toEqual(KEPT);
  });

  it("are what the tool makes of a key and its folder", () => {
    for (const piece of catalogue.pieces.filter((each) => !each.k.includes(".") && !/\(.*\)$/.test(each.m))) expect([piece.k, piece.m]).toEqual([piece.k, pieceName(piece.k, piece.c, piece.p)]);
    expect(pieceName("RFNAgedRamp", "dungeons/fortruins/dungeon/halls/agednarrow", "fort")).toBe("Narrow Hall Aged Ramp");
    // The same letters in another folder are no code: a word is cut only where the folder shows what it is.
    expect(pieceName("RFNAgedRamp", "architecture/castle", "castle")).toBe("N Aged Ramp (RF)");
    expect(pieceName("Skull01", "architecture/skingrad", "towns")).toBe("Skull 01");
    expect(pieceName("MCeilingColumn01", "dungeons/caves", "caves")).toBe("M Ceiling Column 01");
    expect(pieceName("Sewer01", "dungeons/sewers", "prison")).toBe("Sewer 01");
    // A key that is a code and a number keeps its code.
    expect(pieceName("AR01", "dungeons/ayleidruins", "ayleid")).toBe("AR 01");
  });

  it("lose no piece, and leave none without a name", () => {
    const keys = tsv.split("\n").filter(Boolean).map((line) => line.split("\t")[0]);

    expect(prepared.map((piece) => piece.k).sort()).toEqual([...keys].sort());
    expect(prepared.filter((piece) => !piece.name.trim())).toEqual([]);
    expect(catalogue.pieces.filter((piece) => typeof piece.m !== "string")).toEqual([]);
  });

  it("lead with no set's code", () => {
    const codes = new Set(["RF", "RFN", "RFW", "AR", "ARN", "ARW", "IC", "ICAU", "ID", "DO", "OB", "SE", "ST", "UC", "MC", "LC", "JM", "CH", "CS", "CN", "CW", "SI", "CRT", "MS", "MQ", "TG", "ND"]);

    expect(prepared.filter((piece) => !piece.k.includes(".") && codes.has(piece.name.split(" ")[0])).map((piece) => piece.name)).toEqual([]);
  });

  it("stand for one piece each in a set and a part, as much as the editor's ids did", () => {
    const alike = (pieces, nameOf) => {
      const seen = new Map();
      for (const piece of pieces) seen.set(nameOf(piece), [...(seen.get(nameOf(piece)) ?? []), piece.k]);
      return [...seen.values()].filter((keys) => keys.length > 1);
    };
    const now = alike(prepared, (piece) => `${piece.p}|${piece.o ?? ""}|${piece.name.toLowerCase()}`);
    const before = alike(prepared, (piece) => `${piece.p}|${(piece.k.includes(".") ? piece.name : readableName(piece.k)).toLowerCase()}`);

    // Only the catalogue's own pieces share a name: the same part of two houses of a kit, an effect in two forms.
    expect(now.filter((keys) => keys.some((key) => !key.includes(".")))).toEqual([]);
    expect(now.length).toBeLessThanOrEqual(before.length);
    // Everywhere a name stands with its part (the hand's line, the plate at the crosshair), no two of a set are alike.
    expect(alike(prepared.filter((piece) => !piece.k.includes(".")), (piece) => `${piece.p}|${nameWithPart(piece).toLowerCase()}`)).toEqual([]);
  });

  it("are still found by the key, by the editor's code and by the new words", () => {
    expect(found("RF1xCrtyrdWall")).toEqual(["RF1xCrtyrdWall"]);
    expect(found("rf1x crtyrd")).toContain("RF1xCrtyrdWall");
    expect(found("courtyard wall")).toContain("RF1xCrtyrdWall");
    expect(found("ICBasement")).toContain("ICBasement3WayCrypt01");
    expect(found("basement crypt")).toContain("ICBasement3WayCrypt01");
    expect(found("rf").filter((key) => key.startsWith("RF")).length).toBeGreaterThan(400);
    expect(found("anvil")).toEqual(expect.arrayContaining(["ANCastleCourtArc01", "AnvilCastleDoor01", "AnvilMagesGuild01"]));
    expect(found("narrow hall")).toEqual(expect.arrayContaining(["RFN01", "ARNHall01", "CNHall01A"]));
    expect(found("skingrad roof")).toContain("SkCastleRoof02EndR02");
    expect(found("ms12")).toContain("MS12SerpentsTrailDoorIn");
    // A set's and a part's own words find their pieces too.
    expect(found("jerall rock")).toContain("JMRock01");
    expect(found("upper-class chair")).toContain("UpperChair01");
    expect(found("sewers tunnel", "prison")).toContain("sewerTunnel05");
  });

  it("tell two pieces of one name apart by what of their keys the other has not", () => {
    const pieces = [
      { k: "IDPitFloor2WayCol01A", m: "Pit Floor 2 Way Column 01 A", p: "prison" },
      { k: "IDPitFlr2WayCol01A", m: "Pit Floor 2 Way Column 01 A", p: "prison" },
      { k: "Lantern01", m: "Lantern 01", p: "general" },
      { k: "fx.static-lantern-01", m: "Lantern 01", p: "effects" },
      { k: "kit.a_wall", m: "Wall A", p: "kits" },
      { k: "kit.b_wall", m: "Wall A", p: "kits" },
      { k: "RockWestWeald01", m: "Rock 01", p: "wild", o: "West Weald" },
      { k: "JMRock01", m: "Rock 01", p: "wild", o: "Jerall Mountains" },
    ];

    // An effect is of no set: the tool tells it apart from the pieces of no one place, where a lantern is.
    tellApart(pieces, (piece) => (piece.p === "effects" ? "general" : piece.p));

    expect(pieces.map((piece) => piece.m)).toEqual(["Pit Floor 2 Way Column 01 A", "Pit Floor 2 Way Column 01 A (Flr)", "Lantern 01", "Lantern 01 (effect)", "Wall A", "Wall A", "Rock 01", "Rock 01"]);
  });

  it("say a piece's part after its name where the name stands alone", () => {
    expect(nameWithPart(byKey.get("JMRock01"))).toBe("Rock 01, Jerall Mountains");
    expect(nameWithPart(byKey.get("RF1xCrtyrdWall"))).toBe("Courtyard Wall");
    expect(byKey.get("JMRock01").from).toBe("Jerall Mountains");
    expect(byKey.get("RF1xCrtyrdWall").from).toBe("Fort ruins");
  });
});

describe("the page beside the server", () => {
  it("has a name for every size an island can have, and for no other", () => {
    const sizes = readFileSync(new URL("../../src/CyrodiilCreative.Common/Islands/IslandSizes.cs", import.meta.url), "utf8");
    const keys = [...sizes.matchAll(/new\(("[a-z]+"|Usual), [\d.]+f\)/g)].map((match) => (match[1] === "Usual" ? "" : match[1].slice(1, -1)));
    expect(keys).toHaveLength(3);
    expect(Object.keys(TEXTS.islandSize.names).sort()).toEqual(keys.sort());
  });

  // A guide the page names and the server does not know would never be kept, and would show at every join.
  it("names the guides as the server knows them", () => {
    const names = [...guideNames.matchAll(/public const string \w+ = "(\w+)";/g)].map((match) => match[1]);

    expect(Object.values(guides.GUIDES)).toEqual(names);
  });

  it("has a line for every reason the game sends", () => {
    const codes = [
      ...refusals.matchAll(/^\s+(\w+) = [1-9]\d*,$/gm),
      ...notices.matchAll(/public const string \w+ = "(\w+)";/g),
      ...accessWire.matchAll(/^\s+(\w+) = [1-9]\d*,$/gm),
    ].map((match) => match[1]);

    expect(codes).toEqual(expect.arrayContaining(["NotOnIsland", "SentHome", "MadePrivate", "MadeInvited"]));
    expect(codes.filter((code) => !TEXTS.toasts[code])).toEqual([]);
  });

  // A mode the page offers and the server does not know would be refused at every pick, and a bar it offers past the
  // most would be lost with no word but a toast.
  it("offers the modes of access the server knows and as many bars", () => {
    const keys = [...accessWire.matchAll(/public const string \w+ = "(\w+)";/g)].map((match) => match[1]);

    expect(access.MODES).toEqual(keys);
    expect(access.MOST_BARS).toBe(Number(/MostBars = (\d+);/.exec(accessWire)?.[1]));
    expect(Object.keys(TEXTS.access.modes)).toEqual(keys);
  });

  // A visit the page offers to a full island, a co-builder it offers past the most, or a pick it lets a co-builder
  // make, would be refused with no word but a toast.
  it("counts as many on an island, co-builders and pieces a co-builder picks as the server, and as long an invitation", () => {
    const number = (name) => Number(new RegExp(`const int ${name} = ([0-9]+);`).exec(visitWire)?.[1]);

    expect(visits.MOST_ON_ISLAND).toBe(number("MostOnIsland"));
    expect(visits.MOST_CO_BUILDERS).toBe(number("MostCoBuilders"));
    expect(visits.MOST_PICKED_BY_CO_BUILDER).toBe(number("MostPickedByCoBuilder"));
    expect(visits.INVITATION_LINE_SECONDS).toBe(number("InvitationLineSeconds"));
    // The access card says on a player's button for how many minutes an invitation waits for them
    expect(visits.INVITATION_MINUTES * 60).toBe(number("InvitationSeconds"));
    expect(TEXTS.access.invited(visits.INVITATION_MINUTES)).toContain(`${number("InvitationSeconds") / 60} min`);
  });

  // The page refuses a star past them itself, so it holds as many as the server keeps.
  it("counts the most favourites as the server does", () => {
    expect(MOST_FAVOURITES).toBe(Number(/MostFavourites = (\d+);/.exec(pieceLists)?.[1]));
  });

  // A note the page lets through and the server refuses would be lost with no word but a toast.
  it("has as many backup slots and as long a note as the server", () => {
    expect(backups.SLOTS).toBe(Number(/Slots = (\d+);/.exec(backupWire)?.[1]));
    expect(backups.LONGEST_NOTE).toBe(Number(/LongestNote = (\d+);/.exec(backupWire)?.[1]));
  });

  // A save the page offers and the server refuses would be lost with no word but a toast.
  it("holds a group to as few and as many pieces, as many groups and as long a name as the server", () => {
    expect(groupWire).toMatch(/MostPieces = PieceWire\.MostPerMessage;/);
    expect(groups.MOST_PIECES).toBe(Number(/MostPerMessage = (\d+);/.exec(pieceWire)?.[1]));
    expect(groups.LEAST_PIECES).toBe(Number(/LeastPieces = (\d+);/.exec(groupWire)?.[1]));
    expect(groups.MOST_GROUPS).toBe(Number(/MostGroups = (\d+);/.exec(groupWire)?.[1]));
    expect(groups.LONGEST_NAME).toBe(Number(/LongestName = (\d+);/.exec(groupWire)?.[1]));
  });

  // The grid's sizes stand over the bar while G is held, each by the length of its step: a size the game does not
  // have could never be lit, and metres off the game's tile would tell the builder wrong.
  it("has the grid's sizes and its tile as the game does, a word for each size, and a number of its own for each step", () => {
    const sizes = /Sizes = \[([^\]]+)\];/.exec(buildGrid)[1].split(",").map((each) => Number(each.trim().replace(/f$/, "")));
    const unitsPerTile = Number(/UnitsPerTile = ([0-9.]+)f;/.exec(buildGrid)?.[1]);
    const [, centimetres, units] = /CentimetresPerUnit = ([0-9.]+)f \/ ([0-9.]+)f;/.exec(buildGrid);

    expect(sizes.length).toBeGreaterThan(1);
    expect(GRID_SIZES).toEqual(sizes);
    expect(TILE_CENTIMETRES).toBeCloseTo((unitsPerTile * centimetres) / units, 6);
    for (const size of sizes) {
      expect(TEXTS.gridPicker.sizes[size]).toBeTruthy();
      expect(TEXTS.precise.gridSteps[size]).toBeTruthy();
    }
    expect(sizes.map(stepMetres)).toEqual([3.7, 1.8, 0.9, 0.46, 0.23]);
    expect(new Set(sizes.map(stepMetres)).size).toBe(sizes.length);
  });

  // A limit written into a line as a number tells the player wrong once the server's changes.
  it("writes the limits in its lines as the server keeps them", () => {
    const most = (source, name) => Number(new RegExp(`const int ${name} = ([0-9_]+);`).exec(source)?.[1].replaceAll("_", ""));

    expect(TEXTS.toasts.GroupsFull).toContain(`(${most(groupWire, "MostGroups")})`);
    expect(TEXTS.toasts.CoBuildersFull).toContain(`(${most(visitWire, "MostCoBuilders")})`);
    expect(TEXTS.toasts.ClearedFull).toContain(`(${most(worldRefs, "MostCleared").toLocaleString("en")} at most)`);
    expect(TEXTS.groups.empty).toContain(`Select ${most(groupWire, "LeastPieces")} to ${most(pieceWire, "MostPerMessage")} pieces`);
  });

  // By the server's keys, the world's own time first, each at the hour the server sets the island's sky to: a key
  // the server does not know would be refused at every pick, and a tile would say another hour than the sky shows.
  it("offers the times of day the server knows and no other, each with a name and the server's hour", () => {
    const times = [...hours.matchAll(/^\s+new\("(\w+)", ([\d.]+)f\)/gm)].map((match) => ({ key: match[1], hour: Number(match[2]) }));
    expect(times.length).toBeGreaterThan(3);
    expect(HOURS).toEqual([{ key: "", hour: null }, ...times]);
    for (const each of HOURS) expect(TEXTS.islandSettings.hours[each.key]).toBeTruthy();
    expect(clockOf(6)).toBe("6:00");
    expect(clockOf(18.5)).toBe("18:30");
    expect(clockOf(0)).toBe("0:00");
  });

  // By the server's keys, the game's own first: one the server does not know would be refused at every pick.
  it("offers the grounds the server knows and no other, each with a name and a colour", () => {
    const keys = [...grounds.matchAll(/^\s+(?:Of|new)\("(\w+)"/gm)].map((match) => match[1]);
    expect(keys.length).toBeGreaterThan(5);
    expect(GROUNDS.map((each) => each.key)).toEqual(["", ...keys]);
    for (const each of GROUNDS) {
      expect(TEXTS.islandSettings.grounds[each.key]).toBeTruthy();
      expect(each.colour).toMatch(/^#[0-9a-f]{6}$/);
    }
  });

  // By the server's keys, the list built into the server and the game (locations.tsv), which tools/locations/build.mjs
  // writes together with the page's: a key the server does not know would be refused at every move, and one the page
  // does not list could never be picked.
  it("offers the locations the server knows and no other, each with a name, a region, a kind, a line and a picture's address", () => {
    const keys = locationsTsv.split("\n").filter(Boolean).map((line) => line.split("\t")[0]);
    expect(keys.length).toBeGreaterThan(300);
    expect(locations.PLACES.map((each) => each.key)).toEqual(keys);
    expect(keys[0]).toBe("kvatch");
    for (const each of locations.PLACES) {
      expect(each.key).toMatch(/^[a-z0-9]+(-[a-z0-9]+)*$/);
      expect(each.name).toBeTruthy();
      expect(each.line).toBeTruthy();
      expect(locations.REGIONS).toContain(each.region);
      expect(locations.KINDS).toContain(each.kind);
      expect(each.picture).toMatch(/^media[/]places[/]stills[/][a-z0-9-]+[.]webp$/);
    }
    // A card is told from another by its name
    expect(new Set(locations.PLACES.map((each) => each.name)).size).toBe(locations.PLACES.length);
    for (const kind of locations.KINDS) {
      expect(TEXTS.locations.kinds[kind].one).toBeTruthy();
      expect(TEXTS.locations.kinds[kind].many).toBeTruthy();
    }
  });

  // The first screen: from scratch, Kvatch, six places and then the tile that opens every place. Each of its places
  // has words of our own, and so have the first eight locations there were.
  it("puts from scratch first and Kvatch second on the first screen, each of its places with its words", () => {
    const keys = locations.PLACES.map((each) => each.key);
    expect(locations.FIRST).toHaveLength(8);
    expect(locations.FIRST.slice(0, 2)).toEqual(["", "kvatch"]);
    expect(new Set(locations.FIRST).size).toBe(8);
    for (const key of locations.FIRST) {
      if (key) expect(keys).toContain(key);
      const words = locations.wordsOf(key);
      for (const part of ["name", "region", "line", "ground", "around"]) expect(words[part]).toBeTruthy();
      expect(TEXTS.locations.places[key].line).toBe(words.line);
    }
    for (const key of ["anvil-lighthouse", "bruma", "niben-bay"]) expect(TEXTS.locations.places[key].ground).toBeTruthy();
    // Words written for a place the list does not hold would never show
    for (const key of Object.keys(TEXTS.locations.places)) expect(["", ...keys]).toContain(key);
    expect(locations.FIRST).not.toContain("anvil-lighthouse");
    expect(locations.FIRST).not.toContain("niben-bay");
  });

  it("says a location's words and its picture's address on the catalog site, and from scratch's for a key it does not know", () => {
    const site = "https://catalog.obmp.readym.io/thumbs/";
    // Kvatch by the still of the hill below it, without the gate to Oblivion
    expect(locations.pictureOf("kvatch", site)).toBe("https://catalog.obmp.readym.io/media/places/stills/kvatchmapmarker-1a82a6226a.webp");
    expect(locations.pictureOf(locations.MORE, site)).toBe("https://catalog.obmp.readym.io/media/places/maps/cyrodiil-resized-b528e77f04.webp");
    expect(locations.pictureOf("", site)).toBe("");
    expect(locations.pictureOf("atlantis", site)).toBe("");
    expect(locations.pictureOf("kvatch", "")).toBe("");
    expect(locations.wordsOf("atlantis")).toBe(TEXTS.locations.places[""]);
    expect(locations.shortName("")).toBe("From scratch");
    expect(locations.shortName("bruma")).toBe("Bruma");
    expect(locations.wordsOf("bruma").region).toBe("The Jerall Mountains");
    // A place with no words of our own says what it is and where, and not the catalog's words about its still
    const mine = locations.wordsOf("abandonedminemapmarker");
    expect(mine).toMatchObject({ name: "Abandoned Mine", region: "The Nibenay Basin", kind: "mine", line: "A mine in the Nibenay Basin." });
    expect(locations.wordsOf("shardrock").line).toBe(TEXTS.locations.places.shardrock.line);
    expect(mine.ground).toBeUndefined();
    expect(locations.wordsOf(locations.MORE)).toEqual({
      name: TEXTS.locations.more.name,
      region: TEXTS.locations.more.count(locations.PLACES.length),
      line: TEXTS.locations.more.line,
    });
  });

  it("offers the weathers the server knows and no other", () => {
    const keys = [...weathers.matchAll(/^\s+\["(\w+)"\] = 0x[0-9A-F]+,$/gm)].map((match) => match[1]);

    expect(keys.length).toBeGreaterThan(5);
    expect(TEXTS.islandSettings.weathers.map((each) => each.key)).toEqual(["", ...keys]);
  });
});

describe("what the hand holds, in chips", () => {
  const PLAIN = { held: "StoneWall01", group: "", grid: 1, gridLines: true, surface: "Off", axis: "Yaw", scale: 1, lift: 0, locked: false, tipped: false };
  const values = (hud) => Object.fromEntries(handChips(hud).map((chip) => [chip.id, chip.value]));
  const lit = (hud) => handChips(hud).filter((chip) => chip.lit).map((chip) => chip.id);

  it("tell a piece, a group and an empty hand apart", () => {
    expect([handKind(PLAIN), handKind({ ...PLAIN, held: "", group: "Gatehouse bay" }), handKind({ ...PLAIN, held: "" })]).toEqual(["piece", "group", "empty"]);
  });

  it("give a piece its grid, snap, height and size, always, and its tilt only while it has one", () => {
    expect(values(PLAIN)).toEqual({ grid: "1.8 m", snap: "off", height: "0", size: "1x" });
    expect(lit(PLAIN)).toEqual([]);
    expect(pieceDiffers(PLAIN)).toBe(false);

    const changed = { ...PLAIN, grid: 4, surface: "BackTo", lift: 91, scale: 0.5, axis: "Pitch" };
    expect(values(changed)).toEqual({ grid: "0.46 m", snap: "on its back", height: "+91 cm", size: "0.5x", tilt: "forward" });
    expect(lit(changed)).toEqual(["snap", "height", "size", "tilt"]);
    expect(pieceDiffers(changed)).toBe(true);
  });

  // Every grid size is as usual as another, and so is no grid.
  it("never light the grid's chip, whatever its size, and mark it as the plain one", () => {
    for (const grid of [0, 0.5, 1, 2, 4, 8]) {
      const [chip] = handChips({ ...PLAIN, grid });
      expect([chip.id, chip.lit, chip.plain]).toEqual(["grid", false, true]);
    }
    expect(values({ ...PLAIN, grid: 0 }).grid).toBe("off");
    expect(values({ ...PLAIN, grid: 2, gridLines: false }).grid).toBe("0.9 m, lines hidden");
  });

  it("say the height with its sign, and that Alt locks it", () => {
    expect(values({ ...PLAIN, lift: -46 }).height).toBe("-46 cm");
    expect(values({ ...PLAIN, locked: true }).height).toBe("locked at 0");
    expect(lit({ ...PLAIN, locked: true })).toEqual(["height"]);
    // The height it is held at, over the island's ground, not how far it was raised from where it rested
    expect(values({ ...PLAIN, lift: 91, locked: true, level: 366 }).height).toBe("locked at +366 cm");
    expect(values({ ...PLAIN, locked: true, level: -46 }).height).toBe("locked at -46 cm");
  });

  it("say a piece that leans by a chip of the word alone, once Q and E turn it round the upright line again", () => {
    const leaning = handChips({ ...PLAIN, tipped: true }).find((chip) => chip.id === "tilt");
    expect([leaning.name, leaning.value, leaning.lit]).toEqual([TEXTS.chips.tilt.tilted, "", true]);
    expect(pieceDiffers({ ...PLAIN, tipped: true })).toBe(true);
    // Snapping to a surface is the tool's, not the piece's: R held does not reset it, so it does not ask for R
    expect(pieceDiffers({ ...PLAIN, surface: "StandOn" })).toBe(false);
  });

  it("give a group its grid and its height alone, and an empty hand the grid", () => {
    const group = { ...PLAIN, held: "", group: "Gatehouse bay", lift: 91, scale: 2, axis: "Roll", tipped: true };
    expect(values(group)).toEqual({ grid: "1.8 m", height: "+91 cm" });
    expect(pieceDiffers(group)).toBe(false);
    expect(values({ ...PLAIN, held: "", lift: 91 })).toEqual({ grid: "1.8 m" });
  });

  it("say at the crosshair the bare values that differ, and nothing while none does", () => {
    expect(differsLine(PLAIN)).toBe("");
    expect(differsLine({ ...PLAIN, lift: 91, scale: 0.5, tipped: true })).toBe("+91 cm · 0.5x · tilted");
    expect(differsLine({ ...PLAIN, axis: "Roll" })).toBe("tilt sideways");
    expect(differsLine({ ...PLAIN, axis: "Pitch", tipped: true })).toBe("tilted");
    // Neither the grid nor the snap is the piece's own
    expect(differsLine({ ...PLAIN, grid: 8, surface: "StandOn", locked: true })).toBe("");
    expect(differsLine({ ...PLAIN, held: "", group: "Gatehouse bay", lift: -46, scale: 2 })).toBe("-46 cm");
    expect(differsLine({ ...PLAIN, held: "", lift: 91 })).toBe("");
  });

  it("name the piece the aim is on by the catalogue's name, a key it does not know by the key, and nothing for none", () => {
    const index = new Map([["stonewall01", { k: "StoneWall01", name: "Stone Wall 01" }]]);
    expect(aimedName({ index }, { aimed: "StoneWall01" })).toBe("Stone Wall 01");
    expect(aimedName({ index }, { aimed: "Gone01" })).toBe("Gone01");
    expect(aimedName({ index }, { aimed: "" })).toBe("");
    expect(aimedName({ index }, {})).toBe("");
  });
});

describe("the card of all keys", () => {
  const rowsOf = (mode, own = true) => keyCard(mode, own).flatMap((section) => section.rows);
  const keysOf = (mode, own = true) => rowsOf(mode, own).flatMap((row) => row.keys);
  const letters = (keys) => [...new Set(keys.filter((key) => /^[A-Z]$/.test(key)))].sort();

  it("knows what the player does now by what the game says", () => {
    expect(keyCardMode({ mayBuild: true, building: true, overview: false })).toBe("building");
    expect(keyCardMode({ mayBuild: true, building: true, overview: true })).toBe("overview");
    expect(keyCardMode({ mayBuild: true, building: false })).toBe("idle");
    expect(keyCardMode({ mayBuild: false, building: false })).toBe("guest");
  });

  // A key the game half takes with no row on the card is a key nobody finds, and a row for a key it does not take
  // (T, once) is a lie. H is the card's own, said at its head.
  it("lists for building at the crosshair every letter key the game half takes while building, and no other", () => {
    const taken = [...buildKeys.matchAll(/\b(?:Bind|Hear)\((?:ModifierKeys\.[A-Za-z| .]+, )?Key\.([A-Z])\b/g)].map((match) => match[1]);
    const said = letters([...keysOf("building"), ...TEXTS.keyCard.close.keys]);

    expect(taken.length).toBeGreaterThan(15);
    // Y is Ctrl+Y, which the note beside Undo says
    expect(said).toEqual([...new Set(taken)].filter((key) => key !== "Y").sort());
    expect(rowsOf("building").find((row) => row.keys.includes("Z")).note).toContain("Ctrl+Y");
    for (const key of ["lmb", "rmb", "mmb", "Tab", "Alt", "F1", "F5", "F10", "1", "9", "2x", "Space"]) expect(keysOf("building")).toContain(key);
  });

  it("lists for the view from above every letter key that view hears, and none that waits until one is down", () => {
    const table = /const KEYS = \{([\s\S]*?)\n\};/.exec(overviewPage)[1];
    const heard = [...table.matchAll(/^\s+([a-z]): /gm)].map((match) => match[1].toUpperCase());
    const said = letters([...keysOf("overview"), ...TEXTS.keyCard.close.keys]);

    expect(heard.length).toBeGreaterThan(10);
    // W A S D move the view: the card says them as one row
    expect(said).toEqual([...new Set([...heard, "W", "A", "S", "D", "Z"])].sort());
    for (const key of ["P", "B", "F1", "F5", "F10", "2x"]) expect(keysOf("overview")).not.toContain(key);
  });

  it("gives one who is not building the way into it, and a guest the window alone", () => {
    expect(letters(keysOf("idle"))).toEqual(["B", "O"]);
    expect(letters(keysOf("guest"))).toEqual(["O"]);
    expect(keysOf("guest")).toContain("F10");
  });

  // F1 hid the page only while building: anywhere else the game heard it, and opened the character's statistics.
  it("says F1 hides the page whether one builds or not, and the game half takes it once, outside the tool's keys", () => {
    for (const mode of ["building", "idle", "guest"]) expect(rowsOf(mode).find((row) => row.keys[0] === "F1")).toBe(TEXTS.keyCard.rows.hide);
    expect([...buildKeys.matchAll(/\bKey\.F1\b/g)].length).toBe(1);
    expect(buildKeys).toMatch(/_hideKey = input\.RegisterKeyBind\(Key\.F1, overlay\.ToggleHidden, KeySource\.BeforeGame\)/);
  });

  it("says where O leads: one's own island at home, the island and the way home away", () => {
    const island = (mode, own) => rowsOf(mode, own).find((row) => row.keys[0] === "O").does;
    expect([island("building", true), island("building", false), island("idle", false), island("guest", false)]).toEqual([
      TEXTS.keyCard.rows.island.does,
      TEXTS.keyCard.rows.islandAway.does,
      TEXTS.keyCard.rows.islandAway.does,
      TEXTS.keyCard.rows.islandGuest.does,
    ]);
    // One wording for the way home: the row's, the card's, and the button's in the window
    expect(TEXTS.acts.islandAway.does).toBe(TEXTS.keyCard.rows.islandAway.does);
    expect(TEXTS.acts.islandAway.does.toLowerCase()).toContain(TEXTS.visits.home.toLowerCase());
  });

  it("gives every row its keys and what they do, and no row twice in a card", () => {
    for (const mode of ["building", "overview", "idle", "guest"]) {
      const rows = rowsOf(mode);
      for (const row of rows) {
        expect(row.keys.length).toBeGreaterThan(0);
        expect(row.does).toBeTruthy();
      }
      const named = rows.map((row) => `${row.keys.join()} ${row.does}`);
      expect(new Set(named).size).toBe(named.length);
    }
  });
});

describe("the photo mode's looks", () => {
  // The looks as the game's source defines them: a key, and what it sets. Vignette and grain are tenths there.
  const defined = [...photoLooks.matchAll(/^\s+new\("(\w+)"\)(?: \{ (.*) \})?,$/gm)].map(([, key, parts = ""]) => {
    const number = (name, otherwise) => Number(new RegExp(`${name} = ([0-9.]+)`).exec(parts)?.[1] ?? otherwise);
    const tint = /Tint = new Vector3\(([0-9.]+)f, ([0-9.]+)f, ([0-9.]+)f\)/.exec(parts);
    return {
      key,
      saturation: number("Saturation", 1),
      contrast: number("Contrast", 1),
      tint: tint ? tint.slice(1).map(Number) : [1, 1, 1],
      vignette: number("Vignette", 0) / 10,
      grain: number("Grain", 0) / 10,
      focus: Number(/FocusAt\(([0-9.]+)f\)/.exec(parts)?.[1] ?? 0),
    };
  });

  // A look the page has no name for would show its key, and a row it does not know would light nothing.
  it("have a name each on the page, and the rows the game names", () => {
    expect(defined.length).toBeGreaterThan(8);
    expect(Object.keys(TEXTS.photo.looks)).toEqual(defined.map((look) => look.key));

    const rows = /enum PhotoRow\s*\{([^}]*)\}/.exec(photoShot)[1].match(/\w+/g).map((row) => row.toLowerCase());
    expect(rows).toEqual(["look", ...photo.SETTINGS]);
    expect(Object.keys(TEXTS.photo.settings)).toEqual(photo.SETTINGS);
  });

  // The pictures of the page's scenarios show the looks the game has, not ones of the stand-in's own.
  it("are the stand-in's looks, number for number", () => {
    expect(LOOKS).toEqual(defined);
  });

  it("leave a picture as it is with nothing set, and take the colour out of one with no saturation", () => {
    expect(photo.lookMatrix({})).toBe("1 0 0 0 0 0 1 0 0 0 0 0 1 0 0 0 0 0 1 0");

    const grey = photo.lookMatrix({ saturation: 0 }).split(" ").map(Number);
    expect(grey.slice(0, 5)).toEqual([0.2126, 0.7152, 0.0722, 0, 0]);
    expect(grey.slice(5, 10)).toEqual(grey.slice(0, 5));
    expect(grey.slice(10, 15)).toEqual(grey.slice(0, 5));
  });

  it("tint a picture after its colour went, and set its contrast round the middle grey", () => {
    const sepia = photo.lookMatrix({ saturation: 0, tint: [1.2, 1, 0.8] }).split(" ").map(Number);
    // Red is the grey and a fifth more, blue a fifth less: brown where the picture was grey
    expect(sepia[0]).toBeCloseTo(0.2126 * 1.2, 3);
    expect(sepia[10]).toBeCloseTo(0.2126 * 0.8, 3);

    const hard = photo.lookMatrix({ contrast: 1.5 }).split(" ").map(Number);
    expect([hard[0], hard[4]]).toEqual([1.5, -0.25]);
    // The middle grey stays where it was
    expect(hard[0] * 0.5 + hard[4]).toBe(0.5);
    expect(hard.slice(15)).toEqual([0, 0, 0, 1, 0]);
  });

  it("say a setting in words: left to the game, a share, metres, an f-number", () => {
    const state = { vignette: 0.4, grain: 0, focus: 300, aperture: 1.4, focusAt: 0.4, apertureAt: 0.1 };

    expect(photo.SETTINGS.map((key) => photo.settingText(key, state))).toEqual(["40%", TEXTS.photo.gamesOwn, "3 m", "f/1.4"]);
    expect(photo.SETTINGS.map((key) => photo.settingShare(key, state))).toEqual([0.4, 0, 0.4, 0.1]);
    expect(photo.settingText("focus", { ...state, focus: 0 })).toBe(TEXTS.photo.off);
    expect(photo.settingText("focus", { ...state, focus: 75 })).toBe("0.75 m");
    expect(photo.settingText("vignette", { ...state, vignette: 0.7 })).toBe("70%");
    expect(photo.settingShare("grain", {})).toBe(0);
  });
});

describe("the island's locations", () => {
  it("ask before a move only where pieces or people go along", () => {
    expect(locations.asksFirst(0, 0)).toBe(false);
    expect(locations.asksFirst(1, 0)).toBe(true);
    expect(locations.asksFirst(0, 2)).toBe(true);
  });

  it("show a place under its own tile of the first screen, or under the ninth", () => {
    expect(locations.tileOf("")).toBe("");
    expect(locations.tileOf("kvatch")).toBe("kvatch");
    expect(locations.tileOf("bruma")).toBe(locations.MORE);
    expect(locations.tileOf("fortsutchmapmarker")).toBe(locations.MORE);
    expect(locations.tileOf(locations.MORE)).toBe(locations.MORE);
    // A key the page does not know is from scratch's
    expect(locations.tileOf("atlantis")).toBe("");
  });

  it("list every place by name, narrowed to a region, a kind and the words typed", () => {
    const every = locations.searchPlaces();
    expect(every).toHaveLength(locations.PLACES.length);
    expect(every.map((place) => place.name)).toEqual(every.map((place) => place.name).sort((one, other) => one.localeCompare(other, "en")));
    expect(every.map((place) => place.key)).toContain("kvatch");

    const coast = locations.searchPlaces("", "The Gold Coast");
    expect(coast.length).toBeGreaterThan(10);
    expect(coast.every((place) => place.region === "The Gold Coast")).toBe(true);
    const camps = locations.searchPlaces("", "The Gold Coast", "camp");
    expect(camps.length).toBeGreaterThan(0);
    expect(camps.length).toBeLessThan(coast.length);
    expect(camps.map((place) => place.key)).toContain("varuscampmapmarker");

    // Each word typed, in any case and order, in the name, the region or the kind as the page says it
    expect(locations.searchPlaces("  SUTCH fort ").map((place) => place.key)).toEqual(["fortsutchmapmarker"]);
    expect(locations.searchPlaces("ayleid").every((place) => place.kind === "elven ruin")).toBe(true);
    expect(locations.searchPlaces("ayleid").length).toBeGreaterThan(40);
    expect(locations.searchPlaces("jerall cave").every((place) => place.region === "The Jerall Mountains")).toBe(true);
    expect(locations.searchPlaces("sutch", "Blackwood")).toEqual([]);
    expect(locations.searchPlaces("no such place")).toEqual([]);
  });

  it("move the pick with the arrows in rows of three, or of four among all the places, and not past an edge", () => {
    const count = locations.FIRST.length + 1;
    expect(locations.stepFrom(1, "ArrowDown", 10, locations.ALL_COLUMNS)).toBe(5);
    expect(locations.stepFrom(3, "ArrowRight", 10, locations.ALL_COLUMNS)).toBe(3);
    expect(locations.stepFrom(4, "ArrowLeft", 10, locations.ALL_COLUMNS)).toBe(4);
    expect(locations.stepFrom(6, "ArrowDown", 10, locations.ALL_COLUMNS)).toBe(6);
    expect(locations.stepFrom(8, "ArrowRight", 10, locations.ALL_COLUMNS)).toBe(9);
    expect(locations.COLUMNS).toBe(3);
    expect(locations.stepFrom(0, "ArrowRight", count)).toBe(1);
    expect(locations.stepFrom(0, "ArrowLeft", count)).toBe(0);
    expect(locations.stepFrom(2, "ArrowRight", count)).toBe(2);
    expect(locations.stepFrom(3, "ArrowLeft", count)).toBe(3);
    expect(locations.stepFrom(1, "ArrowDown", count)).toBe(4);
    expect(locations.stepFrom(4, "ArrowUp", count)).toBe(1);
    expect(locations.stepFrom(1, "ArrowUp", count)).toBe(1);
    expect(locations.stepFrom(count - 1, "ArrowDown", count)).toBe(count - 1);
    expect(locations.stepFrom(4, "Enter", count)).toBe(4);
  });
});

describe("a backup in words", () => {
  it.each([
    [0, "Just now"],
    [59, "Just now"],
    [60, "1 minute ago"],
    [59 * 60, "59 minutes ago"],
    [3_600, "1 hour ago"],
    [23 * 3_600, "23 hours ago"],
    [24 * 3_600, "Yesterday"],
    [2 * 24 * 3_600 + 60, "2 days ago"],
  ])("saved %i seconds ago reads as %s", (seconds, words) => {
    expect(backups.ago(seconds)).toBe(words);
  });

  it("offers a note of the island now, which never runs past the longest", () => {
    expect(backups.defaultNote(1420, "clear")).toBe("1,420 pieces, Clear");
    expect(backups.defaultNote(1, "")).toBe("1 piece, Changing weather");
    expect(backups.defaultNote(2000, "thunderstorm").length).toBeLessThanOrEqual(backups.LONGEST_NOTE);
  });

  it("says how a slot differs from the island now: by its count, else by its changes, else by its weather", () => {
    const slot = { pieces: 940, weather: "clear", changes: 612 };

    expect(backups.difference(slot, 1420, "clear")).toBe("480 fewer pieces than now");
    expect(backups.difference(slot, 941, "clear")).toBe("1 fewer piece than now");
    expect(backups.difference(slot, 939, "clear")).toBe("1 more piece than now");
    expect(backups.difference(slot, 900, "clear")).toBe("40 more pieces than now");
    expect(backups.difference({ ...slot, changes: 3 }, 940, "clear")).toBe("3 pieces differ from now");
    expect(backups.difference({ ...slot, changes: 0 }, 940, "clear")).toBe(TEXTS.backups.same);
    expect(backups.difference({ ...slot, changes: 0 }, 940, "fog")).toBe("The same pieces as now, different weather");
  });
});

describe("who may come, in words", () => {
  it("asks first before a mode that would send someone home, and not before Public or with nobody there", () => {
    const people = [{ id: 4, name: "Martin" }];

    expect(access.asksFirst("private", "public", people)).toBe(true);
    expect(access.asksFirst("invited", "public", people)).toBe(true);
    expect(access.asksFirst("public", "private", people)).toBe(false);
    expect(access.asksFirst("private", "private", people)).toBe(false);
    expect(access.asksFirst("private", "public", [])).toBe(false);
  });

  it("names a player the server has no nickname for, and the owner who sent one home", () => {
    expect(access.nameOf("")).toBe(TEXTS.access.someone);
    expect(access.nameOf("Martin")).toBe("Martin");
    expect(TEXTS.toasts.SentHome("Valen")).toBe("Valen sent you home.");
    expect(TEXTS.toasts.MadePrivate("")).toBe("The island's owner made their island private, so you are home.");
    expect(TEXTS.access.modeQuestion.private(1)).toBe("1 person is on your island. Making it private sends them home.");
    expect(TEXTS.access.modeQuestion.private(3)).toBe("3 people are on your island. Making it private sends them home.");
  });

  // The line stands on one line over the game: a long name is cut with an ellipsis, as a row of the access card cuts it.
  it("cuts a long name of the owner who sent one home to 24 letters with an ellipsis, never between a letter's halves", () => {
    expect(TEXTS.toasts.SentHome("A".repeat(24))).toBe(`${"A".repeat(24)} sent you home.`);
    expect(TEXTS.toasts.SentHome("A".repeat(32))).toBe(`${"A".repeat(23)}… sent you home.`);
    expect(TEXTS.toasts.MadeInvited("Jauffre of Cloud Ruler Grandmaster")).toBe("Jauffre of Cloud Ruler… made their island invite only, so you are home.");
    expect(TEXTS.toasts.MadePrivate(`${"B".repeat(22)}😀😀😀`)).toBe(`${"B".repeat(22)}😀… made their island private, so you are home.`);
  });
});

describe("a saved group in words", () => {
  const group = (name) => ({ id: 1, name, cover: "", pieces: 2, size: [0, 0, 0] });

  it("offers the next number no group has as a new one's name", () => {
    expect(groups.defaultName([])).toBe("Group 1");
    expect(groups.defaultName([group("Gate"), group("Group 3")])).toBe("Group 4");
    expect(groups.defaultName([group("Group 2"), group("Group 3")])).toBe("Group 4");
  });

  it("says why what is selected is no group: too few, too many, groups not here yet, or full", () => {
    const ready = { ready: true, groups: [] };

    expect(groups.whyNotSave(2, ready)).toBe("");
    expect(groups.whyNotSave(250, ready)).toBe("");
    expect(groups.whyNotSave(1, ready)).toBe("Select 2 to 250 pieces");
    expect(groups.whyNotSave(312, ready)).toBe("312 selected, a group holds 250");
    expect(groups.whyNotSave(14, { ready: false, groups: [] })).toBe(TEXTS.precise.groupsUnread);
    expect(groups.whyNotSave(14, { ready: true, groups: Array.from({ length: 50 }, () => group("A")) })).toBe(TEXTS.precise.groupsFull(50));
  });

  it("finds a group by every word of its name, in any case", () => {
    const list = [group("Gatehouse bay"), group("Street lamp"), group("Gate tower")];

    expect(groups.searchGroups(list, "GATE").map((each) => each.name)).toEqual(["Gatehouse bay", "Gate tower"]);
    expect(groups.searchGroups(list, "gate tow").map((each) => each.name)).toEqual(["Gate tower"]);
    expect(groups.searchGroups(list, "")).toHaveLength(3);
  });
});

describe("a piece's name and size", () => {
  it.each([
    ["StoneWallBend01LR", "Stone Wall Bend 01 LR"],
    ["ARColumn01", "AR Column 01"],
    ["2WayFence", "2 Way Fence"],
    ["IronOutdoorLampPostYellow256", "Iron Outdoor Lamp Post Yellow 256"],
    ["ArenaINteriorWall01", "Arena Interior Wall 01"],
  ])("%s reads as %s", (key, name) => {
    expect(readableName(key)).toBe(name);
  });

  it("is in metres, finer for what is under a metre", () => {
    expect(formatSize([183, 50, 178])).toBe("1.8 x 0.50 x 1.8 m");
  });

  it("is set close for a tile's narrow line", () => {
    expect(formatSize([183, 50, 178], { tight: true })).toBe("1.8×0.50×1.8 m");
    expect(formatSize([0, 0, 0], { tight: true })).toBe("");
  });
});

describe("search", () => {
  const prepared = prepare(catalogue.pieces, catalogue.packs);

  it("takes every word, in any case, from the key, the description and the keywords", () => {
    const found = search(prepared, "", "BRAZIER metal");

    expect(found.length).toBeGreaterThan(0);
    expect(found.every((piece) => piece.text.includes("brazier") && piece.text.includes("metal"))).toBe(true);
  });

  it("stays within a pack", () => {
    expect(search(prepared, "ships", "").every((piece) => piece.p === "ships")).toBe(true);
    expect(search(prepared, "", "")).toHaveLength(prepared.length);
  });
});

describe("the bar", () => {
  it("starts as the starter bar and comes back as it was left", () => {
    const storage = fakeStorage();
    expect(loadBar(storage)).toEqual(STARTER_BAR);

    saveBar(withSlot(STARTER_BAR, 3, "Chair01"), storage);

    expect(loadBar(storage)[3]).toBe("Chair01");
  });

  it("is the starter bar when what was kept cannot be read", () => {
    expect(loadBar(fakeStorage({ "creative.bar.v1": "{not json" }))).toEqual(STARTER_BAR);
    expect(loadBar(null)).toEqual(STARTER_BAR);
  });

  it("always has nine slots", () => {
    expect(loadBar(fakeStorage({ "creative.bar.v1": JSON.stringify(["A", 5, null]) }))).toEqual(["A", "", "", "", "", "", "", "", ""]);
  });

  it("puts a piece in the picked slot, else the first empty one, else the first", () => {
    expect(findSlotFor(STARTER_BAR, 4)).toBe(4);
    expect(findSlotFor(withSlot(STARTER_BAR, 6, ""), -1)).toBe(6);
    expect(findSlotFor(STARTER_BAR, -1)).toBe(0);
  });
});

describe("how fast one flies", () => {
  it("is kept from one session to the next, and the usual pace before that", () => {
    const storage = fakeStorage();
    expect(loadPace(storage)).toBe(USUAL_PACE);

    savePace(150, storage);

    expect(loadPace(storage)).toBe(150);
  });

  it("is the usual pace where what was kept is none", () => {
    for (const kept of ["fast", "", "-50", "1.5", "99999"]) expect(loadPace(fakeStorage({ "creative.flightPace.v1": kept }))).toBe(USUAL_PACE);
    expect(loadPace(null)).toBe(USUAL_PACE);
  });

  it("goes by the game's usual pace, and is said as a piece's size is", () => {
    const pace = readFileSync(new URL("../../src/CyrodiilCreative.Common/Players/FlightPace.cs", import.meta.url), "utf8");
    expect(Number(/const int Usual = (\d+);/.exec(pace)[1])).toBe(USUAL_PACE);
    expect(paceHint(25).does).toBe("Speed 0.25x");
    expect(paceHint().does).toBe("Speed 1x");
  });
});

describe("the catalogue's chips", () => {
  const pieces = prepare([
    { k: "StoneWall01", m: "Stone Wall 01", p: "castle", c: "architecture/castle", d: "", w: "", s: [400, 30, 300], t: "", u: 3 },
    { k: "Chair01", m: "Chair 01", p: "upper", c: "furniture/upperclass", d: "", w: "", s: [45, 45, 90], t: "", r: "FURN", u: 900, g: "furniture" },
    { k: "CandleFat01", m: "Candle Fat 01", p: "general", c: "lights", d: "", w: "", s: [8, 8, 20], t: "", r: "LIGH", g: "lights" },
    { k: "fire.campfire", m: "Campfire Flames", p: "general", c: "fire", d: "", w: "fire", s: [0, 0, 0], t: "", r: "FIRE", g: "lights" },
    { k: "TreeOak", m: "Tree Oak", p: "wild", c: "trees", d: "", w: "", s: [600, 600, 1400], t: "", r: "TREE", u: 40, g: "plants" },
  ]);
  const keys = (found) => found.map((piece) => piece.k);

  it("narrow the pieces to a kind and to a size", () => {
    expect(keys(search(pieces, "", "", { kind: "lights" }))).toEqual(["CandleFat01", "fire.campfire"]);
    // A piece whose kind the file leaves unsaid is a structure.
    expect(keys(search(pieces, "", "", { kind: "structures" }))).toEqual(["StoneWall01"]);
    // A flame has no size: it is of no size's chip
    expect(keys(search(pieces, "", "", { size: "small" }))).toEqual(["CandleFat01"]);
    expect(keys(search(pieces, "", "", { size: "huge" }))).toEqual(["TreeOak"]);
    expect(keys(search(pieces, "", "", { kind: "furniture", size: "huge" }))).toEqual([]);
  });

  it("put the pieces in the order asked for: the catalogue's, most used in the game, by name, smallest first", () => {
    expect(Object.keys(TEXTS.sort.options)).toEqual(SORTS);
    expect(keys(search(pieces, "", ""))).toEqual(["StoneWall01", "Chair01", "CandleFat01", "fire.campfire", "TreeOak"]);
    expect(keys(search(pieces, "", "", { sort: "set" }))).toEqual(["StoneWall01", "Chair01", "CandleFat01", "fire.campfire", "TreeOak"]);
    expect(keys(search(pieces, "", "", { sort: "used" }))).toEqual(["Chair01", "TreeOak", "StoneWall01", "CandleFat01", "fire.campfire"]);
    expect(keys(search(pieces, "", "", { sort: "name" }))).toEqual(["fire.campfire", "CandleFat01", "Chair01", "StoneWall01", "TreeOak"]);
    // A piece of no known size comes last.
    expect(keys(search(pieces, "", "", { sort: "small" }))).toEqual(["CandleFat01", "Chair01", "StoneWall01", "TreeOak", "fire.campfire"]);
  });

  it("take an effect's size as the catalog says it looks, and put it after the measured pieces of that size", () => {
    const withEffects = prepare([
      { k: "TreeOak", m: "Tree Oak", p: "wild", c: "trees", d: "", w: "", s: [600, 600, 1400], t: "", r: "TREE", g: "plants" },
      { k: "fx.mist", m: "Mist", p: EFFECTS, c: "effects/environment", d: "", w: "", s: [0, 0, 0], t: "", r: "FX", g: "smoke", z: "large" },
      { k: "fx.glow", m: "Glow", p: EFFECTS, c: "effects/magic", d: "", w: "", s: [0, 0, 0], t: "", r: "FX", g: "magic", z: "small" },
      { k: "CandleFat01", m: "Candle Fat 01", p: "general", c: "lights", d: "", w: "", s: [8, 8, 20], t: "", r: "LIGH", g: "lights" },
      { k: "StoneWall01", m: "Stone Wall 01", p: "castle", c: "architecture/castle", d: "", w: "", s: [400, 30, 300], t: "", u: 3 },
    ]);

    expect(withEffects.map(sizeOf)).toEqual(["huge", "large", "small", "small", "large"]);
    expect(keys(search(withEffects, EFFECTS, "", { size: "small" }))).toEqual(["fx.glow"]);
    expect(keys(search(withEffects, "", "", { sort: "small" }))).toEqual(["CandleFat01", "fx.glow", "StoneWall01", "fx.mist", "TreeOak"]);
    // An effect has no measure to write.
    expect(formatSize(withEffects[1].s)).toBe("");
    expect(countChips(withEffects, EFFECTS, "")).toEqual({ kinds: { smoke: 1, magic: 1 }, sizes: { large: 1, small: 1 }, anyKind: 2, anySize: 2 });
  });

  it("count what each chip would show, as the set, the words and the other chip stand", () => {
    expect(countChips(pieces, "", "")).toEqual({ kinds: { structures: 1, furniture: 1, lights: 2, plants: 1 }, sizes: { large: 1, medium: 1, small: 1, "": 1, huge: 1 }, anyKind: 5, anySize: 5 });
    // In a set: its own alone.
    expect(countChips(pieces, "general", "").kinds).toEqual({ lights: 2 });
    // With a size picked the kinds count that size, and with a kind picked the sizes count that kind.
    expect(countChips(pieces, "", "", { size: "small" }).kinds).toEqual({ lights: 1 });
    expect(countChips(pieces, "", "", { kind: "lights" }).sizes).toEqual({ small: 1, "": 1 });
    expect(countChips(pieces, "", "", { kind: "lights", size: "huge" })).toMatchObject({ anyKind: 1, anySize: 2 });
    expect(countChips(pieces, "", "candle").anyKind).toBe(1);
  });

  it("name a piece of the catalogue's own by its name and give a flame no size", () => {
    expect(pieces[3].name).toBe("Campfire Flames");
    expect(formatSize(pieces[3].s)).toBe("");
  });
});

describe("the page's size", () => {
  it("follows the window: one rule alone sets the root's font size", () => {
    const css = readFileSync(new URL("../src/style.css", import.meta.url), "utf8").replace(/\/\*[^]*?\*\//g, "");
    const rules = [...css.matchAll(/([^{}]+)\{([^{}]*)\}/g)].map(([, selectors, body]) => ({ selectors: selectors.split(",").map((one) => one.trim()), body }));
    const onRoot = rules.filter((rule) => rule.selectors.some((one) => one === "html" || one === ":root") && /font(-size)?\s*:/.test(rule.body));

    expect(onRoot.map((rule) => rule.body.match(/font(-size)?\s*:\s*([^;]+)/)[2].trim())).toEqual(["calc(1.26vmin + 0.125vmax)"]);
  });
});

describe("a long grid", () => {
  it("has as many columns as fit, and one when none does", () => {
    expect(columnsThatFit(1000, 140)).toBe(7);
    expect(columnsThatFit(979, 140)).toBe(6);
    expect(columnsThatFit(50, 140)).toBe(1);
    expect(columnsThatFit(1000, 0)).toBe(1);
  });

  it("keeps the rows in view and some spare either side, and none past its ends", () => {
    const grid = { rowPx: 152, viewRows: 5, rowCount: 100, spare: 2 };

    expect(rowsInView({ ...grid, scrollTop: 0 })).toEqual({ from: 0, to: 7 });
    expect(rowsInView({ ...grid, scrollTop: 151 })).toEqual({ from: 0, to: 7 });
    expect(rowsInView({ ...grid, scrollTop: 152 * 10 })).toEqual({ from: 8, to: 17 });
    expect(rowsInView({ ...grid, scrollTop: 152 * 98 })).toEqual({ from: 96, to: 100 });
  });

  it("shows its first rows where nothing was measured", () => {
    expect(rowsInView({ scrollTop: 500, rowPx: 0, viewRows: 6, rowCount: 40, spare: 2 })).toEqual({ from: 0, to: 8 });
  });
});

describe("the islands to visit, in words", () => {
  const card = (state) => ({ name: "Valen", people: 0, ownerHere: false, ...state });

  it("say who is on an island: the owner here, away on another island or offline, and how many with them", () => {
    expect(visits.whoIsThere(card({ ownerHere: true, ownerOnline: true, people: 1 }))).toBe("Valen is here");
    expect(visits.whoIsThere(card({ ownerHere: true, ownerOnline: true, people: 3 }))).toBe("Valen is here, 3 on the island");
    expect(visits.whoIsThere(card({ ownerOnline: true }))).toBe("Valen is away");
    expect(visits.whoIsThere(card({ ownerOnline: true, people: 2 }))).toBe("Valen is away, 2 on the island");
    expect(visits.whoIsThere(card({}))).toBe("Valen is offline");
    expect(visits.whoIsThere(card({ people: 2 }))).toBe("Valen is offline, 2 on the island");
    expect(visits.whoIsThere(card({ name: "" }))).toBe("The owner is offline");
  });

  it("name an island for its owner, and an island while the server has no name", () => {
    expect(visits.islandName("Valen")).toBe("Valen's island");
    expect(visits.islandName("")).toBe(TEXTS.visits.someIsland);
  });

  // The owner's place is always kept.
  it("count an island full with 31 others on it, whether its owner is there or not", () => {
    const others = visits.MOST_ON_ISLAND - 1;
    expect(others).toBe(31);
    expect(visits.isFull(card({ people: others }))).toBe(true);
    expect(visits.isFull(card({ people: others, ownerHere: true }))).toBe(false);
    expect(visits.isFull(card({ people: others + 1, ownerHere: true }))).toBe(true);
  });

  it("find an island by every word of its owner's name", () => {
    const islands = [card({ name: "Valen" }), card({ name: "Jauffre of the Blades" })];

    expect(visits.searchIslands(islands, "  ").map((each) => each.name)).toEqual(["Valen", "Jauffre of the Blades"]);
    expect(visits.searchIslands(islands, "blades JAUF").map((each) => each.name)).toEqual(["Jauffre of the Blades"]);
  });

  it("say who came since the list before, and nobody for the first list of an island", () => {
    const before = [{ id: 4, name: "Martin" }];

    expect(visits.cameSince(null, before)).toEqual([]);
    expect(visits.cameSince(before, [...before, { id: 7, name: "Jauffre" }])).toEqual([{ id: 7, name: "Jauffre" }]);
    expect(visits.cameSince(before, [])).toEqual([]);
  });
});

describe("the guides' moments", () => {
  // A new owner on their own island as it stands, empty, with nothing else up.
  const HUD = { onIsland: true, rising: false, role: "owner", mayBuild: true, count: 0, menu: false, hidden: false, placings: 3, turns: 1 };
  // Nothing seen yet: the welcome is the first of the guides, and waits for none of them.
  const welcome = (change = {}) => guides.welcomeNow({ ready: true, seen: [], hud: HUD, ...change });

  it("bring the welcome to an owner on their own island who has not seen it, built on or not, before the choice of where to build", () => {
    expect(welcome()).toBe("show");
    expect(welcome({ hud: { ...HUD, count: 1 } })).toBe("show");
    expect(welcome({ hud: { ...HUD, count: 1842 } })).toBe("show");
    expect(welcome({ seen: ["welcome"] })).toBe("");
    expect(welcome({ ready: false })).toBe("");
    // Whether where to build was asked changes nothing of it
    expect(welcome({ seen: ["location"] })).toBe("show");
    expect(welcome({ seen: ["location"], hud: { ...HUD, location: "kvatch" } })).toBe("show");
  });

  it("ask where to build once the welcome was seen, on the owner's own island with no pieces that stands from scratch, and never over what was built", () => {
    const location = (change = {}) => guides.locationNow({ ready: true, seen: ["welcome"], hud: HUD, ...change });

    expect(location()).toBe("show");
    // Before the welcome it waits, and the welcome shows
    expect(location({ seen: [] })).toBe("wait");
    expect(guides.welcomeNow({ ready: true, seen: [], hud: HUD })).toBe("show");
    expect(location({ seen: ["welcome", "location"] })).toBe("");
    expect(location({ ready: false })).toBe("");
    // One who built, or whose island stands at a place, is never asked, the welcome seen or not
    for (const seen of [[], ["welcome"]]) {
      expect(location({ seen, hud: { ...HUD, count: 1 } })).toBe("");
      expect(location({ seen, hud: { ...HUD, location: "kvatch" } })).toBe("");
    }
    for (const hud of [{ onIsland: false }, { rising: true }, { role: "guest", mayBuild: false }, { menu: true }, { hidden: true }]) {
      expect(location({ hud: { ...HUD, ...hud } })).toBe("wait");
    }
    for (const up of ["catalogueOpen", "preciseOn", "cardUp", "moving", "photoOn"]) expect(location({ [up]: true })).toBe("wait");
  });

  it("hold the welcome while the island is not there, not theirs, or something else is up", () => {
    for (const hud of [{ onIsland: false }, { rising: true }, { role: "guest", mayBuild: false }, { role: "coBuilder" }, { menu: true }, { hidden: true }]) {
      expect(welcome({ hud: { ...HUD, ...hud } })).toBe("wait");
    }
    expect(welcome({ catalogueOpen: true })).toBe("wait");
    expect(welcome({ preciseOn: true })).toBe("wait");
    expect(welcome({ cardUp: true })).toBe("wait");
    expect(welcome({ photoOn: true })).toBe("wait");
    // An island moved from its panel is on its way: the game is about to load
    expect(welcome({ moving: true })).toBe("wait");
    // An island with pieces that is not theirs says nothing of what they built
    expect(welcome({ hud: { ...HUD, role: "guest", mayBuild: false, count: 400 } })).toBe("wait");
  });

  it("begin the checklist after the welcome and the choice of where to build, on the owner's own empty island, once", () => {
    const begins = (change = {}) => guides.checklistBegins({ ready: true, seen: ["welcome", "location"], hud: HUD, ...change });

    expect(begins()).toBe(true);
    expect(begins({ seen: [] })).toBe(false);
    expect(begins({ seen: ["location"] })).toBe(false);
    expect(begins({ seen: ["welcome", "location", "checklist"] })).toBe(false);
    expect(begins({ hud: { ...HUD, count: 2 } })).toBe(false);
    expect(begins({ hud: { ...HUD, role: "guest" } })).toBe(false);
    expect(begins({ cardUp: true })).toBe(false);
    expect(begins({ ready: false })).toBe(false);
  });

  it("hold the checklist while where to build is still to be asked, and while the island is on its way to the place chosen", () => {
    const begins = (change = {}) => guides.checklistBegins({ ready: true, seen: ["welcome"], hud: HUD, ...change });

    // The welcome is closed and the choice not made yet
    expect(begins()).toBe(false);
    // Made, or let go: where the builder stands
    expect(begins({ seen: ["welcome", "location"] })).toBe(true);
    // A place chosen: not before the game shows the island there
    expect(begins({ seen: ["welcome", "location"], moving: true })).toBe(false);
    expect(begins({ seen: ["welcome", "location"], hud: { ...HUD, location: "kvatch" } })).toBe(true);
    // An island that was given a place and never asked has nothing to wait for
    expect(begins({ hud: { ...HUD, location: "kvatch" } })).toBe(true);
  });

  it("tick a step on what was done since the checklist began", () => {
    const begun = { placings: 3, turns: 1 };

    expect(guides.checklistSteps(begun, HUD, false)).toEqual([
      { id: "place", done: false },
      { id: "turn", done: false },
      { id: "catalogue", done: false },
    ]);
    expect(guides.checklistSteps(begun, { ...HUD, placings: 4, turns: 2 }, true).map((step) => step.done)).toEqual([true, true, true]);
    expect(guides.CHECKLIST_STEPS.filter((step) => !TEXTS.guides.checklist.steps[step])).toEqual([]);
  });

  it("say the welcome in plain words", () => {
    // In plain words: no measures, no counts, none of the mode's own names for its parts
    const words = TEXTS.guides.welcome.pages().flatMap((page) => page.steps.flat()).filter((part) => typeof part === "string").join(" ");
    expect(words).not.toMatch(/\d|metres|slab|catalogue|precise|gizmo/i);
  });

  it("give every page of a guide a title and three steps", () => {
    for (const pages of [TEXTS.guides.welcome.pages(), TEXTS.guides.precise.pages()]) {
      expect(pages.length).toBeGreaterThan(0);
      for (const page of pages) {
        expect(page.title).toBeTruthy();
        expect(page.steps).toHaveLength(3);
      }
    }
  });
});
