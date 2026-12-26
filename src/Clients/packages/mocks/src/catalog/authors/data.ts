import type { Author } from "@workspace/types/catalog/authors";

import authorsData from "../../data/authors.json";
import { createCatalogEntityStore } from "../create-entity-mock";

export const mockAuthors: Author[] = authorsData;

export const authorsStore = createCatalogEntityStore<Author>(mockAuthors);
