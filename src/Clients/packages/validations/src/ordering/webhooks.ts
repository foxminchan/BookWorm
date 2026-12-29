import * as v from "valibot";

const webhookEventTypeSchema = v.picklist([
  "order.placed",
  "order.completed",
  "order.cancelled",
]);

export const webhookSubscriptionFormSchema = v.object({
  name: v.pipe(
    v.string(),
    v.trim(),
    v.minLength(1, "Name is required"),
    v.maxLength(100, "Name must be at most 100 characters"),
  ),
  targetUrl: v.pipe(
    v.string(),
    v.trim(),
    v.minLength(1, "Target URL is required"),
    v.maxLength(500, "Target URL must be at most 500 characters"),
    v.url("Must be a valid absolute URL"),
  ),
  eventTypes: v.pipe(
    v.array(webhookEventTypeSchema),
    v.minLength(1, "Select at least one event type"),
  ),
  isActive: v.boolean(),
});

export type WebhookSubscriptionFormValues = v.InferOutput<
  typeof webhookSubscriptionFormSchema
>;

export type WebhookSubscriptionValidationResult =
  | { success: true; data: WebhookSubscriptionFormValues }
  | { success: false; fieldErrors: Record<string, string> };

export function validateWebhookSubscriptionForm(
  input: unknown,
): WebhookSubscriptionValidationResult {
  const parsed = v.safeParse(webhookSubscriptionFormSchema, input);

  if (parsed.success) {
    return { success: true, data: parsed.output };
  }

  const fieldErrors: Record<string, string> = {};
  for (const issue of parsed.issues) {
    const key = issue.path?.[0]?.key;
    if (typeof key === "string" && !fieldErrors[key]) {
      fieldErrors[key] = issue.message;
    }
  }

  return { success: false, fieldErrors };
}
