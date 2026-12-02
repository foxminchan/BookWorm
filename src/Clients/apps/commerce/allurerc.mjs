import { defineConfig } from "allure";
import { qualityGateDefaultRules } from "allure/rules";

import { createFrontendAppAllureConfig } from "@workspace/allure-config";

export default defineConfig(
  createFrontendAppAllureConfig({
    configUrl: import.meta.url,
    scope: "commerce",
    reportName: "Commerce Test Report",
    defaultEpic: "Commerce",
    variables: {
      Framework: "Next.js 16 / React 19",
      "Unit Runner": "Vitest + Happy DOM + MSW",
    },
    environments: {
      featuresScope: "Account, Basket, Checkout & Orders",
      componentsScope: "Commerce Zone Shell & Skeletons",
      coreName: "Proxy & Utilities",
      coreScope: "Auth Proxy, Query Client & Utils",
      coreSegments: ["lib", "utils"],
      e2eScope: "Commerce Journey Scenarios",
      includeFuzz: false,
    },
    qualityGateRules: qualityGateDefaultRules,
  }),
);
