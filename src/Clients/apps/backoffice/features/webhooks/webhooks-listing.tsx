"use client";

import { useState } from "react";

import { Plus } from "lucide-react";

import useWebhookSubscriptions from "@workspace/api-hooks/ordering/webhooks/useWebhookSubscriptions";
import { Button } from "@workspace/ui/components/button";

import { PageContainer } from "@/components/page-container";
import { SimplePagination } from "@/components/simple-pagination";
import { DeleteWebhookDialog } from "@/features/webhooks/delete-webhook-dialog";
import { SecretRevealDialog } from "@/features/webhooks/secret-reveal-dialog";
import { SigningKeysCard } from "@/features/webhooks/signing-keys-card";
import { SubscriptionFormDialog } from "@/features/webhooks/subscription-form-dialog";
import { useWebhookActions } from "@/features/webhooks/use-webhook-actions";
import { WebhookSubscriptionTable } from "@/features/webhooks/webhook-subscription-table";

const breadcrumbs = [
  { label: "Admin", href: "/" },
  { label: "Webhooks", isActive: true },
];

const PAGE_SIZE = 20;

export function WebhooksListing() {
  const [pageIndex, setPageIndex] = useState(1);

  const { data, isLoading, isError, refetch } = useWebhookSubscriptions({
    pageIndex,
    pageSize: PAGE_SIZE,
  });

  const {
    formOpen,
    setFormOpen,
    editingSubscription,
    deleteTarget,
    setDeleteTarget,
    revealedSecret,
    setRevealedSecret,
    isSubmitting,
    isUpdating,
    isRotating,
    isDeleting,
    openCreateDialog,
    openEditDialog,
    handleFormSubmit,
    handleRotateSecret,
    handleReenable,
    handleConfirmDelete,
  } = useWebhookActions();

  const subscriptions = data?.items ?? [];
  const totalCount = data?.totalCount ?? 0;
  const totalPages = Math.max(1, Math.ceil(totalCount / PAGE_SIZE));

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
          <SigningKeysCard />
          <WebhookSubscriptionTable
            subscriptions={subscriptions}
            isLoading={isLoading}
            isUpdating={isUpdating}
            isRotating={isRotating}
            onReenable={handleReenable}
            onEdit={openEditDialog}
            onRotateSecret={handleRotateSecret}
            onDelete={setDeleteTarget}
          />
          <SimplePagination
            pageIndex={pageIndex}
            totalPages={totalPages}
            totalCount={totalCount}
            onPageChange={setPageIndex}
          />
        </div>
      )}

      <SubscriptionFormDialog
        open={formOpen}
        onOpenChange={setFormOpen}
        subscription={editingSubscription}
        isSubmitting={isSubmitting}
        onSubmit={handleFormSubmit}
      />

      <SecretRevealDialog
        open={Boolean(revealedSecret)}
        onOpenChange={() => setRevealedSecret(null)}
        title={revealedSecret?.title ?? ""}
        signingSecret={revealedSecret?.signingSecret ?? ""}
        previousSecretExpiresAt={revealedSecret?.previousSecretExpiresAt}
      />

      <DeleteWebhookDialog
        target={deleteTarget}
        isDeleting={isDeleting}
        onOpenChange={() => setDeleteTarget(null)}
        onConfirm={handleConfirmDelete}
      />
    </PageContainer>
  );
}
