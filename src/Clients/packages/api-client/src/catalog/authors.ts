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
import { createCatalogEntityClient } from "./create-entity-client";

const authorsApiClient = createCatalogEntityClient<
  Author,
  CreateAuthorRequest,
  UpdateAuthorRequest
>({
  list: listAuthorsEndpoint,
  create: createAuthorEndpoint,
  update: updateAuthorEndpoint,
  delete: deleteAuthorEndpoint,
});

export default authorsApiClient;
