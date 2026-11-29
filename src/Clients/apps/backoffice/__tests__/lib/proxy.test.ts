import { NextRequest } from "next/server";

import { describe, expect, it } from "vitest";

import { proxy } from "@/proxy";

const createBackofficeRequest = (url: string) =>
  new NextRequest(url, {
    nextConfig: { basePath: "/backoffice" },
  });

describe("backoffice auth proxy", () => {
  it("redirects unauthenticated requests on protected routes to /backoffice/login", () => {
    const request = createBackofficeRequest(
      "http://localhost:3001/backoffice/books",
    );
    const response = proxy(request);

    expect(response.status).toBe(307);
    expect(response.headers.get("location")).toBe(
      "http://localhost:3001/backoffice/login",
    );
  });

  it("allows unauthenticated requests on /backoffice/login", () => {
    const request = createBackofficeRequest(
      "http://localhost:3001/backoffice/login",
    );
    const response = proxy(request);

    expect(response.status).toBe(200);
    expect(response.headers.get("location")).toBeNull();
  });

  it("allows authenticated requests with backoffice session cookie on protected routes", () => {
    const request = createBackofficeRequest(
      "http://localhost:3001/backoffice/books",
    );
    request.cookies.set("backoffice-auth.session_token", "token-123");
    const response = proxy(request);

    expect(response.status).toBe(200);
    expect(response.headers.get("location")).toBeNull();
  });

  it("redirects authenticated requests on /backoffice/login to /backoffice", () => {
    const request = createBackofficeRequest(
      "http://localhost:3001/backoffice/login",
    );
    request.cookies.set(
      "__Secure-backoffice-auth.session_token",
      "secure-token",
    );
    const response = proxy(request);

    expect(response.status).toBe(307);
    expect(response.headers.get("location")).toBe(
      "http://localhost:3001/backoffice",
    );
  });
});
