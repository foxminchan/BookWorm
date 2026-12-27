import { headers } from "next/headers";
import type { NextRequest } from "next/server";

import { HttpAgent } from "@ag-ui/client";
import {
  CopilotKitRuntime,
  createCopilotKitRuntimeHandler,
} from "@copilotkit/runtime";

import { API_ENDPOINTS } from "@workspace/api-client/endpoints";

import { COPILOT_RUNTIME_URL } from "@/config/app-config";
import { env } from "@/env.mjs";
import { BOOKWORM_CATALOG_ID } from "@/features/chat/a2ui/constants";
import { getAccessToken } from "@/lib/server-auth";

const jsonResponse = (status: number, body: Record<string, unknown>) =>
  new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });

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

const handleRequest = async (req: NextRequest) => {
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
    console.error("CopilotKit runtime error:", {
      method: req.method,
      pathname: req.nextUrl.pathname,
      agentName: env.NEXT_PUBLIC_COPILOT_AGENT_NAME,
      errorName: error instanceof Error ? error.name : "UnknownError",
      errorMessage: error instanceof Error ? error.message : String(error),
    });
    return jsonResponse(500, {
      error: "Failed to process request",
      message: "An unexpected error occurred while processing your request.",
    });
  }
};

export const GET = handleRequest;
export const POST = handleRequest;
