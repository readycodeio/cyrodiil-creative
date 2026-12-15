// Pictures of the page in a browser, with the stand-in game of src/dev behind it: one for each scenario and screen
// size, into test-results/shots. For looking at by eye after a change of the page.
//
//   npm run shots                      every scenario at 1920x1080
//   npm run shots -- all               every scenario at every size
//   npm run shots -- 1366x768          every scenario at the sizes named alone
//   npm run shots -- photo photofocus  the scenarios named alone ("building" for the one with no name)
import { mkdirSync } from "node:fs";
import { fileURLToPath } from "node:url";
import { chromium } from "@playwright/test";
import { createServer } from "vite";

const SCENARIOS = [
  "",
  "changed",
  "moved",
  "placed",
  "crowded",
  "keys",
  "overviewkeys",
  "guestkeys",
  "flying",
  "overview",
  "removing",
  "worldaim",
  "clearing",
  "surroundings",
  "nosurroundings",
  "clearisland",
  "clearingisland",
  "arriving",
  "catalogue",
  "setkind",
  "searching",
  "flatchips",
  "nothing",
  "sorted",
  "effects",
  "effectkind",
  "handpart",
  "island",
  "weather",
  "hour",
  "ground",
  "size",
  "location",
  "locations",
  "moving",
  "places",
  "elsewhere",
  "beside",
  "choose",
  "chooseall",
  "arrived",
  "backups",
  "saving",
  "replacing",
  "broughtback",
  "refused",
  "access",
  "makeprivate",
  "senthome",
  "visit",
  "novisit",
  "invite",
  "invited",
  "visitor",
  "travelled",
  "return",
  "returnaway",
  "away",
  "awaybuilding",
  "cobuilder",
  "favourites",
  "recent",
  "nofavourites",
  "groups",
  "nogroups",
  "stamping",
  "stampfull",
  "savegroup",
  "rising",
  "idle",
  "full",
  "gridpicker",
  "gridpickeroff",
  "empty",
  "precise",
  "turning",
  "welcome",
  "guideagain",
  "preciseguide",
  "checklist",
  "photo",
  "photofocus",
  "cominghome",
  "longname",
  "gamemenu",
];
const EVERY_SIZE = [[1920, 1080], [1366, 768], [1280, 1024], [2560, 1080], [3440, 1440]];
const namedSizes = process.argv
  .slice(2)
  .map((argument) => /^(\d+)x(\d+)$/.exec(argument))
  .filter((match) => match !== null)
  .map((match) => [Number(match[1]), Number(match[2])]);
const SIZES = process.argv.includes("all") ? EVERY_SIZE : namedSizes.length > 0 ? namedSizes : [[1920, 1080]];

// The scenarios named on the command line, or all of them.
const named = process.argv.slice(2).map((name) => (name === "building" ? "" : name)).filter((name) => SCENARIOS.includes(name));
const scenarios = named.length > 0 ? named : SCENARIOS;

// Long enough for the catalogue's data and the first pictures to arrive.
const SETTLE_MS = 2500;

const root = fileURLToPath(new URL("..", import.meta.url));
const out = fileURLToPath(new URL("../test-results/shots/", import.meta.url));
mkdirSync(out, { recursive: true });

const server = await createServer({ root, logLevel: "error" });
await server.listen();
const address = server.resolvedUrls.local[0];
const browser = await chromium.launch();

try {
  for (const [width, height] of SIZES) {
    const page = await browser.newPage({ viewport: { width, height } });
    for (const scenario of scenarios) {
      await page.goto("about:blank");
      await page.goto(`${address}#${scenario}`);
      await page.waitForTimeout(SETTLE_MS);
      await page.waitForLoadState("networkidle");
      const file = `${out}${scenario || "building"}-${width}x${height}.png`;
      await page.screenshot({ path: file });
      console.log(file);
    }

    await page.close();
  }
} finally {
  await browser.close();
  await server.close();
}
