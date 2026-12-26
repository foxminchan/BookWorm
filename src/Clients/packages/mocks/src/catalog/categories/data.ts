import type { Category } from "@workspace/types/catalog/categories";

import categoriesData from "../../data/categories.json";
import { createCatalogEntityStore } from "../create-entity-mock";

export const mockCategories: Category[] = categoriesData;

export const categoriesStore =
  createCatalogEntityStore<Category>(mockCategories);
