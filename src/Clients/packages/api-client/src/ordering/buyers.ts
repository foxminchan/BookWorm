import type {
  Buyer,
  CreateBuyerRequest,
  ListBuyersQuery,
  UpdateAddressRequest,
} from "@workspace/types/ordering/buyers";
import type { PagedResult } from "@workspace/types/shared";

import { HttpHeaders, getHeaderValue } from "../client";
import {
  createBuyerEndpoint,
  deleteBuyerEndpoint,
  getBuyerEndpoint,
  listBuyersEndpoint,
  updateAddressEndpoint,
} from "../generated/ordering/sdk.gen";

const buyersApiClient = {
  async list(
    query?: ListBuyersQuery,
    signal?: AbortSignal,
  ): Promise<PagedResult<Buyer>> {
    const { data, response } = await listBuyersEndpoint({
      query: query as never,
      signal,
      throwOnError: true,
    });

    return {
      items: data as Buyer[],
      totalCount: Number(
        getHeaderValue(response.headers, HttpHeaders.PaginationCount) || 0,
      ),
      link: getHeaderValue(response.headers, HttpHeaders.Link),
    };
  },

  async getCurrentBuyer(signal?: AbortSignal): Promise<Buyer> {
    const { data } = await getBuyerEndpoint({
      query: undefined as never,
      signal,
      throwOnError: true,
    });
    return data as Buyer;
  },

  async create(request: CreateBuyerRequest): Promise<Buyer> {
    const { data } = await createBuyerEndpoint({
      body: request,
      headers: { [HttpHeaders.RequestId]: crypto.randomUUID() },
      throwOnError: true,
    });
    return data as unknown as Buyer;
  },

  async updateAddress(request: UpdateAddressRequest): Promise<Buyer> {
    const { data } = await updateAddressEndpoint({
      body: request,
      throwOnError: true,
    });
    return data as Buyer;
  },

  async delete(id: string): Promise<void> {
    await deleteBuyerEndpoint({ path: { id }, throwOnError: true });
  },
};

export default buyersApiClient;
