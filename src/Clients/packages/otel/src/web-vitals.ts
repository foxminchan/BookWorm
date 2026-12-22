export type WebVitalMetric = {
  id: string;
  name: string;
  value: number;
  rating?: string;
  navigationType?: string;
};

/**
 * Reports a Web Vital metric to the app's `/api/vitals` endpoint using
 * `navigator.sendBeacon` with a `fetch(..., { keepalive: true })` fallback.
 * @param metric - The Web Vital measurement to report.
 * @param endpoint - Target ingestion endpoint path (defaults to `"/api/vitals"`).
 */
export function sendWebVital(
  metric: WebVitalMetric,
  endpoint = "/api/vitals",
): void {
  if (globalThis.window === undefined) {
    return;
  }

  const payload = JSON.stringify({
    id: metric.id,
    name: metric.name,
    value: metric.value,
    rating: metric.rating,
    navigationType: metric.navigationType,
    path: globalThis.location.pathname,
  });

  if (
    typeof navigator !== "undefined" &&
    typeof navigator.sendBeacon === "function"
  ) {
    const blob = new Blob([payload], { type: "application/json" });
    if (navigator.sendBeacon(endpoint, blob)) {
      return;
    }
  }

  void fetch(endpoint, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: payload,
    keepalive: true,
  }).catch((error: unknown) => {
    if (process.env.NODE_ENV !== "production") {
      console.debug("Failed to send Web Vital metric:", error);
    }
  });
}
