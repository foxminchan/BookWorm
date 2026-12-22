import type { OpenTelemetryOptions } from "./index";

/**
 * Next.js instrumentation hook that initializes OpenTelemetry on the Node.js runtime.
 * @param options - Optional OpenTelemetry SDK configuration.
 */
export async function register(options?: OpenTelemetryOptions): Promise<void> {
  if (process.env.NEXT_RUNTIME === "nodejs") {
    const { initializeOpenTelemetry } = await import("./index");
    initializeOpenTelemetry(options);
  }
}
