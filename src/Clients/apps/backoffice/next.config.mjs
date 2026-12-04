import { createNextConfig } from "@workspace/app-config/next";

import "./env.mjs";

const nextConfig = createNextConfig({
  basePath: "/backoffice",
  optimizePackageImports: [
    "lucide-react",
    "recharts",
    "date-fns",
    "@tanstack/react-table",
    "ts-pattern",
  ],
});

const baseHeaders = nextConfig.headers;

nextConfig.headers = async () => [
  ...(baseHeaders ? await baseHeaders() : []),
  ...(process.env.NODE_ENV === "development"
    ? [
        {
          source: "/mockServiceWorker.js",
          headers: [
            {
              key: "Service-Worker-Allowed",
              value: "/",
            },
          ],
        },
      ]
    : []),
];

export default nextConfig;
