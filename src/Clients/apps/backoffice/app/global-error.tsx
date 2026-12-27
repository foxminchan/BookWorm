"use client";

import { GlobalErrorView } from "@workspace/ui/components/global-error-view";

export default function GlobalError({
  error,
  reset,
}: Readonly<{
  error: Error & { digest?: string };
  reset: () => void;
}>) {
  return (
    <GlobalErrorView
      appName="Backoffice"
      error={error}
      reset={reset}
      headingClassName="text-2xl font-bold"
      buttonClassName="rounded-md bg-primary px-4 py-2 text-sm font-medium text-primary-foreground"
    />
  );
}
