import * as v from "valibot";

/**
 * Creates Valibot `createSchema` and `updateSchema` validators for named catalog entities
 * (e.g., author, category, publisher) with the given maximum name length.
 * @param maxLength - Maximum allowed character length for the entity `name`.
 * @returns An object containing `createSchema` and `updateSchema` Valibot schemas.
 */
export function createNamedEntitySchemas(maxLength: number) {
  const nameSchema = v.pipe(
    v.string(),
    v.minLength(1, "Name is required"),
    v.maxLength(maxLength, `Name must be ${maxLength} characters or less`),
  );

  return {
    createSchema: v.object({
      name: nameSchema,
    }),
    updateSchema: v.object({
      id: v.pipe(v.string(), v.uuid("Invalid ID format")),
      name: nameSchema,
    }),
  };
}
