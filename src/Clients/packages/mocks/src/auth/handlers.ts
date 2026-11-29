import { HttpResponse, type RequestHandler, http } from "msw";

const MOCK_ADMIN_USER = {
  id: "admin-1",
  name: "Admin User",
  email: "admin@bookworm.com",
  emailVerified: true,
  roles: ["admin"],
};

const MOCK_CUSTOMER_USER = {
  id: "test-user-id",
  name: "Test User",
  email: "test@example.com",
  emailVerified: true,
  roles: ["customer"],
};

function createSessionPayload(user: typeof MOCK_ADMIN_USER) {
  return {
    session: {
      id: "mock-session-id",
      userId: user.id,
      expiresAt: new Date(Date.now() + 3600 * 1000).toISOString(),
      token: "mock-session-token",
    },
    user,
  };
}

function handleGetSession({
  request,
  cookies,
}: {
  request: Request;
  cookies: Record<string, string>;
}) {
  const authState = cookies["mock-auth-state"];
  if (authState === "unauthenticated") {
    return HttpResponse.json(null);
  }

  const isBackoffice = new URL(request.url).pathname.startsWith("/backoffice");
  if (isBackoffice) {
    return HttpResponse.json(createSessionPayload(MOCK_ADMIN_USER));
  }

  if (
    authState === "authenticated" ||
    Boolean(cookies["better-auth.session_token"])
  ) {
    return HttpResponse.json(createSessionPayload(MOCK_CUSTOMER_USER));
  }

  return HttpResponse.json(null);
}

function handleSignOut() {
  return HttpResponse.json(
    { success: true },
    {
      headers: {
        "Set-Cookie": "mock-auth-state=unauthenticated; Path=/",
      },
    },
  );
}

async function handleSignInSocial({ request }: { request: Request }) {
  const isBackoffice = new URL(request.url).pathname.startsWith("/backoffice");

  if (!isBackoffice) {
    // Allow auth redirect pages (/login, /register) to render their status UI
    // before the client navigates to the external Entra ID authorization URL.
    await new Promise((resolve) => setTimeout(resolve, 800));
  }

  return HttpResponse.json({
    url: "https://login.microsoftonline.com/common/oauth2/v2.0/authorize",
    redirect: !isBackoffice,
  });
}

function handleListAccounts() {
  return HttpResponse.json([
    {
      id: "mock-account-1",
      providerId: "microsoft-entra-id",
    },
  ]);
}

function handleGetAccessToken() {
  return HttpResponse.json({
    accessToken: "mock-access-token",
  });
}

export const authHandlers: RequestHandler[] = [
  http.get("*/api/auth/get-session", handleGetSession),
  http.get("*/backoffice/get-session", handleGetSession),
  http.post("*/api/auth/sign-out", handleSignOut),
  http.post("*/backoffice/sign-out", handleSignOut),
  http.post("*/api/auth/sign-in/social", handleSignInSocial),
  http.post("*/backoffice/sign-in/social", handleSignInSocial),
  http.get("*/api/auth/list-accounts", handleListAccounts),
  http.get("*/backoffice/list-accounts", handleListAccounts),
  http.post("*/api/auth/get-access-token", handleGetAccessToken),
  http.post("*/backoffice/get-access-token", handleGetAccessToken),
];
