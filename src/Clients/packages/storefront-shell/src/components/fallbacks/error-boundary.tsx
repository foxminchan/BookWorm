"use client";

import { useEffect } from "react";

import { Link } from "@vercel/microfrontends/next/client";
import { Home, RotateCcw } from "lucide-react";

import { Button } from "@workspace/ui/components/button";

export function StorefrontErrorBoundary({
  error,
  reset,
  logPrefix = "Error boundary caught:",
}: Readonly<{
  error: Error & { digest?: string };
  reset: () => void;
  logPrefix?: string;
}>) {
  useEffect(() => {
    console.error(logPrefix, {
      name: error.name,
      message: error.message,
      digest: error.digest,
      pathname:
        globalThis.window === undefined
          ? undefined
          : globalThis.window.location.pathname,
    });
  }, [error, logPrefix]);

  return (
    <div className="flex min-h-dvh items-center justify-center bg-background px-4">
      <div className="w-full max-w-2xl space-y-8 text-center">
        <div className="space-y-4">
          <h1 className="font-serif text-4xl font-medium text-balance text-foreground md:text-5xl">
            Something Went Wrong
          </h1>
          <p className="mx-auto max-w-md text-lg leading-relaxed text-pretty text-muted-foreground">
            An unexpected error occurred while loading this page. Please try
            again or return home.
          </p>
          {error.digest && (
            <p className="font-mono text-xs text-muted-foreground">
              Reference ID: {error.digest}
            </p>
          )}
        </div>
        <div className="flex flex-col items-center justify-center gap-4 pt-6 sm:flex-row">
          <Button
            type="button"
            size="lg"
            onClick={reset}
            className="gap-2 rounded-full px-8 shadow-lg shadow-primary/20"
          >
            <RotateCcw className="size-5" />
            Try Again
          </Button>
          <Button
            render={
              <Link href="/">
                <Home className="size-5" />
                Return Home
              </Link>
            }
            nativeButton={false}
            variant="outline"
            size="lg"
            className="gap-2 rounded-full bg-transparent px-8"
          />
        </div>
      </div>
    </div>
  );
}
