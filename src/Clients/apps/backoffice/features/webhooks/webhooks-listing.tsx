"use client";

import { useState } from "react";

import Link from "next/link";

import { Activity, KeyRound, Pencil, Plus, Trash2 } from "lucide-react";
import { toast } from "sonner";

import useCreateWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useCreateWebhookSubscription";
import useDeleteWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useDeleteWebhookSubscription";
import useRotateWebhookSecret from "@workspace/api-hooks/ordering/webhooks/useRotateWebhookSecret";
import useUpdateWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useUpdateWebhookSubscription";
import useWebhookSubscriptions from "@workspace/api-hooks/ordering/webhooks/useWebhookSubscriptions";
import type { WebhookSubscription } from "@workspace/types/ordering/webhooks";
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
} from "@workspace/ui/components/alert-dialog";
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
import type { WebhookSubscriptionFormValues } from "@workspace/validations/ordering/webhooks";

import { PageContainer } from "@/components/page-container";
import { SecretRevealDialog } from "@/features/webhooks/secret-reveal-dialog";
import { SubscriptionFormDialog } from "@/features/webhooks/subscription-form-dialog";

const breadcrumbs = [
  { label: "Admin", href: "/" },
  { label: "Webhooks", isActive: true },
];

type RevealedSecretState = {
  title: string;
  signingSecret: string;
  previousSecretExpiresAt?: string | null;
};

