import type {
  CreateWebhookSubscriptionRequest,
  CreateWebhookSubscriptionResponse,
  ListWebhookDeliveriesQuery,
  ListWebhookSubscriptionsQuery,
  RotateWebhookSecretRequest,
  RotateWebhookSecretResponse,
  UpdateWebhookSubscriptionRequest,
  WebhookDelivery,
  WebhookSigningKeys,
  WebhookSubscription,
} from "@workspace/types/ordering/webhooks";
import type { PagedResult } from "@workspace/types/shared";

import { getHeaderValue, HttpHeaders } from "../client";
import {
  createSubscriptionEndpoint,
  deleteSubscriptionEndpoint,
  getSigningKeysEndpoint,
  getSubscriptionEndpoint,
  listDeliveriesEndpoint,
  listSubscriptionsEndpoint,
  replayDeliveryEndpoint,
  rotateSecretEndpoint,
  updateSubscriptionEndpoint,
} from "../generated/ordering-webhooks/sdk.gen";

const webhooksApiClient = {
  async listSubscriptions(
    query?: ListWebhookSubscriptionsQuery,
    signal?: AbortSignal,
  ): Promise<PagedResult<WebhookSubscription>> {
    const { data, response } = await listSubscriptionsEndpoint({
      query: query
        ? { PageIndex: query.pageIndex, PageSize: query.pageSize }
        : undefined,
      signal,
      throwOnError: true,
    });

    return {
      items: data as WebhookSubscription[],
      totalCount: Number(
        getHeaderValue(response.headers, HttpHeaders.PaginationCount) || 0,
      ),
      link: getHeaderValue(response.headers, HttpHeaders.Link),
    };
  },

  async getSubscription(
    id: string,
    signal?: AbortSignal,
  ): Promise<WebhookSubscription> {
    const { data } = await getSubscriptionEndpoint({
      path: { id },
      signal,
      throwOnError: true,
    });
    return data as WebhookSubscription;
  },

  async createSubscription(
    body: CreateWebhookSubscriptionRequest,
  ): Promise<CreateWebhookSubscriptionResponse> {
    const { data } = await createSubscriptionEndpoint({
      body,
      throwOnError: true,
    });
    return data as CreateWebhookSubscriptionResponse;
  },

  async updateSubscription(
    id: string,
    body: UpdateWebhookSubscriptionRequest,
  ): Promise<WebhookSubscription> {
    const { data } = await updateSubscriptionEndpoint({
      path: { id },
      body,
      throwOnError: true,
    });
    return data as WebhookSubscription;
  },

  async deleteSubscription(id: string): Promise<void> {
    await deleteSubscriptionEndpoint({
      path: { id },
      throwOnError: true,
    });
  },

  async rotateSecret(
    id: string,
    body?: RotateWebhookSecretRequest,
  ): Promise<RotateWebhookSecretResponse> {
    const { data } = await rotateSecretEndpoint({
      path: { id },
      body,
      throwOnError: true,
    });
    return data as RotateWebhookSecretResponse;
  },

  async listDeliveries(
    subscriptionId: string,
    query?: ListWebhookDeliveriesQuery,
    signal?: AbortSignal,
  ): Promise<PagedResult<WebhookDelivery>> {
    const { data, response } = await listDeliveriesEndpoint({
      path: { subscriptionId },
      query: query
        ? {
            Status: query.status,
            PageIndex: query.pageIndex,
            PageSize: query.pageSize,
          }
        : undefined,
      signal,
      throwOnError: true,
    });

    return {
      items: data as WebhookDelivery[],
      totalCount: Number(
        getHeaderValue(response.headers, HttpHeaders.PaginationCount) || 0,
      ),
      link: getHeaderValue(response.headers, HttpHeaders.Link),
    };
  },

  async replayDelivery(id: string): Promise<void> {
    await replayDeliveryEndpoint({
      path: { id },
      throwOnError: true,
    });
  },

  async getSigningKeys(signal?: AbortSignal): Promise<WebhookSigningKeys> {
    const { data } = await getSigningKeysEndpoint({
      signal,
      throwOnError: true,
    });
    return data as WebhookSigningKeys;
  },
};

export default webhooksApiClient;
