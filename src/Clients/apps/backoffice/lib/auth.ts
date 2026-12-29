import { createEntraAuth } from "@workspace/auth/server";

import { env } from "@/env.mjs";

export const auth = createEntraAuth({
  env,
  defaultBaseUrl: "http://localhost:3001/backoffice",
  cookiePrefix: "backoffice-auth",
  scopes: [
    "catalog_read",
    "catalog_write",
    "ordering_read",
    "ordering_write",
    "ordering-webhooks_read",
    "ordering-webhooks_write",
    "rating_read",
    "rating_write",
  ],
});
