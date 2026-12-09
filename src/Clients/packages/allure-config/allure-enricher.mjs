import {
  reconcileHistoryPoints,
  seedBaselineHistoryPoint,
} from "./src/enricher/history.mjs";
import { enrichTestResultLabels } from "./src/enricher/label-enricher.mjs";

export {
  createAppAllureConfig,
  createFrontendAppAllureConfig,
  createFrontendEnvironments,
} from "./src/config/config.mjs";
export {
  backendEnvironments,
  unifiedEnvironments,
} from "./src/config/environments.mjs";
export {
  defaultCategoriesConfig,
  defaultFlakyDetectionConfig,
} from "./src/enricher/defaults.mjs";
export { enrichTestResultLabels } from "./src/enricher/label-enricher.mjs";
export {
  hasPathSegment,
  humanizeSegment,
  isE2ETest,
} from "./src/enricher/label-utils.mjs";

export default class AllureEnricherPlugin {
  constructor(options = {}) {
    this.options = options;
  }

  async done(context, store) {
    const testResults = await store.allTestResults({ includeRetries: true });
    for (const tr of testResults) {
      enrichTestResultLabels(tr, this.options);
    }

    const historyPoints = await store.allHistoryDataPoints();
    if (historyPoints.length > 0) {
      reconcileHistoryPoints(historyPoints, testResults, this.options);
      store.updateHistoryFlags();
    } else if (testResults.length > 0) {
      seedBaselineHistoryPoint(historyPoints, testResults, context);
      store.updateHistoryFlags();
    }
  }
}
