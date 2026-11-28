import { createNextConfig } from "@workspace/app-config/next";

import "./env.mjs";

const nextConfig = createNextConfig({
  basePath: "/backoffice",
  optimizePackageImports: [
    "lucide-react",
    "recharts",
    "date-fns",
    "@tanstack/react-table",
  ],
});

nextConfig.headers = async () => [
  {
    source: "/mockServiceWorker.js",
    headers: [
      {
        key: "Service-Worker-Allowed",
        value: "/",
      },
    ],
  },
];

export default nextConfig;
