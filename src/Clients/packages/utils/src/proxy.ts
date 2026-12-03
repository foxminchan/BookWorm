export interface PublicOriginRequest {
  headers: {
    get(name: string): string | null;
  };
  nextUrl: {
    origin: string;
    host: string;
  };
}

function tryParseOriginUrl(value: string | undefined): URL | null {
  if (!value) {
    return null;
  }

  try {
    const parsed = new URL(value);
    return parsed.protocol === "http:" || parsed.protocol === "https:"
      ? parsed
      : null;
  } catch {
    return null;
  }
}

function isValidHostHeader(proto: string, host: string): boolean {
  if (!host || /\s/.test(host)) {
    return false;
  }

  try {
    const parsed = new URL(`${proto}://${host}`);
    return (
      parsed.host.toLowerCase() === host.toLowerCase() &&
      parsed.pathname === "/" &&
      !parsed.username &&
      !parsed.password &&
      !parsed.search &&
      !parsed.hash
    );
  } catch {
    return false;
  }
}

function getAllowedHosts(nextUrlHost: string): {
  hosts: Set<string>;
  hasConfiguredAllowlist: boolean;
} {
  const hosts = new Set<string>([nextUrlHost.toLowerCase()]);
  let hasConfiguredAllowlist = false;

  const appUrl = tryParseOriginUrl(process.env.NEXT_PUBLIC_APP_URL);
  if (appUrl) {
    hosts.add(appUrl.host.toLowerCase());
    hasConfiguredAllowlist = true;
  }

  for (const envUrl of [
    process.env.NEXT_PUBLIC_GATEWAY_HTTPS,
    process.env.NEXT_PUBLIC_GATEWAY_HTTP,
  ]) {
    const parsed = tryParseOriginUrl(envUrl);
    if (parsed) {
      hosts.add(parsed.host.toLowerCase());
    }
  }

  return { hosts, hasConfiguredAllowlist };
}

/**
 * Resolves the external browser origin honoring validated reverse-proxy headers
 * (`x-forwarded-proto`, `x-forwarded-host`, `host`) so Azure Container Apps
 * internal HTTP hops never downgrade redirect `Location` headers to `http://`,
 * while preventing open-redirect Host header injection.
 */
export function resolvePublicOrigin(request: PublicOriginRequest): string {
  const rawProto = request.headers
    .get("x-forwarded-proto")
    ?.split(",")[0]
    ?.trim()
    .toLowerCase();
  const forwardedProto =
    rawProto === "http" || rawProto === "https" ? rawProto : null;

  const forwardedHost = (
    request.headers.get("x-forwarded-host") ?? request.headers.get("host")
  )
    ?.split(",")[0]
    ?.trim();

  const fallbackOrigin =
    tryParseOriginUrl(process.env.NEXT_PUBLIC_APP_URL)?.origin ??
    request.nextUrl.origin;

  if (!forwardedProto || !forwardedHost) {
    return fallbackOrigin;
  }

  if (!isValidHostHeader(forwardedProto, forwardedHost)) {
    return fallbackOrigin;
  }

  const { hosts, hasConfiguredAllowlist } = getAllowedHosts(
    request.nextUrl.host,
  );
  if (
    (hasConfiguredAllowlist || process.env.NODE_ENV === "production") &&
    !hosts.has(forwardedHost.toLowerCase())
  ) {
    return fallbackOrigin;
  }

  return `${forwardedProto}://${forwardedHost}`;
}
