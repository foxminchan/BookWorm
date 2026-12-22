import { setupServer } from "msw/node";

import { allHandlers } from "./handlers";

export const server = setupServer(...allHandlers);

let isServerStarted = false;

/**
 * Starts the shared MSW Node server once (idempotent) for unit and integration tests.
 * @returns Nothing; subsequent calls are no-ops once started.
 */
export const startServer = () => {
  if (isServerStarted) {
    return;
  }
  isServerStarted = true;
  server.listen({ onUnhandledFrame: "warn" });
};
