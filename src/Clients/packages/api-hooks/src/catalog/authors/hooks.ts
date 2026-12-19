"use client";

import authorsApiClient from "@workspace/api-client/catalog/authors";

import { catalogKeys } from "../../keys";
import { createCatalogMutationHooks } from "../create-mutation-hooks";

const { useCreate, useUpdate, useDelete } = createCatalogMutationHooks(
  authorsApiClient,
  catalogKeys.authors,
);

export {
  useCreate as useCreateAuthor,
  useUpdate as useUpdateAuthor,
  useDelete as useDeleteAuthor,
};
