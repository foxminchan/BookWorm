import { NodeSDK } from "@opentelemetry/sdk-node";

export interface OpenTelemetryOptions {
  /**
   * Fallback `service.name` resource attribute used only when neither
   * `OTEL_SERVICE_NAME` nor `OTEL_RESOURCE_ATTRIBUTES` sets `service.name`.
   */
  serviceName?: string;
}

const OTEL_SDK_SYMBOL = Symbol.for("@workspace/otel/sdk");

type GlobalWithOtel = typeof globalThis & {
  [OTEL_SDK_SYMBOL]?: NodeSDK;
};

/**
 * Initializes OpenTelemetry `NodeSDK` using standard `OTEL_*` environment variables.
 *
 * Configuration is read automatically by `@opentelemetry/sdk-node`:
 * - `OTEL_EXPORTER_OTLP_ENDPOINT` / `OTEL_EXPORTER_OTLP_TRACES_ENDPOINT`
 * - `OTEL_EXPORTER_OTLP_PROTOCOL` / `OTEL_EXPORTER_OTLP_TRACES_PROTOCOL`
 * - `OTEL_EXPORTER_OTLP_HEADERS` / `OTEL_EXPORTER_OTLP_TRACES_HEADERS`
 * - `OTEL_SERVICE_NAME` / `OTEL_RESOURCE_ATTRIBUTES`
 * - `OTEL_SDK_DISABLED`
 * @param options - Optional OpenTelemetry SDK configuration overrides.
 * @returns The initialized `NodeSDK`, or `undefined` when disabled or missing an OTLP endpoint.
 */
export function initializeOpenTelemetry(
  options?: OpenTelemetryOptions,
): NodeSDK | undefined {
  if (process.env.OTEL_SDK_DISABLED?.toLowerCase() === "true") {
    return undefined;
  }

  const globalWithOtel = globalThis as GlobalWithOtel;
  if (globalWithOtel[OTEL_SDK_SYMBOL]) {
    return globalWithOtel[OTEL_SDK_SYMBOL];
  }

  const otlpEndpoint =
    process.env.OTEL_EXPORTER_OTLP_ENDPOINT ??
    process.env.OTEL_EXPORTER_OTLP_TRACES_ENDPOINT ??
    process.env.OTEL_EXPORTER_OTLP_METRICS_ENDPOINT ??
    process.env.OTEL_EXPORTER_OTLP_LOGS_ENDPOINT;

  if (!otlpEndpoint) {
    console.warn(
      "OTEL_EXPORTER_OTLP_ENDPOINT is not set. Skipping OpenTelemetry instrumentation.",
    );
    return undefined;
  }

  const hasEnvServiceName =
    Boolean(process.env.OTEL_SERVICE_NAME) ||
    Boolean(process.env.OTEL_RESOURCE_ATTRIBUTES?.includes("service.name="));

  const sdk = new NodeSDK({
    serviceName: hasEnvServiceName ? undefined : options?.serviceName,
  });

  sdk.start();
  globalWithOtel[OTEL_SDK_SYMBOL] = sdk;

  const shutdown = () => {
    void sdk.shutdown().catch((error: unknown) => {
      console.error("Error shutting down OpenTelemetry SDK:", error);
    });
  };

  process.once("SIGTERM", shutdown);
  process.once("SIGINT", shutdown);

  return sdk;
}
