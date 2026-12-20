import { basketStore } from "./basket/index";
import {
  authorsStore,
  booksStore,
  categoriesStore,
  publishersStore,
} from "./catalog/index";
import { buyersStoreManager, ordersStoreManager } from "./ordering/index";
import { feedbacksStoreManager } from "./rating/index";

export {
  basketHandlers,
  basketStore,
  MOCK_USER_ID as BASKET_MOCK_USER_ID,
} from "./basket/index";
export * from "./catalog/index";
export {
  buyersHandlers,
  buyersStoreManager,
  MOCK_USER_ID as ORDERING_MOCK_USER_ID,
  ordersHandlers,
  ordersStoreManager,
} from "./ordering/index";
export * from "./rating/index";

/** Resets all mutable in-memory mock stores to their initial seeded state. */
export function resetAllMockStores(): void {
  basketStore.reset();
  authorsStore.reset();
  booksStore.reset();
  categoriesStore.reset();
  publishersStore.reset();
  buyersStoreManager.reset();
  ordersStoreManager.reset();
  feedbacksStoreManager.reset();
}
