const isDotNetTest = (labels) =>
  labels.some(
    ({ name, value }) =>
      (name === "language" && value?.toLowerCase() === "c#") ||
      (name === "parentSuite" && value?.startsWith("BookWorm.")),
  );

const isArchTest = (labels) =>
  labels.some(
    ({ name, value }) =>
      name === "parentSuite" &&
      (value === "BookWorm.ArchTests" || value?.endsWith(".ArchTests")),
  );

const isContractOrIntegrationTest = (labels) =>
  labels.some(
    ({ name, value }) =>
      name === "parentSuite" &&
      (value?.endsWith(".ContractTests") ||
        value?.endsWith(".IntegrationTests")),
  );

const createFrontendAppMatcher =
  (appName) =>
  ({ labels }) =>
    labels.some(
      ({ name, value }) =>
        (name === "package" && value?.includes(appName)) ||
        (name === "epic" && value?.toLowerCase() === appName),
    );

export const backendEnvironments = {
  unit: {
    name: "Microservice Unit Tests",
    variables: {
      Layer: "Unit",
      Scope: "Domain & Application Vertical Slices",
      Runner: "TUnit + Microsoft.Testing.Platform",
    },
    matcher: ({ labels }) =>
      isDotNetTest(labels) &&
      !isArchTest(labels) &&
      !isContractOrIntegrationTest(labels),
  },
  architecture: {
    name: "Architecture Fitness Tests",
    variables: {
      Layer: "Architecture",
      Scope: "DDD & Vertical Slice Boundaries",
      Runner: "ArchUnitNET + TUnit",
    },
    matcher: ({ labels }) => isArchTest(labels),
  },
  contract: {
    name: "Contract & Integration Tests",
    variables: {
      Layer: "Contract & Integration",
      Scope: "Pact Consumer & Provider Messaging",
      Runner: "PactNet + TUnit",
    },
    matcher: ({ labels }) => isContractOrIntegrationTest(labels),
  },
};

export const unifiedEnvironments = {
  backend_unit: {
    name: "Backend Unit",
    variables: {
      Stack: ".NET 11 / C# 15",
      Runner: "TUnit",
      Layer: "Unit",
    },
    matcher: ({ labels }) =>
      isDotNetTest(labels) &&
      !isArchTest(labels) &&
      !isContractOrIntegrationTest(labels),
  },
  backend_arch: {
    name: "Backend Architecture",
    variables: {
      Stack: ".NET 11 / C# 15",
      Runner: "ArchUnitNET + TUnit",
      Layer: "Architecture",
    },
    matcher: ({ labels }) => isArchTest(labels),
  },
  backend_contract: {
    name: "Backend Contract & Integration",
    variables: {
      Stack: ".NET 11 / C# 15",
      Runner: "PactNet + TUnit",
      Layer: "Contract & Integration",
    },
    matcher: ({ labels }) => isContractOrIntegrationTest(labels),
  },
  backoffice: {
    name: "Backoffice (FE)",
    variables: {
      Stack: "Next.js 16 / React 19",
      Runner: "Vitest + Playwright BDD",
      Application: "@bookworm/backoffice",
    },
    matcher: createFrontendAppMatcher("backoffice"),
  },
  commerce: {
    name: "Commerce (FE)",
    variables: {
      Stack: "Next.js 16 / React 19",
      Runner: "Vitest + Playwright BDD",
      Application: "@bookworm/commerce",
    },
    matcher: createFrontendAppMatcher("commerce"),
  },
  storefront: {
    name: "Storefront (FE)",
    variables: {
      Stack: "Next.js 16 / React 19",
      Runner: "Vitest + Playwright BDD",
      Application: "@bookworm/storefront",
    },
    matcher: createFrontendAppMatcher("storefront"),
  },
};
