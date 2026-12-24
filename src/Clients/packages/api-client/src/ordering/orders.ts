import type {
  ListOrdersQuery,
  Order,
  OrderDetail,
  OrderEventHistory,
  OrderSummaryQuery,
  OrderSummarySnapshot,
} from "@workspace/types/ordering/orders";
import type { PagedResult } from "@workspace/types/shared";

import {
  apiClient,
  type ConditionalResponse,
  getHeaderValue,
  HttpHeaders,
} from "../client";
import { API_ENDPOINTS } from "../endpoints";
import {
  cancelOrderEndpoint,
  completeOrderEndpoint,
  createOrderEndpoint,
  deleteOrderEndpoint,
  getOrderEndpoint,
  getOrderHistoryEndpoint,
  getOrderSummaryEndpoint,
  listOrdersEndpoint,
  streamOrderSummaryEndpoint,
} from "../generated/ordering/sdk.gen";

const ordersApiClient = {
  async list(
    query?: ListOrdersQuery,
    signal?: AbortSignal,
  ): Promise<PagedResult<Order>> {
    const { data, response } = await listOrdersEndpoint({
      query: query as never,
      signal,
      throwOnError: true,
    });

    return {
      items: data as Order[],
      totalCount: Number(
        getHeaderValue(response.headers, HttpHeaders.PaginationCount) || 0,
      ),
      link: getHeaderValue(response.headers, HttpHeaders.Link),
    };
  },

  async get(id: string, signal?: AbortSignal): Promise<OrderDetail> {
    const { data } = await getOrderEndpoint({
      path: { id },
      signal,
      throwOnError: true,
    });
    return data as OrderDetail;
  },

  async getHistory(
    id: string,
    signal?: AbortSignal,
  ): Promise<OrderEventHistory[]> {
    const { data } = await getOrderHistoryEndpoint({
      path: { id },
      signal,
      throwOnError: true,
    });
    return data as OrderEventHistory[];
  },

  async getSummary(
    id: string,
    query?: OrderSummaryQuery,
    signal?: AbortSignal,
  ): Promise<OrderSummarySnapshot> {
    if (query?.version !== undefined || query?.at !== undefined) {
      const { data } = await getOrderSummaryEndpoint({
        path: { id },
        query,
        signal,
        throwOnError: true,
      });
      return data as OrderSummarySnapshot;
    }

    const { data } = await streamOrderSummaryEndpoint({
      path: { id },
      signal,
      throwOnError: true,
    });
    return data as OrderSummarySnapshot;
  },

  async getSummaryConditional(
    id: string,
    query?: OrderSummaryQuery,
    options?: { ifNoneMatch?: string; signal?: AbortSignal },
  ): Promise<ConditionalResponse<OrderSummarySnapshot>> {
    const isPointInTime =
      query?.version !== undefined || query?.at !== undefined;
    const url = isPointInTime
      ? API_ENDPOINTS.ordering.orders.summary(id)
      : API_ENDPOINTS.ordering.orders.summaryStream(id);

    return apiClient.getConditional<OrderSummarySnapshot>(url, {
      searchParams: isPointInTime ? query : undefined,
      ifNoneMatch: options?.ifNoneMatch,
      signal: options?.signal,
    });
  },

  async create(basketId: string): Promise<string> {
    const { data } = await createOrderEndpoint({
      headers: { [HttpHeaders.RequestId]: crypto.randomUUID() },
      body: { basketId } as never,
      throwOnError: true,
    });
    return data as string;
  },

  async cancel(id: string): Promise<Order> {
    const { data } = await cancelOrderEndpoint({
      path: { orderId: id },
      headers: { [HttpHeaders.RequestId]: crypto.randomUUID() },
      throwOnError: true,
    });
    return data as Order;
  },

  async complete(id: string): Promise<Order> {
    const { data } = await completeOrderEndpoint({
      path: { orderId: id },
      headers: { [HttpHeaders.RequestId]: crypto.randomUUID() },
      throwOnError: true,
    });
    return data as Order;
  },

  async delete(id: string): Promise<void> {
    await deleteOrderEndpoint({ path: { id }, throwOnError: true });
  },
};

export default ordersApiClient;
