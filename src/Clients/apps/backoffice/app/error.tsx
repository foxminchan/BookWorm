"use client";

import { useEffect } from "react";

import Link from "next/link";

import { Button } from "@workspace/ui/components/button";

export default function ErrorBoundary({
  error,
  reset,
}: Readonly<{
  error: Error & { digest?: string };
  reset: () => void;
}>) {
  useEffect(() => {
    console.error("Backoffice error boundary caught:", {
      name: error.name,
      message: error.message,
      digest: error.digest,
      pathname:
        globalThis.window === undefined
          ? undefined
          : globalThis.window.location.pathname,
    });
  }, [error]);

  return (
    <div className="flex min-h-dvh items-center justify-center bg-background px-4">
      <div className="space-y-6 text-center">
        <div className="space-y-2">
          <h1 className="text-3xl font-bold text-balance text-foreground">
            Something went wrong
          </h1>
          <p className="max-w-md text-pretty text-foreground/60">
            An unexpected error occurred. Please try again or return to the
            dashboard.
          </p>
          {error.digest && (
            <p className="font-mono text-xs text-muted-foreground">
              Reference ID: {error.digest}
            </p>
          )}
        </div>

        <div className="flex justify-center gap-3">
          <Button type="button" onClick={reset}>
            Try Again
          </Button>
          <Button
            render={<Link href="/">Go to Dashboard</Link>}
            nativeButton={false}
            variant="outline"
          />
        </div>
      </div>
    </div>
  );
}
