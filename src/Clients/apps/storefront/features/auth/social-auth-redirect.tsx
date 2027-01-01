"use client";

import { Suspense, useCallback, useEffect, useState } from "react";

import { useSearchParams } from "next/navigation";

import { Loader2 } from "lucide-react";

import { signIn } from "@workspace/storefront-shell/auth-client";
import { Button } from "@workspace/ui/components/button";
import { MicrosoftIcon } from "@workspace/ui/components/icons";
import { AUTH } from "@workspace/utils/constants";

type SocialAuthRedirectProps = Readonly<{
  title: string;
  description: string;
  errorContext: string;
  readCallbackFromQuery?: boolean;
}>;

function getSafeCallbackUrl(raw: string | null): string {
  if (
    raw &&
    raw.startsWith("/") &&
    !raw.startsWith("//") &&
    !raw.startsWith("/\\") &&
    !/[\\\r\n]/.test(raw)
  ) {
    try {
      const parsed = new URL(raw, "https://placeholder.local");
      if (parsed.origin === "https://placeholder.local") {
        return raw;
      }
    } catch {
      return AUTH.CALLBACK_URL;
    }
  }
  return AUTH.CALLBACK_URL;
}

type RedirectTriggerProps = Readonly<{
  callbackURL: string;
  title: string;
  description: string;
  errorContext: string;
}>;

function RedirectTrigger({
  callbackURL,
  title,
  description,
  errorContext,
}: RedirectTriggerProps) {
  const [hasError, setHasError] = useState(false);

  const triggerSignIn = useCallback(() => {
    setHasError(false);
    Promise.resolve(
      signIn.social({
        provider: AUTH.PROVIDER,
        callbackURL,
      }),
    )
      .then((result) => {
        if (
          result &&
          typeof result === "object" &&
          "error" in result &&
          result.error
        ) {
          console.error(errorContext, result.error);
          setHasError(true);
        }
      })
      .catch((error: unknown) => {
        console.error(errorContext, error);
        setHasError(true);
      });
  }, [callbackURL, errorContext]);

  useEffect(() => {
    triggerSignIn();
  }, [triggerSignIn]);

  return (
    <div
      className="space-y-4 text-center"
      role={hasError ? "alert" : "status"}
      aria-live={hasError ? "assertive" : "polite"}
    >
      <div
        className="flex items-center justify-center gap-3"
        aria-hidden="true"
      >
        <MicrosoftIcon className="size-9" />
        {!hasError && <Loader2 className="size-9 animate-spin text-primary" />}
      </div>
      <h1 className="text-2xl font-semibold">{title}</h1>
      <p className="text-muted-foreground">
        {hasError
          ? "Unable to connect to Microsoft Entra ID. Please try again."
          : description}
      </p>
      {hasError && (
        <Button type="button" onClick={triggerSignIn} className="gap-2">
          <MicrosoftIcon className="size-4" aria-hidden="true" />
          <span>Continue with Microsoft</span>
        </Button>
      )}
    </div>
  );
}

function QueryRedirectContent(
  props: Readonly<Omit<SocialAuthRedirectProps, "readCallbackFromQuery">>,
) {
  const searchParams = useSearchParams();
  const callbackURL = getSafeCallbackUrl(searchParams.get("callbackUrl"));

  return <RedirectTrigger {...props} callbackURL={callbackURL} />;
}

/**
 * Initiates Microsoft Entra ID OAuth login/registration redirect with a loading fallback.
 * @param props - Heading text, error context label, and optional `callbackUrl` query reading.
 * @param props.title - Status heading shown while redirecting.
 * @param props.description - Status message shown while redirecting.
 * @param props.errorContext - Label identifying the flow in error messages.
 * @param props.readCallbackFromQuery - When `true`, reads `callbackUrl` from the URL query string inside a `Suspense` boundary.
 * @returns The redirect component, wrapped in `Suspense` when reading query params.
 */
export function SocialAuthRedirect({
  title,
  description,
  errorContext,
  readCallbackFromQuery = false,
}: SocialAuthRedirectProps) {
  if (!readCallbackFromQuery) {
    return (
      <RedirectTrigger
        callbackURL={AUTH.CALLBACK_URL}
        title={title}
        description={description}
        errorContext={errorContext}
      />
    );
  }

  return (
    <Suspense
      fallback={
        <div className="space-y-4 text-center">
          <Loader2 className="mx-auto size-12 animate-spin text-primary" />
          <h1 className="text-2xl font-semibold">{title}</h1>
        </div>
      }
    >
      <QueryRedirectContent
        title={title}
        description={description}
        errorContext={errorContext}
      />
    </Suspense>
  );
}
