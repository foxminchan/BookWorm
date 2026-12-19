import type { OpenTelemetryOptions } from "./index";

/** Next.js instrumentation hook that initializes OpenTelemetry on Node.js runtime. */
export async function register(options?: OpenTelemetryOptions): Promise<void> {
  if (process.env.NEXT_RUNTIME === "nodejs") {
    const { initializeOpenTelemetry } = await import("./index");
    initializeOpenTelemetry(options);
  }
}

/** Creates a Next.js `register` hook that initializes OpenTelemetry and optional dev mocks. */
export function createInstrumentationRegister(
  serviceName: string,
  startMocks?: () => Promise<void>,
) {
  return async function registerApp(): Promise<void> {
    await register({ serviceName });

    if (
      startMocks &&
      process.env.NEXT_RUNTIME === "nodejs" &&
      process.env.NODE_ENV === "development" &&
      !process.env.NEXT_PUBLIC_GATEWAY_HTTPS &&
      !process.env.NEXT_PUBLIC_GATEWAY_HTTP
    ) {
      await startMocks();
    }
  };
}
