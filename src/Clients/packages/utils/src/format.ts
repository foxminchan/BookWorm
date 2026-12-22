import { format, parseISO } from "date-fns";

import { currencyFormatter } from "./constants";

/**
 * Formats a numeric amount using the shared currency formatter.
 * @param price - The numeric price value to format.
 * @returns A localized currency string.
 */
export function formatPrice(price: number): string {
  return currencyFormatter.format(price);
}

/**
 * Formats an ISO date string or `Date` as `"MMMM d, yyyy"`.
 * @param date - The ISO date string or `Date` instance to format.
 * @returns The formatted date string.
 */
export function formatDate(date: string | Date): string {
  const dateObj = typeof date === "string" ? parseISO(date) : date;
  return format(dateObj, "MMMM d, yyyy");
}

/**
 * Returns the rounded percentage discount from `originalPrice` to `salePrice`.
 * @param originalPrice - The original list price.
 * @param salePrice - The discounted sale price.
 * @returns The rounded discount percentage (0–100).
 */
export function calculateDiscount(
  originalPrice: number,
  salePrice: number,
): number {
  return Math.round(((originalPrice - salePrice) / originalPrice) * 100);
}
