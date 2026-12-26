import { API_ENDPOINTS } from "@workspace/api-client/endpoints";
import type {
  Category,
  CreateCategoryRequest,
  UpdateCategoryRequest,
} from "@workspace/types/catalog/categories";
import {
  createCategorySchema,
  updateCategorySchema,
} from "@workspace/validations/catalog/categories";

import { createCatalogEntityHandlers } from "../create-entity-mock";
import { categoriesStore } from "./data";

export const categoriesHandlers = createCatalogEntityHandlers<
  Category,
  CreateCategoryRequest,
  UpdateCategoryRequest
>({
  entityName: "Category",
  endpoints: API_ENDPOINTS.catalog.categories,
  store: categoriesStore,
  createSchema: createCategorySchema,
  updateSchema: updateCategorySchema,
});
