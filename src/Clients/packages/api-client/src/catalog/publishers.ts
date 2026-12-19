import type {
  CreatePublisherRequest,
  Publisher,
  UpdatePublisherRequest,
} from "@workspace/types/catalog/publishers";

import {
  createPublisherEndpoint,
  deletePublisherEndpoint,
  listPublishersEndpoint,
  updatePublisherEndpoint,
} from "../generated/catalog/sdk.gen";
import { createCatalogEntityClient } from "./create-entity-client";

const publishersApiClient = createCatalogEntityClient<
  Publisher,
  CreatePublisherRequest,
  UpdatePublisherRequest
>({
  list: listPublishersEndpoint,
  create: createPublisherEndpoint,
  update: updatePublisherEndpoint,
  delete: deletePublisherEndpoint,
});

export default publishersApiClient;
