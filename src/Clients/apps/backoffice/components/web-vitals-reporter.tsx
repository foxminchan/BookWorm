"use client";

import { useReportWebVitals } from "next/web-vitals";

import { sendWebVital } from "@workspace/otel/web-vitals";

/**
 * Subscribes to Next.js Web Vitals and forwards metrics to `/backoffice/api/vitals`.
 * @returns `null`; registers the Web Vitals listener on mount.
 */
export function WebVitalsReporter() {
  useReportWebVitals((metric) => {
    sendWebVital(metric, "/backoffice/api/vitals");
  });

  return null;
}
