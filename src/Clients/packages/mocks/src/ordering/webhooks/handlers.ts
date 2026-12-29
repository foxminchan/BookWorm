import { http, HttpResponse } from "msw";

import { API_ENDPOINTS } from "@workspace/api-client/endpoints";
import { HttpHeaders } from "@workspace/api-client/headers";
import type {
  CreateWebhookSubscriptionRequest,
  UpdateWebhookSubscriptionRequest,
  WebhookDeliveryStatus,
} from "@workspace/types/ordering/webhooks";
import { buildPaginationLinks } from "@workspace/utils/link";

import {
  createCorsHeaders,
  createPreflightResponse,
  createProblemDetailsResponse,
  mockUrl,
} from "../../helpers/index";
import { webhooksStoreManager } from "./data";

export const webhooksHandlers = [
  http.options(
    mockUrl(API_ENDPOINTS.orderingWebhooks.subscriptions.root),
    ({ request }) => createPreflightResponse(request),
  ),
  http.options(
    mockUrl(API_ENDPOINTS.orderingWebhooks.subscriptions.byId()),
    ({ request }) => createPreflightResponse(request),
  ),
  http.options(
    mockUrl(API_ENDPOINTS.orderingWebhooks.subscriptions.rotateSecret()),
    ({ request }) => createPreflightResponse(request),
  ),
  http.options(
    mockUrl(API_ENDPOINTS.orderingWebhooks.subscriptions.deliveries()),
    ({ request }) => createPreflightResponse(request),
  ),
  http.options(
    mockUrl(API_ENDPOINTS.orderingWebhooks.deliveries.replay()),
    ({ request }) => createPreflightResponse(request),
  ),

  http.get(
    mockUrl(API_ENDPOINTS.orderingWebhooks.subscriptions.root),
    ({ request }) => {
      const url = new URL(request.url);
      const pageIndex = Number.parseInt(
        url.searchParams.get("PageIndex") ||
          url.searchParams.get("pageIndex") ||
          "1",
      );
      const pageSize = Number.parseInt(
        url.searchParams.get("PageSize") ||
          url.searchParams.get("pageSize") ||
          "20",
      );

      const all = webhooksStoreManager.listSubscriptions();
      const totalCount = all.length;
      const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
      const start = (pageIndex - 1) * pageSize;
      const items = all.slice(start, start + pageSize);

      const links = buildPaginationLinks(
        request.url,
        pageIndex,
        pageSize,
        totalPages,
        pageIndex > 1,
        pageIndex < totalPages,
      );

      return HttpResponse.json(items, {
        status: 200,
        headers: createCorsHeaders(request, {
          [HttpHeaders.Link]: links.join(","),
          [HttpHeaders.PaginationCount]: totalCount.toString(),
        }),
      });
    },
  ),

  http.get(
    mockUrl(API_ENDPOINTS.orderingWebhooks.subscriptions.byId()),
    ({ params, request }) => {
      const id = String(params.id ?? "");
      const subscription = webhooksStoreManager.getSubscription(id);

      if (!subscription) {
        return createProblemDetailsResponse(
          404,
          "Resource not found.",
          "The requested resource was not found.",
        );
      }

      return HttpResponse.json(subscription, {
        status: 200,
        headers: createCorsHeaders(request),
      });
    },
  ),

  http.post(
    mockUrl(API_ENDPOINTS.orderingWebhooks.subscriptions.root),
    async ({ request }) => {
      const body = (await request.json()) as CreateWebhookSubscriptionRequest;
      const created = webhooksStoreManager.createSubscription(body);

      return HttpResponse.json(created, {
        status: 201,
        headers: createCorsHeaders(request),
      });
    },
  ),

  http.put(
    mockUrl(API_ENDPOINTS.orderingWebhooks.subscriptions.byId()),
    async ({ params, request }) => {
      const id = String(params.id ?? "");
      const body = (await request.json()) as UpdateWebhookSubscriptionRequest;
      const updated = webhooksStoreManager.updateSubscription(id, body);

      if (!updated) {
        return createProblemDetailsResponse(
          404,
          "Resource not found.",
          "The requested resource was not found.",
        );
      }

      return HttpResponse.json(updated, {
        status: 200,
        headers: createCorsHeaders(request),
      });
    },
  ),

  http.delete(
    mockUrl(API_ENDPOINTS.orderingWebhooks.subscriptions.byId()),
    ({ params, request }) => {
      const id = String(params.id ?? "");
      const deleted = webhooksStoreManager.deleteSubscription(id);

      if (!deleted) {
        return createProblemDetailsResponse(
          404,
          "Resource not found.",
          "The requested resource was not found.",
        );
      }

      return new HttpResponse(null, {
        status: 204,
        headers: createCorsHeaders(request),
      });
    },
  ),

  http.post(
    mockUrl(API_ENDPOINTS.orderingWebhooks.subscriptions.rotateSecret()),
    ({ params, request }) => {
      const id = String(params.id ?? "");
      const rotated = webhooksStoreManager.rotateSecret(id);

      if (!rotated) {
        return createProblemDetailsResponse(
          404,
          "Resource not found.",
          "The requested resource was not found.",
        );
      }

      return HttpResponse.json(rotated, {
        status: 200,
        headers: createCorsHeaders(request),
      });
    },
  ),

  http.get(
    mockUrl(API_ENDPOINTS.orderingWebhooks.subscriptions.deliveries()),
    ({ params, request }) => {
      const subscriptionId = String(params.subscriptionId ?? "");
      const url = new URL(request.url);
      const status = (url.searchParams.get("Status") ||
        url.searchParams.get("status") ||
        undefined) as WebhookDeliveryStatus | undefined;
      const pageIndex = Number.parseInt(
        url.searchParams.get("PageIndex") ||
          url.searchParams.get("pageIndex") ||
          "1",
      );
      const pageSize = Number.parseInt(
        url.searchParams.get("PageSize") ||
          url.searchParams.get("pageSize") ||
          "20",
      );

      const all = webhooksStoreManager.listDeliveries(subscriptionId, status);
      const totalCount = all.length;
      const totalPages = Math.max(1, Math.ceil(totalCount / pageSize));
      const start = (pageIndex - 1) * pageSize;
      const items = all.slice(start, start + pageSize);

      const links = buildPaginationLinks(
        request.url,
        pageIndex,
        pageSize,
        totalPages,
        pageIndex > 1,
        pageIndex < totalPages,
      );

      return HttpResponse.json(items, {
        status: 200,
        headers: createCorsHeaders(request, {
          [HttpHeaders.Link]: links.join(","),
          [HttpHeaders.PaginationCount]: totalCount.toString(),
        }),
      });
    },
  ),

  http.post(
    mockUrl(API_ENDPOINTS.orderingWebhooks.deliveries.replay()),
    ({ params, request }) => {
      const id = String(params.id ?? "");
      const replayed = webhooksStoreManager.replayDelivery(id);

      if (!replayed) {
        return createProblemDetailsResponse(
          404,
          "Resource not found.",
          "The requested resource was not found.",
        );
      }

      return new HttpResponse(null, {
        status: 202,
        headers: createCorsHeaders(request),
      });
    },
  ),
];
