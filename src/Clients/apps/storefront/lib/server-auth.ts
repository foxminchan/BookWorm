import { AUTH } from "@workspace/utils/constants";

import { auth } from "@/lib/auth";

/**
 * Resolves the Microsoft Entra ID access token for the current Better Auth session.
 * Better Auth refreshes the token automatically when it has expired.
 */
export const getAccessToken = async (
  requestHeaders: Headers,
): Promise<string | null> => {
  try {
    const session = await auth.api.getSession({ headers: requestHeaders });
    if (!session?.user) {
      return null;
    }

    const accounts = await auth.api.listUserAccounts({
      headers: requestHeaders,
    });
    const account = accounts?.find(
      (account) => account.providerId === AUTH.PROVIDER,
    );
    if (!account) {
      return null;
    }

    const token = await auth.api.getAccessToken({
      body: { accountId: account.id },
      headers: requestHeaders,
    });

    return token?.accessToken ?? null;
  } catch (error) {
    console.error("Failed to resolve access token for chat:", error);
    return null;
  }
};
