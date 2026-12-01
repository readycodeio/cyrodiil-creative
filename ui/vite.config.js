import vue from "@vitejs/plugin-vue";
import { defineConfig } from "vite";

export default defineConfig({
  // Relative, because the game serves the page from readym://creative/index.html.
  base: "./",
  plugins: [vue()],
  server: { host: "127.0.0.1", port: 5183, strictPort: true },
  build: {
    outDir: "dist",
    emptyOutDir: true,
    // The page may load nothing but its own files.
    assetsInlineLimit: 0,
    // The catalogue's data is one chunk of about 3 MB, loaded from the player's own disk.
    chunkSizeWarningLimit: 4000,
  },
  test: {
    environment: "jsdom",
    include: ["tests/**/*.test.js"],
  },
});
