import { PRICE_RANGE } from "@workspace/utils/constants";

export type ShopSearchParams = {
  category?: string;
  publisher?: string;
  author?: string;
  search?: string;
  page?: string;
  sort?: string;
  minPrice?: string;
  maxPrice?: string;
};

export function parsePageNumber(page: string | undefined): number {
  const parsed = Number.parseInt(page ?? "1", 10);
  return Number.isNaN(parsed) || parsed < 1 ? 1 : parsed;
}

export function parsePrice(
  value: string | undefined,
  fallback: number,
): number {
  if (!value) return fallback;
  const parsed = Number.parseInt(value, 10);
  if (Number.isNaN(parsed)) return fallback;
  return Math.min(PRICE_RANGE.max, Math.max(PRICE_RANGE.min, parsed));
}

export function parsePriceRange(
  minParam: string | undefined,
  maxParam: string | undefined,
): { minPrice: number; maxPrice: number } {
  const min = parsePrice(minParam, PRICE_RANGE.min);
  const max = parsePrice(maxParam, PRICE_RANGE.max);
  return min <= max
    ? { minPrice: min, maxPrice: max }
    : { minPrice: max, maxPrice: min };
}
