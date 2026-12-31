"use client";

import type {
  WebhookDelivery,
  WebhookDeliveryStatus,
} from "@workspace/types/ordering/webhooks";
import { Badge } from "@workspace/ui/components/badge";
import { Button } from "@workspace/ui/components/button";
import { Skeleton } from "@workspace/ui/components/skeleton";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@workspace/ui/components/table";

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

type WebhookDeliveriesTableProps = Readonly<{
  deliveries: WebhookDelivery[];
  isLoading: boolean;
  isReplaying: boolean;
  onReplay: (delivery: WebhookDelivery) => void;
}>;

export function WebhookDeliveriesTable({
  deliveries,
  isLoading,
  isReplaying,
  onReplay,
}: WebhookDeliveriesTableProps) {
  let tableBodyContent: React.ReactNode;

  if (isLoading) {
    tableBodyContent = Array.from({ length: 4 }).map((_, index) => (
      <TableRow key={index}>
        <TableCell colSpan={7}>
          <Skeleton className="h-6 w-full" />
        </TableCell>
      </TableRow>
    ));
  } else if (deliveries.length === 0) {
    tableBodyContent = (
      <TableRow>
        <TableCell
          colSpan={7}
          className="h-24 text-center text-muted-foreground"
        >
          No deliveries recorded yet.
        </TableCell>
      </TableRow>
    );
  } else {
    tableBodyContent = deliveries.map((delivery) => {
      const canReplay =
        delivery.status === "Failed" || delivery.status === "DeadLettered";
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
                onClick={() => onReplay(delivery)}
                disabled={isReplaying}
              >
                Replay
              </Button>
            ) : null}
          </TableCell>
        </TableRow>
      );
    });
  }

  return (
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
        <TableBody>{tableBodyContent}</TableBody>
      </Table>
    </div>
  );
}
