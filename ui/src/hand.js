// What the hand holds, as the HUD says it: the chips of its settings over the bar, and the few words at the crosshair.
// The numbers are the game's (the Hud message, bridge.js), the words texts.js's.
import { stepMetres } from "./buildGrid.js";
import { findPiece, nameWithPart } from "./pieces.js";
import { TEXTS } from "./texts.js";

// What kind of thing the hand holds: a saved group, a piece (of the bar, or one of the island being moved), or nothing.
export function handKind(hud) {
  if (hud.group) return "group";
  return hud.held ? "piece" : "empty";
}

// Whether Q and E turn the piece round another line than the upright one.
const tilting = (hud) => Boolean(TEXTS.chips.tilt.values[hud.axis]);

// Whether anything of the piece itself differs from plain: its height, its size or its tilt. R held sets all of it
// plain again (BuildTool.Straighten), and nothing of a group, which R does not touch.
export function pieceDiffers(hud) {
  return handKind(hud) === "piece" && (hud.lift !== 0 || hud.scale !== 1 || Boolean(hud.tipped) || tilting(hud));
}

// The chips over the bar, in their order: { id, keys, name, value, lit, plain }. The grid's first, plain (it is never
// lit, and has no frame to light): it holds for whatever the hand takes next. Then what applies to what the hand
// holds: for a piece how it attaches to a surface, its height (while Alt holds it, the height it is locked at), its
// size, and its tilt while it has one; for a group, which stands upright at its pieces' own sizes, its height alone;
// for an empty hand nothing.
export function handChips(hud) {
  const { grid, snap, height, size, tilt } = TEXTS.chips;
  const step = hud.grid > 0 ? TEXTS.gridPicker.metres(stepMetres(hud.grid)) + (hud.gridLines === false ? grid.linesHidden : "") : grid.off;
  const chips = [{ id: "grid", keys: grid.keys, name: grid.name, value: step, lit: false, plain: true }];
  const kind = handKind(hud);
  if (kind === "empty") return chips;

  const lifted = height.value(hud.lift);
  const heightChip = { id: "height", keys: height.keys, name: height.name, value: hud.locked ? height.locked(height.value(hud.level ?? 0)) : lifted, lit: hud.lift !== 0 || Boolean(hud.locked) };
  if (kind === "group") return [...chips, heightChip];

  const surface = snap.values[hud.surface] ? hud.surface : "Off";
  chips.push({ id: "snap", keys: snap.keys, name: snap.name, value: snap.values[surface], lit: surface !== "Off" });
  chips.push(heightChip);
  chips.push({ id: "size", keys: size.keys, name: size.name, value: size.value(hud.scale), lit: hud.scale !== 1 });
  if (tilting(hud)) chips.push({ id: "tilt", keys: tilt.keys, name: tilt.name, value: tilt.values[hud.axis], lit: true });
  else if (hud.tipped) chips.push({ id: "tilt", keys: tilt.keys, name: tilt.tilted, value: "", lit: true });
  return chips;
}

// The words just above the crosshair: the values of what the hand holds that differ from plain, "" for none. A
// group's height alone; a piece's height, size and tilt.
export function differsLine(hud) {
  const kind = handKind(hud);
  if (kind === "empty") return "";
  const values = [];
  if (hud.lift !== 0) values.push(TEXTS.chips.height.value(hud.lift));
  if (kind === "piece") {
    if (hud.scale !== 1) values.push(TEXTS.chips.size.value(hud.scale));
    if (hud.tipped) values.push(TEXTS.differs.tilted);
    else if (tilting(hud)) values.push(TEXTS.differs.tilts[hud.axis]);
  }
  return TEXTS.differs.join(values);
}

// The name of the piece of the island the aim is on, with the part of its set where it is of one ("Rock 01, West
// Weald"), "" for none: the game says its key (aimed) only while the buttons would act on it.
export function aimedName(catalogue, hud) {
  return hud.aimed ? nameWithPart(findPiece(catalogue, hud.aimed)) : "";
}
