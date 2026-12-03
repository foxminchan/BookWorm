import { toNextJsHandler } from "better-auth/next-js";

export { createEntraAuth } from "@workspace/utils/auth";
export { getSessionCookie } from "better-auth/cookies";

type AuthHandlerInput = Parameters<typeof toNextJsHandler>[0];
type NextJsAuthHandlers = ReturnType<typeof toNextJsHandler>;

/** Creates Next.js App Router route handlers for a Better Auth instance. */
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
