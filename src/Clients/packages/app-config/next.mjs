/**
 * Creates a shared Next.js configuration for BookWorm frontend applications.
 * @param options - App-specific Next.js settings.
 * @param options.basePath - Optional route base path (e.g. `"/backoffice"`).
 * @param options.assetPrefix - Optional static asset prefix for microfrontend hosting.
 * @param options.optimizePackageImports - Optional list of packages for import optimization.
 * @param options.cacheComponents - Optional flag enabling Next.js `cacheComponents`.
 * @returns A `NextConfig` object with shared security headers and defaults.
 */
export function createNextConfig({
  basePath,
  assetPrefix,
  optimizePackageImports,
  cacheComponents,
}) {
  const securityHeaders = [
    {
      key: "X-Content-Type-Options",
      value: "nosniff",
    },
    {
      key: "X-Frame-Options",
      value: "DENY",
    },
    {
      key: "Referrer-Policy",
      value: "strict-origin-when-cross-origin",
    },
    {
      key: "Permissions-Policy",
      value: "camera=(), microphone=(), geolocation=()",
    },
    {
      key: "Content-Security-Policy",
      value: `base-uri 'self'; object-src 'none'; frame-ancestors 'none'; report-uri ${basePath ?? ""}/api/csp-report`,
    },
    ...(process.env.NODE_ENV === "production"
      ? [
          {
            key: "Strict-Transport-Security",
            value: "max-age=31536000; includeSubDomains",
          },
        ]
      : []),
  ];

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
      goRoutes: true,
      optimizePackageImports,
    },
    async headers() {
      return [
        {
          source: "/:path*",
          headers: securityHeaders,
        },
      ];
    },
    images: {
      remotePatterns: [
        {
          protocol: "https",
          hostname: "*.blob.core.windows.net",
        },
        ...(process.env.NODE_ENV === "development"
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
    output: "standalone",
  };

  return nextConfig;
}
