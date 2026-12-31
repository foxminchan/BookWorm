"use client";

import Link from "next/link";

import { Activity, KeyRound, Pencil, Power, Trash2 } from "lucide-react";

import type { WebhookSubscription } from "@workspace/types/ordering/webhooks";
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

type WebhookSubscriptionTableProps = Readonly<{
  subscriptions: WebhookSubscription[];
  isLoading: boolean;
  isUpdating: boolean;
  isRotating: boolean;
  onReenable: (subscription: WebhookSubscription) => void;
  onEdit: (subscription: WebhookSubscription) => void;
  onRotateSecret: (subscription: WebhookSubscription) => void;
  onDelete: (subscription: WebhookSubscription) => void;
}>;

function SubscriptionStatusCell({
  subscription,
}: Readonly<{ subscription: WebhookSubscription }>) {
  let statusBadge: React.ReactNode;
  if (subscription.isActive) {
    statusBadge = <Badge variant="default">Active</Badge>;
  } else if (subscription.disabledReason) {
    statusBadge = (
      <Badge variant="destructive" title={subscription.disabledReason}>
        Auto-disabled
      </Badge>
    );
  } else {
    statusBadge = <Badge variant="outline">Inactive</Badge>;
  }

  return (
    <div className="flex flex-col items-start gap-1">
      {statusBadge}
      {(subscription.consecutiveFailureCount ?? 0) > 0 ? (
        <span className="text-[11px] text-muted-foreground">
          {subscription.consecutiveFailureCount} consecutive{" "}
          {subscription.consecutiveFailureCount === 1 ? "failure" : "failures"}
        </span>
      ) : null}
      {!subscription.isActive && subscription.disabledReason ? (
        <span
          className="max-w-[200px] truncate text-[11px] text-muted-foreground"
          title={subscription.disabledReason}
        >
          {subscription.disabledReason}
        </span>
      ) : null}
    </div>
  );
}

export function WebhookSubscriptionTable({
  subscriptions,
  isLoading,
  isUpdating,
  isRotating,
  onReenable,
  onEdit,
  onRotateSecret,
  onDelete,
}: WebhookSubscriptionTableProps) {
  let tableBodyContent: React.ReactNode;

  if (isLoading) {
    tableBodyContent = Array.from({ length: 4 }).map((_, index) => (
      <TableRow key={index}>
        <TableCell colSpan={6}>
          <Skeleton className="h-6 w-full" />
        </TableCell>
      </TableRow>
    ));
  } else if (subscriptions.length === 0) {
    tableBodyContent = (
      <TableRow>
        <TableCell
          colSpan={6}
          className="h-24 text-center text-muted-foreground"
        >
          No webhook subscriptions registered yet.
        </TableCell>
      </TableRow>
    );
  } else {
    tableBodyContent = subscriptions.map((subscription) => (
      <TableRow key={subscription.id}>
        <TableCell className="font-medium">{subscription.name}</TableCell>
        <TableCell className="max-w-xs truncate font-mono text-xs">
          {subscription.targetUrl}
        </TableCell>
        <TableCell>
          <div className="flex flex-wrap gap-1">
            {subscription.eventTypes.map((eventType) => (
              <Badge
                key={eventType}
                variant="secondary"
                className="font-mono text-[10px]"
              >
                {eventType}
              </Badge>
            ))}
          </div>
        </TableCell>
        <TableCell className="font-mono text-xs">
          {subscription.maskedSigningSecret}
        </TableCell>
        <TableCell>
          <SubscriptionStatusCell subscription={subscription} />
        </TableCell>
        <TableCell className="text-right">
          <div className="flex justify-end gap-1">
            {!subscription.isActive ? (
              <Button
                variant="ghost"
                size="icon"
                onClick={() => onReenable(subscription)}
                disabled={isUpdating}
                aria-label={`Re-enable ${subscription.name}`}
                title={`Re-enable ${subscription.name}`}
              >
                <Power className="size-4" aria-hidden="true" />
              </Button>
            ) : null}
            <Button
              variant="ghost"
              size="icon"
              nativeButton={false}
              render={<Link href={`/webhooks/${subscription.id}`} />}
              aria-label={`View deliveries for ${subscription.name}`}
            >
              <Activity className="size-4" aria-hidden="true" />
            </Button>
            <Button
              variant="ghost"
              size="icon"
              onClick={() => onEdit(subscription)}
              aria-label={`Edit ${subscription.name}`}
            >
              <Pencil className="size-4" aria-hidden="true" />
            </Button>
            <Button
              variant="ghost"
              size="icon"
              onClick={() => onRotateSecret(subscription)}
              disabled={isRotating}
              aria-label={`Rotate secret for ${subscription.name}`}
            >
              <KeyRound className="size-4" aria-hidden="true" />
            </Button>
            <Button
              variant="ghost"
              size="icon"
              onClick={() => onDelete(subscription)}
              aria-label={`Delete ${subscription.name}`}
            >
              <Trash2 className="size-4 text-destructive" aria-hidden="true" />
            </Button>
          </div>
        </TableCell>
      </TableRow>
    ));
  }

  return (
    <div className="rounded-md border">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Name</TableHead>
            <TableHead>Target URL</TableHead>
            <TableHead>Events</TableHead>
            <TableHead>Secret</TableHead>
            <TableHead>Status</TableHead>
            <TableHead className="text-right">Actions</TableHead>
          </TableRow>
        </TableHeader>
        <TableBody>{tableBodyContent}</TableBody>
      </Table>
    </div>
  );
}
