import { defineConfig } from "allure";
import { qualityGateDefaultRules } from "allure/rules";

import { createFrontendAppAllureConfig } from "@workspace/allure-config";

export default defineConfig(
  createFrontendAppAllureConfig({
    configUrl: import.meta.url,
    scope: "backoffice",
    reportName: "Backoffice Test Report",
    defaultEpic: "Backoffice",
    variables: {
      Framework: "Next.js 16 / React 19",
      "Unit Runner": "Vitest + Happy DOM + MSW",
      "E2E Runner": "Playwright BDD + Chromium",
    },
    environments: {
      featuresScope: "Books, Orders, Customers, Overview, Reviews",
      componentsScope: "Dashboard Layout, Tables, Dialogs & Guards",
      coreName: "Hooks & Core Utilities",
      coreScope: "Hooks, API Client, Lib, Factories & Utils",
      coreSegments: ["hooks", "lib", "utils", "factories"],
      e2eScope: "BDD Backoffice Admin Scenarios",
    },
    qualityGateRules: qualityGateDefaultRules,
  }),
);
