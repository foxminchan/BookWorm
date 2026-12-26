import { API_ENDPOINTS } from "@workspace/api-client/endpoints";
import type {
  Author,
  CreateAuthorRequest,
  UpdateAuthorRequest,
} from "@workspace/types/catalog/authors";
import {
  createAuthorSchema,
  updateAuthorSchema,
} from "@workspace/validations/catalog/authors";

import { createCatalogEntityHandlers } from "../create-entity-mock";
import { authorsStore } from "./data";

export const authorsHandlers = createCatalogEntityHandlers<
  Author,
  CreateAuthorRequest,
  UpdateAuthorRequest
>({
  entityName: "Author",
  endpoints: API_ENDPOINTS.catalog.authors,
  store: authorsStore,
  createSchema: createAuthorSchema,
  updateSchema: updateAuthorSchema,
});
