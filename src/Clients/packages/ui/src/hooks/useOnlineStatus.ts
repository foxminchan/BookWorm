"use client";

import { useCallback, useSyncExternalStore } from "react";

function subscribe(onStoreChange: () => void): () => void {
  globalThis.addEventListener("online", onStoreChange);
  globalThis.addEventListener("offline", onStoreChange);

  return () => {
    globalThis.removeEventListener("online", onStoreChange);
    globalThis.removeEventListener("offline", onStoreChange);
  };
}

function getSnapshot(): boolean {
  return typeof navigator === "undefined" ? true : navigator.onLine;
}

/**
 * Subscribes to the browser's online/offline status using `useSyncExternalStore`
 * in an SSR-safe and concurrent-safe manner.
 *
 * @param serverFallback - Value returned during SSR and hydration (defaults to `true`).
 */
export function useOnlineStatus(serverFallback = true): boolean {
  const getServerSnapshot = useCallback(() => serverFallback, [serverFallback]);

  return useSyncExternalStore(subscribe, getSnapshot, getServerSnapshot);
}
