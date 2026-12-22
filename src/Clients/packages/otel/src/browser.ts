import { registerInstrumentations } from "@opentelemetry/instrumentation";
import { FetchInstrumentation } from "@opentelemetry/instrumentation-fetch";
import { resourceFromAttributes } from "@opentelemetry/resources";
import { WebTracerProvider } from "@opentelemetry/sdk-trace-web";
import { ATTR_SERVICE_NAME } from "@opentelemetry/semantic-conventions";

export interface BrowserTelemetryOptions {
  /** Service name reported on browser-originated spans. */
  serviceName: string;
  /** Cross-origin URLs (e.g. API Gateway) that should receive W3C `traceparent` headers. */
  propagateTraceHeaderCorsUrls?: Array<string | RegExp>;
  /** URLs to exclude from fetch tracing. */
  ignoreUrls?: Array<string | RegExp>;
}

const OTEL_BROWSER_SYMBOL = Symbol.for("@workspace/otel/browser-provider");

type GlobalWithBrowserOtel = typeof globalThis & {
  [OTEL_BROWSER_SYMBOL]?: WebTracerProvider;
};

const DEFAULT_IGNORE_URLS: Array<string | RegExp> = [
  /\/api\/vitals$/,
  /\/api\/health$/,
  /\/api\/ready$/,
];

function escapeRegExp(value: string): string {
  return value.replaceAll(/[.*+?^${}()|[\]\\]/g, String.raw`\$&`);
}

function trimTrailingSlashes(value: string): string {
  let end = value.length;
  while (end > 0 && value[end - 1] === "/") {
    end -= 1;
  }
  return end === value.length ? value : value.slice(0, end);
}

/**
 * Initializes OpenTelemetry `WebTracerProvider` and `FetchInstrumentation` in the browser
 * so client-side API requests propagate W3C `traceparent` headers to the API Gateway.
 * Idempotent across calls via a global symbol guard.
 * @param options - Browser telemetry configuration including service name and CORS propagation URLs.
 * @returns The registered `WebTracerProvider`, or `undefined` when called outside the browser.
 */
export function initializeBrowserTelemetry(
  options: BrowserTelemetryOptions,
): WebTracerProvider | undefined {
  if (globalThis.window === undefined) {
    return undefined;
  }

  const globalWithOtel = globalThis as GlobalWithBrowserOtel;
  if (globalWithOtel[OTEL_BROWSER_SYMBOL]) {
    return globalWithOtel[OTEL_BROWSER_SYMBOL];
  }

  const provider = new WebTracerProvider({
    resource: resourceFromAttributes({
      [ATTR_SERVICE_NAME]: options.serviceName,
    }),
  });

  provider.register();

  const corsPatterns: Array<string | RegExp> = (
    options.propagateTraceHeaderCorsUrls ?? []
  )
    .filter(Boolean)
    .map((entry) =>
      typeof entry === "string"
        ? new RegExp(`^${escapeRegExp(trimTrailingSlashes(entry))}`)
        : entry,
    );

  registerInstrumentations({
    tracerProvider: provider,
    instrumentations: [
      new FetchInstrumentation({
        clearTimingResources: true,
        propagateTraceHeaderCorsUrls: corsPatterns,
        ignoreUrls: [...DEFAULT_IGNORE_URLS, ...(options.ignoreUrls ?? [])],
      }),
    ],
  });

  globalWithOtel[OTEL_BROWSER_SYMBOL] = provider;
  return provider;
}