export function WebhooksListing() {
  const [pageIndex, setPageIndex] = useState(1);
  const pageSize = 20;

  const { data, isLoading, isError, refetch } = useWebhookSubscriptions({
    pageIndex,
    pageSize,
  });

  const createMutation = useCreateWebhookSubscription();
  const updateMutation = useUpdateWebhookSubscription();
  const deleteMutation = useDeleteWebhookSubscription();
  const rotateMutation = useRotateWebhookSecret();

  const [formOpen, setFormOpen] = useState(false);
  const [editingSubscription, setEditingSubscription] =
    useState<WebhookSubscription | null>(null);
  const [deleteTarget, setDeleteTarget] = useState<WebhookSubscription | null>(
    null,
  );
  const [revealedSecret, setRevealedSecret] =
    useState<RevealedSecretState | null>(null);

  const subscriptions = data?.items ?? [];
  const totalCount = data?.totalCount ?? 0;
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));

  function openCreateDialog() {
    setEditingSubscription(null);
    setFormOpen(true);
  }

  function openEditDialog(subscription: WebhookSubscription) {
    setEditingSubscription(subscription);
    setFormOpen(true);
  }

  async function handleFormSubmit(values: WebhookSubscriptionFormValues) {
    try {
      if (editingSubscription) {
        await updateMutation.mutateAsync({
          id: editingSubscription.id,
          body: values,
        });
        toast.success("Webhook subscription updated");
        setFormOpen(false);
        return;
      }

      const created = await createMutation.mutateAsync(values);
      toast.success("Webhook subscription created");
      setFormOpen(false);
      setRevealedSecret({
        title: "Subscription Created — Save Your Secret",
        signingSecret: created.signingSecret,
      });
    } catch {
      toast.error(
        editingSubscription
          ? "Failed to update webhook subscription"
          : "Failed to create webhook subscription",
      );
    }
  }

  async function handleRotateSecret(subscription: WebhookSubscription) {
    try {
      const rotated = await rotateMutation.mutateAsync({
        id: subscription.id,
      });
      toast.success("Signing secret rotated");
      setRevealedSecret({
        title: `New Secret for ${subscription.name}`,
        signingSecret: rotated.signingSecret,
        previousSecretExpiresAt: rotated.previousSecretExpiresAt,
      });
    } catch {
      toast.error("Failed to rotate signing secret");
    }
  }

  async function handleConfirmDelete() {
    if (!deleteTarget) {
      return;
    }

    try {
      await deleteMutation.mutateAsync(deleteTarget.id);
      toast.success("Webhook subscription deleted");
      setDeleteTarget(null);
    } catch {
      toast.error("Failed to delete webhook subscription");
    }
  }

  return (
    <PageContainer
      title="Webhooks"
      description="Manage partner webhook subscriptions, signing secrets, and order event deliveries"
      breadcrumbs={breadcrumbs}
      action={
        <Button onClick={openCreateDialog}>
          <Plus className="mr-2 size-4" aria-hidden="true" />
          New Subscription
        </Button>
      }
    >
      {isError ? (
        <div className="flex flex-col items-center justify-center gap-3 rounded-md border p-8 text-center">
          <p className="text-sm text-muted-foreground">
            Failed to load webhook subscriptions.
          </p>
          <Button variant="outline" onClick={() => refetch()}>
            Retry
          </Button>
        </div>
      ) : (
        <div className="space-y-4">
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
              <TableBody>
                {isLoading ? (
                  Array.from({ length: 4 }).map((_, index) => (
                    <TableRow key={index}>
                      <TableCell colSpan={6}>
                        <Skeleton className="h-6 w-full" />
                      </TableCell>
                    </TableRow>
                  ))
                ) : subscriptions.length === 0 ? (
                  <TableRow>
                    <TableCell
                      colSpan={6}
                      className="h-24 text-center text-muted-foreground"
                    >
                      No webhook subscriptions registered yet.
                    </TableCell>
                  </TableRow>
                ) : (
                  subscriptions.map((subscription) => (
                    <TableRow key={subscription.id}>
                      <TableCell className="font-medium">
                        {subscription.name}
                      </TableCell>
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
                        <Badge
                          variant={
                            subscription.isActive ? "default" : "outline"
                          }
                        >
                          {subscription.isActive ? "Active" : "Inactive"}
                        </Badge>
                      </TableCell>
                      <TableCell className="text-right">
                        <div className="flex justify-end gap-1">
                          <Button
                            variant="ghost"
                            size="icon"
                            nativeButton={false}
                            render={
                              <Link href={`/webhooks/${subscription.id}`} />
                            }
                            aria-label={`View deliveries for ${subscription.name}`}
                          >
                            <Activity className="size-4" aria-hidden="true" />
                          </Button>
                          <Button
                            variant="ghost"
                            size="icon"
                            onClick={() => openEditDialog(subscription)}
                            aria-label={`Edit ${subscription.name}`}
                          >
                            <Pencil className="size-4" aria-hidden="true" />
                          </Button>
                          <Button
                            variant="ghost"
                            size="icon"
                            onClick={() => handleRotateSecret(subscription)}
                            disabled={rotateMutation.isPending}
                            aria-label={`Rotate secret for ${subscription.name}`}
                          >
                            <KeyRound className="size-4" aria-hidden="true" />
                          </Button>
                          <Button
                            variant="ghost"
                            size="icon"
                            onClick={() => setDeleteTarget(subscription)}
                            aria-label={`Delete ${subscription.name}`}
                          >
                            <Trash2
                              className="size-4 text-destructive"
                              aria-hidden="true"
                            />
                          </Button>
                        </div>
                      </TableCell>
                    </TableRow>
                  ))
                )}
              </TableBody>
            </Table>
          </div>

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
                  onClick={() =>
                    setPageIndex((p) => Math.min(totalPages, p + 1))
                  }
                  disabled={pageIndex >= totalPages}
                >
                  Next
                </Button>
              </div>
            </div>
          ) : null}
        </div>
      )}

      <SubscriptionFormDialog
        open={formOpen}
        onOpenChange={setFormOpen}
        subscription={editingSubscription}
        isSubmitting={createMutation.isPending || updateMutation.isPending}
        onSubmit={handleFormSubmit}
      />

      <SecretRevealDialog
        open={Boolean(revealedSecret)}
        onOpenChange={(open) => {
          if (!open) {
            setRevealedSecret(null);
          }
        }}
        title={revealedSecret?.title ?? ""}
        signingSecret={revealedSecret?.signingSecret ?? ""}
        previousSecretExpiresAt={revealedSecret?.previousSecretExpiresAt}
      />

      <AlertDialog
        open={Boolean(deleteTarget)}
        onOpenChange={(open) => {
          if (!open) {
            setDeleteTarget(null);
          }
        }}
      >
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Delete webhook subscription?</AlertDialogTitle>
            <AlertDialogDescription>
              This permanently removes{" "}
              <span className="font-medium">{deleteTarget?.name}</span> and all
              of its delivery logs.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Cancel</AlertDialogCancel>
            <AlertDialogAction
              onClick={handleConfirmDelete}
              disabled={deleteMutation.isPending}
            >
              {deleteMutation.isPending ? "Deleting..." : "Delete"}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      </AlertDialog>
    </PageContainer>
  );
}
