import { createInstrumentationRegister } from "@workspace/otel/instrumentation";

export const register = createInstrumentationRegister("commerce", async () => {
  const { startServer } = await import("@workspace/mocks/node");
  startServer();
});
