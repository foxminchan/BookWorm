import { queryOptions } from "@tanstack/react-query";

import buyersApiClient from "@workspace/api-client/ordering/buyers";
import ordersApiClient from "@workspace/api-client/ordering/orders";
import webhooksApiClient from "@workspace/api-client/ordering/webhooks";
import type { ListBuyersQuery } from "@workspace/types/ordering/buyers";
import type { ListOrdersQuery } from "@workspace/types/ordering/orders";
import type {
  ListWebhookDeliveriesQuery,
  ListWebhookSubscriptionsQuery,
} from "@workspace/types/ordering/webhooks";

import { orderingKeys } from "../keys";

export const orderQueries = {
  all: () => orderingKeys.orders.all,
  list: (query?: ListOrdersQuery) =>
    queryOptions({
      queryKey: orderingKeys.orders.list(query),
      queryFn: ({ signal }) => ordersApiClient.list(query, signal),
    }),
  detail: (id: string) =>
    queryOptions({
      queryKey: orderingKeys.orders.detail(id),
      queryFn: ({ signal }) => ordersApiClient.get(id, signal),
    }),
  history: (id: string) =>
    queryOptions({
      queryKey: orderingKeys.orders.history(id),
      queryFn: ({ signal }) => ordersApiClient.getHistory(id, signal),
    }),
};

export const buyerQueries = {
  all: () => orderingKeys.buyers.all,
  current: () =>
    queryOptions({
      queryKey: orderingKeys.buyers.current(),
      queryFn: ({ signal }) => buyersApiClient.getCurrentBuyer(signal),
    }),
  list: (query?: ListBuyersQuery) =>
    queryOptions({
      queryKey: orderingKeys.buyers.list(query),
      queryFn: ({ signal }) => buyersApiClient.list(query, signal),
    }),
};

export const webhookQueries = {
  all: () => orderingKeys.webhooks.all,
  signingKeys: () =>
    queryOptions({
      queryKey: orderingKeys.webhooks.signingKeys(),
      queryFn: ({ signal }) => webhooksApiClient.getSigningKeys(signal),
    }),
  subscriptions: (query?: ListWebhookSubscriptionsQuery) =>
    queryOptions({
      queryKey: orderingKeys.webhooks.subscriptions.list(query),
      queryFn: ({ signal }) =>
        webhooksApiClient.listSubscriptions(query, signal),
    }),
  subscription: (id: string) =>
    queryOptions({
      queryKey: orderingKeys.webhooks.subscriptions.detail(id),
      queryFn: ({ signal }) => webhooksApiClient.getSubscription(id, signal),
    }),
  deliveries: (subscriptionId: string, query?: ListWebhookDeliveriesQuery) =>
    queryOptions({
      queryKey: orderingKeys.webhooks.deliveries.list(subscriptionId, query),
      queryFn: ({ signal }) =>
        webhooksApiClient.listDeliveries(subscriptionId, query, signal),
    }),
};
