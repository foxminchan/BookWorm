"use client";

import { useCallback, useEffect, useState } from "react";

import { Button } from "@workspace/ui/components/button";
import { Card, CardContent } from "@workspace/ui/components/card";
import { MicrosoftIcon } from "@workspace/ui/components/icons";
import { Spinner } from "@workspace/ui/components/spinner";
import { AUTH } from "@workspace/utils/constants";

import { useUserContext } from "@/hooks/useUserContext";
import { signIn } from "@/lib/auth-client";

type AuthStatusCardProps = Readonly<{
  title: string;
  description: string;
  showProviderIcon?: boolean;
  errorMessage?: string | null;
  onRetry?: () => void;
}>;

function AuthStatusCard({
  title,
  description,
  showProviderIcon = false,
  errorMessage,
  onRetry,
}: AuthStatusCardProps) {
  const isError = Boolean(errorMessage);

  return (
    <div className="bg-background flex h-dvh items-center justify-center">
      <Card
        className="border-muted/50 w-full max-w-md shadow-lg"
        role={isError ? "alert" : "status"}
        aria-live={isError ? "assertive" : "polite"}
        aria-busy={!isError}
      >
        <CardContent className="space-y-6 pt-6 pb-6">
          <div
            className="flex items-center justify-center gap-3"
            aria-hidden="true"
          >
            {showProviderIcon && <MicrosoftIcon className="size-7" />}
            {!isError && <Spinner className="size-8" />}
          </div>
          <div className="space-y-2 text-center">
            <h1 className="text-foreground text-xl font-semibold">{title}</h1>
            <p className="text-muted-foreground text-sm">
              {errorMessage ?? description}
            </p>
          </div>
          {isError && onRetry && (
            <div className="flex justify-center">
              <Button type="button" onClick={onRetry} className="gap-2">
                <MicrosoftIcon className="size-4" aria-hidden="true" />
                <span>Sign in with Microsoft</span>
              </Button>
            </div>
          )}
        </CardContent>
      </Card>
    </div>
  );
}

const ALLOWED_BACKOFFICE_ROLES = new Set([
  "admin",
  "business",
  "business_user",
]);

function normalizeRoles(value: unknown): string[] {
  if (typeof value === "string") {
    return [value.trim().toLowerCase()];
  }
  if (Array.isArray(value)) {
    return value
      .filter((item): item is string => typeof item === "string")
      .map((item) => item.trim().toLowerCase());
  }
  return [];
}

/** Checks whether the authenticated user holds an allowed backoffice role. */
export function hasBackofficeRole(user: unknown): boolean {
  if (!user || typeof user !== "object") {
    return false;
  }

  const record = user as Record<string, unknown>;
  const roles = [
    ...normalizeRoles(record.roles),
    ...normalizeRoles(record.role),
  ];

  return roles.some((role) => ALLOWED_BACKOFFICE_ROLES.has(role));
}

export function AuthGuard({
  children,
}: Readonly<{ children: React.ReactNode }>) {
  const {
    user,
    isAuthenticated,
    isLoading,
    error: sessionError,
  } = useUserContext();
  const [authError, setAuthError] = useState<string | null>(null);
  const isAuthorized = isAuthenticated && hasBackofficeRole(user);

  const triggerSignIn = useCallback(() => {
    setAuthError(null);
    Promise.resolve(
      signIn.social({
        provider: AUTH.PROVIDER,
        callbackURL: AUTH.CALLBACK_URL,
      }),
    )
      .then((result) => {
        if (
          result &&
          typeof result === "object" &&
          "error" in result &&
          result.error
        ) {
          setAuthError(
            "Unable to start Microsoft Entra ID sign-in. Please try again.",
          );
        }
      })
      .catch(() => {
        setAuthError(
          "Unable to start Microsoft Entra ID sign-in. Please try again.",
        );
      });
  }, []);

  useEffect(() => {
    if (!isLoading && !isAuthenticated && !sessionError) {
      triggerSignIn();
    }
  }, [isAuthenticated, isLoading, sessionError, triggerSignIn]);

  if (isLoading) {
    return (
      <AuthStatusCard
        title="Loading Dashboard"
        description="Please wait while we verify your credentials..."
      />
    );
  }

  if (!isAuthenticated) {
    const errorMessage =
      authError ??
      (sessionError
        ? "Unable to verify your session. Please sign in again."
        : null);

    return (
      <AuthStatusCard
        title="Authentication Required"
        description="Redirecting to secure login..."
        showProviderIcon
        errorMessage={errorMessage}
        onRetry={triggerSignIn}
      />
    );
  }

  if (!isAuthorized) {
    return (
      <AuthStatusCard
        title="Access Denied"
        description="You do not have permission to access the backoffice."
        showProviderIcon
        errorMessage="Access denied. An administrator or business role is required."
      />
    );
  }

  return children;
}
