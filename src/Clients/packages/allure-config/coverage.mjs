import { existsSync, readFileSync, readdirSync } from "node:fs";
import path from "node:path";

const formatPct = (pct) => `${Number(pct).toFixed(1)}%`;

const formatRatio = (covered, total) => {
  if (typeof covered !== "number" || typeof total !== "number" || total <= 0) {
    return null;
  }
  const pct = (covered / total) * 100;
  return `${formatPct(pct)} (${covered}/${total})`;
};

/**
 * Reads Vitest's `coverage/coverage-summary.json` and returns structured totals.
 * Returns `null` when the file is missing or malformed.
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

const collectFilesRecursive = (dir, predicate, results = []) => {
  if (!dir || !existsSync(dir)) {
    return results;
  }

  for (const entry of readdirSync(dir, { withFileTypes: true })) {
    const fullPath = path.join(dir, entry.name);
    if (entry.isDirectory()) {
      collectFilesRecursive(fullPath, predicate, results);
    } else if (entry.isFile() && predicate(entry.name, fullPath)) {
      results.push(fullPath);
    }
  }

  return results;
};

const parseReportGeneratorSummaryFile = (file) => {
  try {
    const parsed = JSON.parse(readFileSync(file, "utf8"));
    const summary = parsed?.summary;
    if (!summary || typeof summary !== "object") {
      return null;
    }

    const coveredLines = Number(summary.coveredlines);
    const totalLines = Number(summary.coverablelines);
    if (!Number.isFinite(totalLines) || totalLines <= 0) {
      return null;
    }

    const coveredBranches = Number(summary.coveredbranches);
    const totalBranches = Number(summary.totalbranches);

    const linesPct =
      typeof summary.linecoverage === "number"
        ? summary.linecoverage
        : (coveredLines / totalLines) * 100;

    let branchesPct = null;
    if (Number.isFinite(totalBranches) && totalBranches > 0) {
      branchesPct =
        typeof summary.branchcoverage === "number"
          ? summary.branchcoverage
          : (coveredBranches / totalBranches) * 100;
    }

    return {
      linesPct,
      coveredLines,
      totalLines,
      branchesPct,
      coveredBranches: Number.isFinite(coveredBranches)
        ? coveredBranches
        : null,
      totalBranches: Number.isFinite(totalBranches) ? totalBranches : null,
    };
  } catch {
    // Ignore malformed summary files and try fallback
    return null;
  }
};

const readReportGeneratorSummary = (searchDir) => {
  const summaryFiles = collectFilesRecursive(
    searchDir,
    (name) => name === "Summary.json",
  );

  for (const file of summaryFiles) {
    const result = parseReportGeneratorSummaryFile(file);
    if (result) {
      return result;
    }
  }

  return null;
};

const parseAttribute = (tag, name) => {
  const match = new RegExp(String.raw`\b${name}="(\d+)"`).exec(tag);
  return match ? Number(match[1]) : 0;
};

const readMtpXmlCoverage = (searchDir) => {
  const xmlFiles = collectFilesRecursive(searchDir, (name) =>
    name.endsWith(".xml"),
  );
  if (xmlFiles.length === 0) {
    return null;
  }

  let coveredLines = 0;
  let notCoveredLines = 0;
  let partiallyCoveredLines = 0;
  let coveredBlocks = 0;
  let notCoveredBlocks = 0;
  let matchedModules = 0;

  for (const file of xmlFiles) {
    try {
      const content = readFileSync(file, "utf8");
      const moduleTags = content.match(/<module\b[^>]*>/g);
      if (!moduleTags) {
        continue;
      }

      for (const tag of moduleTags) {
        matchedModules += 1;
        coveredLines += parseAttribute(tag, "lines_covered");
        notCoveredLines += parseAttribute(tag, "lines_not_covered");
        partiallyCoveredLines += parseAttribute(tag, "lines_partially_covered");
        coveredBlocks += parseAttribute(tag, "blocks_covered");
        notCoveredBlocks += parseAttribute(tag, "blocks_not_covered");
      }
    } catch {
      // Ignore unreadable XML files
    }
  }

  const totalLines = coveredLines + notCoveredLines + partiallyCoveredLines;
  if (matchedModules === 0 || totalLines <= 0) {
    return null;
  }

  const totalBlocks = coveredBlocks + notCoveredBlocks;
  return {
    linesPct: (coveredLines / totalLines) * 100,
    coveredLines,
    totalLines,
    branchesPct: null,
    blocksPct: totalBlocks > 0 ? (coveredBlocks / totalBlocks) * 100 : null,
    coveredBlocks: totalBlocks > 0 ? coveredBlocks : null,
    totalBlocks: totalBlocks > 0 ? totalBlocks : null,
  };
};

/**
 * Reads backend coverage from a directory containing ReportGenerator `Summary.json`
 * or Microsoft.Testing.Platform `*.xml` coverage reports.
 */
export const readBackendCoverageSummary = (searchDir) =>
  readReportGeneratorSummary(searchDir) ?? readMtpXmlCoverage(searchDir);

/**
 * Formats backend coverage summary into Allure `variables` entries.
 */
export const getBackendCoverageVariables = (searchDir, { reportUrl } = {}) => {
  const summary = readBackendCoverageSummary(searchDir);
  if (!summary) {
    return {};
  }

  const variables = {};

  const linesStr =
    formatRatio(summary.coveredLines, summary.totalLines) ??
    formatPct(summary.linesPct);
  if (linesStr) {
    variables["Coverage (Lines)"] = linesStr;
  }

  if (typeof summary.branchesPct === "number") {
    variables["Coverage (Branches)"] =
      formatRatio(summary.coveredBranches, summary.totalBranches) ??
      formatPct(summary.branchesPct);
  } else if (typeof summary.blocksPct === "number") {
    variables["Coverage (Blocks)"] =
      formatRatio(summary.coveredBlocks, summary.totalBlocks) ??
      formatPct(summary.blocksPct);
  }

  if (reportUrl) {
    variables["Coverage Report"] = reportUrl;
  }

  return variables;
};

/**
 * Formats a compact one-line backend coverage summary for unified reports.
 */
export const formatBackendCoverageLine = (searchDir) => {
  const summary = readBackendCoverageSummary(searchDir);
  if (!summary) {
    return null;
  }

  const parts = [`Lines ${formatPct(summary.linesPct)}`];
  if (typeof summary.branchesPct === "number") {
    parts.push(`Branches ${formatPct(summary.branchesPct)}`);
  } else if (typeof summary.blocksPct === "number") {
    parts.push(`Blocks ${formatPct(summary.blocksPct)}`);
  }

  return parts.join(" | ");
};
