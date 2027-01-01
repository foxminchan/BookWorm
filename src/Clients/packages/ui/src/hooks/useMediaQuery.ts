"use client";

import { useCallback, useSyncExternalStore } from "react";

/**
 * Subscribes to a CSS media query via `useSyncExternalStore`, safe for SSR and
 * concurrent rendering.
 *
 * @param query - The CSS media query string to evaluate.
 * @param serverFallback - Value returned during SSR and hydration (defaults to `false`).
 * @returns `true` when the media query currently matches; otherwise `false`.
 */
export function useMediaQuery(query: string, serverFallback = false): boolean {
  const subscribe = useCallback(
    (onStoreChange: () => void) => {
      if (typeof globalThis.matchMedia !== "function") {
        return () => {};
      }

      const mediaQueryList = globalThis.matchMedia(query);
      mediaQueryList.addEventListener("change", onStoreChange);
      return () => {
        mediaQueryList.removeEventListener("change", onStoreChange);
      };
    },
    [query],
  );

  const getSnapshot = useCallback(() => {
    if (typeof globalThis.matchMedia !== "function") {
      return serverFallback;
    }

    return globalThis.matchMedia(query).matches;
  }, [query, serverFallback]);

  const getServerSnapshot = useCallback(() => serverFallback, [serverFallback]);

  return useSyncExternalStore(subscribe, getSnapshot, getServerSnapshot);
}
