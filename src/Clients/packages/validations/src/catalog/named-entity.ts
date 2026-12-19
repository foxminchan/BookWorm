import * as v from "valibot";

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
