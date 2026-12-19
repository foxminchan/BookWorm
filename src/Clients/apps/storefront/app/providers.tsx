"use client";

import * as React from "react";
import { useEffect, useState } from "react";

import dynamic from "next/dynamic";

import { type QueryClient } from "@tanstack/react-query";
import { useAtomValue, useSetAtom } from "jotai";
import { ThemeProvider as NextThemesProvider } from "next-themes";

import { initializeBrowserTelemetry } from "@workspace/otel/browser";
import { isAuthenticatedAtom } from "@workspace/storefront-shell/atoms/basket-atom";
import { StorefrontProvidersShell } from "@workspace/storefront-shell/components/providers-shell";
import { useAccessToken } from "@workspace/ui/hooks/useAccessToken";

import { bookwormCatalog } from "@/a2ui/catalog";
import { isCopilotEnabledAtom } from "@/atoms/feature-flags-atom";
import { env } from "@/env.mjs";
import { useWebMCPTools } from "@/hooks/useWebMCPTools";
import { authClient, useSession } from "@/lib/auth-client";
import { COPILOT_RUNTIME_URL } from "@/lib/constants";
import { getQueryClient } from "@/lib/query-client";

const CopilotKitProvider = dynamic(
  () => import("@copilotkit/react-core").then((m) => m.CopilotKitProvider),
  { ssr: false },
);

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
  const [isMocksReady, setIsMocksReady] = useState(!shouldMock);
  const hasGateway = Boolean(
    gatewayUrl ||
    process.env.NODE_ENV === "production" ||
    hasFeatureGatewayOverride,
  );

  useEffect(() => {
    if (!shouldMock) {
      return;
    }

    let isMounted = true;
    void import("@workspace/mocks/init")
      .then(({ initMocks }) => initMocks())
      .catch((error: unknown) => {
        console.error("Failed to initialize storefront mocks:", error);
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
    if (!shouldMock || !isMocksReady) {
      return;
    }

    void queryClient.invalidateQueries();
  }, [shouldMock, isMocksReady, queryClient]);

  useEffect(() => {
    let effectiveCopilotEnabled = isCopilotEnabled;
    let gatewayOverride = false;
    try {
      const storedFlags = localStorage.getItem("feature-flags");
      if (storedFlags) {
        const parsed = JSON.parse(storedFlags) as {
          copilotEnabled?: boolean;
          gatewayAvailable?: boolean;
        };
        if (typeof parsed.copilotEnabled === "boolean") {
          effectiveCopilotEnabled = parsed.copilotEnabled;
          gatewayOverride =
            parsed.copilotEnabled && parsed.gatewayAvailable !== false;
        }
      }
    } catch {
      // Ignore invalid localStorage feature-flags
    }
    setHasFeatureGatewayOverride(gatewayOverride);
    setIsCopilotEnabled(effectiveCopilotEnabled);
  }, [isCopilotEnabled, setIsCopilotEnabled, gatewayUrl]);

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

  return shouldShowCopilot ? (
    <CopilotKitProvider
      runtimeUrl={COPILOT_RUNTIME_URL}
      agentId={env.NEXT_PUBLIC_COPILOT_AGENT_NAME}
      injectStyles={false}
      generativeUI={{ ui: bookwormCatalog }}
    >
      <div className="pb-16 md:pb-0">{isMocksReady ? children : null}</div>
    </CopilotKitProvider>
  ) : (
    <div className="pb-16 md:pb-0">{isMocksReady ? children : null}</div>
  );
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
