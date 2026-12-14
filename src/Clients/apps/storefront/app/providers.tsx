"use client";

import * as React from "react";
import { useEffect } from "react";

import dynamic from "next/dynamic";

import { type QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { PrefetchCrossZoneLinksProvider } from "@vercel/microfrontends/next/client";
import { Provider as JotaiProvider, useAtomValue, useSetAtom } from "jotai";
import { queryClientAtom } from "jotai-tanstack-query";
import { useHydrateAtoms } from "jotai/utils";
import { ThemeProvider as NextThemesProvider } from "next-themes";

import { initializeBrowserTelemetry } from "@workspace/otel/browser";
import { isAuthenticatedAtom } from "@workspace/storefront-shell/atoms/basket-atom";
import { BackToTop } from "@workspace/storefront-shell/components/back-to-top";
import { WebVitalsReporter } from "@workspace/storefront-shell/components/web-vitals-reporter";
import { Toaster } from "@workspace/ui/components/sonner";
import { useAccessToken } from "@workspace/ui/hooks/useAccessToken";

import { bookwormCatalog } from "@/a2ui/catalog";
import { isCopilotEnabledAtom } from "@/atoms/feature-flags-atom";
import { env } from "@/env.mjs";
import { useWebMCPTools } from "@/hooks/useWebMCPTools";
import { authClient, useSession } from "@/lib/auth-client";
import { COPILOT_RUNTIME_URL } from "@/lib/constants";
import { getQueryClient } from "@/lib/query-client";

const CopilotKitProvider = dynamic(
  () => import("@copilotkit/react-core/v2").then((m) => m.CopilotKitProvider),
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
    React.useState(false);
  const gatewayUrl =
    env.NEXT_PUBLIC_GATEWAY_HTTPS || env.NEXT_PUBLIC_GATEWAY_HTTP;
  const hasGateway = Boolean(
    gatewayUrl ||
    process.env.NODE_ENV === "production" ||
    hasFeatureGatewayOverride,
  );

  useEffect(() => {
    if (!gatewayUrl && process.env.NODE_ENV === "development") {
      void import("@workspace/mocks/init")
        .then(({ initMocks }) => initMocks())
        .then(async () => {
          await queryClient.invalidateQueries();
          await queryClient.refetchQueries(
            { type: "active" },
            { cancelRefetch: true },
          );
        })
        .catch((error: unknown) => {
          console.error("Failed to initialize storefront mocks:", error);
        });
    }
  }, [gatewayUrl, queryClient]);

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
  }, [isCopilotEnabled, setIsCopilotEnabled, gatewayUrl, queryClient]);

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

  return (
    <QueryClientProvider client={queryClient}>
      <NextThemesProvider
        attribute="class"
        defaultTheme="light"
        disableTransitionOnChange
        enableColorScheme
      >
        <PrefetchCrossZoneLinksProvider>
          {shouldShowCopilot ? (
            <CopilotKitProvider
              runtimeUrl={COPILOT_RUNTIME_URL}
              generativeUI={{ ui: bookwormCatalog }}
            >
              <div className="pb-16 md:pb-0">{children}</div>
            </CopilotKitProvider>
          ) : (
            <div className="pb-16 md:pb-0">{children}</div>
          )}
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
  isCopilotEnabled,
}: Readonly<{
  children: React.ReactNode;
  isCopilotEnabled: boolean;
}>) {
  const queryClient = getQueryClient();

  return (
    <JotaiProvider>
      <HydrateAtoms queryClient={queryClient}>
        <ProvidersContent
          isCopilotEnabled={isCopilotEnabled}
          queryClient={queryClient}
        >
          {children}
        </ProvidersContent>
      </HydrateAtoms>
    </JotaiProvider>
  );
}
