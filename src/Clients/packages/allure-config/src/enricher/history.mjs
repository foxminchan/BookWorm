import { enrichTestResultLabels } from "./label-enricher.mjs";

const createBaselineHistoryEntry = (tr, baselineTimestamp) => ({
  id: `${tr.id}-baseline`,
  name: tr.name,
  fullName: tr.fullName,
  environment: tr.environment,
  status: tr.status,
  retries: [],
  message: tr.error?.message,
  trace: tr.error?.trace,
  start: tr.start ? tr.start - 60_000 : baselineTimestamp,
  stop: tr.stop ? tr.stop - 60_000 : baselineTimestamp + (tr.duration ?? 0),
  duration: tr.duration ?? 0,
  labels: tr.labels,
  flaky: false,
  transition: undefined,
  url: "",
  retryHash: tr.retryHash,
  reportLinks: [],
});

const buildCurrentResultLookups = (nonRetryResults) => {
  const currentByRetryHash = new Map();
  const currentByFullName = new Map();

  for (const tr of nonRetryResults) {
    currentByRetryHash.set(tr.retryHash, tr);
    if (tr.fullName) {
      currentByFullName.set(tr.fullName, tr);
    }
  }

  return { currentByRetryHash, currentByFullName };
};

const findMatchingCurrentResult = (key, htr, lookups) => {
  const byHash = lookups.currentByRetryHash.get(key);
  if (byHash) {
    return byHash;
  }
  return htr.fullName ? lookups.currentByFullName.get(htr.fullName) : undefined;
};

const reconcileSingleHistoryPoint = (point, lookups, options) => {
  const nextTestResults = {};
  const knownIds = new Set(point.knownTestCaseIds ?? []);

  for (const [key, htr] of Object.entries(point.testResults ?? {})) {
    enrichTestResultLabels(htr, options);
    const matchedTr = findMatchingCurrentResult(key, htr, lookups);

    if (matchedTr) {
      htr.environment = matchedTr.environment;
      htr.retryHash = matchedTr.retryHash;
      if (matchedTr.testCase?.id) {
        knownIds.add(matchedTr.testCase.id);
      }
    }

    const targetKey = htr.retryHash || key;
    nextTestResults[targetKey] = htr;
  }

  point.testResults = nextTestResults;
  point.knownTestCaseIds = [...knownIds];
};

const backfillLatestHistoryPoint = (latestPoint, nonRetryResults) => {
  latestPoint.testResults ??= {};
  const knownIds = new Set(latestPoint.knownTestCaseIds ?? []);
  const fallbackTimestamp = latestPoint.timestamp || Date.now() - 60_000;

  for (const tr of nonRetryResults) {
    if (!latestPoint.testResults[tr.retryHash]) {
      latestPoint.testResults[tr.retryHash] = createBaselineHistoryEntry(
        tr,
        fallbackTimestamp,
      );
    }
    if (tr.testCase?.id) {
      knownIds.add(tr.testCase.id);
    }
  }

  latestPoint.knownTestCaseIds = [...knownIds];
};

export const reconcileHistoryPoints = (historyPoints, testResults, options) => {
  const nonRetryResults = testResults.filter(
    (tr) => !tr.isRetry && tr.retryHash,
  );
  const lookups = buildCurrentResultLookups(nonRetryResults);

  for (const point of historyPoints) {
    reconcileSingleHistoryPoint(point, lookups, options);
  }

  // Ensure the most recent history point covers all active test results so
  // per-environment stability & coverage diff charts always have baseline data.
  if (historyPoints.length > 0 && nonRetryResults.length > 0) {
    backfillLatestHistoryPoint(historyPoints[0], nonRetryResults);
  }
};

export const seedBaselineHistoryPoint = (
  historyPoints,
  testResults,
  context,
) => {
  const nonRetryResults = testResults.filter(
    (tr) => !tr.isRetry && tr.retryHash,
  );
  if (nonRetryResults.length === 0) {
    return;
  }

  const minStart = nonRetryResults.reduce(
    (min, tr) => (tr.start && tr.start < min ? tr.start : min),
    Date.now(),
  );
  const baselineTimestamp = minStart - 60_000;
  const historyTestResults = {};
  const knownTestCaseIds = [];

  for (const tr of nonRetryResults) {
    if (tr.testCase?.id) {
      knownTestCaseIds.push(tr.testCase.id);
    }
    historyTestResults[tr.retryHash] = createBaselineHistoryEntry(
      tr,
      baselineTimestamp,
    );
  }

  historyPoints.push({
    uuid: `${context.reportUuid}-baseline`,
    name: "Baseline",
    timestamp: baselineTimestamp,
    knownTestCaseIds: [...new Set(knownTestCaseIds)],
    testResults: historyTestResults,
    metrics: {},
    url: "",
  });
};
