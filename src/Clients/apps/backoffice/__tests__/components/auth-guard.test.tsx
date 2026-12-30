import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { AuthGuard } from "@/components/auth-guard";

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
        callbackURL: "/backoffice",
      });
    });
  });

  it("should render children when authenticated", () => {
    mockUseUserContext.mockReturnValue({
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
