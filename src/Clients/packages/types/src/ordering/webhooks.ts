export const WEBHOOK_EVENT_TYPES = [
  "order.placed",
  "order.completed",
  "order.cancelled",
] as const;

export type WebhookEventType = (typeof WEBHOOK_EVENT_TYPES)[number];

export type WebhookDeliveryStatus =
  "Pending" | "Succeeded" | "Failed" | "DeadLettered";

export type WebhookSigningMode = "Symmetric" | "Asymmetric" | "Dual";

export type WebhookSigningKeys = {
  signingMode: WebhookSigningMode;
  signatureVersions: string;
  publicKeys: string[];
  keyId?: string | null;
};

export type WebhookSubscription = {
  id: string;
  name: string;
  targetUrl: string;
  maskedSigningSecret: string;
  hasPreviousSecret: boolean;
  previousSecretExpiresAt?: string | null;
  isActive: boolean;
  eventTypes: WebhookEventType[];
  createdAt: string;
  lastModifiedAt?: string | null;
  consecutiveFailureCount?: number;
  disabledReason?: string | null;
};

export type CreateWebhookSubscriptionRequest = {
  name: string;
  targetUrl: string;
  eventTypes: WebhookEventType[];
  isActive?: boolean;
};

export type CreateWebhookSubscriptionResponse = {
  id: string;
  name: string;
  targetUrl: string;
  signingSecret: string;
  isActive: boolean;
  eventTypes: WebhookEventType[];
  createdAt: string;
};

export type UpdateWebhookSubscriptionRequest = {
  name: string;
  targetUrl: string;
  eventTypes: WebhookEventType[];
  isActive: boolean;
};

export type RotateWebhookSecretRequest = {
  gracePeriodHours?: number | null;
};

export type RotateWebhookSecretResponse = {
  id: string;
  signingSecret: string;
  previousSecretExpiresAt?: string | null;
};

export type WebhookDelivery = {
  id: string;
  subscriptionId: string;
  eventId: string;
  eventType: string;
  status: WebhookDeliveryStatus;
  attemptCount: number;
  lastResponseStatusCode?: number | null;
  lastError?: string | null;
  createdAt: string;
  deliveredAt?: string | null;
};

export type ListWebhookSubscriptionsQuery = {
  pageIndex?: number;
  pageSize?: number;
};

export type ListWebhookDeliveriesQuery = {
  status?: WebhookDeliveryStatus;
  pageIndex?: number;
  pageSize?: number;
};
