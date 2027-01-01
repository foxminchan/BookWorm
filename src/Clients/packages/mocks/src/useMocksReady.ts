"use client";

import { useEffect, useState } from "react";

type UseMocksReadyOptions = {
  /** Whether mocks should be initialized in the current environment. */
  shouldMock: boolean;
  /** App label used in error logging if initialization fails. */
  label: string;
  /** Stable loader callback that dynamically imports and starts MSW mocks. */
  init: () => Promise<void>;
};

/**
 * Dynamically initializes browser mocks when `shouldMock` is enabled and
 * reports when the app is safe to render without racing mock setup.
 *
 * Pass a module-level `init` function so the effect only runs when
 * `shouldMock` or `label` changes.
 * @param options - Mock initialization options.
 * @param options.shouldMock - Whether mocks should start in the current environment.
 * @param options.label - App label used in error logs if setup fails.
 * @param options.init - Stable async loader that starts MSW mocks.
 * @returns `true` once mocks are ready (or immediately when `shouldMock` is `false`).
 */
export function useMocksReady({
  shouldMock,
  label,
  init,
}: Readonly<UseMocksReadyOptions>): boolean {
  const [isMocksReady, setIsMocksReady] = useState(!shouldMock);

  useEffect(() => {
    if (!shouldMock) {
      return;
    }

    let isMounted = true;
    void init()
      .catch((error: unknown) => {
        console.error(`Failed to initialize ${label} mocks:`, error);
      })
      .finally(() => {
        if (isMounted) {
          setIsMocksReady(true);
        }
      });

    return () => {
      isMounted = false;
    };
  }, [shouldMock, label, init]);

  return isMocksReady;
}
