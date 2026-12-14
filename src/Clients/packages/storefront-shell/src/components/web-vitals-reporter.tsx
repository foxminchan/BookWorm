"use client";

import { useReportWebVitals } from "next/web-vitals";

import { sendWebVital } from "@workspace/ui/lib/web-vitals";

/**
 * Subscribes to Next.js Web Vitals and forwards metrics to `/api/vitals`.
 */
export function WebVitalsReporter({
  endpoint = "/api/vitals",
}: Readonly<{ endpoint?: string }>) {
  useReportWebVitals((metric) => {
    sendWebVital(metric, endpoint);
  });

  return null;
}
