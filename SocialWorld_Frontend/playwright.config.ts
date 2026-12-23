import { defineConfig, devices } from "@playwright/test";

export default defineConfig({
  testDir: "./src/e2e",
  expect: { timeout: 20_000 },
  use: { baseURL: "http://localhost:5173", ignoreHTTPSErrors: true, trace: "retain-on-failure" },
  webServer: [
    {
      command: "dotnet run --no-build --project ../SocialWorld_Backend/src/SocialWorld.Api/SocialWorld.Api.csproj --launch-profile https",
      url: "https://localhost:7443/api/health/ready",
      reuseExistingServer: true,
      ignoreHTTPSErrors: true,
      timeout: 180_000,
      // One long-lived API serves every sequential browser journey from the same client address.
      // Raise only this local harness budget; production defaults in appsettings stay at 120/12/30 per window.
      env: {
        ASPNETCORE_ENVIRONMENT: "Development",
        DOTNET_ROLL_FORWARD: "LatestPatch",
        "RateLimiting__PermitLimit": "5000",
        "RateLimiting__AuthPermitLimit": "2000",
        "RateLimiting__MediaPermitLimit": "500",
      },
    },
    {
      command: ".\\.tools\\node-v24.22.1-win-x64\\node.exe .\\node_modules\\vite\\bin\\vite.js --host localhost --port 5173",
      url: "http://localhost:5173",
      reuseExistingServer: true,
      timeout: 120_000,
    },
  ],
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
});
