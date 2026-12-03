import { NextRequest } from "next/server";

import { describe, expect, it } from "vitest";

import { proxy } from "@/proxy";

describe("backoffice auth proxy", () => {
  it("redirects unauthenticated requests to /backoffice/login", () => {
    const request = new NextRequest(
      "https://admin.example.com/backoffice/books",
    );
    const response = proxy(request);

    expect(response.status).toBe(307);
    expect(response.headers.get("location")).toBe(
      "https://admin.example.com/backoffice/login",
    );
  });

  it("allows authenticated requests with standard backoffice session cookie", () => {
    const request = new NextRequest("http://localhost:3001/backoffice/books");
    request.cookies.set("backoffice-auth.session_token", "token-123");
    const response = proxy(request);

    expect(response.status).toBe(200);
    expect(response.headers.get("location")).toBeNull();
  });

  it("allows authenticated requests with __Secure- prefixed backoffice session cookie", () => {
    const request = new NextRequest("https://admin.example.com/backoffice");
    request.cookies.set(
      "__Secure-backoffice-auth.session_token",
      "secure-token",
    );
    const response = proxy(request);

    expect(response.status).toBe(200);
    expect(response.headers.get("location")).toBeNull();
  });

  it("redirects authenticated requests on /login to /backoffice", () => {
    const request = new NextRequest(
      "https://admin.example.com/backoffice/login",
    );
    request.cookies.set(
      "__Secure-backoffice-auth.session_token",
      "secure-token",
    );
    const response = proxy(request);

    expect(response.status).toBe(307);
    expect(response.headers.get("location")).toBe(
      "https://admin.example.com/backoffice",
    );
  });

  it("rejects spoofed x-forwarded-host when NEXT_PUBLIC_APP_URL is configured", () => {
    const previousAppUrl = process.env.NEXT_PUBLIC_APP_URL;
    process.env.NEXT_PUBLIC_APP_URL = "https://admin.example.com";

    try {
      const request = new NextRequest(
        "http://backoffice:3001/backoffice/orders",
        {
          headers: {
            "x-forwarded-proto": "https",
            "x-forwarded-host": "evil.example.com",
          },
        },
      );
      const response = proxy(request);

      expect(response.status).toBe(307);
      expect(response.headers.get("location")).toBe(
        "https://admin.example.com/backoffice/login",
      );
    } finally {
      if (previousAppUrl === undefined) {
        delete process.env.NEXT_PUBLIC_APP_URL;
      } else {
        process.env.NEXT_PUBLIC_APP_URL = previousAppUrl;
      }
    }
  });
});
