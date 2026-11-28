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
    console.error(logPrefix, error);
  }, [error, logPrefix]);

  return (
    <div className="bg-background flex min-h-dvh items-center justify-center px-4">
      <div className="w-full max-w-2xl space-y-8 text-center">
        <div className="space-y-4">
          <h1 className="text-foreground font-serif text-4xl font-medium text-balance md:text-5xl">
            Something Went Wrong
          </h1>
          <p className="text-muted-foreground mx-auto max-w-md text-lg leading-relaxed text-pretty">
            An unexpected error occurred while loading this page. Please try
            again or return home.
          </p>
        </div>
        <div className="flex flex-col items-center justify-center gap-4 pt-6 sm:flex-row">
          <Button
            type="button"
            size="lg"
            onClick={reset}
            className="shadow-primary/20 gap-2 rounded-full px-8 shadow-lg"
          >
            <RotateCcw className="size-5" aria-hidden="true" />
            Try Again
          </Button>
          <Button
            render={
              <Link href="/">
                <Home className="size-5" aria-hidden="true" />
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
