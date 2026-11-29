import type { NextRequest } from "next/server";

const ALLOWED_PROTOCOLS = new Set(["http", "https"]);

function getAllowedOrigins(): Set<string> | null {
  const candidates = [
    process.env.NEXT_PUBLIC_APP_URL,
    process.env.NEXT_PUBLIC_GATEWAY_HTTPS,
    process.env.NEXT_PUBLIC_GATEWAY_HTTP,
  ].filter((value): value is string => Boolean(value));

  if (candidates.length === 0) {
    return null;
  }

  const origins = new Set<string>();
  for (const candidate of candidates) {
    try {
      origins.add(new URL(candidate).origin);
    } catch {
      // Ignore malformed environment values
    }
  }

  return origins.size > 0 ? origins : null;
}

/**
 * Resolves the external browser origin honoring reverse-proxy headers
 * (`x-forwarded-proto`, `x-forwarded-host`, `host`) so Azure Container Apps
 * internal HTTP hops never downgrade redirect `Location` headers to `http://`.
 */
export function resolvePublicOrigin(request: NextRequest): string {
  const forwardedProto = request.headers
    .get("x-forwarded-proto")
    ?.split(",")[0]
    ?.trim()
    .toLowerCase();
  const forwardedHost = (
    request.headers.get("x-forwarded-host") ?? request.headers.get("host")
  )
    ?.split(",")[0]
    ?.trim();

  if (
    forwardedProto &&
    forwardedHost &&
    ALLOWED_PROTOCOLS.has(forwardedProto)
  ) {
    try {
      const parsed = new URL(`${forwardedProto}://${forwardedHost}`);
      if (parsed.host === forwardedHost.toLowerCase()) {
        const allowedOrigins = getAllowedOrigins();
        if (allowedOrigins?.has(parsed.origin)) {
          return parsed.origin;
        }
      }
    } catch {
      // Fall through to request.nextUrl.origin
    }
  }

  return request.nextUrl.origin;
}
