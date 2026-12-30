import { headers } from "next/headers";

import { API_ENDPOINTS } from "@workspace/api-client/endpoints";

import { env } from "@/env.mjs";
import { getAccessToken } from "@/lib/server-auth";

export type AgentDiscoveryCard = {
  id: string;
  name: string;
  description?: string;
};

const jsonResponse = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), {
    status,
    headers: {
      "Content-Type": "application/json",
      "Cache-Control": "no-store",
    },
  });

export const GET = async () => {
  const accessToken = await getAccessToken(await headers());

  if (!accessToken) {
    return jsonResponse(401, {
      error: "Unauthorized",
      message: "You must be signed in to discover available agents.",
    });
  }

  const gatewayUrl =
    env.NEXT_PUBLIC_GATEWAY_HTTPS || env.NEXT_PUBLIC_GATEWAY_HTTP;

  if (!gatewayUrl) {
    return jsonResponse(500, {
      error: "ConfigurationError",
      message: "Gateway URL is not configured.",
    });
  }

  try {
    const response = await fetch(
      `${gatewayUrl}${API_ENDPOINTS.chatting.agents}`,
      {
        headers: {
          authorization: `Bearer ${accessToken}`,
        },
        cache: "no-store",
        signal: AbortSignal.timeout(10_000),
      },
    );

    if (!response.ok) {
      console.error("Agent discovery upstream error:", {
        route: "/api/agents",
        status: response.status,
        statusText: response.statusText,
      });
      return jsonResponse(response.status, {
        error: "DiscoveryFailed",
        message: "Failed to retrieve agents from the chat service.",
      });
    }

    const agents = (await response.json()) as AgentDiscoveryCard[];
    return jsonResponse(200, agents);
  } catch (error) {
    console.error("Agent discovery error:", {
      route: "/api/agents",
      errorName: error instanceof Error ? error.name : "UnknownError",
      errorMessage: error instanceof Error ? error.message : String(error),
    });
    return jsonResponse(502, {
      error: "DiscoveryFailed",
      message: "Unable to reach the chat service for agent discovery.",
    });
  }
};
