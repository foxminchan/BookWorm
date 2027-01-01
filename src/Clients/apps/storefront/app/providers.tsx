"use client";

import * as React from "react";
import { useEffect, useState } from "react";

import dynamic from "next/dynamic";

import { type QueryClient } from "@tanstack/react-query";
import { useAtomValue, useSetAtom } from "jotai";
import { ThemeProvider as NextThemesProvider } from "next-themes";

import { useAccessToken } from "@workspace/auth/useAccessToken";
import { useMocksReady } from "@workspace/mocks/useMocksReady";
import { initializeBrowserTelemetry } from "@workspace/otel/browser";
import { isAuthenticatedAtom } from "@workspace/storefront-shell/atoms/basket-atom";
import {
  authClient,
  useSession,
} from "@workspace/storefront-shell/auth-client";
import { StorefrontProvidersShell } from "@workspace/storefront-shell/components/providers-shell";
import { getQueryClient } from "@workspace/storefront-shell/lib/query-client";

import { isCopilotEnabledAtom } from "@/atoms/feature-flags-atom";
import { env } from "@/env.mjs";
import { useWebMCPTools } from "@/features/chat/hooks/useWebMCPTools";
import { readStoredFeatureFlags } from "@/lib/feature-flags";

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

const initStorefrontMocks = () =>
  import("@workspace/mocks/init").then(({ initMocks }) => initMocks());

function ProvidersContent({
  children,
  isCopilotEnabled,
  queryClient,
}: Readonly<{
  children: React.ReactNode;
  isCopilotEnabled: boolean;
  queryClient: QueryClient;
}>) {
  const setIsCopilotEnabled = useSetAtom(isCopilotEnabledAtom);
  const isCopilotAtomValue = useAtomValue(isCopilotEnabledAtom);
  const setIsAuthenticated = useSetAtom(isAuthenticatedAtom);
  const { data: session } = useSession();
  const [hasFeatureGatewayOverride, setHasFeatureGatewayOverride] =
    useState(false);
  const gatewayUrl =
    env.NEXT_PUBLIC_GATEWAY_HTTPS || env.NEXT_PUBLIC_GATEWAY_HTTP;
  const shouldMock = !gatewayUrl && process.env.NODE_ENV === "development";
  const isMocksReady = useMocksReady({
    shouldMock,
    label: "storefront",
    init: initStorefrontMocks,
  });
  const hasGateway = Boolean(
    gatewayUrl ||
    process.env.NODE_ENV === "production" ||
    hasFeatureGatewayOverride,
  );

  useEffect(() => {
    if (!shouldMock || !isMocksReady) {
      return;
    }

    void queryClient.invalidateQueries();
  }, [shouldMock, isMocksReady, queryClient]);

  useEffect(() => {
    const parsed = readStoredFeatureFlags();
    const hasCopilotOverride = typeof parsed?.copilotEnabled === "boolean";
    const effectiveCopilotEnabled = hasCopilotOverride
      ? parsed.copilotEnabled!
      : isCopilotEnabled;
    const gatewayOverride = hasCopilotOverride
      ? parsed.copilotEnabled! && parsed.gatewayAvailable !== false
      : false;

    setHasFeatureGatewayOverride(gatewayOverride);
    setIsCopilotEnabled(effectiveCopilotEnabled);
  }, [isCopilotEnabled, setIsCopilotEnabled]);

  useEffect(() => {
    setIsAuthenticated(!!session?.user);
  }, [session, setIsAuthenticated]);

  useEffect(() => {
    initializeBrowserTelemetry({
      serviceName: "bookworm-storefront-browser",
      propagateTraceHeaderCorsUrls: gatewayUrl ? [gatewayUrl] : undefined,
    });
  }, [gatewayUrl]);

  useAccessToken(authClient, useSession);

  // The chat agent (AG-UI) requires an authenticated user
  const shouldShowCopilot =
    !!isCopilotAtomValue && hasGateway && !!session?.user;

  useWebMCPTools(!shouldShowCopilot);

  return <div className="pb-16 md:pb-0">{isMocksReady ? children : null}</div>;
}

export function Providers({
  children,
  isCopilotEnabled,
}: Readonly<{
  children: React.ReactNode;
  isCopilotEnabled: boolean;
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
            <ReactQueryDevtools
              initialIsOpen={false}
              buttonPosition="bottom-left"
            />
            <JotaiDevTools />
          </>
        }
      >
        <ProvidersContent
          isCopilotEnabled={isCopilotEnabled}
          queryClient={queryClient}
        >
          {children}
        </ProvidersContent>
      </StorefrontProvidersShell>
    </NextThemesProvider>
  );
}
