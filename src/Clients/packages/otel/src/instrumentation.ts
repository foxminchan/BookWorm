import type { OpenTelemetryOptions } from "./index";

export interface NextRequestErrorInfo {
  path: string;
  method: string;
  headers: Record<string, string | string[] | undefined>;
}

export interface NextRequestErrorContext {
  routerKind: "Pages Router" | "App Router";
  routePath: string;
  routeType: "render" | "route" | "action" | "middleware";
  renderSource?:
    | "react-server-components"
    | "react-server-components-payload"
    | "server-rendering";
  revalidateReason?: "on-demand" | "stale";
  renderType?: "dynamic" | "dynamic-resume";
}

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

/**
 * Next.js server-side error hook that captures unhandled Server Component,
 * Route Handler, and Server Action errors with structured route and digest context.
 * @param error - Thrown error instance, optionally including a Next.js `digest`.
 * @param request - HTTP method, path, and headers of the failing request.
 * @param context - Next.js router kind and matched route metadata.
 */
export function onRequestError(
  error: Readonly<Error & { digest?: string }>,
  request: Readonly<NextRequestErrorInfo>,
  context: Readonly<NextRequestErrorContext>,
): void {
  const payload = {
    level: "error",
    msg: "next_request_error",
    errorName: error.name,
    errorMessage: error.message,
    digest: error.digest,
    method: request.method,
    path: request.path,
    routerKind: context.routerKind,
    routePath: context.routePath,
    routeType: context.routeType,
    renderSource: context.renderSource,
  };

  console.error(JSON.stringify(payload));
}
