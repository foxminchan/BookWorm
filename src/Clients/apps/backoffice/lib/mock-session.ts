const MOCK_AUTH_COOKIE_NAME = "mock-auth-state";

/**
 * Returns true only when Backoffice is running in standalone mocked
 * development mode (no gateway URL and no Entra ID configuration).
 */
export function isStandaloneMockMode(): boolean {
  if (process.env.NODE_ENV !== "development") {
    return false;
  }

  const gatewayUrl =
    process.env.NEXT_PUBLIC_GATEWAY_HTTPS ||
    process.env.NEXT_PUBLIC_GATEWAY_HTTP;
  const hasEntraConfig = Boolean(
    process.env.ENTRA_TENANT_ID || process.env.ENTRA_CLIENT_ID,
  );

  return !gatewayUrl && !hasEntraConfig;
}

/**
 * Checks whether the request carries an explicit authenticated mock cookie
 * in standalone mocked development mode.
 */
export function hasMockAuthenticatedCookie(
  cookieHeader: string | null,
): boolean {
  if (!isStandaloneMockMode() || !cookieHeader) {
    return false;
  }

  return cookieHeader
    .split(";")
    .some((part) => part.trim() === `${MOCK_AUTH_COOKIE_NAME}=authenticated`);
}
