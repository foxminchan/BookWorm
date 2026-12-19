import { createInstrumentationRegister } from "@workspace/otel/instrumentation";

export const register = createInstrumentationRegister(
  "backoffice",
  async () => {
    const { startServer } = await import("@workspace/mocks/node");
    startServer();
  },
);
