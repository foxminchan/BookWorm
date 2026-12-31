"use client";

import { useState } from "react";

import Link from "next/link";

import { ArrowLeft, RotateCw } from "lucide-react";
import { toast } from "sonner";

import { getProblemDetailsMessage } from "@workspace/api-client/client";
import useReplayWebhookDelivery from "@workspace/api-hooks/ordering/webhooks/useReplayWebhookDelivery";
import useWebhookDeliveries from "@workspace/api-hooks/ordering/webhooks/useWebhookDeliveries";
import useWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useWebhookSubscription";
import type {
  WebhookDelivery,
  WebhookDeliveryStatus,
} from "@workspace/types/ordering/webhooks";
import { Button } from "@workspace/ui/components/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@workspace/ui/components/select";

import { PageContainer } from "@/components/page-container";
import { SimplePagination } from "@/components/simple-pagination";
import { WebhookDeliveriesTable } from "@/features/webhooks/webhook-deliveries-table";

const STATUS_FILTERS: readonly (WebhookDeliveryStatus | "All")[] = [
  "All",
  "Pending",
  "Succeeded",
  "Failed",
  "DeadLettered",
];

const PAGE_SIZE = 20;

export function WebhookDeliveriesView({
  subscriptionId,
}: Readonly<{
  subscriptionId: string;
}>) {
  const [statusFilter, setStatusFilter] = useState<
    WebhookDeliveryStatus | undefined
  >();
  const [pageIndex, setPageIndex] = useState(1);

  const { data: subscription } = useWebhookSubscription(subscriptionId);
  const { data, isLoading, isError, refetch } = useWebhookDeliveries(
    subscriptionId,
    { status: statusFilter, pageIndex, pageSize: PAGE_SIZE },
  );
  const replayMutation = useReplayWebhookDelivery();

  const deliveries = data?.items ?? [];
  const totalCount = data?.totalCount ?? 0;
  const totalPages = Math.max(1, Math.ceil(totalCount / PAGE_SIZE));

  const breadcrumbs = [
    { label: "Admin", href: "/" },
    { label: "Webhooks", href: "/webhooks" },
    { label: subscription?.name ?? "Deliveries", isActive: true },
  ];

  async function handleReplay(delivery: WebhookDelivery) {
    try {
      await replayMutation.mutateAsync({
        deliveryId: delivery.id,
        subscriptionId,
      });
      toast.success("Delivery re-enqueued for replay");
    } catch (error) {
      toast.error(
        await getProblemDetailsMessage(
          error,
          "Failed to replay webhook delivery",
        ),
      );
    }
  }

  return (
    <PageContainer
      title={
        subscription ? `${subscription.name} Deliveries` : "Webhook Deliveries"
      }
      description={
        subscription
          ? subscription.targetUrl
          : "Inspect webhook delivery attempts and replay failed events"
      }
      breadcrumbs={breadcrumbs}
      action={
        <Button
          variant="outline"
          nativeButton={false}
          render={<Link href="/webhooks" />}
        >
          <ArrowLeft className="mr-2 size-4" aria-hidden="true" />
          Back to Webhooks
        </Button>
      }
    >
      <div className="space-y-4">
        <div className="flex items-center justify-between gap-4">
          <Select
            value={statusFilter ?? "All"}
            onValueChange={(value) => {
              setStatusFilter(
                value === "All" ? undefined : (value as WebhookDeliveryStatus),
              );
              setPageIndex(1);
            }}
          >
            <SelectTrigger className="w-48" aria-label="Filter by status">
              <SelectValue placeholder="Filter by status" />
            </SelectTrigger>
            <SelectContent>
              {STATUS_FILTERS.map((status) => (
                <SelectItem key={status} value={status}>
                  {status}
                </SelectItem>
              ))}
            </SelectContent>
          </Select>
          <Button variant="outline" size="sm" onClick={() => refetch()}>
            <RotateCw className="mr-2 size-4" aria-hidden="true" />
            Refresh
          </Button>
        </div>

        {isError ? (
          <div className="flex flex-col items-center justify-center gap-3 rounded-md border p-8 text-center">
            <p className="text-sm text-muted-foreground">
              Failed to load webhook deliveries.
            </p>
            <Button variant="outline" onClick={() => refetch()}>
              Retry
            </Button>
          </div>
        ) : (
          <WebhookDeliveriesTable
            deliveries={deliveries}
            isLoading={isLoading}
            isReplaying={replayMutation.isPending}
            onReplay={handleReplay}
          />
        )}

        <SimplePagination
          pageIndex={pageIndex}
          totalPages={totalPages}
          totalCount={totalCount}
          onPageChange={setPageIndex}
        />
      </div>
    </PageContainer>
  );
}
