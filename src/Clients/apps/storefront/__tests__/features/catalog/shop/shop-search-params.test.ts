import { describe, expect, it } from "vitest";

import { PRICE_RANGE } from "@workspace/utils/constants";

import {
  parsePageNumber,
  parsePriceRange,
} from "@/features/catalog/shop/shop-search-params";

describe("shop-search-params", () => {
  describe("parsePageNumber", () => {
    it("defaults to 1 when page is undefined", () => {
      expect(parsePageNumber(undefined)).toBe(1);
    });

    it("parses valid positive integer strings", () => {
      expect(parsePageNumber("3")).toBe(3);
    });

    it("defaults to 1 for non-numeric or non-positive values", () => {
      expect(parsePageNumber("abc")).toBe(1);
      expect(parsePageNumber("0")).toBe(1);
      expect(parsePageNumber("-5")).toBe(1);
    });
  });

  describe("parsePriceRange", () => {
    it("uses default PRICE_RANGE bounds when params are undefined", () => {
      expect(parsePriceRange(undefined, undefined)).toEqual({
        minPrice: PRICE_RANGE.min,
        maxPrice: PRICE_RANGE.max,
      });
    });

    it("falls back when values are non-numeric", () => {
      expect(parsePriceRange("invalid", "nope")).toEqual({
        minPrice: PRICE_RANGE.min,
        maxPrice: PRICE_RANGE.max,
      });
    });

    it("clamps values to PRICE_RANGE bounds", () => {
      expect(parsePriceRange("-10", "99999")).toEqual({
        minPrice: PRICE_RANGE.min,
        maxPrice: PRICE_RANGE.max,
      });
    });

    it("swaps min and max when min exceeds max", () => {
      expect(parsePriceRange("80", "20")).toEqual({
        minPrice: 20,
        maxPrice: 80,
      });
    });

    it("returns parsed values when min is less than or equal to max", () => {
      expect(parsePriceRange("15", "60")).toEqual({
        minPrice: 15,
        maxPrice: 60,
      });
    });
  });
});
