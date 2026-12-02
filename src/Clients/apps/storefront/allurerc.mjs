import { defineConfig } from "allure";
import { qualityGateDefaultRules } from "allure/rules";

import { createFrontendAppAllureConfig } from "@workspace/allure-config";

export default defineConfig(
  createFrontendAppAllureConfig({
    configUrl: import.meta.url,
    scope: "storefront",
    reportName: "Storefront Test Report",
    defaultEpic: "Storefront",
    variables: {
      Framework: "Next.js 16 / React 19 / CopilotKit",
      "Unit Runner": "Vitest + Happy DOM + MSW + fast-check",
      "E2E Runner": "Playwright BDD + Chromium",
    },
    environments: {
      featuresScope: "Account, Basket, Catalog, Home, Ordering, Rating",
      componentsScope: "Storefront Shell, AI Copilot & A2UI Widgets",
      coreName: "Hooks, Atoms & Utilities",
      coreScope: "Hooks, Jotai Atoms, WebMCP, Lib & Utils",
      coreSegments: ["hooks", "atoms", "lib", "utils"],
      e2eScope: "BDD Customer Journey Scenarios",
      includeFuzz: true,
    },
    qualityGateRules: qualityGateDefaultRules,
  }),
);
