"use client";

import type * as React from "react";

import { type QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { PrefetchCrossZoneLinksProvider } from "@vercel/microfrontends/next/client";
import { Provider as JotaiProvider } from "jotai";
import { queryClientAtom } from "jotai-tanstack-query";
import { useHydrateAtoms } from "jotai/utils";

import { Toaster } from "@workspace/ui/components/sonner";

import { PwaInstallPrompt } from "../pwa/pwa-install-prompt";
import { PwaRegister } from "../pwa/pwa-register";
import { BackToTop } from "./back-to-top";
import { WebVitalsReporter } from "./web-vitals-reporter";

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

export function StorefrontProvidersShell({
  children,
  queryClient,
  devtools,
}: Readonly<{
  children: React.ReactNode;
  queryClient: QueryClient;
  devtools?: React.ReactNode;
}>) {
  return (
    <JotaiProvider>
      <HydrateAtoms queryClient={queryClient}>
        <QueryClientProvider client={queryClient}>
          <PrefetchCrossZoneLinksProvider>
            {children}
            <BackToTop />
            <PwaInstallPrompt />
            <PwaRegister />
            <Toaster />
            <WebVitalsReporter />
            {devtools}
          </PrefetchCrossZoneLinksProvider>
        </QueryClientProvider>
      </HydrateAtoms>
    </JotaiProvider>
  );
}
