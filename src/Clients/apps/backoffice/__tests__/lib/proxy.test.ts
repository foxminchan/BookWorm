import { NextRequest } from "next/server";

import { beforeEach, describe, expect, it, vi } from "vitest";

import { proxy } from "@/proxy";

const mockGetSession = vi.hoisted(() => vi.fn());
vi.mock("@/lib/auth", () => ({
  auth: {
    api: {
      getSession: mockGetSession,
    },
  },
}));

const createBackofficeRequest = (url: string) =>
  new NextRequest(url, {
    nextConfig: { basePath: "/backoffice" },
  });

describe("backoffice auth proxy", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("redirects unauthenticated requests on protected routes to /backoffice/login", async () => {
    mockGetSession.mockResolvedValueOnce(null);
    const request = createBackofficeRequest(
      "http://localhost:3001/backoffice/books",
    );
    const response = await proxy(request);

    expect(mockGetSession).toHaveBeenCalledWith({ headers: request.headers });
    expect(response.status).toBe(307);
    expect(response.headers.get("location")).toBe(
      "http://localhost:3001/backoffice/login",
    );
  });

  it("rejects forged or expired session cookies when server-side getSession returns null", async () => {
    mockGetSession.mockResolvedValueOnce(null);
    const request = createBackofficeRequest(
      "http://localhost:3001/backoffice/books",
    );
    request.cookies.set("backoffice-auth.session_token", "forged-token");
    const response = await proxy(request);

    expect(response.status).toBe(307);
    expect(response.headers.get("location")).toBe(
      "http://localhost:3001/backoffice/login",
    );
  });

  it("fails closed and redirects to /backoffice/login when getSession throws", async () => {
    mockGetSession.mockRejectedValueOnce(new Error("Session backend error"));
    const request = createBackofficeRequest(
      "http://localhost:3001/backoffice/books",
    );
    const response = await proxy(request);

    expect(response.status).toBe(307);
    expect(response.headers.get("location")).toBe(
      "http://localhost:3001/backoffice/login",
    );
  });

  it("allows unauthenticated requests on /backoffice/login", async () => {
    mockGetSession.mockResolvedValueOnce(null);
    const request = createBackofficeRequest(
      "http://localhost:3001/backoffice/login",
    );
    const response = await proxy(request);

    expect(response.status).toBe(200);
    expect(response.headers.get("location")).toBeNull();
  });

  it("allows requests with a valid server-side session on protected routes", async () => {
    mockGetSession.mockResolvedValueOnce({
      session: { id: "sess-1" },
      user: { id: "admin-1", roles: ["admin"] },
    });
    const request = createBackofficeRequest(
      "http://localhost:3001/backoffice/books",
    );
    const response = await proxy(request);

    expect(response.status).toBe(200);
    expect(response.headers.get("location")).toBeNull();
  });

  it("redirects requests with a valid server-side session on /backoffice/login to /backoffice", async () => {
    mockGetSession.mockResolvedValueOnce({
      session: { id: "sess-1" },
      user: { id: "admin-1", roles: ["admin"] },
    });
    const request = createBackofficeRequest(
      "http://localhost:3001/backoffice/login",
    );
    const response = await proxy(request);

    expect(response.status).toBe(307);
    expect(response.headers.get("location")).toBe(
      "http://localhost:3001/backoffice",
    );
  });
});
