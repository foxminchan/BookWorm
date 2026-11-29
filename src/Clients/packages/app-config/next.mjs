const VALID_HOSTNAME_PATTERN =
  /^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?(?:\.[a-z0-9](?:[a-z0-9-]*[a-z0-9])?)+$/i;

/**
 * Resolves and validates a pinned Azure Blob Storage hostname.
 * Rejects wildcards so `/_next/image` cannot be abused as an open proxy.
 *
 * @param {string | undefined} rawValue
 * @returns {string | null}
 */
export function resolveStorageHostname(rawValue) {
  if (!rawValue || typeof rawValue !== "string") {
    return null;
  }

  const trimmed = rawValue.trim();
  if (!trimmed || trimmed.includes("*")) {
    return null;
  }

  let candidate = trimmed;
  if (/^https?:\/\//i.test(trimmed)) {
    try {
      candidate = new URL(trimmed).hostname;
    } catch {
      return null;
    }
  }

  if (!VALID_HOSTNAME_PATTERN.test(candidate)) {
    return null;
  }

  return candidate.toLowerCase();
}

/**
 * Extracts a safe origin string (scheme + host + optional port) from an env URL.
 *
 * @param {string | undefined} rawUrl
 * @returns {string | null}
 */
function resolveOrigin(rawUrl) {
  if (!rawUrl || typeof rawUrl !== "string") {
    return null;
  }

  try {
    const parsed = new URL(rawUrl.trim());
    if (parsed.protocol !== "http:" && parsed.protocol !== "https:") {
      return null;
    }
    return parsed.origin;
  } catch {
    return null;
  }
}

/**
 * Builds a Content-Security-Policy compatible with Next.js App Router,
 * Better Auth (Entra ID OAuth), and CopilotKit.
 *
 * @param {{ isDevelopment?: boolean, storageHostname?: string | null, gatewayOrigins?: string[] }} [options]
 * @returns {string}
 */
export function buildContentSecurityPolicy({
  isDevelopment = process.env.NODE_ENV === "development",
  storageHostname = null,
  gatewayOrigins = [],
} = {}) {
  const scriptSrc = ["'self'", "'unsafe-inline'"];
  if (isDevelopment) {
    scriptSrc.push("'unsafe-eval'");
  }

  const imgSrc = ["'self'", "data:", "blob:"];
  if (storageHostname) {
    imgSrc.push(`https://${storageHostname}`);
  }
  if (isDevelopment) {
    imgSrc.push(
      "https://images.unsplash.com",
      "http://localhost:*",
      "https://localhost:*",
    );
  }

  const connectSrc = new Set(["'self'", "https://login.microsoftonline.com"]);
  for (const origin of gatewayOrigins) {
    const resolved = resolveOrigin(origin);
    if (resolved) {
      connectSrc.add(resolved);
    }
  }
  if (isDevelopment) {
    connectSrc.add("http://localhost:*");
    connectSrc.add("https://localhost:*");
    connectSrc.add("ws://localhost:*");
    connectSrc.add("wss://localhost:*");
  }

  const directives = [
    "default-src 'self'",
    `script-src ${scriptSrc.join(" ")}`,
    "style-src 'self' 'unsafe-inline'",
    `img-src ${imgSrc.join(" ")}`,
    "font-src 'self' data:",
    `connect-src ${Array.from(connectSrc).join(" ")}`,
    "form-action 'self' https://login.microsoftonline.com",
    "frame-ancestors 'none'",
    "base-uri 'self'",
    "object-src 'none'",
  ];

  if (!isDevelopment) {
    directives.push("upgrade-insecure-requests");
  }

  return directives.join("; ");
}

/**
 * Builds the baseline HTTP security headers applied to all frontend responses.
 *
 * @param {{ isDevelopment?: boolean, storageHostname?: string | null, gatewayOrigins?: string[] }} [options]
 * @returns {Array<{ key: string, value: string }>}
 */
export function buildSecurityHeaders(options = {}) {
  return [
    {
      key: "X-Content-Type-Options",
      value: "nosniff",
    },
    {
      key: "Referrer-Policy",
      value: "strict-origin-when-cross-origin",
    },
    {
      key: "X-Frame-Options",
      value: "DENY",
    },
    {
      key: "Strict-Transport-Security",
      value: "max-age=63072000; includeSubDomains; preload",
    },
    {
      key: "Content-Security-Policy",
      value: buildContentSecurityPolicy(options),
    },
  ];
}

/**
 * Creates a shared Next.js configuration for BookWorm frontend applications.
 */
export function createNextConfig({
  basePath,
  assetPrefix,
  optimizePackageImports,
  cacheComponents,
  storageHostname,
} = {}) {
  const isDevelopment = process.env.NODE_ENV === "development";
  const resolvedStorageHostname = resolveStorageHostname(
    storageHostname ??
      process.env.NEXT_PUBLIC_STORAGE_HOSTNAME ??
      process.env.AZURE_STORAGE_BLOB_HOSTNAME,
  );
  const gatewayOrigins = [
    process.env.NEXT_PUBLIC_GATEWAY_HTTPS,
    process.env.NEXT_PUBLIC_GATEWAY_HTTP,
  ].filter(Boolean);

  const securityHeaders = buildSecurityHeaders({
    isDevelopment,
    storageHostname: resolvedStorageHostname,
    gatewayOrigins,
  });

  /** @type {import('next').NextConfig} */
  const nextConfig = {
    poweredByHeader: false,
    ...(basePath ? { basePath } : {}),
    ...(assetPrefix ? { assetPrefix } : {}),
    ...(cacheComponents
      ? { cacheComponents: true, partialPrefetching: true }
      : {}),
    transpilePackages: [
      "@workspace/ui",
      "@workspace/auth",
      "@workspace/seo",
      "@workspace/storefront-shell",
    ],
    experimental: {
      optimizePackageImports,
    },
    images: {
      remotePatterns: [
        ...(resolvedStorageHostname
          ? [
              {
                protocol: "https",
                hostname: resolvedStorageHostname,
                pathname: "/catalog-blob/**",
              },
            ]
          : []),
        ...(isDevelopment
          ? [
              {
                protocol: "https",
                hostname: "images.unsplash.com",
              },
              {
                protocol: "http",
                hostname: "localhost",
              },
              {
                protocol: "https",
                hostname: "localhost",
              },
            ]
          : []),
      ],
    },
    headers: async () => [
      {
        source: "/(.*)",
        headers: securityHeaders,
      },
    ],
    output: "standalone",
  };

  return nextConfig;
}
