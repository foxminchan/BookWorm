"use client";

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

type DeleteWebhookDialogProps = Readonly<{
  target: WebhookSubscription | null;
  isDeleting: boolean;
  onOpenChange: (open: boolean) => void;
  onConfirm: (target: WebhookSubscription) => void;
}>;

export function DeleteWebhookDialog({
  target,
  isDeleting,
  onOpenChange,
  onConfirm,
}: DeleteWebhookDialogProps) {
  return (
    <AlertDialog open={Boolean(target)} onOpenChange={onOpenChange}>
      {target ? (
        <AlertDialogContent>
          <AlertDialogHeader>
            <AlertDialogTitle>Delete webhook subscription?</AlertDialogTitle>
            <AlertDialogDescription>
              This permanently removes{" "}
              <span className="font-medium">{target.name}</span> and all of its
              delivery logs.
            </AlertDialogDescription>
          </AlertDialogHeader>
          <AlertDialogFooter>
            <AlertDialogCancel>Cancel</AlertDialogCancel>
            <AlertDialogAction
              onClick={() => onConfirm(target)}
              disabled={isDeleting}
            >
              {isDeleting ? "Deleting..." : "Delete"}
            </AlertDialogAction>
          </AlertDialogFooter>
        </AlertDialogContent>
      ) : null}
    </AlertDialog>
  );
}
