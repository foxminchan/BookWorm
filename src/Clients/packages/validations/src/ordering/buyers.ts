import * as v from "valibot";

const MAX_LENGTH_MEDIUM = 50;

const addressSchema = v.object({
  street: v.pipe(
    v.string(),
    v.minLength(1, "Street is required"),
    v.maxLength(
      MAX_LENGTH_MEDIUM,
      `Street must not exceed ${MAX_LENGTH_MEDIUM} characters`,
    ),
  ),
  city: v.pipe(
    v.string(),
    v.minLength(1, "City is required"),
    v.maxLength(
      MAX_LENGTH_MEDIUM,
      `City must not exceed ${MAX_LENGTH_MEDIUM} characters`,
    ),
  ),
  province: v.pipe(
    v.string(),
    v.minLength(1, "Province is required"),
    v.maxLength(
      MAX_LENGTH_MEDIUM,
      `Province must not exceed ${MAX_LENGTH_MEDIUM} characters`,
    ),
  ),
});

export const createBuyerSchema = addressSchema;
export const updateAddressSchema = addressSchema;

export type UpdateAddressInput = v.InferOutput<typeof updateAddressSchema>;
