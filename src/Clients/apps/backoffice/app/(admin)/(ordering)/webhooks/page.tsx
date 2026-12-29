import type { Metadata } from "next";

import { createMetadata } from "@workspace/seo/metadata";

import { APP_CONFIG } from "@/config/app-config";
import { WebhooksListing } from "@/features/webhooks/webhooks-listing";

export const metadata: Metadata = createMetadata({
  title: "Webhooks",
  description:
    "Manage partner webhook subscriptions and order event deliveries",
  appName: APP_CONFIG.name,
});

export default function WebhooksPage() {
  return <WebhooksListing />;
}
