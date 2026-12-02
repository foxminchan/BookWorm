import { defineConfig, devices } from "@playwright/test";
import { defineBddConfig } from "playwright-bdd";

import { createPlaywrightConfig } from "@workspace/app-config/playwright";

const testDir = defineBddConfig({
  features: "e2e/features/**/*.feature",
  steps: "e2e/steps/**/*.ts",
});

export default defineConfig(
  createPlaywrightConfig({
    testDir,
    epic: "Commerce",
    application: "@bookworm/commerce",
    defaultPort: 3001,
    desktopChromeDevice: devices["Desktop Chrome"],
  }),
);
