import type {
  CreatePublisherRequest,
  Publisher,
  UpdatePublisherRequest,
} from "@workspace/types/catalog/publishers";

import {
  createPublisherEndpoint,
  deletePublisherEndpoint,
  listPublishersEndpoint,
  updatePublisherEndpoint,
} from "../generated/catalog/sdk.gen";

const publishersApiClient = {
  async list(signal?: AbortSignal): Promise<Publisher[]> {
    const { data } = await listPublishersEndpoint({
      signal,
      throwOnError: true,
    });
    return data as Publisher[];
  },

  async create(request: CreatePublisherRequest): Promise<Publisher> {
    const { data } = await createPublisherEndpoint({
      body: request,
      throwOnError: true,
    });
    return data as unknown as Publisher;
  },

  async update(request: UpdatePublisherRequest): Promise<Publisher> {
    const { data } = await updatePublisherEndpoint({
      body: request,
      throwOnError: true,
    });
    return data as unknown as Publisher;
  },

  async delete(id: string): Promise<void> {
    await deletePublisherEndpoint({ path: { id }, throwOnError: true });
  },
};

export default publishersApiClient;
