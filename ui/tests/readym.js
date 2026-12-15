// The game for a test: game.emit(name, ...args) plays it, and game.readSent(name) is what the page sent under a name,
// each call's arguments in order.
export function createGame() {
  const handlers = new Map();
  const sent = [];

  const readym = new Proxy(
    {
      on(name, handler) {
        handlers.set(name, handler);
      },
    },
    {
      get(target, property) {
        if (property in target) return target[property];
        if (typeof property !== "string" || !property.startsWith("send")) return undefined;
        return (...args) => sent.push({ name: property.slice("send".length), args });
      },
    },
  );

  return {
    readym,
    emit: (name, ...args) => handlers.get(name)?.(...args),
    readSent: (name) => sent.filter((each) => each.name === name).map((each) => each.args),
  };
}

export const HUD = {
  building: true,
  onIsland: true,
  mayBuild: true,
  weather: "",
  standing: 312,
  rising: false,
  size: "",
  sizes: [
    { key: "small", side: 64, outside: 0 },
    { key: "", side: 128, outside: 0 },
    { key: "large", side: 192, outside: 0 },
  ],
  flying: true,
  pace: 100,
  slot: 1,
  held: "StoneWall01",
  count: 312,
  most: 2000,
  grid: 1,
  axis: "Yaw",
  scale: 1,
  lift: 0,
  locked: false,
  fits: true,
};
