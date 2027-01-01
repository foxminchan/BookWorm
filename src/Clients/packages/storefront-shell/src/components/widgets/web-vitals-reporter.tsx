"use client";

import { useReportWebVitals } from "next/web-vitals";

import { sendWebVital } from "@workspace/otel/web-vitals";

/**
 * Subscribes to Next.js Web Vitals and forwards metrics to the configured endpoint.
 * @param props - Component props.
 * @param props.endpoint - Target ingestion route (defaults to `"/api/vitals"`).
 * @returns `null`; registers the Web Vitals listener on mount.
 */
export function WebVitalsReporter({
  endpoint = "/api/vitals",
}: Readonly<{ endpoint?: string }>) {
  useReportWebVitals((metric) => {
    sendWebVital(metric, endpoint);
  });

  return null;
}
