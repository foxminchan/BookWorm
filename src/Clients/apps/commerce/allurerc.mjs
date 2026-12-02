import path from "node:path";
import { fileURLToPath } from "node:url";

import { defineConfig } from "allure";
import { qualityGateDefaultRules } from "allure/rules";

import {
  createAppAllureConfig,
  createFrontendEnvironments,
} from "@workspace/allure-config";
import { getFrontendCoverageVariables } from "@workspace/allure-config/coverage";

const configDir = path.dirname(fileURLToPath(import.meta.url));
const coverageVariables = getFrontendCoverageVariables(
  path.join(configDir, "coverage", "coverage-summary.json"),
  {
    reportUrl:
      "https://foxminchan.github.io/BookWorm/reports/coverage/commerce/",
  },
);

export default defineConfig(
  createAppAllureConfig({
    reportName: "Commerce Test Report",
    enricherOptions: {
      scope: "commerce",
      defaultEpic: "Commerce",
    },
    variables: {
      Application: "@bookworm/commerce",
      Framework: "Next.js 16 / React 19",
      "Unit Runner": "Vitest + Happy DOM + MSW",
      ...coverageVariables,
    },
    environments: createFrontendEnvironments({
      featuresScope: "Account, Basket, Checkout & Orders",
      componentsScope: "Commerce Zone Shell & Skeletons",
      coreName: "Proxy & Utilities",
      coreScope: "Auth Proxy, Query Client & Utils",
      coreSegments: ["lib", "utils"],
      e2eScope: "Commerce Journey Scenarios",
      includeFuzz: false,
    }),
    qualityGateRules: qualityGateDefaultRules,
  }),
);
