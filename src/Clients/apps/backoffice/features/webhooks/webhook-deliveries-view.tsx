"use client";

import { useState } from "react";

import Link from "next/link";

import { ArrowLeft, RotateCw } from "lucide-react";
import { toast } from "sonner";

import useReplayWebhookDelivery from "@workspace/api-hooks/ordering/webhooks/useReplayWebhookDelivery";
import useWebhookDeliveries from "@workspace/api-hooks/ordering/webhooks/useWebhookDeliveries";
import useWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useWebhookSubscription";
import type {
  WebhookDelivery,
  WebhookDeliveryStatus,
} from "@workspace/types/ordering/webhooks";
import { Badge } from "@workspace/ui/components/badge";
import { Button } from "@workspace/ui/components/button";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@workspace/ui/components/select";
import { Skeleton } from "@workspace/ui/components/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@workspace/ui/components/table";

import { PageContainer } from "@/components/page-container";

const STATUS_FILTERS: readonly (WebhookDeliveryStatus | "All")[] = [
  "All",
  "Pending",
  "Succeeded",
  "Failed",
  "DeadLettered",
];

function statusBadgeVariant(status: WebhookDeliveryStatus) {
  switch (status) {
    case "Succeeded":
      return "default" as const;
    case "Failed":
    case "DeadLettered":
      return "destructive" as const;
    default:
      return "secondary" as const;
  }
}

export function WebhookDeliveriesView({
  subscriptionId,
}: {
  subscriptionId: string;
}) {
  const [statusFilter, setStatusFilter] = useState<
    WebhookDeliveryStatus | undefined
  >();
  const [pageIndex, setPageIndex] = useState(1);
  const pageSize = 20;

  const { data: subscription } = useWebhookSubscription(subscriptionId);
  const { data, isLoading, isError, refetch } = useWebhookDeliveries(
    subscriptionId,
    { status: statusFilter, pageIndex, pageSize },
  );
  const replayMutation = useReplayWebhookDelivery();

  const deliveries = data?.items ?? [];
  const totalCount = data?.totalCount ?? 0;
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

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
    } catch {
      toast.error("Failed to replay webhook delivery");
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
          <div className="rounded-md border">
            <Table>
              <TableHeader>
                <TableRow>
                  <TableHead>Event</TableHead>
                  <TableHead>Status</TableHead>
                  <TableHead>Attempts</TableHead>
                  <TableHead>HTTP Status</TableHead>
                  <TableHead>Error</TableHead>
                  <TableHead>Created</TableHead>
                  <TableHead className="text-right">Action</TableHead>
                </TableRow>
              </TableHeader>
              <TableBody>
                {isLoading ? (
                  Array.from({ length: 4 }).map((_, index) => (
                    <TableRow key={index}>
                      <TableCell colSpan={7}>
                        <Skeleton className="h-6 w-full" />
                      </TableCell>
                    </TableRow>
                  ))
                ) : deliveries.length === 0 ? (
                  <TableRow>
                    <TableCell
                      colSpan={7}
                      className="h-24 text-center text-muted-foreground"
                    >
                      No deliveries recorded yet.
                    </TableCell>
                  </TableRow>
                ) : (
                  deliveries.map((delivery) => {
                    const canReplay =
                      delivery.status === "Failed" ||
                      delivery.status === "DeadLettered";
                    return (
                      <TableRow key={delivery.id}>
                        <TableCell>
                          <div className="flex flex-col">
                            <span className="font-mono text-xs font-medium">
                              {delivery.eventType}
                            </span>
                            <span className="font-mono text-[10px] text-muted-foreground">
                              {delivery.eventId}
                            </span>
                          </div>
                        </TableCell>
                        <TableCell>
                          <Badge variant={statusBadgeVariant(delivery.status)}>
                            {delivery.status}
                          </Badge>
                        </TableCell>
                        <TableCell>{delivery.attemptCount}</TableCell>
                        <TableCell className="font-mono text-xs">
                          {delivery.lastResponseStatusCode ?? "—"}
                        </TableCell>
                        <TableCell className="max-w-xs truncate text-xs text-muted-foreground">
                          {delivery.lastError ?? "—"}
                        </TableCell>
                        <TableCell className="text-xs whitespace-nowrap">
                          {new Date(delivery.createdAt).toLocaleString()}
                        </TableCell>
                        <TableCell className="text-right">
                          {canReplay ? (
                            <Button
                              variant="outline"
                              size="sm"
                              onClick={() => handleReplay(delivery)}
                              disabled={replayMutation.isPending}
                            >
                              Replay
                            </Button>
                          ) : null}
                        </TableCell>
                      </TableRow>
                    );
                  })
                )}
              </TableBody>
            </Table>
          </div>
        )}

        {totalPages > 1 ? (
          <div className="flex items-center justify-between text-sm">
            <span className="text-muted-foreground">
              Page {pageIndex} of {totalPages} ({totalCount} total)
            </span>
            <div className="flex gap-2">
              <Button
                variant="outline"
                size="sm"
                onClick={() => setPageIndex((p) => Math.max(1, p - 1))}
                disabled={pageIndex <= 1}
              >
                Previous
              </Button>
              <Button
                variant="outline"
                size="sm"
                onClick={() => setPageIndex((p) => Math.min(totalPages, p + 1))}
                disabled={pageIndex >= totalPages}
              >
                Next
              </Button>
            </div>
          </div>
        ) : null}
      </div>
    </PageContainer>
  );
}
