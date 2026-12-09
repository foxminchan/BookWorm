export const SPECIAL_TOKENS = new Map([
  ["a11y", "Accessibility"],
  ["a2ui", "A2UI"],
  ["ai", "AI"],
  ["api", "API"],
  ["bdd", "BDD"],
  ["bo", "Backoffice"],
  ["ci", "CI"],
  ["crud", "CRUD"],
  ["db", "DB"],
  ["ddd", "DDD"],
  ["dto", "DTO"],
  ["e2e", "E2E"],
  ["fe", "Frontend"],
  ["grpc", "gRPC"],
  ["http", "HTTP"],
  ["id", "ID"],
  ["jwt", "JWT"],
  ["kpi", "KPI"],
  ["mcp", "MCP"],
  ["msw", "MSW"],
  ["otel", "OpenTelemetry"],
  ["pwa", "PWA"],
  ["seo", "SEO"],
  ["sf", "Storefront"],
  ["sse", "SSE"],
  ["tunit", "TUnit"],
  ["ui", "UI"],
  ["url", "URL"],
  ["uuid", "UUID"],
  ["webmcp", "WebMCP"],
]);

export const FRONTEND_AREA_EPICS = new Map([
  ["atoms", "Hooks & State"],
  ["components", "UI Components"],
  ["e2e", "E2E Flows"],
  ["factories", "Core & Utilities"],
  ["fuzz", "Property & Fuzzing"],
  ["hooks", "Hooks & State"],
  ["lib", "Core & Utilities"],
  ["utils", "Core & Utilities"],
]);

export const FEATURE_UNIT_FILE_PATTERN =
  /(?:\.test\.ts$|-(?:card|cards|header|button|chart|slider|filter|select|input|image|state|summary|timeline|navigation|item|actions)\.test\.tsx$|\/(?:columns|cell-action)\.test\.tsx$)/i;

export const defaultFlakyDetectionConfig = {
  algorithm: "retry-failure-rate",
  retryFailureThreshold: 0.1,
  historyDepth: 20,
  stabilizationPeriod: 5,
  includePassedTests: true,
};

export const defaultCategoriesConfig = [
  {
    id: "architecture-violations",
    name: "Architecture & Boundary Violations",
    matchers: {
      statuses: ["failed", "broken"],
      labels: { epic: /Architecture/i },
    },
    groupBy: ["severity", { label: "feature" }],
    groupByMessage: true,
  },
  {
    id: "contract-failures",
    name: "Contract & Messaging Verification Failures",
    matchers: {
      statuses: ["failed", "broken"],
      message: /Pact|Contract|Consumer|Provider|Schema/i,
    },
    groupBy: ["environment", { label: "epic" }],
    groupByMessage: true,
  },
  {
    id: "ui-assertion-failures",
    name: "UI & Component Assertion Failures",
    matchers: {
      statuses: ["failed"],
      message:
        /TestingLibraryElementError|Unable to find|toBeInTheDocument|toHaveTextContent|expect\(/i,
    },
    groupBy: ["layer", { label: "epic" }, { label: "feature" }],
    groupByMessage: true,
  },
  {
    id: "timeout-infrastructure-errors",
    name: "Timeout & Infrastructure Errors",
    matchers: {
      statuses: ["failed", "broken"],
      message: /Timeout|timed out|ETIMEDOUT|ECONNREFUSED|network/i,
    },
    groupBy: ["environment", "layer"],
    groupByMessage: true,
  },
  {
    id: "flaky-tests",
    name: "Flaky Tests",
    matchers: {
      flaky: true,
    },
    groupBy: ["environment", { label: "epic" }],
    groupByMessage: false,
  },
];
