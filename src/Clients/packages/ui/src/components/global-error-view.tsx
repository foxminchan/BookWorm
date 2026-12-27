"use client";

import { useEffect } from "react";

export interface GlobalErrorViewProps {
  appName: string;
  error: Error & { digest?: string };
  reset: () => void;
  headingClassName?: string;
  buttonClassName?: string;
}

export function GlobalErrorView({
  appName,
  error,
  reset,
  headingClassName = "text-3xl font-semibold",
  buttonClassName = "rounded-full bg-primary px-6 py-2.5 text-sm font-medium text-primary-foreground",
}: Readonly<GlobalErrorViewProps>) {
  useEffect(() => {
    console.error(`${appName} global error boundary caught:`, {
      name: error.name,
      message: error.message,
      digest: error.digest,
      pathname:
        globalThis.window === undefined
          ? undefined
          : globalThis.window.location.pathname,
    });
  }, [appName, error]);

  return (
    <html lang="en">
      <body className="flex min-h-dvh items-center justify-center bg-background px-4 font-sans text-foreground antialiased">
        <div className="w-full max-w-md space-y-6 text-center">
          <h1 className={headingClassName}>Application Error</h1>
          <p className="text-sm text-muted-foreground">
            A critical error occurred. Please reload or try again.
          </p>
          {error.digest && (
            <p className="font-mono text-xs text-muted-foreground">
              Reference ID: {error.digest}
            </p>
          )}
          <button type="button" onClick={reset} className={buttonClassName}>
            Try Again
          </button>
        </div>
      </body>
    </html>
  );
}
