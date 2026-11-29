import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { authKeys } from "@workspace/env/auth";

describe("authKeys BETTER_AUTH_SECRET validation", () => {
  beforeEach(() => {
    vi.stubGlobal("window", undefined);
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    vi.unstubAllEnvs();
  });

  it("requires BETTER_AUTH_SECRET with minLength(32) in production runtime", () => {
    vi.stubEnv("NODE_ENV", "production");
    vi.stubEnv("NEXT_PHASE", "");
    vi.stubEnv("BETTER_AUTH_SECRET", "");
    vi.stubEnv("SKIP_ENV_VALIDATION", "");

    expect(() => authKeys()).toThrow();

    vi.stubEnv("BETTER_AUTH_SECRET", "too-short-secret");
    expect(() => authKeys()).toThrow();

    const validSecret = "a".repeat(32);
    vi.stubEnv("BETTER_AUTH_SECRET", validSecret);
    expect(authKeys().BETTER_AUTH_SECRET).toBe(validSecret);
  });

  it("allows missing BETTER_AUTH_SECRET during next build phase", () => {
    vi.stubEnv("NODE_ENV", "production");
    vi.stubEnv("NEXT_PHASE", "phase-production-build");
    vi.stubEnv("BETTER_AUTH_SECRET", "");
    vi.stubEnv("SKIP_ENV_VALIDATION", "");

    expect(authKeys().BETTER_AUTH_SECRET).toBeUndefined();
  });

  it("allows missing BETTER_AUTH_SECRET in development but rejects short secrets", () => {
    vi.stubEnv("NODE_ENV", "development");
    vi.stubEnv("NEXT_PHASE", "");
    vi.stubEnv("BETTER_AUTH_SECRET", "");
    vi.stubEnv("SKIP_ENV_VALIDATION", "");

    expect(authKeys().BETTER_AUTH_SECRET).toBeUndefined();

    vi.stubEnv("BETTER_AUTH_SECRET", "short");
    expect(() => authKeys()).toThrow();
  });
});
