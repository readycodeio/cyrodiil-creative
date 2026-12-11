// The game's visual effects that keep playing where they stand: fireflies, mist, smoke, sparks, glows, falling water.
// Each is a Niagara system of the asset catalog's bundle (its effects.json), which the game plays as a piece of its own
// as it does the fires (fires.mjs). Only one with a picture, that plays on and on, and that stands by itself (not one
// made to burn on a character's body). A key is "fx." and the catalog's slug, and is forever: never rename one.
import { existsSync, readFileSync } from "node:fs";
import { join, resolve } from "node:path";

// A developer's test, and a decal, which paints a surface it is laid on and shows nothing standing by itself.
const LEFT_OUT = /test|decal/i;

// The words of a system's name every one shares, or that say nothing to a builder.
const NAME_NOISE = /^(NS|Static|Dynamic)$/i;

// The effects stand in the Pieces window in a place of their own, beside the sets and none of them: an effect is from
// no place of the game's, and is no kind of piece.
export const EFFECTS_PACK = { id: "effects", name: "Effects" };

// What an effect shows, in the order of the page's chips. The catalog says of each what it looks like, in its own
// words and the most telling first (its "look.kind", read from a recording of the effect): the first of them that is
// one of ours says the effect's kind. A word of the catalog's that says a colour of other things and no kind by
// itself (frost, shadow) is in no list, so that a frost mist is a mist.
export const EFFECT_KINDS = ["fire", "smoke", "water", "dust", "wildlife", "magic", "portals"];
const KIND_OF = new Map(Object.entries({
  fire: ["fire", "embers"],
  smoke: ["smoke", "steam", "poison"],
  water: ["water", "blood"],
  dust: ["dust", "sparks", "leaves"],
  wildlife: ["insects"],
  magic: ["magic glow", "holy light", "beam", "shock", "lightning", "aura", "ward"],
  portals: ["portal"],
}).flatMap(([kind, words]) => words.map((word) => [word, kind])));

// What the catalog's words do not say: a school of fish, which it calls "other".
const KIND_BY_SLUG = new Map([["static-smallfishes-01", "wildlife"]]);

// What is left is a glow of some magic: an orb of ice, a ball of shadow.
const PLAIN_EFFECT_KIND = "magic";

export const effectKind = (slug, looks = []) =>
  KIND_BY_SLUG.get(slug) ?? looks.map((look) => KIND_OF.get(look)).find(Boolean) ?? PLAIN_EFFECT_KIND;

// How big an effect looks, which the catalog says in words ("hand-sized") and not in metres, as the size of pieces
// (SIZES in the page's pieces.js) a builder would stand it among. An effect of no known size says none.
const SIZE_OF = new Map([["tiny", "small"], ["hand-sized", "small"], ["body-sized", "medium"], ["room-sized", "large"], ["huge", "huge"]]);

// What a builder may call an effect, for the search.
const SEARCHED_AS = "effect effects vfx fx particle particles";

// "NS_Static_WaterStream_01" reads "Water Stream 01".
export const effectName = (system) => {
  const words = system.split("_").filter((word) => word && !NAME_NOISE.test(word))
    .flatMap((word) => word.replace(/([a-z])([A-Z])/g, "$1 $2").split(" "))
    .map((word) => word.charAt(0).toUpperCase() + word.slice(1));
  return words.join(" ") || system;
};

// The effects as pieces, leaving out those whose system the catalogue stands already (a fire).
export function readEffects(bundle, takenAssets) {
  const path = join(resolve(bundle), "effects.json");
  if (!existsSync(path))
    throw new Error(`No effects.json in ${resolve(bundle)}: the catalogue's effects come from it.`);

  const effects = JSON.parse(readFileSync(path, "utf8")).effects;
  if (!Array.isArray(effects))
    throw new Error('effects.json holds no list of effects under "effects".');

  const taken = new Set([...takenAssets].map((asset) => asset.toLowerCase()));
  return effects
    .filter((effect) => !effect.template && !effect.debug && effect.poster && effect.slug && effect.path)
    .filter((effect) => effect.look?.plays === "loop" && ["none", "ground"].includes(effect.look?.attachedTo))
    .filter((effect) => !LEFT_OUT.test(effect.path) && !LEFT_OUT.test((effect.category ?? []).join(" ")))
    .filter((effect) => !taken.has(effect.path.toLowerCase()))
    .map((effect) => ({
      k: `fx.${effect.slug}`,
      m: effectName(effect.name ?? effect.slug),
      a: effect.path,
      c: ["effects", ...(effect.category ?? [])].join("/"),
      d: effect.description ?? "",
      w: [...(effect.keywords ?? []), ...(effect.look?.kind ?? []), ...(effect.tags ?? []), SEARCHED_AS].join(" "),
      // The catalog serves its pictures of effects from the root of its site, not from the folder of the props'.
      t: `/media/${effect.poster}`,
      // The effect playing, a few seconds that go round: the page shows it in a tile under the mouse.
      ...(effect.video?.webm ? { v: `/media/${effect.video.webm}` } : {}),
      g: effectKind(effect.slug, effect.look?.kind),
      ...(SIZE_OF.has(effect.look?.size) ? { z: SIZE_OF.get(effect.look.size) } : {}),
    }));
}
