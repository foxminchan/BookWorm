import type {
  Category,
  CreateCategoryRequest,
  UpdateCategoryRequest,
} from "@workspace/types/catalog/categories";

import {
  createCategoryEndpoint,
  deleteCategoryEndpoint,
  listCategoriesEndpoint,
  updateCategoryEndpoint,
} from "../generated/catalog/sdk.gen";

const categoriesApiClient = {
  async list(signal?: AbortSignal): Promise<Category[]> {
    const { data } = await listCategoriesEndpoint({
      signal,
      throwOnError: true,
    });
    return data as Category[];
  },

  async create(request: CreateCategoryRequest): Promise<Category> {
    const { data } = await createCategoryEndpoint({
      body: request,
      throwOnError: true,
    });
    return data as unknown as Category;
  },

  async update(request: UpdateCategoryRequest): Promise<Category> {
    const { data } = await updateCategoryEndpoint({
      body: request,
      throwOnError: true,
    });
    return data as unknown as Category;
  },

  async delete(id: string): Promise<void> {
    await deleteCategoryEndpoint({ path: { id }, throwOnError: true });
  },
};

export default categoriesApiClient;
