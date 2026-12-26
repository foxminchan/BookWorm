import type { Wishlist } from "@workspace/types/basket";

import {
  addWishlistItemEndpoint,
  getWishlistEndpoint,
  removeWishlistItemEndpoint,
} from "../generated/basket/sdk.gen";

const wishlistApiClient = {
  async get(signal?: AbortSignal): Promise<Wishlist> {
    const { data } = await getWishlistEndpoint({ signal, throwOnError: true });
    return data as Wishlist;
  },

  async add(bookId: string): Promise<void> {
    await addWishlistItemEndpoint({
      path: { bookId },
      throwOnError: true,
    });
  },

  async remove(bookId: string): Promise<void> {
    await removeWishlistItemEndpoint({
      path: { bookId },
      throwOnError: true,
    });
  },
};

export default wishlistApiClient;
