// The building grid as the page shows it. Its numbers are the game half's (BuildGrid.cs): a test holds the two
// together ("the page beside the server" in tests/data.test.js).

// A tile, in centimetres: 128 of the game's units, each 100 / 70 of a centimetre.
export const TILE_CENTIMETRES = (128 * 100) / 70;

// The grid's sizes as steps a tile, from the coarsest to the finest.
export const GRID_SIZES = [0.5, 1, 2, 4, 8];

// How long a step of the grid is, in metres as a builder reads them: to a tenth from half a metre up, to a hundredth
// under it, where a tenth would give two sizes one number.
export function stepMetres(stepsPerTile) {
  const metres = TILE_CENTIMETRES / stepsPerTile / 100;
  const places = metres >= 0.5 ? 10 : 100;
  return Math.round(metres * places) / places;
}
