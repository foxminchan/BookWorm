import { headers } from "next/headers";
import type { NextRequest } from "next/server";

import { HttpAgent } from "@ag-ui/client";
import {
  CopilotKitRuntime,
  createCopilotKitRuntimeHandler,
} from "@copilotkit/runtime/v2";

import { API_ENDPOINTS } from "@workspace/api-client/endpoints";
import { resolvePublicOrigin } from "@workspace/storefront-shell/lib/proxy";
import { AUTH } from "@workspace/utils/constants";

import { BOOKWORM_CATALOG_ID } from "@/a2ui/constants";
import { env } from "@/env.mjs";
import { auth } from "@/lib/auth";
import { COPILOT_RUNTIME_URL } from "@/lib/constants";

const jsonResponse = (status: number, body: Record<string, unknown>) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });

/**
 * Resolves the Microsoft Entra ID access token for the current Better Auth session.
 * Better Auth refreshes the token automatically when it has expired.
 */
const getAccessToken = async (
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

const getRuntime = (accessToken: string) => {
  const gatewayUrl =
    env.NEXT_PUBLIC_GATEWAY_HTTPS || env.NEXT_PUBLIC_GATEWAY_HTTP;

  if (!gatewayUrl) {
    throw new Error("Gateway URL is not configured");
  }

  const agUiUrl = `${gatewayUrl}${API_ENDPOINTS.chatting.agUi}`;
  const agentName = env.NEXT_PUBLIC_COPILOT_AGENT_NAME;

  return new CopilotKitRuntime({
    agents: {
      [agentName]: new HttpAgent({
        url: agUiUrl,
        headers: { authorization: `Bearer ${accessToken}` },
      }),
    },
    generativeUI: {
      a2uiVersion: "0.9",
      defaultCatalogId: BOOKWORM_CATALOG_ID,
    },
  });
};

const validateSameOriginRequest = (req: NextRequest): Response | null => {
  const secFetchSite = req.headers.get("sec-fetch-site");

  if (req.method === "GET" || req.method === "HEAD") {
    if (secFetchSite === "cross-site") {
      return jsonResponse(403, {
        error: "Forbidden",
        message: "Cross-site requests are not allowed.",
      });
    }
    return null;
  }

  if (
    secFetchSite &&
    secFetchSite !== "same-origin" &&
    secFetchSite !== "none"
  ) {
    return jsonResponse(403, {
      error: "Forbidden",
      message: "Cross-origin requests are not allowed.",
    });
  }

  const origin = req.headers.get("origin");
  const expectedOrigins = new Set([
    req.nextUrl.origin,
    resolvePublicOrigin(req),
  ]);

  if (!origin || !expectedOrigins.has(origin)) {
    return jsonResponse(403, {
      error: "Forbidden",
      message: "Invalid or missing request origin.",
    });
  }

  const contentType = req.headers.get("content-type")?.toLowerCase() ?? "";
  if (!contentType.startsWith("application/json")) {
    return jsonResponse(415, {
      error: "Unsupported Media Type",
      message: "Content-Type must be application/json.",
    });
  }

  return null;
};

const handleRequest = async (req: NextRequest) => {
  const csrfError = validateSameOriginRequest(req);
  if (csrfError) {
    return csrfError;
  }

  const accessToken = await getAccessToken(await headers());

  if (!accessToken) {
    return jsonResponse(401, {
      error: "Unauthorized",
      message: "You must be signed in to use the chat assistant.",
    });
  }

  try {
    const runtime = getRuntime(accessToken);
    const handler = createCopilotKitRuntimeHandler({
      runtime,
      basePath: COPILOT_RUNTIME_URL,
    });

    return await handler(req);
  } catch (error) {
    console.error("CopilotKit runtime error:", error);
    return jsonResponse(500, {
      error: "Failed to process request",
      message: "An unexpected error occurred while processing your request.",
    });
  }
};

export const GET = handleRequest;
export const POST = handleRequest;
