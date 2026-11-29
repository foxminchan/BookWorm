import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { AuthGuard, hasBackofficeRole } from "@/components/auth-guard";

// Mock useUserContext hook
const mockUseUserContext = vi.hoisted(() => vi.fn());
vi.mock("@/hooks/useUserContext", () => ({
  useUserContext: () => mockUseUserContext(),
}));

// Mock signIn from auth-client
vi.mock("@/lib/auth-client", () => ({
  signIn: {
    social: vi.fn(),
  },
  signOut: vi.fn().mockResolvedValue(undefined),
  useSession: vi.fn().mockReturnValue({ data: null }),
  authClient: {
    getAccessToken: vi.fn().mockResolvedValue({ data: null }),
    signOut: vi.fn().mockResolvedValue(undefined),
  },
}));

describe("AuthGuard", () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("should show loading state when authentication is loading", () => {
    mockUseUserContext.mockReturnValue({
      isAuthenticated: false,
      isLoading: true,
    });

    render(
      <AuthGuard>
        <div>Protected Content</div>
      </AuthGuard>,
    );

    expect(screen.getByText("Loading Dashboard")).toBeInTheDocument();
    expect(
      screen.getByText("Please wait while we verify your credentials..."),
    ).toBeInTheDocument();
    expect(screen.getByRole("status")).toBeInTheDocument();
    expect(screen.queryByText("Protected Content")).not.toBeInTheDocument();
  });

  it("should trigger social sign-in when not authenticated and not loading", async () => {
    mockUseUserContext.mockReturnValue({
      isAuthenticated: false,
      isLoading: false,
    });

    const { signIn } = await import("@/lib/auth-client");

    render(
      <AuthGuard>
        <div>Protected Content</div>
      </AuthGuard>,
    );

    await waitFor(() => {
      expect(signIn.social).toHaveBeenCalledWith({
        provider: "microsoft-entra-id",
        callbackURL: "/",
      });
    });
  });

  it("should render children when authenticated with an admin role", () => {
    mockUseUserContext.mockReturnValue({
      user: { id: "admin-1", roles: ["admin"] },
      isAuthenticated: true,
      isLoading: false,
    });

    render(
      <AuthGuard>
        <div>Protected Content</div>
      </AuthGuard>,
    );

    expect(screen.getByText("Protected Content")).toBeInTheDocument();
    expect(screen.queryByText("Loading Dashboard")).not.toBeInTheDocument();
  });

  it("should render children when authenticated with a business role", () => {
    mockUseUserContext.mockReturnValue({
      user: { id: "biz-1", roles: ["business_user"] },
      isAuthenticated: true,
      isLoading: false,
    });

    render(
      <AuthGuard>
        <div>Protected Content</div>
      </AuthGuard>,
    );

    expect(screen.getByText("Protected Content")).toBeInTheDocument();
  });

  it("should deny access when authenticated without an admin or business role", async () => {
    mockUseUserContext.mockReturnValue({
      user: { id: "cust-1", roles: ["customer"] },
      isAuthenticated: true,
      isLoading: false,
    });

    const { signIn } = await import("@/lib/auth-client");

    render(
      <AuthGuard>
        <div>Protected Content</div>
      </AuthGuard>,
    );

    expect(screen.getByRole("alert")).toHaveTextContent(
      "Access denied. An administrator or business role is required.",
    );
    expect(screen.queryByText("Protected Content")).not.toBeInTheDocument();
    expect(signIn.social).not.toHaveBeenCalled();
  });

  it("should have proper accessibility attributes in loading state", () => {
    mockUseUserContext.mockReturnValue({
      isAuthenticated: false,
      isLoading: true,
    });

    render(
      <AuthGuard>
        <div>Protected Content</div>
      </AuthGuard>,
    );

    const statusCard = screen.getByRole("status");
    expect(statusCard).toHaveAttribute("aria-live", "polite");
    expect(statusCard).toHaveAttribute("aria-busy", "true");
    expect(screen.getByText("Loading Dashboard")).toBeInTheDocument();
  });

  it("should not call signIn when already loading", async () => {
    mockUseUserContext.mockReturnValue({
      isAuthenticated: false,
      isLoading: true,
    });

    const { signIn } = await import("@/lib/auth-client");

    render(
      <AuthGuard>
        <div>Protected Content</div>
      </AuthGuard>,
    );

    expect(signIn.social).not.toHaveBeenCalled();
  });

  it("should not call signIn when already authenticated", async () => {
    mockUseUserContext.mockReturnValue({
      user: { id: "admin-1", roles: ["admin"] },
      isAuthenticated: true,
      isLoading: false,
    });

    const { signIn } = await import("@/lib/auth-client");

    render(
      <AuthGuard>
        <div>Protected Content</div>
      </AuthGuard>,
    );

    expect(signIn.social).not.toHaveBeenCalled();
  });

  it("should show error alert and retry button when signIn.social fails", async () => {
    mockUseUserContext.mockReturnValue({
      isAuthenticated: false,
      isLoading: false,
    });

    const { signIn } = await import("@/lib/auth-client");
    vi.mocked(signIn.social).mockResolvedValueOnce({
      error: { message: "OAuth failed" },
    } as never);

    render(
      <AuthGuard>
        <div>Protected Content</div>
      </AuthGuard>,
    );

    const alert = await screen.findByRole("alert");
    expect(alert).toHaveTextContent(
      "Unable to start Microsoft Entra ID sign-in. Please try again.",
    );

    const retryButton = screen.getByRole("button", {
      name: /sign in with microsoft/i,
    });
    fireEvent.click(retryButton);

    await waitFor(() => {
      expect(signIn.social).toHaveBeenCalledTimes(2);
    });
  });

  it("should show session error state without calling signIn.social", async () => {
    mockUseUserContext.mockReturnValue({
      isAuthenticated: false,
      isLoading: false,
      error: new Error("Session check failed"),
    });

    const { signIn } = await import("@/lib/auth-client");

    render(
      <AuthGuard>
        <div>Protected Content</div>
      </AuthGuard>,
    );

    expect(screen.getByRole("alert")).toHaveTextContent(
      "Unable to verify your session. Please sign in again.",
    );
    expect(signIn.social).not.toHaveBeenCalled();
  });
});

describe("hasBackofficeRole", () => {
  it("accepts admin, business, and business_user roles case-insensitively", () => {
    expect(hasBackofficeRole({ roles: ["Admin"] })).toBe(true);
    expect(hasBackofficeRole({ roles: ["business"] })).toBe(true);
    expect(hasBackofficeRole({ role: "business_user" })).toBe(true);
  });

  it("rejects missing, empty, or customer-only roles", () => {
    expect(hasBackofficeRole(null)).toBe(false);
    expect(hasBackofficeRole({})).toBe(false);
    expect(hasBackofficeRole({ roles: [] })).toBe(false);
    expect(hasBackofficeRole({ roles: ["customer"] })).toBe(false);
    expect(hasBackofficeRole({ role: "customer" })).toBe(false);
  });
});
