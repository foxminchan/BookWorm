import React from "react";

import { faker } from "@faker-js/faker";
import "@testing-library/jest-dom/vitest";
import { cleanup } from "@testing-library/react";
import { MicrofrontendsServer } from "@vercel/microfrontends/microfrontends/server";
import path from "node:path";
import { afterAll, afterEach, beforeAll, vi } from "vitest";

import {
  createNextImageMock,
  createNextNavigationMock,
  setupMfeTestEnv,
  setupTestLifecycle,
} from "@workspace/app-config/vitest-setup";
import { resetAllMockStores } from "@workspace/mocks";
import { server } from "@workspace/mocks/node";

setupMfeTestEnv({
  MicrofrontendsServer,
  configPath: path.resolve(import.meta.dirname, "../microfrontends.json"),
  appName: "storefront",
});

setupTestLifecycle({
  faker,
  server,
  cleanup,
  beforeAll,
  afterEach,
  afterAll,
  onUnhandledFrame: "error",
  httpsGatewayUrl: "https://localhost:5001",
  resetMocks: resetAllMockStores,
});

vi.mock("next/navigation", () => createNextNavigationMock(vi));
vi.mock("next/image", () => createNextImageMock(React.createElement));
