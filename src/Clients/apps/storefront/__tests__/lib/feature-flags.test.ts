import { beforeEach, describe, expect, it, vi } from "vitest";

import { readStoredFeatureFlags } from "@/lib/feature-flags";

describe("readStoredFeatureFlags", () => {
  beforeEach(() => {
    localStorage.clear();
    vi.restoreAllMocks();
  });

  it("should return null when no feature flags are stored", () => {
    expect(readStoredFeatureFlags()).toBeNull();
  });

  it("should return parsed feature flags when a valid object is stored", () => {
    localStorage.setItem(
      "feature-flags",
      JSON.stringify({ copilotEnabled: true, gatewayAvailable: false }),
    );

    expect(readStoredFeatureFlags()).toEqual({
      copilotEnabled: true,
      gatewayAvailable: false,
    });
  });

  it.each([
    ["null", "null"],
    ["string", JSON.stringify("enabled")],
    ["number", JSON.stringify(42)],
    ["boolean", JSON.stringify(true)],
  ])("should return null when stored JSON is %s", (_label, raw) => {
    localStorage.setItem("feature-flags", raw);

    expect(readStoredFeatureFlags()).toBeNull();
  });

  it("should return null when stored value is invalid JSON", () => {
    localStorage.setItem("feature-flags", "{invalid");

    expect(readStoredFeatureFlags()).toBeNull();
  });

  it("should return null when localStorage throws", () => {
    vi.spyOn(Storage.prototype, "getItem").mockImplementation(() => {
      throw new Error("Storage unavailable");
    });

    expect(readStoredFeatureFlags()).toBeNull();
  });
});
