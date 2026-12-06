import { createApp } from "vue";
import App from "./App.vue";
import { createBridge } from "./bridge.js";
import "./fonts.css";
import "./style.css";

async function start() {
  if (import.meta.env.DEV && !window.readym) {
    // No game behind the page in a browser: a stand-in for it, and a sky to see the page against.
    const { installReadym } = await import("./dev/readym.js");
    const { pretendGame } = await import("./dev/pretend.js");
    await import("./dev/preview.css");
    document.documentElement.classList.add("preview");
    pretendGame(installReadym());
  }

  createApp(App, { bridge: createBridge(window.readym) }).mount("#root");
}

start();
