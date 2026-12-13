import type {
  Author,
  CreateAuthorRequest,
  UpdateAuthorRequest,
} from "@workspace/types/catalog/authors";

import {
  createAuthorEndpoint,
  deleteAuthorEndpoint,
  listAuthorsEndpoint,
  updateAuthorEndpoint,
} from "../generated/catalog/sdk.gen";

const authorsApiClient = {
  async list(signal?: AbortSignal): Promise<Author[]> {
    const { data } = await listAuthorsEndpoint({ signal, throwOnError: true });
    return data as Author[];
  },

  async create(request: CreateAuthorRequest): Promise<Author> {
    const { data } = await createAuthorEndpoint({
      body: request,
      throwOnError: true,
    });
    return data as unknown as Author;
  },

  async update(request: UpdateAuthorRequest): Promise<Author> {
    const { data } = await updateAuthorEndpoint({
      body: request,
      throwOnError: true,
    });
    return data as unknown as Author;
  },

  async delete(id: string): Promise<void> {
    await deleteAuthorEndpoint({ path: { id }, throwOnError: true });
  },
};

export default authorsApiClient;
