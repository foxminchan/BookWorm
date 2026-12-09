import { FRONTEND_AREA_EPICS } from "./defaults.mjs";
import {
  ensureLabel,
  getLabel,
  humanizeSegment,
  isFeatureIntegrationPath,
  setLabel,
} from "./label-utils.mjs";

const resolveDotNetEpic = (parentSuite) => {
  if (
    parentSuite === "BookWorm.ArchTests" ||
    parentSuite.endsWith(".ArchTests")
  ) {
    return "Architecture";
  }

  return (
    parentSuite
      .replace(/^BookWorm\./, "")
      .replace(/\.(UnitTests|ContractTests|IntegrationTests|ArchTests)$/, "") ||
    "Backend"
  );
};

const enrichDotNetTestLabels = (
  testResult,
  labels,
  { parentSuite, suite, subSuite },
) => {
  const isIntegrationOrContract =
    parentSuite.endsWith(".ContractTests") ||
    parentSuite.endsWith(".IntegrationTests");

  setLabel(labels, "layer", isIntegrationOrContract ? "integration" : "unit");
  ensureLabel(labels, "framework", "TUnit");
  ensureLabel(labels, "package", suite || parentSuite);

  const epic = resolveDotNetEpic(parentSuite);
  setLabel(labels, "epic", epic);

  const relativeSuite =
    parentSuite && suite.startsWith(`${parentSuite}.`)
      ? suite.slice(parentSuite.length + 1)
      : suite;
  const suiteSegments = relativeSuite.split(".").filter(Boolean);

  const feature =
    suiteSegments[0] === "Features" && suiteSegments.length > 1
      ? suiteSegments[1]
      : suiteSegments[0] || subSuite || epic;

  setLabel(labels, "feature", feature);
  setLabel(
    labels,
    "story",
    subSuite || suiteSegments.at(-1) || testResult.name,
  );
};

const resolveFrontendLayer = (isE2E, normalizedParent) => {
  if (isE2E) {
    return "e2e";
  }
  if (isFeatureIntegrationPath(normalizedParent)) {
    return "integration";
  }
  return "unit";
};

const resolveFrontendAppName = (defaultEpic, pkg, fullName) => {
  if (defaultEpic) {
    return defaultEpic;
  }
  if (pkg.includes("backoffice") || fullName.includes("backoffice")) {
    return "Backoffice";
  }
  if (pkg.includes("commerce") || fullName.includes("commerce")) {
    return "Commerce";
  }
  if (pkg.includes("storefront") || fullName.includes("storefront")) {
    return "Storefront";
  }
  return "Frontend";
};

const resolveFrontendDomainSegment = (
  topFolder,
  pathSegments,
  isE2E,
  appName,
) => {
  if (topFolder === "features" && pathSegments.length > 1) {
    return humanizeSegment(pathSegments[1]);
  }
  const areaEpic = FRONTEND_AREA_EPICS.get(topFolder);
  if (areaEpic) {
    return areaEpic;
  }
  if (isE2E) {
    return "E2E Flows";
  }
  return humanizeSegment(topFolder) || appName;
};

const applyIndividualFrontendLabels = (
  labels,
  {
    appName,
    domainSegment,
    fileModuleName,
    pathSegments,
    suite,
    subSuite,
    testName,
  },
) => {
  const nestedSegment =
    pathSegments.length > 2 ? humanizeSegment(pathSegments[2]) : "";
  const individualEpic = domainSegment || appName;
  const individualFeature =
    fileModuleName || nestedSegment || suite || individualEpic;
  const individualStory = subSuite || suite || fileModuleName || testName;

  setLabel(labels, "epic", individualEpic);
  setLabel(labels, "feature", individualFeature);
  setLabel(labels, "story", individualStory);
};

const applyUnifiedFrontendLabels = (
  labels,
  { appName, domainSegment, fileModuleName, suite, subSuite, testName },
) => {
  const unifiedFeature = domainSegment || fileModuleName || suite || appName;
  const unifiedStory = fileModuleName || subSuite || suite || testName;

  setLabel(labels, "epic", appName);
  setLabel(labels, "feature", unifiedFeature);
  setLabel(labels, "story", unifiedStory);
};

const enrichFrontendTestLabels = (
  testResult,
  labels,
  options,
  { framework, pkg, parentSuite, suite, subSuite },
) => {
  const normalizedParent = parentSuite.replaceAll("\\", "/");
  const cleanedPath = normalizedParent.replace(/^(__tests__|e2e)\//, "");
  const pathSegments = cleanedPath.split("/").filter(Boolean);
  const topFolder = (pathSegments[0] || "").toLowerCase();

  const isE2E =
    framework.toLowerCase() === "playwright" ||
    normalizedParent.startsWith("e2e/") ||
    normalizedParent.includes("/e2e/") ||
    normalizedParent.endsWith(".feature");

  setLabel(labels, "layer", resolveFrontendLayer(isE2E, normalizedParent));
  ensureLabel(labels, "framework", isE2E ? "playwright" : "vitest");

  const fullName = testResult.fullName ?? "";
  const appName = resolveFrontendAppName(options.defaultEpic, pkg, fullName);
  const fileModuleName = humanizeSegment(pathSegments.at(-1) || "");
  const domainSegment = resolveFrontendDomainSegment(
    topFolder,
    pathSegments,
    isE2E,
    appName,
  );

  const scope = options.scope || "unified";
  const isIndividualFrontendScope =
    scope === "backoffice" || scope === "commerce" || scope === "storefront";
  const labelContext = {
    appName,
    domainSegment,
    fileModuleName,
    pathSegments,
    suite,
    subSuite,
    testName: testResult.name,
  };

  if (isIndividualFrontendScope) {
    applyIndividualFrontendLabels(labels, labelContext);
  } else {
    applyUnifiedFrontendLabels(labels, labelContext);
  }
};

export const enrichTestResultLabels = (testResult, options = {}) => {
  testResult.labels ??= [];
  const { labels } = testResult;

  const language = getLabel(labels, "language") ?? "";
  const framework = getLabel(labels, "framework") ?? "";
  const pkg = getLabel(labels, "package") ?? "";
  const parentSuite = getLabel(labels, "parentSuite") ?? "";
  const suite = getLabel(labels, "suite") ?? "";
  const subSuite = getLabel(labels, "subSuite") ?? "";

  const isDotNet =
    language.toLowerCase() === "c#" || parentSuite.startsWith("BookWorm.");

  if (isDotNet) {
    enrichDotNetTestLabels(testResult, labels, {
      parentSuite,
      suite,
      subSuite,
    });
  } else {
    enrichFrontendTestLabels(testResult, labels, options, {
      framework,
      pkg,
      parentSuite,
      suite,
      subSuite,
    });
  }

  ensureLabel(labels, "severity", "normal");
  ensureLabel(labels, "owner", "BookWorm Engineering");
};
