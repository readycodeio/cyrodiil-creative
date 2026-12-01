// The Remaster's own fires: a Niagara system each, which the game plays where the piece stands. The game shows
// Oblivion's fire forms with prefabs of its own and not as their 2006 effects, so the systems are the pieces. Each is
// walked through and brings a light of the catalogue's own (red, green, blue, and its reach in centimetres), since an
// effect lights nothing by itself. A key is forever: never rename one.
const FOLDER = "/Game/Art/FX/Environment/";
const GLOW = [255, 150, 60];

export const LIGHTS_PACK = "lights";

export const FIRES = [
  { k: "fire.brazier", m: "Brazier Fire", system: "NS_FireBrazier", reach: 700, d: "Flames for a brazier's bowl, which the game ships empty." },
  { k: "fire.campfire", m: "Campfire Flames", system: "NS_Static_Campfire_01", reach: 900, d: "The flames of a campfire, to stand over a ring of stones or a pile of logs." },
  { k: "fire.bonfire", m: "Bonfire", system: "NS_Static_Bonfire_Big_01", reach: 1500, d: "A big fire that lights a whole yard." },
  { k: "fire.fireplace", m: "Fireplace Fire", system: "NS_Static_Fireplace", reach: 800, d: "The fire of a hearth, to stand inside a fireplace." },
  { k: "fire.ground", m: "Fire on the Ground", system: "NS_Static_GroundFire_01", reach: 600, d: "A low fire burning on the bare ground." },
  { k: "fire.torch", m: "Torch Flame", system: "NS_Static_Torch_01", reach: 500, d: "The flame of a torch, for a sconce or a torch on a wall." },
  { k: "fire.candle", m: "Candle Flame", system: "NS_Static_Candle_01", reach: 250, d: "A small flame for a candle." },
].map((fire) => ({
  k: fire.k,
  m: fire.m,
  a: `${FOLDER}${fire.system}.${fire.system}`,
  d: fire.d,
  light: [...GLOW, fire.reach],
}));
