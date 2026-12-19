"use client";

import publishersApiClient from "@workspace/api-client/catalog/publishers";

import { catalogKeys } from "../../keys";
import { createCatalogMutationHooks } from "../create-mutation-hooks";

const { useCreate, useUpdate, useDelete } = createCatalogMutationHooks(
  publishersApiClient,
  catalogKeys.publishers,
);

export {
  useCreate as useCreatePublisher,
  useUpdate as useUpdatePublisher,
  useDelete as useDeletePublisher,
};
