import { NextResponse } from "next/server";
import type { NextRequest } from "next/server";

import { getSessionCookie } from "better-auth/cookies";

const LOGIN_PATH = "/login";

export function proxy(request: NextRequest) {
  const path = request.nextUrl.pathname;
  const sessionToken = getSessionCookie(request, {
    cookiePrefix: "backoffice-auth",
  });

  if (path === LOGIN_PATH) {
    if (sessionToken) {
      const homeUrl = request.nextUrl.clone();
      homeUrl.pathname = "/";
      homeUrl.search = "";
      return NextResponse.redirect(homeUrl);
    }

    return NextResponse.next();
  }

  if (!sessionToken) {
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
