import { createEnv } from "@t3-oss/env-nextjs";
import * as v from "valibot";

/**
 * Validates OpenTelemetry exporter and Next.js runtime environment variables.
 * @returns T3 Env preset for OTEL server/client keys.
 */
export const otelKeys = () =>
  createEnv({
    server: {
      OTEL_EXPORTER_OTLP_ENDPOINT: v.optional(v.string()),
      OTEL_EXPORTER_OTLP_TRACES_ENDPOINT: v.optional(v.string()),
      OTEL_EXPORTER_OTLP_METRICS_ENDPOINT: v.optional(v.string()),
      OTEL_EXPORTER_OTLP_LOGS_ENDPOINT: v.optional(v.string()),
      OTEL_EXPORTER_OTLP_HEADERS: v.optional(v.string()),
      OTEL_EXPORTER_OTLP_PROTOCOL: v.optional(
        v.picklist(["grpc", "http/protobuf", "http/json"]),
      ),
      OTEL_SERVICE_NAME: v.optional(v.string()),
      OTEL_RESOURCE_ATTRIBUTES: v.optional(v.string()),
      OTEL_SDK_DISABLED: v.optional(v.string()),
    },
    shared: {
      NEXT_RUNTIME: v.optional(v.picklist(["nodejs", "edge"])),
    },
    runtimeEnv: {
      OTEL_EXPORTER_OTLP_ENDPOINT: process.env.OTEL_EXPORTER_OTLP_ENDPOINT,
      OTEL_EXPORTER_OTLP_TRACES_ENDPOINT:
        process.env.OTEL_EXPORTER_OTLP_TRACES_ENDPOINT,
      OTEL_EXPORTER_OTLP_METRICS_ENDPOINT:
        process.env.OTEL_EXPORTER_OTLP_METRICS_ENDPOINT,
      OTEL_EXPORTER_OTLP_LOGS_ENDPOINT:
        process.env.OTEL_EXPORTER_OTLP_LOGS_ENDPOINT,
      OTEL_EXPORTER_OTLP_HEADERS: process.env.OTEL_EXPORTER_OTLP_HEADERS,
      OTEL_EXPORTER_OTLP_PROTOCOL: process.env.OTEL_EXPORTER_OTLP_PROTOCOL,
      OTEL_SERVICE_NAME: process.env.OTEL_SERVICE_NAME,
      OTEL_RESOURCE_ATTRIBUTES: process.env.OTEL_RESOURCE_ATTRIBUTES,
      OTEL_SDK_DISABLED: process.env.OTEL_SDK_DISABLED,
      NEXT_RUNTIME: process.env.NEXT_RUNTIME,
    },
    skipValidation: !!process.env.SKIP_ENV_VALIDATION,
    emptyStringAsUndefined: true,
  });
