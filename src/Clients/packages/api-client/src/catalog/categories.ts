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
import { createCatalogEntityClient } from "./create-entity-client";

const categoriesApiClient = createCatalogEntityClient<
  Category,
  CreateCategoryRequest,
  UpdateCategoryRequest
>({
  list: listCategoriesEndpoint,
  create: createCategoryEndpoint,
  update: updateCategoryEndpoint,
  delete: deleteCategoryEndpoint,
});

export default categoriesApiClient;
