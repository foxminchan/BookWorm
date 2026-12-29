import type { Metadata } from "next";

import { createMetadata } from "@workspace/seo/metadata";

import { APP_CONFIG } from "@/config/app-config";
import { WebhookDeliveriesView } from "@/features/webhooks/webhook-deliveries-view";

export const metadata: Metadata = createMetadata({
  title: "Webhook Deliveries",
  description: "Inspect webhook delivery attempts and replay failed events",
  appName: APP_CONFIG.name,
});

export default async function WebhookDeliveriesPage({
  params,
}: Readonly<{
  params: Promise<{ id: string }>;
}>) {
  const { id } = await params;
  return <WebhookDeliveriesView subscriptionId={id} />;
}
