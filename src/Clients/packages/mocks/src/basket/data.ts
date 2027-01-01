import type { CustomerBasket, Wishlist } from "@workspace/types/basket";

import basketsData from "../data/baskets.json";

const STORAGE_KEY = "__msw_baskets__";
const WISHLIST_STORAGE_KEY = "__msw_wishlists__";

const mockBaskets: CustomerBasket[] = basketsData;

const basketsMap = new Map<string, CustomerBasket>(
  mockBaskets.map((basket) => [basket.id!, basket]),
);

function loadMapFromStorage<T>(
  key: string,
  fallback: Map<string, T>,
): Map<string, T> {
  if (globalThis.sessionStorage === undefined) {
    return fallback;
  }
  try {
    const raw = globalThis.sessionStorage.getItem(key);
    if (raw !== null) {
      const entries = JSON.parse(raw) as Array<[string, T]>;
      return new Map(entries);
    }
  } catch {
    return fallback;
  }
  return fallback;
}

function saveMapToStorage<T>(key: string, map: Map<string, T>): void {
  if (globalThis.sessionStorage === undefined) {
    return;
  }
  try {
    globalThis.sessionStorage.setItem(
      key,
      JSON.stringify(Array.from(map.entries())),
    );
  } catch {
    return;
  }
}

function clearStorageKey(key: string): void {
  if (globalThis.sessionStorage === undefined) {
    return;
  }
  try {
    globalThis.sessionStorage.removeItem(key);
  } catch {
    return;
  }
}

function loadFromStorage(): Map<string, CustomerBasket> {
  return loadMapFromStorage(STORAGE_KEY, basketsMap);
}

function saveToStorage(map: Map<string, CustomerBasket>): void {
  saveMapToStorage(STORAGE_KEY, map);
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
    clearStorageKey(STORAGE_KEY);
  },
};

const wishlistsMap = new Map<string, Wishlist>();

function loadWishlistsFromStorage(): Map<string, Wishlist> {
  return loadMapFromStorage(WISHLIST_STORAGE_KEY, wishlistsMap);
}

function saveWishlistsToStorage(map: Map<string, Wishlist>): void {
  saveMapToStorage(WISHLIST_STORAGE_KEY, map);
}

export const wishlistStore = {
  get: (userId: string = MOCK_USER_ID): Wishlist => {
    return loadWishlistsFromStorage().get(userId) ?? { items: [] };
  },

  add: (userId: string, bookId: string): void => {
    const map = loadWishlistsFromStorage();
    const existing = map.get(userId) ?? { items: [] };
    if (
      existing.items.some(
        (item) => item.id.toLowerCase() === bookId.toLowerCase(),
      )
    ) {
      return;
    }
    const next: Wishlist = {
      items: [
        {
          id: bookId,
          addedAt: new Date().toISOString(),
          name: `Book ${bookId.substring(0, 8)}`,
          price: 29.99,
          priceSale: null,
        },
        ...existing.items,
      ],
    };
    map.set(userId, next);
    saveWishlistsToStorage(map);
  },

  remove: (userId: string, bookId: string): boolean => {
    const map = loadWishlistsFromStorage();
    const existing = map.get(userId);
    if (!existing) {
      return false;
    }
    const filtered = existing.items.filter(
      (item) => item.id.toLowerCase() !== bookId.toLowerCase(),
    );
    if (filtered.length === existing.items.length) {
      return false;
    }
    map.set(userId, { items: filtered });
    saveWishlistsToStorage(map);
    return true;
  },

  reset: () => {
    wishlistsMap.clear();
    clearStorageKey(WISHLIST_STORAGE_KEY);
  },
};
