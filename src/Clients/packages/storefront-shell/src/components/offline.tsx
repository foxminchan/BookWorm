"use client";

import { Link } from "@vercel/microfrontends/next/client";
import { Home, RefreshCw, WifiOff } from "lucide-react";

import { Button } from "@workspace/ui/components/button";

export function StorefrontOffline() {
  return (
    <div className="bg-background flex min-h-dvh items-center justify-center px-4">
      <div className="w-full max-w-2xl space-y-8 text-center">
        <div className="space-y-4">
          <div className="bg-muted mx-auto flex size-20 items-center justify-center rounded-full">
            <WifiOff
              className="text-muted-foreground size-10"
              aria-hidden="true"
            />
          </div>
          <h1 className="text-foreground font-serif text-4xl font-medium text-balance md:text-5xl">
            You&apos;re Offline
          </h1>
          <p className="text-muted-foreground mx-auto max-w-md text-lg leading-relaxed text-pretty">
            We couldn&apos;t reach BookWorm right now. Check your internet
            connection and try again.
          </p>
        </div>
        <div className="flex flex-col items-center justify-center gap-4 pt-6 sm:flex-row">
          <Button
            type="button"
            size="lg"
            className="shadow-primary/20 gap-2 rounded-full px-8 shadow-lg"
            onClick={() => window.location.reload()}
          >
            <RefreshCw className="size-5" aria-hidden="true" />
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
