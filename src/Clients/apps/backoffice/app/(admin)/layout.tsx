import type React from "react";

import { headers } from "next/headers";
import Link from "next/link";
import { redirect } from "next/navigation";

import { AUTH } from "@workspace/utils/constants";

import { AuthGuard } from "@/components/auth-guard";
import { DashboardHeader } from "@/components/dashboard-header";
import { DashboardNav } from "@/components/dashboard-nav";
import { MobileBlocker } from "@/components/mobile-blocker";
import { env } from "@/env.mjs";
import { auth } from "@/lib/auth";

const ALLOWED_BACKOFFICE_ROLES = new Set(["admin", "business_user"]);

function extractRolesFromJwt(token: string): string[] | null {
  const parts = token.split(".");
  if (parts.length < 2 || !parts[1]) {
    return null;
  }

  try {
    const payload = JSON.parse(
      Buffer.from(parts[1], "base64url").toString("utf8"),
    ) as { roles?: unknown };

    if (!Array.isArray(payload.roles)) {
      return null;
    }

    return payload.roles.filter(
      (role): role is string => typeof role === "string",
    );
  } catch (error) {
    console.warn("Failed to decode JWT roles claim:", {
      errorName: error instanceof Error ? error.name : "UnknownError",
    });
    return null;
  }
}

async function resolveBackofficeSession(reqHeaders: Headers): Promise<{
  isAuthenticated: boolean;
  roles: string[] | null;
}> {
  try {
    const session = await auth.api.getSession({ headers: reqHeaders });
    if (!session?.user) {
      return { isAuthenticated: false, roles: null };
    }

    const accounts = await auth.api.listUserAccounts({ headers: reqHeaders });
    const account = accounts?.find((item) => item.providerId === AUTH.PROVIDER);

    if (!account) {
      return { isAuthenticated: true, roles: null };
    }

    const token = await auth.api.getAccessToken({
      body: { accountId: account.id },
      headers: reqHeaders,
    });

    return {
      isAuthenticated: true,
      roles: token?.accessToken ? extractRolesFromJwt(token.accessToken) : null,
    };
  } catch (error) {
    console.error("Failed to resolve backoffice session:", {
      errorName: error instanceof Error ? error.name : "UnknownError",
      errorMessage: error instanceof Error ? error.message : String(error),
    });
    return { isAuthenticated: false, roles: null };
  }
}

async function enforceBackofficeAuth(): Promise<void> {
  const isDevMockMode =
    process.env.NODE_ENV === "development" &&
    !env.NEXT_PUBLIC_GATEWAY_HTTPS &&
    !env.NEXT_PUBLIC_GATEWAY_HTTP;

  if (isDevMockMode) {
    return;
  }

  const reqHeaders = await headers();
  const { isAuthenticated, roles } = await resolveBackofficeSession(reqHeaders);

  if (!isAuthenticated) {
    redirect("/login");
  }

  if (
    !roles?.some((role) => ALLOWED_BACKOFFICE_ROLES.has(role.toLowerCase()))
  ) {
    redirect("/unauthorized");
  }
}

export default async function AdminLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  await enforceBackofficeAuth();

  return (
    <AuthGuard>
      <MobileBlocker>
        <Link
          href="#main-content"
          className="sr-only focus:not-sr-only focus:absolute focus:top-4 focus:left-4 focus:z-50 focus:rounded-md focus:bg-primary focus:px-4 focus:py-2 focus:text-primary-foreground focus:ring-2 focus:ring-ring focus:ring-offset-2 focus:outline-none"
        >
          Skip to main content
        </Link>
        <div className="flex h-dvh bg-background">
          <DashboardNav />

          <div className="flex flex-1 flex-col overflow-hidden">
            <DashboardHeader />
            <main
              id="main-content"
              className="flex-1 overflow-auto bg-background p-6"
              // Scrollable region needs keyboard access (axe scrollable-region-focusable)
              // eslint-disable-next-line jsx-a11y/no-noninteractive-tabindex
              tabIndex={0}
            >
              {children}
            </main>
          </div>
        </div>
      </MobileBlocker>
    </AuthGuard>
  );
}
