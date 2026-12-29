"use client";

import { useEffect, useState } from "react";

import {
  WEBHOOK_EVENT_TYPES,
  type WebhookEventType,
  type WebhookSubscription,
} from "@workspace/types/ordering/webhooks";
import { Button } from "@workspace/ui/components/button";
import { Checkbox } from "@workspace/ui/components/checkbox";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@workspace/ui/components/dialog";
import { Input } from "@workspace/ui/components/input";
import { Label } from "@workspace/ui/components/label";
import {
  validateWebhookSubscriptionForm,
  type WebhookSubscriptionFormValues,
} from "@workspace/validations/ordering/webhooks";

type SubscriptionFormDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  subscription?: WebhookSubscription | null;
  isSubmitting: boolean;
  onSubmit: (values: WebhookSubscriptionFormValues) => Promise<void>;
};

export function SubscriptionFormDialog({
  open,
  onOpenChange,
  subscription,
  isSubmitting,
  onSubmit,
}: Readonly<SubscriptionFormDialogProps>) {
  const isEditing = Boolean(subscription);

  const [name, setName] = useState("");
  const [targetUrl, setTargetUrl] = useState("");
  const [eventTypes, setEventTypes] = useState<WebhookEventType[]>([
    "order.placed",
  ]);
  const [isActive, setIsActive] = useState(true);
  const [errors, setErrors] = useState<Record<string, string>>({});

  useEffect(() => {
    if (!open) {
      return;
    }

    setName(subscription?.name ?? "");
    setTargetUrl(subscription?.targetUrl ?? "");
    setEventTypes(
      subscription?.eventTypes.length
        ? [...subscription.eventTypes]
        : ["order.placed"],
    );
    setIsActive(subscription?.isActive ?? true);
    setErrors({});
  }, [open, subscription]);

  function toggleEventType(eventType: WebhookEventType, checked: boolean) {
    setEventTypes((prev) =>
      checked
        ? Array.from(new Set([...prev, eventType]))
        : prev.filter((item) => item !== eventType),
    );
  }

  async function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const parsed = validateWebhookSubscriptionForm({
      name,
      targetUrl,
      eventTypes,
      isActive,
    });

    if (!parsed.success) {
      setErrors(parsed.fieldErrors);
      return;
    }

    setErrors({});
    await onSubmit(parsed.data);
  }

  let submitLabel = isEditing ? "Save Changes" : "Create Subscription";
  if (isSubmitting) {
    submitLabel = "Saving...";
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>
            {isEditing
              ? "Edit Webhook Subscription"
              : "Create Webhook Subscription"}
          </DialogTitle>
          <DialogDescription>
            {isEditing
              ? "Update the partner endpoint URL, subscribed order events, or active state."
              : "Register a partner HTTPS endpoint to receive signed order lifecycle events."}
          </DialogDescription>
        </DialogHeader>

        <form onSubmit={handleSubmit} className="space-y-4">
          <div className="space-y-2">
            <Label htmlFor="webhook-name">Name</Label>
            <Input
              id="webhook-name"
              placeholder="Partner ERP"
              value={name}
              onChange={(event) => setName(event.target.value)}
              disabled={isSubmitting}
              aria-invalid={Boolean(errors.name)}
            />
            {errors.name ? (
              <p className="text-xs text-destructive">{errors.name}</p>
            ) : null}
          </div>

          <div className="space-y-2">
            <Label htmlFor="webhook-target-url">Target URL</Label>
            <Input
              id="webhook-target-url"
              type="url"
              placeholder="https://partner.example.com/webhooks"
              value={targetUrl}
              onChange={(event) => setTargetUrl(event.target.value)}
              disabled={isSubmitting}
              aria-invalid={Boolean(errors.targetUrl)}
            />
            {errors.targetUrl ? (
              <p className="text-xs text-destructive">{errors.targetUrl}</p>
            ) : null}
          </div>

          <div className="space-y-2">
            <Label>Event Types</Label>
            <div className="grid gap-2 rounded-md border p-3">
              {WEBHOOK_EVENT_TYPES.map((eventType) => {
                const checked = eventTypes.includes(eventType);
                const checkboxId = `event-${eventType}`;
                return (
                  <div key={eventType} className="flex items-center gap-2">
                    <Checkbox
                      id={checkboxId}
                      checked={checked}
                      disabled={isSubmitting}
                      onCheckedChange={(value) =>
                        toggleEventType(eventType, value === true)
                      }
                    />
                    <Label
                      htmlFor={checkboxId}
                      className="cursor-pointer font-mono text-xs font-normal"
                    >
                      {eventType}
                    </Label>
                  </div>
                );
              })}
            </div>
            {errors.eventTypes ? (
              <p className="text-xs text-destructive">{errors.eventTypes}</p>
            ) : null}
          </div>

          <div className="flex items-center gap-2">
            <Checkbox
              id="webhook-active"
              checked={isActive}
              disabled={isSubmitting}
              onCheckedChange={(value) => setIsActive(value === true)}
            />
            <Label htmlFor="webhook-active" className="cursor-pointer">
              Active subscription
            </Label>
          </div>

          <DialogFooter>
            <Button
              type="button"
              variant="outline"
              onClick={() => onOpenChange(false)}
              disabled={isSubmitting}
            >
              Cancel
            </Button>
            <Button type="submit" disabled={isSubmitting}>
              {submitLabel}
            </Button>
          </DialogFooter>
        </form>
      </DialogContent>
    </Dialog>
  );
}
