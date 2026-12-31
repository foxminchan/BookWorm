import { useState } from "react";

import { toast } from "sonner";

import { getProblemDetailsMessage } from "@workspace/api-client/client";
import useCreateWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useCreateWebhookSubscription";
import useDeleteWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useDeleteWebhookSubscription";
import useRotateWebhookSecret from "@workspace/api-hooks/ordering/webhooks/useRotateWebhookSecret";
import useUpdateWebhookSubscription from "@workspace/api-hooks/ordering/webhooks/useUpdateWebhookSubscription";
import type { WebhookSubscription } from "@workspace/types/ordering/webhooks";
import type { WebhookSubscriptionFormValues } from "@workspace/validations/ordering/webhooks";

export type RevealedSecretState = {
  title: string;
  signingSecret: string;
  previousSecretExpiresAt?: string | null;
};

export function useWebhookActions() {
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
    } catch (error) {
      const fallback = editingSubscription
        ? "Failed to update webhook subscription"
        : "Failed to create webhook subscription";
      toast.error(await getProblemDetailsMessage(error, fallback));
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
    } catch (error) {
      toast.error(
        await getProblemDetailsMessage(
          error,
          "Failed to rotate signing secret",
        ),
      );
    }
  }

  async function handleReenable(subscription: WebhookSubscription) {
    try {
      await updateMutation.mutateAsync({
        id: subscription.id,
        body: {
          name: subscription.name,
          targetUrl: subscription.targetUrl,
          eventTypes: subscription.eventTypes,
          isActive: true,
        },
      });
      toast.success("Webhook subscription re-enabled");
    } catch (error) {
      toast.error(
        await getProblemDetailsMessage(
          error,
          "Failed to re-enable webhook subscription",
        ),
      );
    }
  }

  async function handleConfirmDelete(target: WebhookSubscription) {
    try {
      await deleteMutation.mutateAsync(target.id);
      toast.success("Webhook subscription deleted");
      setDeleteTarget(null);
    } catch (error) {
      toast.error(
        await getProblemDetailsMessage(
          error,
          "Failed to delete webhook subscription",
        ),
      );
    }
  }

  return {
    formOpen,
    setFormOpen,
    editingSubscription,
    deleteTarget,
    setDeleteTarget,
    revealedSecret,
    setRevealedSecret,
    isSubmitting: createMutation.isPending || updateMutation.isPending,
    isUpdating: updateMutation.isPending,
    isRotating: rotateMutation.isPending,
    isDeleting: deleteMutation.isPending,
    openCreateDialog,
    openEditDialog,
    handleFormSubmit,
    handleRotateSecret,
    handleReenable,
    handleConfirmDelete,
  };
}
