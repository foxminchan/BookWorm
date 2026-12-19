"use client";

import categoriesApiClient from "@workspace/api-client/catalog/categories";

import { catalogKeys } from "../../keys";
import { createCatalogMutationHooks } from "../create-mutation-hooks";

const { useCreate, useUpdate, useDelete } = createCatalogMutationHooks(
  categoriesApiClient,
  catalogKeys.categories,
);

export {
  useCreate as useCreateCategory,
  useUpdate as useUpdateCategory,
  useDelete as useDeleteCategory,
};
