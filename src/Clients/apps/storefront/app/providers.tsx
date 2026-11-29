"use client";

import * as React from "react";
import { useEffect, useState } from "react";

import dynamic from "next/dynamic";

import { type QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { PrefetchCrossZoneLinksProvider } from "@vercel/microfrontends/next/client";
import { Provider as JotaiProvider, useAtom, useSetAtom } from "jotai";
import { queryClientAtom } from "jotai-tanstack-query";
import { useHydrateAtoms } from "jotai/utils";
import { ThemeProvider as NextThemesProvider } from "next-themes";

import { isAuthenticatedAtom } from "@workspace/storefront-shell/atoms/basket-atom";
import { BackToTop } from "@workspace/storefront-shell/components/back-to-top";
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
  const [copilotEnabled, setIsCopilotEnabled] = useAtom(isCopilotEnabledAtom);
  const setIsAuthenticated = useSetAtom(isAuthenticatedAtom);
  const { data: session } = useSession();
  const gatewayUrl =
    env.NEXT_PUBLIC_GATEWAY_HTTPS || env.NEXT_PUBLIC_GATEWAY_HTTP;
  const [devFlags, setDevFlags] = useState<{
    copilotEnabled?: boolean;
    gatewayAvailable?: boolean;
  } | null>(null);
  const hasGateway = Boolean(
    gatewayUrl ||
    process.env.NODE_ENV === "production" ||
    (process.env.NODE_ENV === "development" &&
      devFlags?.gatewayAvailable !== false),
  );
  const shouldMock = !gatewayUrl && process.env.NODE_ENV === "development";
  const [isMocksReady, setIsMocksReady] = useState(!shouldMock);

  useEffect(() => {
    let resolvedCopilotEnabled = isCopilotEnabled;
    if (process.env.NODE_ENV === "development") {
      try {
        const raw = globalThis.localStorage.getItem("feature-flags");
        if (raw) {
          const parsed = JSON.parse(raw) as {
            copilotEnabled?: boolean;
            gatewayAvailable?: boolean;
          };
          setDevFlags(parsed);
          if (typeof parsed.copilotEnabled === "boolean") {
            resolvedCopilotEnabled = parsed.copilotEnabled;
          }
        }
      } catch {
        // Ignore invalid localStorage feature-flags
      }
    }
    setIsCopilotEnabled(resolvedCopilotEnabled);
  }, [isCopilotEnabled, setIsCopilotEnabled]);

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
    setIsAuthenticated(!!session?.user);
  }, [session, setIsAuthenticated]);

  useAccessToken(authClient, useSession);

  // The chat agent (AG-UI) requires an authenticated user
  const shouldShowCopilot = !!copilotEnabled && hasGateway && !!session?.user;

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
          {isMocksReady ? (
            shouldShowCopilot ? (
              <CopilotKitProvider
                runtimeUrl={COPILOT_RUNTIME_URL}
                generativeUI={{ ui: bookwormCatalog }}
              >
                <div className="pb-16 md:pb-0">{children}</div>
              </CopilotKitProvider>
            ) : (
              <div className="pb-16 md:pb-0">{children}</div>
            )
          ) : null}
          <BackToTop />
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
