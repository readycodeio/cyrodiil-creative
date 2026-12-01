// The arithmetic of a long grid of which only the rows in view are in the page.

// How many columns of this pitch fit the width, one at the least.
export function columnsThatFit(widthPx, pitchPx) {
  return pitchPx > 0 ? Math.max(1, Math.floor(widthPx / pitchPx)) : 1;
}

// The rows to keep in the page: those in view, and some spare above and below so a scroll shows no gap. From the first
// kept row up to, not with, the last.
export function rowsInView({ scrollTop, rowPx, viewRows, rowCount, spare }) {
  const first = rowPx > 0 ? Math.floor(scrollTop / rowPx) : 0;
  return { from: Math.max(0, first - spare), to: Math.min(rowCount, first + viewRows + spare) };
}
