import type { ReactElement, ReactNode } from "react";

import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import {
  render,
  type RenderOptions,
  type RenderResult,
} from "@testing-library/react";
import { NuqsTestingAdapter } from "nuqs/adapters/testing";
import { vi } from "vitest";

/**
 * Create a new QueryClient for testing with default options
 * that disable retries and set cache time to 0
 */
export function createTestQueryClient() {
  return new QueryClient({
    defaultOptions: {
      queries: {
        retry: false,
        gcTime: 0,
        staleTime: 0,
      },
      mutations: {
        retry: false,
      },
    },
  });
}

type AllTheProvidersProps = {
  children: ReactNode;
};

/**
 * Wrapper component that provides all necessary contexts for testing
 */
function AllTheProviders({ children }: Readonly<AllTheProvidersProps>) {
  const queryClient = createTestQueryClient();

  return (
    <NuqsTestingAdapter hasMemory>
      <QueryClientProvider client={queryClient}>{children}</QueryClientProvider>
    </NuqsTestingAdapter>
  );
}

/**
 * Create wrapper for hook testing with renderHook
 */
export function createWrapper() {
  return AllTheProviders;
}

/**
 * Custom render function that wraps components with necessary providers
 */
export function renderWithProviders(
  ui: ReactElement,
  options?: Omit<RenderOptions, "wrapper">,
): RenderResult {
  return render(ui, { wrapper: AllTheProviders, ...options });
}

/**
 * Mock session object for testing authenticated components
 */
const mockSession = {
  user: {
    id: "test-admin-id",
    email: "admin@bookworm.com",
    name: "Admin User",
    role: "admin",
  },
  session: {
    token: "mock-admin-token",
    expiresAt: new Date(Date.now() + 3600000).toISOString(),
  },
} as const;

// Re-export everything from React Testing Library
export * from "@testing-library/react";
export { default as userEvent } from "@testing-library/user-event";

// Re-export all factory functions
export * from "../factories";
