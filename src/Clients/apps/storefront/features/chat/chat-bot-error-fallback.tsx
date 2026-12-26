"use client";

import { AlertCircle, RefreshCw } from "lucide-react";

import { Button } from "@workspace/ui/components/button";

export function ChatBotErrorFallback({
  onReset,
}: Readonly<{ onReset: () => void }>) {
  return (
    <div className="flex h-full flex-col items-center justify-center gap-4 p-6">
      <div className="flex h-16 w-16 items-center justify-center rounded-full bg-red-100 dark:bg-red-950">
        <AlertCircle className="h-8 w-8 text-red-600 dark:text-red-400" />
      </div>
      <div className="text-center">
        <h3 className="mb-2 text-lg font-semibold">Something went wrong</h3>
        <p className="mb-4 text-sm text-muted-foreground">
          The chat encountered an error. Please try again.
        </p>
        <Button onClick={onReset} size="sm" className="gap-2">
          <RefreshCw className="h-4 w-4" />
          Retry
        </Button>
      </div>
    </div>
  );
}
