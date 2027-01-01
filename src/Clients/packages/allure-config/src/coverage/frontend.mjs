import { existsSync, readFileSync } from "node:fs";

import { formatPct, formatRatio } from "./utils.mjs";

/**
 * Reads Vitest's `coverage/coverage-summary.json` and returns structured totals.
 * @param summaryPath - Absolute or relative path to `coverage-summary.json`.
 * @returns Object with `lines`, `branches`, `functions`, and `statements` totals, or `null` if missing or malformed.
 */
export const readVitestCoverageSummary = (summaryPath) => {
  if (!summaryPath || !existsSync(summaryPath)) {
    return null;
  }

  try {
    const raw = JSON.parse(readFileSync(summaryPath, "utf8"));
    const total = raw?.total;
    if (!total || typeof total !== "object") {
      return null;
    }

    return {
      lines: total.lines,
      branches: total.branches,
      functions: total.functions,
      statements: total.statements,
    };
  } catch {
    return null;
  }
};

/**
 * Formats a Vitest coverage summary into Allure `variables` entries.
 * @param summaryPath - Path to Vitest's `coverage-summary.json`.
 * @param options - Optional report metadata.
 * @param options.reportUrl - Optional URL added as `"Coverage Report"`.
 * @returns Key-value record of Allure variable labels and formatted coverage strings.
 */
export const getFrontendCoverageVariables = (
  summaryPath,
  { reportUrl } = {},
) => {
  const summary = readVitestCoverageSummary(summaryPath);
  if (!summary) {
    return {};
  }

  const variables = {};

  if (summary.lines) {
    variables["Coverage (Lines)"] =
      formatRatio(summary.lines.covered, summary.lines.total) ??
      formatPct(summary.lines.pct);
  }
  if (summary.branches) {
    variables["Coverage (Branches)"] =
      formatRatio(summary.branches.covered, summary.branches.total) ??
      formatPct(summary.branches.pct);
  }
  if (summary.functions) {
    variables["Coverage (Functions)"] =
      formatRatio(summary.functions.covered, summary.functions.total) ??
      formatPct(summary.functions.pct);
  }
  if (summary.statements) {
    variables["Coverage (Statements)"] =
      formatRatio(summary.statements.covered, summary.statements.total) ??
      formatPct(summary.statements.pct);
  }
  if (reportUrl) {
    variables["Coverage Report"] = reportUrl;
  }

  return variables;
};

/**
 * Formats a compact one-line summary for unified reports.
 * @param summaryPath - Path to Vitest's `coverage-summary.json`.
 * @returns Formatted summary line, or `null` when coverage data is unavailable.
 */
export const formatVitestCoverageLine = (summaryPath) => {
  const summary = readVitestCoverageSummary(summaryPath);
  if (!summary) {
    return null;
  }

  const parts = [];
  if (typeof summary.lines?.pct === "number") {
    parts.push(`Lines ${formatPct(summary.lines.pct)}`);
  }
  if (typeof summary.branches?.pct === "number") {
    parts.push(`Branches ${formatPct(summary.branches.pct)}`);
  }
  if (typeof summary.functions?.pct === "number") {
    parts.push(`Functions ${formatPct(summary.functions.pct)}`);
  }

  return parts.length > 0 ? parts.join(" | ") : null;
};
