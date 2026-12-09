import path from "node:path";
import { fileURLToPath } from "node:url";

import { getFrontendCoverageVariables } from "../coverage/frontend.mjs";
import {
  defaultCategoriesConfig,
  defaultFlakyDetectionConfig,
} from "../enricher/defaults.mjs";
import {
  hasFeatureIntegrationSegment,
  hasPathSegment,
  isE2ETest,
} from "../enricher/label-utils.mjs";

const defaultEnricherPluginPath = fileURLToPath(
  new URL("../../allure-enricher.mjs", import.meta.url),
);

export const createFrontendEnvironments = ({
  featuresScope,
  componentsScope,
  coreName,
  coreScope,
  coreSegments,
  e2eScope,
  includeFuzz = false,
}) => {
  const environments = {
    features: {
      name: "Domain Features",
      variables: {
        Layer: "Integration",
        Scope: featuresScope,
        Runner: "Vitest + MSW + TanStack Query",
      },
      matcher: ({ labels }) =>
        !isE2ETest(labels) &&
        hasPathSegment(labels, "features") &&
        hasFeatureIntegrationSegment(labels),
    },
    components: {
      name: "UI Components",
      variables: {
        Layer: "Unit",
        Scope: componentsScope,
        Runner: "Vitest + Testing Library",
      },
      matcher: ({ labels }) =>
        !isE2ETest(labels) &&
        (hasPathSegment(labels, "components") ||
          (hasPathSegment(labels, "features") &&
            !hasFeatureIntegrationSegment(labels))),
    },
    core: {
      name: coreName,
      variables: {
        Layer: "Unit",
        Scope: coreScope,
        Runner: "Vitest",
      },
      matcher: ({ labels }) =>
        !isE2ETest(labels) &&
        coreSegments.some((segment) => hasPathSegment(labels, segment)),
    },
  };

  if (includeFuzz) {
    environments.fuzz = {
      name: "Property & Fuzz Tests",
      variables: {
        Layer: "Unit",
        Scope: "Property-Based Invariants & Fuzzing",
        Runner: "Vitest + fast-check",
      },
      matcher: ({ labels }) =>
        !isE2ETest(labels) && hasPathSegment(labels, "fuzz"),
    };
  }

  environments.e2e = {
    name: "E2E (Playwright BDD)",
    variables: {
      Layer: "E2E",
      Scope: e2eScope,
      Runner: "Playwright + Chromium",
    },
    matcher: ({ labels }) => isE2ETest(labels),
  };

  return environments;
};

export const createAppAllureConfig = ({
  reportName,
  enricherPluginPath = defaultEnricherPluginPath,
  enricherOptions,
  variables,
  environments,
  qualityGateRules,
}) => ({
  name: reportName,
  output: "allure-report",
  historyPath: "./.allure/history.jsonl",
  historyLimit: 20,
  flakyDetection: defaultFlakyDetectionConfig,
  defaultLabels: {
    severity: "normal",
    owner: "BookWorm Engineering",
  },
  variables,
  environments,
  categories: defaultCategoriesConfig,
  plugins: {
    enricher: {
      import: enricherPluginPath,
      options: enricherOptions,
    },
    awesome: {
      options: {
        singleFile: true,
        reportLanguage: "en",
        reportName,
        groupBy: ["parentSuite", "suite", "subSuite"],
      },
    },
    log: {
      options: {
        groupBy: "none",
        filter: ({ status }) => status === "failed" || status === "broken",
      },
    },
    dashboard: {
      options: {
        reportName,
        reportLanguage: "en",
      },
    },
  },
  qualityGate: {
    rules: [
      {
        maxFailures: 0,
        fastFail: true,
      },
    ],
    use: [...qualityGateRules],
  },
});

export const createFrontendAppAllureConfig = ({
  configUrl,
  scope,
  reportName,
  defaultEpic,
  variables,
  environments,
  qualityGateRules,
}) => {
  const configDir = path.dirname(fileURLToPath(configUrl));
  const coverageVariables = getFrontendCoverageVariables(
    path.join(configDir, "coverage", "coverage-summary.json"),
    {
      reportUrl: `https://foxminchan.github.io/BookWorm/reports/coverage/${scope}/`,
    },
  );

  return createAppAllureConfig({
    reportName,
    enricherOptions: {
      scope,
      defaultEpic,
    },
    variables: {
      Application: `@bookworm/${scope}`,
      ...variables,
      ...coverageVariables,
    },
    environments: createFrontendEnvironments(environments),
    qualityGateRules,
  });
};
