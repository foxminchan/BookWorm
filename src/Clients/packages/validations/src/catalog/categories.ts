import { createNamedEntitySchemas } from "./named-entity";

const MAX_CATEGORY_NAME_LENGTH = 50;

export const {
  createSchema: createCategorySchema,
  updateSchema: updateCategorySchema,
} = createNamedEntitySchemas(MAX_CATEGORY_NAME_LENGTH);
