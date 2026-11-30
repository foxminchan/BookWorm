import { setupServer } from "msw/node";

import { allHandlers } from "./handlers";

export const server = setupServer(...allHandlers);

let isServerStarted = false;

export const startServer = () => {
  if (isServerStarted) {
    return;
  }
  isServerStarted = true;
  server.listen({ onUnhandledFrame: "warn" });
};
