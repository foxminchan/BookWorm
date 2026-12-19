"use client";

import type React from "react";
import { useEffect } from "react";

import dynamic from "next/dynamic";

import { QueryClientProvider } from "@tanstack/react-query";
import { ThemeProvider as NextThemesProvider } from "next-themes";

import { getQueryClient } from "@workspace/api-hooks/query-client";
import { initializeBrowserTelemetry } from "@workspace/otel/browser";
import { Toaster } from "@workspace/ui/components/sonner";
import { useAccessToken } from "@workspace/ui/hooks/useAccessToken";
import { useMocksReady } from "@workspace/ui/hooks/useMocksReady";

import { WebVitalsReporter } from "@/components/web-vitals-reporter";
import { env } from "@/env.mjs";
import { authClient, useSession } from "@/lib/auth-client";

const ReactQueryDevtools =
  process.env.NODE_ENV === "development"
    ? dynamic(
        () =>
          import("@tanstack/react-query-devtools").then(
            (m) => m.ReactQueryDevtools,
          ),
        { ssr: false },
      )
    : () => null;

const initBackofficeMocks = () =>
  import("@workspace/mocks/init").then(({ initMocks }) =>
    initMocks("/backoffice/mockServiceWorker.js"),
  );

export function Providers({
  children,
}: Readonly<{ children: React.ReactNode }>) {
  const queryClient = getQueryClient();

  const gatewayUrl =
    env.NEXT_PUBLIC_GATEWAY_HTTPS || env.NEXT_PUBLIC_GATEWAY_HTTP;
  const shouldMock = !gatewayUrl && process.env.NODE_ENV === "development";
  const isMocksReady = useMocksReady({
    shouldMock,
    label: "backoffice",
    init: initBackofficeMocks,
  });

  useEffect(() => {
    initializeBrowserTelemetry({
      serviceName: "bookworm-backoffice-browser",
      propagateTraceHeaderCorsUrls: gatewayUrl ? [gatewayUrl] : undefined,
    });
  }, [gatewayUrl]);

  useAccessToken(authClient, useSession);

  return (
    <QueryClientProvider client={queryClient}>
      <NextThemesProvider
        attribute="class"
        defaultTheme="dark"
        storageKey="backoffice-theme"
        enableSystem
        enableColorScheme
        disableTransitionOnChange
      >
        {isMocksReady ? children : null}
        <Toaster />
        <WebVitalsReporter />
        <ReactQueryDevtools initialIsOpen={false} />
      </NextThemesProvider>
    </QueryClientProvider>
  );
}
