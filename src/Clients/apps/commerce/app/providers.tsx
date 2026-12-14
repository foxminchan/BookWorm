"use client";

import * as React from "react";
import { useEffect, useState } from "react";

import dynamic from "next/dynamic";

import { type QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { PrefetchCrossZoneLinksProvider } from "@vercel/microfrontends/next/client";
import { Provider as JotaiProvider, useSetAtom } from "jotai";
import { queryClientAtom } from "jotai-tanstack-query";
import { useHydrateAtoms } from "jotai/utils";
import { ThemeProvider as NextThemesProvider } from "next-themes";

import { initializeBrowserTelemetry } from "@workspace/otel/browser";
import { isAuthenticatedAtom } from "@workspace/storefront-shell/atoms/basket-atom";
import { BackToTop } from "@workspace/storefront-shell/components/back-to-top";
import { WebVitalsReporter } from "@workspace/storefront-shell/components/web-vitals-reporter";
import { Toaster } from "@workspace/ui/components/sonner";
import { useAccessToken } from "@workspace/ui/hooks/useAccessToken";

import { env } from "@/env.mjs";
import { authClient, useSession } from "@/lib/auth-client";
import { getQueryClient } from "@/lib/query-client";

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

const JotaiDevTools =
  process.env.NODE_ENV === "development"
    ? dynamic(() => import("jotai-devtools").then((m) => m.DevTools), {
        ssr: false,
      })
    : () => null;

function HydrateAtoms({
  queryClient,
  children,
}: Readonly<{
  queryClient: QueryClient;
  children: React.ReactNode;
}>) {
  useHydrateAtoms([[queryClientAtom, queryClient]]);
  return children;
}

function ProvidersContent({
  children,
  queryClient,
}: Readonly<{
  children: React.ReactNode;
  queryClient: QueryClient;
}>) {
  const setIsAuthenticated = useSetAtom(isAuthenticatedAtom);
  const { data: session } = useSession();
  const gatewayUrl =
    env.NEXT_PUBLIC_GATEWAY_HTTPS || env.NEXT_PUBLIC_GATEWAY_HTTP;
  const shouldMock = !gatewayUrl && process.env.NODE_ENV === "development";
  const [isMocksReady, setIsMocksReady] = useState(!shouldMock);

  useEffect(() => {
    if (!shouldMock) {
      return;
    }

    let isMounted = true;
    void import("@workspace/mocks/init")
      .then(({ initMocks }) => initMocks())
      .catch((error: unknown) => {
        console.error("Failed to initialize commerce mocks:", error);
      })
      .finally(() => {
        if (isMounted) {
          setIsMocksReady(true);
        }
      });

    return () => {
      isMounted = false;
    };
  }, [shouldMock]);

  useEffect(() => {
    setIsAuthenticated(!!session?.user);
  }, [session, setIsAuthenticated]);

  useEffect(() => {
    initializeBrowserTelemetry({
      serviceName: "bookworm-commerce-browser",
      propagateTraceHeaderCorsUrls: gatewayUrl ? [gatewayUrl] : undefined,
    });
  }, [gatewayUrl]);

  useAccessToken(authClient, useSession);

  return (
    <QueryClientProvider client={queryClient}>
      <NextThemesProvider
        attribute="class"
        defaultTheme="light"
        disableTransitionOnChange
        enableColorScheme
      >
        <PrefetchCrossZoneLinksProvider>
          <div className="pb-16 md:pb-0">{isMocksReady ? children : null}</div>
          <BackToTop />
          <Toaster />
          <WebVitalsReporter />
          <ReactQueryDevtools initialIsOpen={false} />
          <JotaiDevTools />
        </PrefetchCrossZoneLinksProvider>
      </NextThemesProvider>
    </QueryClientProvider>
  );
}

export function Providers({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  const queryClient = getQueryClient();

  return (
    <JotaiProvider>
      <HydrateAtoms queryClient={queryClient}>
        <ProvidersContent queryClient={queryClient}>
          {children}
        </ProvidersContent>
      </HydrateAtoms>
    </JotaiProvider>
  );
}
