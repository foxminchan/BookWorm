"use client";

export function StorefrontGlobalError({
  reset,
}: Readonly<{
  error: Error & { digest?: string };
  reset: () => void;
}>) {
  return (
    <html lang="en">
      <body className="flex min-h-dvh items-center justify-center bg-background px-4 font-sans text-foreground antialiased">
        <div className="w-full max-w-md space-y-6 text-center">
          <h1 className="text-3xl font-semibold">Application Error</h1>
          <p className="text-sm text-muted-foreground">
            A critical error occurred. Please reload or try again.
          </p>
          <button
            type="button"
            onClick={reset}
            className="rounded-full bg-primary px-6 py-2.5 text-sm font-medium text-primary-foreground"
          >
            Try Again
          </button>
        </div>
      </body>
    </html>
  );
}
