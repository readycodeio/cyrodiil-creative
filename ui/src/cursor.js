// The game hands every page its mouse cursor each tick while it draws one, by calling window.__readym_cursor with the
// cursor's place on the page, and once with (-1, -1) when the cursor goes. The game draws a cursor exactly while one
// of its own menus is up, and tells a mod nothing else about them, so this is how building knows to keep its hands
// off the mouse meanwhile. The platform puts a function of its own under that name, before or after the page's script
// runs, so the name is taken over: whatever is put there is kept and still called.
const GONE = -1;

export function watchGameCursor(report, target = window) {
  let platform = target.__readym_cursor;
  let shown = false;

  function relay(x, y) {
    const now = !(x === GONE && y === GONE);
    if (now !== shown) {
      shown = now;
      report(now);
    }

    return typeof platform === "function" ? platform.call(this, x, y) : undefined;
  }

  Object.defineProperty(target, "__readym_cursor", {
    configurable: true,
    get: () => relay,
    set: (handler) => {
      platform = handler;
    },
  });
}
