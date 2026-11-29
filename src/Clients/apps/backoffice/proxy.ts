import { NextResponse } from "next/server";
import type { NextRequest } from "next/server";

import { auth } from "@/lib/auth";
import { hasMockAuthenticatedCookie } from "@/lib/mock-session";

const LOGIN_PATH = "/login";

async function getValidatedSession(request: NextRequest) {
  try {
    const session = await auth.api.getSession({
      headers: request.headers,
    });
    if (session) {
      return session;
    }
  } catch {
    // Fall through to standalone mock check or fail closed
  }

  if (hasMockAuthenticatedCookie(request.headers.get("cookie"))) {
    return { session: { id: "mock-session-id" } };
  }

  return null;
}

export async function proxy(request: NextRequest) {
  const path = request.nextUrl.pathname;
  const session = await getValidatedSession(request);

  if (path === LOGIN_PATH) {
    if (session) {
      const homeUrl = request.nextUrl.clone();
      homeUrl.pathname = "/";
      homeUrl.search = "";
      return NextResponse.redirect(homeUrl);
    }

    return NextResponse.next();
  }

  if (!session) {
    const loginUrl = request.nextUrl.clone();
    loginUrl.pathname = LOGIN_PATH;
    loginUrl.search = "";
    return NextResponse.redirect(loginUrl);
  }

  return NextResponse.next();
}

export const config = {
  matcher: [
    /*
     * Match all request paths except for the ones starting with:
     * - api (API routes)
     * - _next/static (static files)
     * - _next/image (image optimization files)
     * - favicon.ico (favicon file)
     */
    "/((?!api|_next/static|_next/image|favicon.ico|.*[.].*|mockServiceWorker[.]js).*)",
  ],
};
