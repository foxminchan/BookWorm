import { API_ENDPOINTS } from "@workspace/api-client/endpoints";
import type {
  CreatePublisherRequest,
  Publisher,
  UpdatePublisherRequest,
} from "@workspace/types/catalog/publishers";
import {
  createPublisherSchema,
  updatePublisherSchema,
} from "@workspace/validations/catalog/publishers";

import { createCatalogEntityHandlers } from "../create-entity-mock";
import { publishersStore } from "./data";

export const publishersHandlers = createCatalogEntityHandlers<
  Publisher,
  CreatePublisherRequest,
  UpdatePublisherRequest
>({
  entityName: "Publisher",
  endpoints: API_ENDPOINTS.catalog.publishers,
  store: publishersStore,
  createSchema: createPublisherSchema,
  updateSchema: updatePublisherSchema,
});
