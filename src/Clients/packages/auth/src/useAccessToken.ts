"use client";

import { useCallback, useEffect, useRef } from "react";

import { apiClient } from "@workspace/api-client/client";
import { AUTH } from "@workspace/utils/constants";

/**
 * Minimal contract for the auth client's token retrieval method.
 * Only the subset of the Better Auth client used by this hook.
 */
type AuthClientLike = {
  listAccounts(): Promise<{
    data?: { id: string; providerId: string }[] | null;
  }>;
  getAccessToken(opts: {
    accountId: string;
  }): Promise<{ data?: { accessToken?: string } | null }>;
};

/**
 * Minimal contract for the session hook.
 * Mirrors the return shape of Better Auth's `useSession`.
 */
type UseSessionHook = () => { data: { user?: { id?: string } } | null };

type CachedToken = {
  token: string;
  expiresAtMs: number;
};

const TOKEN_EXPIRY_BUFFER_MS = 60_000;

function decodeJwtExpiryMs(token: string): number | null {
  try {
    const [, payload] = token.split(".");
    if (!payload) {
      return null;
    }

    const base64 = payload.replaceAll("-", "+").replaceAll("_", "/");
    const padded = base64.padEnd(Math.ceil(base64.length / 4) * 4, "=");
    const decoded = JSON.parse(atob(padded)) as { exp?: unknown };

    return typeof decoded.exp === "number" ? decoded.exp * 1000 : null;
  } catch {
    return null;
  }
}

/**
 * Registers an async token provider with the shared API client so every
 * outgoing request includes an `Authorization: Bearer <token>` header.
 *
 * Caches the resolved account ID and JWT expiration in refs and deduplicates
 * concurrent calls to avoid redundant Better Auth lookups.
 *
 * @param authClient - The Better Auth client instance (app-specific).
 * @param useSessionHook - The `useSession` hook from the app's auth client.
 */
export function useAccessToken(
  authClient: AuthClientLike,
  useSessionHook: UseSessionHook,
): void {
  const { data: session } = useSessionHook();
  const isAuthenticated = !!session?.user;
  const userId = session?.user?.id ?? null;

  const accountIdRef = useRef<string | null>(null);
  const tokenCacheRef = useRef<CachedToken | null>(null);
  const inFlightRef = useRef<Promise<string | null> | null>(null);
  const generationRef = useRef(0);

  useEffect(() => {
    generationRef.current += 1;
    accountIdRef.current = null;
    tokenCacheRef.current = null;
    inFlightRef.current = null;
  }, [isAuthenticated, userId]);

  const getToken = useCallback(async (): Promise<string | null> => {
    if (!isAuthenticated) {
      accountIdRef.current = null;
      tokenCacheRef.current = null;
      return null;
    }

    const cached = tokenCacheRef.current;
    if (cached && Date.now() + TOKEN_EXPIRY_BUFFER_MS < cached.expiresAtMs) {
      return cached.token;
    }

    if (inFlightRef.current) {
      return inFlightRef.current;
    }

    const generation = generationRef.current;
    const promise = (async () => {
      try {
        let accountId = accountIdRef.current;
        if (!accountId) {
          const { data: accounts } = await authClient.listAccounts();
          const account = accounts?.find(
            (account) => account.providerId === AUTH.PROVIDER,
          );

          if (!account || generationRef.current !== generation) {
            return null;
          }

          accountId = account.id;
          accountIdRef.current = accountId;
        }

        const { data } = await authClient.getAccessToken({
          accountId,
        });

        if (generationRef.current !== generation) {
          return null;
        }

        const token = data?.accessToken ?? null;
        if (token) {
          const expiresAtMs = decodeJwtExpiryMs(token);
          tokenCacheRef.current =
            expiresAtMs !== null ? { token, expiresAtMs } : null;
        } else {
          tokenCacheRef.current = null;
        }

        return token;
      } catch (error) {
        if (generationRef.current === generation) {
          accountIdRef.current = null;
          tokenCacheRef.current = null;
        }
        console.warn("Failed to retrieve access token:", {
          errorName: error instanceof Error ? error.name : "UnknownError",
          errorMessage: error instanceof Error ? error.message : String(error),
        });
        return null;
      } finally {
        if (generationRef.current === generation) {
          inFlightRef.current = null;
        }
      }
    })();

    inFlightRef.current = promise;
    return promise;
  }, [isAuthenticated, authClient]);

  useEffect(() => {
    apiClient.setTokenProvider(getToken);
  }, [getToken]);
}
