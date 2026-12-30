import type {
  CreateBasketRequest,
  CustomerBasket,
  UpdateBasketRequest,
} from "@workspace/types/basket";

import {
  createBasketEndpoint,
  deleteBasketEndpoint,
  getBasketEndpoint,
  updateBasketEndpoint,
} from "../generated/basket/sdk.gen";

const basketApiClient = {
  async get(signal?: AbortSignal): Promise<CustomerBasket> {
    const { data } = await getBasketEndpoint({ signal, throwOnError: true });
    return data as CustomerBasket;
  },

  async create(request: CreateBasketRequest): Promise<string> {
    const { data } = await createBasketEndpoint({
      body: request,
      throwOnError: true,
    });
    return data as string;
  },

  async update(request: UpdateBasketRequest): Promise<void> {
    await updateBasketEndpoint({
      body: request,
      throwOnError: true,
    });
  },

  async delete(): Promise<void> {
    await deleteBasketEndpoint({ throwOnError: true });
  },
};

export default basketApiClient;
