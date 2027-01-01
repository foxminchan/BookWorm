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
 * Subscribes to browser online/offline status via `useSyncExternalStore`, safe
 * for SSR and concurrent rendering.
 *
 * @param serverFallback - Value returned during SSR and hydration (defaults to `true`).
 * @returns `true` when the browser reports online status; otherwise `false`.
 */
export function useOnlineStatus(serverFallback = true): boolean {
  const getServerSnapshot = useCallback(() => serverFallback, [serverFallback]);

  return useSyncExternalStore(subscribe, getSnapshot, getServerSnapshot);
}
