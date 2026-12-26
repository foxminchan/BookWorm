import type { Publisher } from "@workspace/types/catalog/publishers";

import publishersData from "../../data/publishers.json";
import { createCatalogEntityStore } from "../create-entity-mock";

export const mockPublishers: Publisher[] = publishersData;

export const publishersStore =
  createCatalogEntityStore<Publisher>(mockPublishers);
