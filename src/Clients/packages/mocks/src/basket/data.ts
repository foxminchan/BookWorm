import type { CustomerBasket } from "@workspace/types/basket";

import basketsData from "../data/baskets.json";

const STORAGE_KEY = "__msw_baskets__";

const mockBaskets: CustomerBasket[] = basketsData;

const basketsMap = new Map<string, CustomerBasket>(
  mockBaskets.map((basket) => [basket.id!, basket]),
);

function loadFromStorage(): Map<string, CustomerBasket> {
  if (typeof globalThis.sessionStorage === "undefined") {
    return basketsMap;
  }
  try {
    const raw = globalThis.sessionStorage.getItem(STORAGE_KEY);
    if (raw !== null) {
      const entries = JSON.parse(raw) as Array<[string, CustomerBasket]>;
      return new Map(entries);
    }
  } catch {
    // Ignore storage errors and fall back to in-memory map
  }
  return basketsMap;
}

function saveToStorage(map: Map<string, CustomerBasket>): void {
  if (typeof globalThis.sessionStorage === "undefined") {
    return;
  }
  try {
    globalThis.sessionStorage.setItem(
      STORAGE_KEY,
      JSON.stringify(Array.from(map.entries())),
    );
  } catch {
    // Ignore storage errors
  }
}

export const MOCK_USER_ID = mockBaskets[0]?.id || "";

export const basketStore = {
  get: (userId: string = MOCK_USER_ID): CustomerBasket | undefined => {
    return loadFromStorage().get(userId);
  },

  createOrUpdate: (
    userId: string,
    items: CustomerBasket["items"],
  ): CustomerBasket => {
    const map = loadFromStorage();
    const basket: CustomerBasket = {
      id: userId,
      items: items.map((item) => ({
        ...item,
        name: item.name || `Book ${item.id.substring(0, 8)}`,
        price: item.price || 29.99,
        priceSale: item.priceSale,
      })),
    };
    map.set(userId, basket);
    saveToStorage(map);
    return basket;
  },

  delete: (userId: string = MOCK_USER_ID): boolean => {
    const map = loadFromStorage();
    const deleted = map.delete(userId);
    saveToStorage(map);
    return deleted;
  },

  reset: () => {
    basketsMap.clear();
    mockBaskets.forEach((basket) => {
      if (basket.id) {
        basketsMap.set(basket.id, basket);
      }
    });
    if (typeof globalThis.sessionStorage !== "undefined") {
      try {
        globalThis.sessionStorage.removeItem(STORAGE_KEY);
      } catch {
        // Ignore storage errors
      }
    }
  },
};
