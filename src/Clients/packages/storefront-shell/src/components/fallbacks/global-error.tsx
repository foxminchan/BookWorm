"use client";

import { GlobalErrorView } from "@workspace/ui/components/global-error-view";

export function StorefrontGlobalError({
  error,
  reset,
}: Readonly<{
  error: Error & { digest?: string };
  reset: () => void;
}>) {
  return <GlobalErrorView appName="Storefront" error={error} reset={reset} />;
}
