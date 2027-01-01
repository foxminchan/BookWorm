"use client";

import { useEffect } from "react";

/**
 * Registers the root PWA service worker in production.
 * Skipped in development so it does not compete with MSW (`/mockServiceWorker.js`) on scope `/`.
 * @returns `null`; registers `/sw.js` via effect when in production.
 */
export function PwaRegister() {
  useEffect(() => {
    if (
      process.env.NODE_ENV !== "production" ||
      !("serviceWorker" in navigator)
    ) {
      return;
    }

    void navigator.serviceWorker
      .register("/sw.js", { scope: "/", updateViaCache: "none" })
      .catch((error: unknown) => {
        console.error("Failed to register service worker:", error);
      });
  }, []);

  return null;
}
