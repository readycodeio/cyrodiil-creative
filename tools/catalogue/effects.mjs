// The game's visual effects that keep playing where they stand: fireflies, mist, smoke, sparks, glows, falling water.
// Each is a Niagara system of the asset catalog's bundle (its effects.json), which the game plays as a piece of its own
// as it does the fires (fires.mjs). Only one with a picture, that plays on and on, and that stands by itself (not one
// made to burn on a character's body). A key is "fx." and the catalog's slug, and is forever: never rename one.
import { existsSync, readFileSync } from "node:fs";
import { join, resolve } from "node:path";

export const EFFECTS_PACK = "effects";

// A developer's test, and a decal, which paints a surface it is laid on and shows nothing standing by itself.
const LEFT_OUT = /test|decal/i;

// The words of a system's name every one shares, or that say nothing to a builder.
const NAME_NOISE = /^(NS|Static|Dynamic)$/i;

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
      w: [...(effect.keywords ?? []), ...(effect.look?.kind ?? []), ...(effect.tags ?? []), "effect"].join(" "),
      // The catalog serves its pictures of effects from the root of its site, not from the folder of the props'.
      t: `/media/${effect.poster}`,
    }));
}
