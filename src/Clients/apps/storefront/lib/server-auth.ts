import { AUTH } from "@workspace/utils/constants";

import { auth } from "@/lib/auth";

/**
 * Resolves the Microsoft Entra ID access token for the current Better Auth session.
 * Better Auth refreshes the token automatically when it has expired.
 * @param requestHeaders - Incoming request headers containing the session cookie.
 * @returns The access token string, or `null` when unauthenticated or unavailable.
 */
export const getAccessToken = async (
  requestHeaders: Headers,
): Promise<string | null> => {
  let stage: "getSession" | "listUserAccounts" | "getAccessToken" =
    "getSession";
  try {
    const session = await auth.api.getSession({ headers: requestHeaders });
    if (!session?.user) {
      return null;
    }

    stage = "listUserAccounts";
    const accounts = await auth.api.listUserAccounts({
      headers: requestHeaders,
    });
    const account = accounts?.find(
      (account) => account.providerId === AUTH.PROVIDER,
    );
    if (!account) {
      return null;
    }

    stage = "getAccessToken";
    const token = await auth.api.getAccessToken({
      body: { accountId: account.id },
      headers: requestHeaders,
    });

    return token?.accessToken ?? null;
  } catch (error) {
    console.error("Failed to resolve access token for chat:", {
      stage,
      errorName: error instanceof Error ? error.name : "UnknownError",
      errorMessage: error instanceof Error ? error.message : String(error),
    });
    return null;
  }
};
