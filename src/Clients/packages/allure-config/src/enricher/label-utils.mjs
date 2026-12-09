import { FEATURE_UNIT_FILE_PATTERN, SPECIAL_TOKENS } from "./defaults.mjs";

export const getLabel = (labels, name) =>
  labels.find((label) => label.name === name)?.value;

export const ensureLabel = (labels, name, value) => {
  if (!value) {
    return;
  }
  if (!labels.some((label) => label.name === name && label.value)) {
    labels.push({ name, value });
  }
};

export const setLabel = (labels, name, value) => {
  if (!value) {
    return;
  }
  const existing = labels.find((label) => label.name === name);
  if (existing) {
    existing.value = value;
  } else {
    labels.push({ name, value });
  }
};

const stripFileExtension = (value) =>
  value
    .replace(/\.(test|spec|fuzz)\.[a-z0-9]+$/i, "")
    .replace(/\.(test|spec|fuzz)$/i, "")
    .replace(/\.feature$/i, "");

export const humanizeSegment = (raw) => {
  if (!raw) {
    return "";
  }
  const cleaned = stripFileExtension(raw.trim());
  if (!cleaned) {
    return "";
  }
  // Preserve camelCase hook/utility identifiers such as useBasketActions or forEachSequentially
  if (/^(use[A-Z]|[a-z]+[A-Z])/.test(cleaned) && !cleaned.includes("-")) {
    return cleaned;
  }
  return cleaned
    .split(/[-_.\s]+/)
    .filter(Boolean)
    .map((word) => {
      const lower = word.toLowerCase();
      if (SPECIAL_TOKENS.has(lower)) {
        return SPECIAL_TOKENS.get(lower);
      }
      return word.charAt(0).toUpperCase() + word.slice(1);
    })
    .join(" ");
};

const isExplicitIntegrationPath = (normalizedParent) =>
  normalizedParent.includes("/integration/") ||
  /\.integration\.(test|spec)\.[a-z0-9]+$/i.test(normalizedParent);

export const isFeatureIntegrationPath = (normalizedParent) => {
  const lower = normalizedParent.replaceAll("\\", "/").toLowerCase();
  if (isExplicitIntegrationPath(lower)) {
    return true;
  }
  const cleaned = lower.replace(/^(@[^/]+\/[^/]+\/)?(__tests__|e2e)\//, "");
  const topFolder = cleaned.split("/")[0] || "";
  return topFolder === "features" && !FEATURE_UNIT_FILE_PATTERN.test(lower);
};

export const hasPathSegment = (labels, segment) =>
  labels.some(({ name, value }) => {
    if (!value || (name !== "parentSuite" && name !== "package")) {
      return false;
    }
    const normalized = value.replaceAll("\\", "/").toLowerCase();
    return (
      normalized.includes(`/${segment}/`) ||
      normalized.startsWith(`${segment}/`) ||
      normalized.includes(`.${segment}.`)
    );
  });

export const isE2ETest = (labels) =>
  labels.some(
    ({ name, value }) =>
      (name === "framework" && value?.toLowerCase() === "playwright") ||
      (name === "layer" && value?.toLowerCase() === "e2e") ||
      (name === "parentSuite" &&
        (value?.startsWith("e2e/") || value?.endsWith(".feature"))),
  );

const normalizePackageLabelPath = (pkg) =>
  pkg
    .replace(/\.(test|spec|fuzz)\.(ts|tsx|js|jsx)$/i, "__EXT__$1.$2")
    .replaceAll(".", "/")
    .replace("__EXT__", ".");

export const hasFeatureIntegrationSegment = (labels) => {
  const parentSuite = getLabel(labels, "parentSuite");
  if (parentSuite) {
    return isFeatureIntegrationPath(parentSuite);
  }
  const pkg = getLabel(labels, "package");
  return pkg ? isFeatureIntegrationPath(normalizePackageLabelPath(pkg)) : false;
};
