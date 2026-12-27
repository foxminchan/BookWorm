import { register as registerOtel } from "@workspace/otel/instrumentation";

export { onRequestError } from "@workspace/otel/instrumentation";

export async function register() {
  await registerOtel({ serviceName: "storefront" });

  if (
    process.env.NEXT_RUNTIME === "nodejs" &&
    process.env.NODE_ENV === "development" &&
    !process.env.NEXT_PUBLIC_GATEWAY_HTTPS &&
    !process.env.NEXT_PUBLIC_GATEWAY_HTTP
  ) {
    const { startServer } = await import("@workspace/mocks/node");
    startServer();
  }
}
