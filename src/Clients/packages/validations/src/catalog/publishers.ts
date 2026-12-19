import { createNamedEntitySchemas } from "./named-entity";

const MAX_PUBLISHER_NAME_LENGTH = 50;

export const {
  createSchema: createPublisherSchema,
  updateSchema: updatePublisherSchema,
} = createNamedEntitySchemas(MAX_PUBLISHER_NAME_LENGTH);
