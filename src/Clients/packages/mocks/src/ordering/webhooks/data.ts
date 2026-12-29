import type {
  CreateWebhookSubscriptionRequest,
  UpdateWebhookSubscriptionRequest,
  WebhookDelivery,
  WebhookDeliveryStatus,
  WebhookSubscription,
} from "@workspace/types/ordering/webhooks";

const initialSubscriptions: WebhookSubscription[] = [
  {
    id: "0194e8a0-0000-7000-8000-000000000101",
    name: "Partner ERP",
    targetUrl: "https://erp.partner.example.com/webhooks/orders",
    maskedSigningSecret: "whsec_••••1234",
    hasPreviousSecret: false,
    previousSecretExpiresAt: null,
    isActive: true,
    eventTypes: ["order.placed", "order.completed"],
    createdAt: "2026-12-01T10:00:00.000Z",
    lastModifiedAt: null,
  },
  {
    id: "0194e8a0-0000-7000-8000-000000000102",
    name: "Analytics Warehouse",
    targetUrl: "https://analytics.example.com/ingest",
    maskedSigningSecret: "whsec_••••5678",
    hasPreviousSecret: false,
    previousSecretExpiresAt: null,
    isActive: true,
    eventTypes: ["order.placed", "order.completed", "order.cancelled"],
    createdAt: "2026-12-05T14:30:00.000Z",
    lastModifiedAt: null,
  },
];

const initialDeliveries: WebhookDelivery[] = [
  {
    id: "0194e8a0-0000-7000-8000-000000000201",
    subscriptionId: "0194e8a0-0000-7000-8000-000000000101",
    eventId: "evt_0194e8a00001",
    eventType: "order.placed",
    status: "Succeeded",
    attemptCount: 1,
    lastResponseStatusCode: 202,
    lastError: null,
    createdAt: "2026-12-20T09:00:00.000Z",
    deliveredAt: "2026-12-20T09:00:01.000Z",
  },
  {
    id: "0194e8a0-0000-7000-8000-000000000202",
    subscriptionId: "0194e8a0-0000-7000-8000-000000000101",
    eventId: "evt_0194e8a00002",
    eventType: "order.completed",
    status: "Failed",
    attemptCount: 3,
    lastResponseStatusCode: 502,
    lastError: "Partner endpoint returned HTTP 502 (Bad Gateway).",
    createdAt: "2026-12-21T11:15:00.000Z",
    deliveredAt: null,
  },
];

let subscriptionsStore: WebhookSubscription[] =
  structuredClone(initialSubscriptions);
let deliveriesStore: WebhookDelivery[] = structuredClone(initialDeliveries);

export const webhooksStoreManager = {
  listSubscriptions(): WebhookSubscription[] {
    return subscriptionsStore;
  },

  getSubscription(id: string): WebhookSubscription | undefined {
    return subscriptionsStore.find((item) => item.id === id);
  },

  createSubscription(input: CreateWebhookSubscriptionRequest) {
    const id = crypto.randomUUID();
    const signingSecret = `whsec_mock_${id.slice(0, 8)}`;
    const now = new Date().toISOString();
    const subscription: WebhookSubscription = {
      id,
      name: input.name,
      targetUrl: input.targetUrl,
      maskedSigningSecret: `whsec_••••${signingSecret.slice(-4)}`,
      hasPreviousSecret: false,
      previousSecretExpiresAt: null,
      isActive: input.isActive ?? true,
      eventTypes: input.eventTypes,
      createdAt: now,
      lastModifiedAt: null,
    };
    subscriptionsStore = [subscription, ...subscriptionsStore];

    return {
      id: subscription.id,
      name: subscription.name,
      targetUrl: subscription.targetUrl,
      signingSecret,
      isActive: subscription.isActive,
      eventTypes: subscription.eventTypes,
      createdAt: subscription.createdAt,
    };
  },

  updateSubscription(
    id: string,
    input: UpdateWebhookSubscriptionRequest,
  ): WebhookSubscription | undefined {
    const index = subscriptionsStore.findIndex((item) => item.id === id);
    if (index === -1) {
      return undefined;
    }

    const updated: WebhookSubscription = {
      ...subscriptionsStore[index]!,
      name: input.name,
      targetUrl: input.targetUrl,
      eventTypes: input.eventTypes,
      isActive: input.isActive,
      lastModifiedAt: new Date().toISOString(),
    };
    subscriptionsStore[index] = updated;
    return updated;
  },

  deleteSubscription(id: string): boolean {
    const before = subscriptionsStore.length;
    subscriptionsStore = subscriptionsStore.filter((item) => item.id !== id);
    deliveriesStore = deliveriesStore.filter(
      (item) => item.subscriptionId !== id,
    );
    return subscriptionsStore.length < before;
  },

  rotateSecret(id: string) {
    const index = subscriptionsStore.findIndex((item) => item.id === id);
    if (index === -1) {
      return undefined;
    }

    const signingSecret = `whsec_rot_${crypto.randomUUID().slice(0, 8)}`;
    const previousSecretExpiresAt = new Date(
      Date.now() + 24 * 60 * 60 * 1000,
    ).toISOString();

    subscriptionsStore[index] = {
      ...subscriptionsStore[index]!,
      maskedSigningSecret: `whsec_••••${signingSecret.slice(-4)}`,
      hasPreviousSecret: true,
      previousSecretExpiresAt,
      lastModifiedAt: new Date().toISOString(),
    };

    return {
      id,
      signingSecret,
      previousSecretExpiresAt,
    };
  },

  listDeliveries(
    subscriptionId: string,
    status?: WebhookDeliveryStatus,
  ): WebhookDelivery[] {
    return deliveriesStore.filter(
      (item) =>
        item.subscriptionId === subscriptionId &&
        (!status || item.status === status),
    );
  },

  replayDelivery(id: string): boolean {
    const index = deliveriesStore.findIndex((item) => item.id === id);
    if (index === -1) {
      return false;
    }

    deliveriesStore[index] = {
      ...deliveriesStore[index]!,
      status: "Pending",
      lastError: null,
    };
    return true;
  },
};
