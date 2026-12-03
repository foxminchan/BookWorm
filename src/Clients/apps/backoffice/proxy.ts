import { NextResponse } from "next/server";
import type { NextRequest } from "next/server";

import { getSessionCookie } from "@workspace/auth/server";
import { resolvePublicOrigin } from "@workspace/utils/proxy";

const BACKOFFICE_COOKIE_PREFIX = "backoffice-auth";
const BACKOFFICE_BASE_PATH = "/backoffice";

function matchesRoute(path: string, route: string): boolean {
  const prefixedRoute = `${BACKOFFICE_BASE_PATH}${route}`;
  return (
    path === route ||
    path.startsWith(`${route}/`) ||
    path === prefixedRoute ||
    path.startsWith(`${prefixedRoute}/`)
  );
}

export function proxy(request: NextRequest) {
  if (
    process.env.NODE_ENV === "development" &&
    !process.env.NEXT_PUBLIC_GATEWAY_HTTPS &&
    !process.env.NEXT_PUBLIC_GATEWAY_HTTP
  ) {
    return NextResponse.next();
  }

  const path = request.nextUrl.pathname;
  const sessionToken = getSessionCookie(request, {
    cookiePrefix: BACKOFFICE_COOKIE_PREFIX,
  });

  const isLoginRoute = matchesRoute(path, "/login");
  const isUnauthorizedRoute = matchesRoute(path, "/unauthorized");

  if (isLoginRoute && sessionToken) {
    return NextResponse.redirect(
      new URL(BACKOFFICE_BASE_PATH, resolvePublicOrigin(request)),
    );
  }

  if (!isLoginRoute && !isUnauthorizedRoute && !sessionToken) {
    return NextResponse.redirect(
      new URL(`${BACKOFFICE_BASE_PATH}/login`, resolvePublicOrigin(request)),
    );
  }

  return NextResponse.next();
}

export const config = {
  matcher: [
    String.raw`/((?!api|_next/static|_next/image|favicon.ico|.*\..*|mockServiceWorker\.js).*)`,
  ],
};
