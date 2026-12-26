import { http, HttpResponse } from "msw";
import * as v from "valibot";

import { API_ENDPOINTS } from "@workspace/api-client/endpoints";
import { HttpHeaders } from "@workspace/api-client/headers";
import { formatValidationErrors } from "@workspace/utils/validation";
import {
  createBasketSchema,
  updateBasketSchema,
} from "@workspace/validations/basket";

import { mockUrl } from "../helpers/index";
import { basketStore, MOCK_USER_ID, wishlistStore } from "./data";

// Support both direct basket URL and gateway pattern
const basketPaths = [
  mockUrl(API_ENDPOINTS.basket.root),
  `*${API_ENDPOINTS.basket.root}`, // Gateway pattern
];

const wishlistPaths = [
  mockUrl(API_ENDPOINTS.basket.wishlist.root),
  `*${API_ENDPOINTS.basket.wishlist.root}`,
];

const wishlistItemPaths = [
  mockUrl(API_ENDPOINTS.basket.wishlist.item()),
  `*${API_ENDPOINTS.basket.wishlist.item()}`,
];

const corsHeaders = {
  "Access-Control-Allow-Origin": "*",
  "Access-Control-Allow-Methods": "DELETE, GET, OPTIONS, POST, PUT",
  "Access-Control-Allow-Headers": "Authorization, Content-Type",
};

export const basketHandlers = [
  ...basketPaths.map((path) =>
    http.options(
      path,
      () => new HttpResponse(null, { status: 204, headers: corsHeaders }),
    ),
  ),

  ...basketPaths.map((path) =>
    http.get(path, () => {
      const basket = basketStore.get(MOCK_USER_ID);

      if (!basket) {
        return new HttpResponse(null, { status: 404 });
      }

      return HttpResponse.json(basket, { status: 200 });
    }),
  ),

  ...basketPaths.map((path) =>
    http.post(path, async ({ request }) => {
      const body = await request.json();
      const result = v.safeParse(createBasketSchema, body);

      if (!result.success) {
        return HttpResponse.json(
          formatValidationErrors({ issues: result.issues }),
          {
            status: 400,
          },
        );
      }

      const existing = basketStore.get(MOCK_USER_ID);
      const mergedItems = [...(existing?.items ?? [])];
      for (const item of result.output.items) {
        const existingIdx = mergedItems.findIndex((i) => i.id === item.id);
        if (existingIdx >= 0) {
          mergedItems[existingIdx] = {
            ...mergedItems[existingIdx]!,
            quantity: item.quantity,
          };
        } else {
          mergedItems.push({
            id: item.id,
            quantity: item.quantity,
            name: `Book ${item.id.substring(0, 8)}`,
            price: 29.99,
            priceSale: null,
          });
        }
      }

      const basket = basketStore.createOrUpdate(MOCK_USER_ID, mergedItems);

      const headers = new Headers();
      headers.set(HttpHeaders.Location, mockUrl(API_ENDPOINTS.basket.root));

      return HttpResponse.json(basket.id, { status: 201, headers });
    }),
  ),

  ...basketPaths.map((path) =>
    http.put(path, async ({ request }) => {
      const body = await request.json();
      const result = v.safeParse(updateBasketSchema, body);

      if (!result.success) {
        return HttpResponse.json(
          formatValidationErrors({ issues: result.issues }),
          {
            status: 400,
          },
        );
      }

      const existingBasket = basketStore.get(MOCK_USER_ID);

      if (!existingBasket) {
        return new HttpResponse(null, { status: 404 });
      }

      const updatedBasket = basketStore.createOrUpdate(
        MOCK_USER_ID,
        result.output.items.map((item) => {
          const existingItem = existingBasket.items.find(
            (i) => i.id === item.id,
          );
          return {
            id: item.id,
            quantity: item.quantity,
            name: existingItem?.name || `Book ${item.id.substring(0, 8)}`,
            price: existingItem?.price ?? 29.99,
            priceSale: existingItem?.priceSale ?? null,
          };
        }),
      );

      return HttpResponse.json(updatedBasket, { status: 200 });
    }),
  ),

  ...basketPaths.map((path) =>
    http.delete(path, () => {
      const deleted = basketStore.delete(MOCK_USER_ID);

      if (!deleted) {
        return new HttpResponse("Basket not found", { status: 404 });
      }

      return new HttpResponse(null, { status: 204 });
    }),
  ),

  ...wishlistPaths.map((path) =>
    http.options(
      path,
      () => new HttpResponse(null, { status: 204, headers: corsHeaders }),
    ),
  ),

  ...wishlistPaths.map((path) =>
    http.get(path, () => {
      const wishlist = wishlistStore.get(MOCK_USER_ID);
      return HttpResponse.json(wishlist, { status: 200 });
    }),
  ),

  ...wishlistItemPaths.map((path) =>
    http.options(
      path,
      () => new HttpResponse(null, { status: 204, headers: corsHeaders }),
    ),
  ),

  ...wishlistItemPaths.map((path) =>
    http.put(path, ({ params }) => {
      const bookId = String(params.bookId ?? "");
      if (!bookId) {
        return new HttpResponse(null, { status: 400 });
      }
      wishlistStore.add(MOCK_USER_ID, bookId);
      return new HttpResponse(null, { status: 204 });
    }),
  ),

  ...wishlistItemPaths.map((path) =>
    http.delete(path, ({ params }) => {
      const bookId = String(params.bookId ?? "");
      const removed = wishlistStore.remove(MOCK_USER_ID, bookId);
      if (!removed) {
        return new HttpResponse("Wishlist item not found", { status: 404 });
      }
      return new HttpResponse(null, { status: 204 });
    }),
  ),
];
