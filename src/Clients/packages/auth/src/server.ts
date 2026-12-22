import { toNextJsHandler } from "better-auth/next-js";

export { createEntraAuth } from "./entra";

type AuthHandlerInput = Parameters<typeof toNextJsHandler>[0];
type NextJsAuthHandlers = ReturnType<typeof toNextJsHandler>;

/**
 * Creates lazily initialized Next.js App Router route handlers for a Better Auth instance.
 * @param auth - The Better Auth instance passed to `toNextJsHandler`.
 * @returns An object exposing `GET`, `POST`, `PATCH`, `PUT`, and `DELETE` route handlers.
 */
export function createAuthRouteHandler(
  auth: AuthHandlerInput,
): NextJsAuthHandlers {
  let handlers: NextJsAuthHandlers | undefined;
  const getHandlers = () => (handlers ??= toNextJsHandler(auth));

  return {
    GET: (request) => getHandlers().GET(request),
    POST: (request) => getHandlers().POST(request),
    PATCH: (request) => getHandlers().PATCH(request),
    PUT: (request) => getHandlers().PUT(request),
    DELETE: (request) => getHandlers().DELETE(request),
  };
}
