import { setupWorker } from "msw/browser";

import { allHandlers } from "./handlers";

export const worker = setupWorker(...allHandlers);

let startPromise: ReturnType<typeof worker.start> | undefined;

export const startMocking = async (
  serviceWorkerUrl = "/mockServiceWorker.js",
) => {
  startPromise ??= worker.start({
    onUnhandledFrame: "warn",
    serviceWorker: {
      url: serviceWorkerUrl,
      options: {
        scope: "/",
      },
    },
    quiet: false,
  });

  await startPromise;
};
