import { createNamedEntitySchemas } from "./named-entity";

const MAX_AUTHOR_NAME_LENGTH = 100;

export const {
  createSchema: createAuthorSchema,
  updateSchema: updateAuthorSchema,
} = createNamedEntitySchemas(MAX_AUTHOR_NAME_LENGTH);
