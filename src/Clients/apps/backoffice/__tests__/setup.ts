import { faker } from "@faker-js/faker";
import "@testing-library/jest-dom/vitest";
import { cleanup } from "@testing-library/react";
import { afterAll, afterEach, beforeAll, vi } from "vitest";

import {
  createNextNavigationMock,
  setupTestLifecycle,
} from "@workspace/app-config/vitest-setup";
import { resetAllMockStores } from "@workspace/mocks";
import { server } from "@workspace/mocks/node";
import { DEFAULT_GATEWAY_URL } from "@workspace/utils/constants";

setupTestLifecycle({
  faker,
  server,
  cleanup,
  beforeAll,
  afterEach,
  afterAll,
  onUnhandledFrame: "warn",
  httpsGatewayUrl: DEFAULT_GATEWAY_URL,
  resetMocks: resetAllMockStores,
});

vi.mock("next/navigation", () => createNextNavigationMock(vi));

const globalForMocks = globalThis as typeof globalThis & {
  __mockImageCompression?: ReturnType<typeof vi.fn>;
};
globalForMocks.__mockImageCompression ??= vi.fn(async (file: File) => file);

vi.mock("browser-image-compression", () => ({
  default: globalForMocks.__mockImageCompression,
}));

// Polyfill for Radix UI pointer capture (required for Select component in tests)
if (!HTMLElement.prototype.hasPointerCapture) {
  HTMLElement.prototype.hasPointerCapture = vi.fn(() => false);
}
if (!HTMLElement.prototype.setPointerCapture) {
  HTMLElement.prototype.setPointerCapture = vi.fn();
}
if (!HTMLElement.prototype.releasePointerCapture) {
  HTMLElement.prototype.releasePointerCapture = vi.fn();
}
