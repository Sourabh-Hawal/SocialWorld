import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";

const apiTarget = process.env.VITE_API_TARGET ?? "https://localhost:7443";

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      "/api": {
        target: apiTarget,
        changeOrigin: true,
        secure: false,
      },
      "/hubs": {
        target: apiTarget,
        changeOrigin: true,
        secure: false,
        ws: true,
      },
    },
  },
  // Public production bundles do not need to ship source maps. They can be
  // enabled explicitly for an owner-approved private diagnostic build.
  build: { sourcemap: process.env.VITE_BUILD_SOURCEMAP === "true" },
});
