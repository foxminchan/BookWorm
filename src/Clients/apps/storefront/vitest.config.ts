import react from "@vitejs/plugin-react";
import { defineConfig } from "vitest/config";

import { createVitestConfig } from "@workspace/app-config/vitest";

export default defineConfig(
  createVitestConfig({
    appName: "storefront",
    epic: "Storefront",
    application: "@bookworm/storefront",
    appDir: import.meta.dirname,
    plugins: [react()],
    extraCoverageExclude: [
      "config/**",
      "lib/cached-catalog.ts",
      "**/robots.ts",
      "**/sitemap.ts",
      "**/manifest.ts",
      "**/opengraph-image.tsx",
      "lib/seo.ts",
      "hooks/useUserContext.ts",
      "components/chat-bot.tsx",
      "features/auth/social-auth-redirect.tsx",
      "features/content/**",
      "features/home/**",
    ],
  }),
);
