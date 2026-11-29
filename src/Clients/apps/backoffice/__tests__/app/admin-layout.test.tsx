import type React from "react";

import { render, screen } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import AdminLayout from "@/app/(admin)/layout";

const mockGetSession = vi.hoisted(() => vi.fn());
const mockHeaders = vi.hoisted(() => vi.fn());
const mockRedirect = vi.hoisted(() =>
  vi.fn((url: string) => {
    throw new Error(`NEXT_REDIRECT:${url}`);
  }),
);

vi.mock("next/headers", () => ({
  headers: mockHeaders,
}));

vi.mock("next/navigation", () => ({
  redirect: mockRedirect,
}));

vi.mock("@/lib/auth", () => ({
  auth: {
    api: {
      getSession: mockGetSession,
    },
  },
}));

vi.mock("@/components/auth-guard", () => ({
  AuthGuard: ({ children }: { children: React.ReactNode }) => <>{children}</>,
}));

vi.mock("@/components/mobile-blocker", () => ({
  MobileBlocker: ({ children }: { children: React.ReactNode }) => (
    <>{children}</>
  ),
}));

vi.mock("@/components/dashboard-nav", () => ({
  DashboardNav: () => <nav>Nav</nav>,
}));

vi.mock("@/components/dashboard-header", () => ({
  DashboardHeader: () => <header>Header</header>,
}));

describe("AdminLayout", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    mockHeaders.mockResolvedValue(new Headers());
  });

  it("redirects to /login when server-side session is missing", async () => {
    mockGetSession.mockResolvedValueOnce(null);

    await expect(
      AdminLayout({ children: <div>Dashboard</div> }),
    ).rejects.toThrow("NEXT_REDIRECT:/login");

    expect(mockRedirect).toHaveBeenCalledWith("/login");
  });

  it("renders children when server-side session is valid", async () => {
    mockGetSession.mockResolvedValueOnce({
      session: { id: "sess-1" },
      user: { id: "admin-1", roles: ["admin"] },
    });

    const element = await AdminLayout({ children: <div>Dashboard</div> });
    render(element);

    expect(screen.getByText("Dashboard")).toBeInTheDocument();
    expect(mockRedirect).not.toHaveBeenCalled();
  });
});
