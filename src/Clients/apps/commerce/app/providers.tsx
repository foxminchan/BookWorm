"use client";

import * as React from "react";
import { useEffect, useState } from "react";

import dynamic from "next/dynamic";

import { useSetAtom } from "jotai";
import { ThemeProvider as NextThemesProvider } from "next-themes";

import { initializeBrowserTelemetry } from "@workspace/otel/browser";
import { isAuthenticatedAtom } from "@workspace/storefront-shell/atoms/basket-atom";
import { StorefrontProvidersShell } from "@workspace/storefront-shell/components/providers-shell";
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

function ProvidersContent({
  children,
}: Readonly<{
  children: React.ReactNode;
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

  return <div className="pb-16 md:pb-0">{isMocksReady ? children : null}</div>;
}

export function Providers({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  const queryClient = getQueryClient();

  return (
    <NextThemesProvider
      attribute="class"
      defaultTheme="light"
      disableTransitionOnChange
      enableColorScheme
    >
      <StorefrontProvidersShell
        queryClient={queryClient}
        devtools={
          <>
            <ReactQueryDevtools initialIsOpen={false} />
            <JotaiDevTools />
          </>
        }
      >
        <ProvidersContent>{children}</ProvidersContent>
      </StorefrontProvidersShell>
    </NextThemesProvider>
  );
}
