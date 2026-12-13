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

  async create(request: CreateBasketRequest): Promise<CustomerBasket> {
    const { data } = await createBasketEndpoint({
      body: request,
      throwOnError: true,
    });
    return data as unknown as CustomerBasket;
  },

  async update(request: UpdateBasketRequest): Promise<CustomerBasket> {
    const { data } = await updateBasketEndpoint({
      body: request,
      throwOnError: true,
    });
    return data as unknown as CustomerBasket;
  },

  async delete(): Promise<void> {
    await deleteBasketEndpoint({ throwOnError: true });
  },
};

export default basketApiClient;
