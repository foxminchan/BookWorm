"use client";

import { useReportWebVitals } from "next/web-vitals";

import { sendWebVital } from "@workspace/ui/lib/web-vitals";

/**
 * Subscribes to Next.js Web Vitals and forwards metrics to `/backoffice/api/vitals`.
 */
export function WebVitalsReporter() {
  useReportWebVitals((metric) => {
    sendWebVital(metric, "/backoffice/api/vitals");
  });

  return null;
}
