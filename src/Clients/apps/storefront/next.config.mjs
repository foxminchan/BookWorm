import path from "node:path";

import { withMicrofrontends } from "@vercel/microfrontends/next/config";

import { createNextConfig } from "@workspace/app-config/next";

import "./env.mjs";

const nextConfig = createNextConfig({
  cacheComponents: true,
  optimizePackageImports: ["lucide-react", "date-fns", "ts-pattern"],
});

const baseHeaders = nextConfig.headers;

nextConfig.headers = async () => [
  ...(baseHeaders ? await baseHeaders() : []),
  {
    source: "/sw.js",
    headers: [
      {
        key: "Content-Type",
        value: "application/javascript; charset=utf-8",
      },
      {
        key: "Cache-Control",
        value: "no-cache, no-store, must-revalidate",
      },
      {
        key: "Content-Security-Policy",
        value: "default-src 'self'; script-src 'self'",
      },
    ],
  },
];

export default withMicrofrontends(nextConfig, {
  appName: "storefront",
  configPath: path.resolve(import.meta.dirname, "./microfrontends.json"),
  skipTransforms: ["redirects"],
});
