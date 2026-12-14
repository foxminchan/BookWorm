import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";

import {
  HeaderSearch,
  MobileSearch,
} from "@workspace/storefront-shell/components/header-search";

import { renderWithProviders, screen } from "@/__tests__/utils/test-utils";

const mockPush = vi.hoisted(() => vi.fn());
const mockUseBooks = vi.hoisted(() => vi.fn());

vi.mock("next/navigation", async () => {
  const actual =
    await vi.importActual<typeof import("next/navigation")>("next/navigation");
  return {
    ...actual,
    useRouter: () => ({
      push: mockPush,
      replace: vi.fn(),
      prefetch: vi.fn(),
      back: vi.fn(),
    }),
    useSearchParams: () => new URLSearchParams(),
    usePathname: () => "/",
  };
});

vi.mock("@workspace/api-hooks/catalog/books/useBooks", () => ({
  default: mockUseBooks,
}));

describe("HeaderSearch", () => {
  const user = userEvent.setup();

  beforeEach(() => {
    vi.clearAllMocks();
    mockUseBooks.mockReturnValue({
      data: { items: [], totalCount: 0 },
      isLoading: false,
    });
  });

  it("renders search trigger button with closed aria state", () => {
    renderWithProviders(<HeaderSearch />);

    const button = screen.getByRole("button", { name: /search books/i });
    expect(button).toHaveAttribute("aria-expanded", "false");
    expect(button).toHaveAttribute("aria-haspopup", "dialog");
  });

  it("opens command dialog when search button is clicked", async () => {
    renderWithProviders(<HeaderSearch />);

    await user.click(screen.getByRole("button", { name: /search books/i }));

    expect(
      await screen.findByPlaceholderText(
        "Search books by title, author, or keyword...",
      ),
    ).toBeInTheDocument();
  });

  it("opens command dialog with Cmd+K / Ctrl+K shortcut", async () => {
    renderWithProviders(<HeaderSearch />);

    await user.keyboard("{Control>}k{/Control}");

    expect(
      await screen.findByPlaceholderText(
        "Search books by title, author, or keyword...",
      ),
    ).toBeInTheDocument();
  });

  it("navigates to shop search when selecting search-all item", async () => {
    renderWithProviders(<HeaderSearch />);

    await user.click(screen.getByRole("button", { name: /search books/i }));
    const input = await screen.findByPlaceholderText(
      "Search books by title, author, or keyword...",
    );
    await user.type(input, "fantasy novels");
    await user.click(screen.getByText(/Search all books for/i));

    expect(mockPush).toHaveBeenCalledWith(
      `/shop?search=${encodeURIComponent("fantasy novels")}`,
    );
  });

  it("performs hard navigation when hardNavigate is true", async () => {
    const mockAssign = vi.fn();
    vi.stubGlobal("location", { ...globalThis.location, assign: mockAssign });
    renderWithProviders(<HeaderSearch hardNavigate />);

    await user.click(screen.getByRole("button", { name: /search books/i }));
    const input = await screen.findByPlaceholderText(
      "Search books by title, author, or keyword...",
    );
    await user.type(input, "clean architecture");
    await user.click(screen.getByText(/Search all books for/i));

    expect(mockAssign).toHaveBeenCalledWith(
      `/shop?search=${encodeURIComponent("clean architecture")}`,
    );
    expect(mockPush).not.toHaveBeenCalled();
    vi.unstubAllGlobals();
  });

  it("navigates to an explore link when selected", async () => {
    renderWithProviders(<HeaderSearch />);

    await user.click(screen.getByRole("button", { name: /search books/i }));
    await user.click(await screen.findByText("Shop"));

    expect(mockPush).toHaveBeenCalledWith("/shop");
  });
});

describe("MobileSearch", () => {
  const user = userEvent.setup();

  beforeEach(() => {
    vi.clearAllMocks();
  });

  it("renders mobile search form with search role", () => {
    renderWithProviders(<MobileSearch />);

    expect(
      screen.getByRole("search", { name: /search books/i }),
    ).toBeInTheDocument();
  });

  it("navigates to shop on submit with search term", async () => {
    renderWithProviders(<MobileSearch />);

    const input = screen.getByPlaceholderText("Search books...");
    await user.type(input, "mystery{enter}");

    expect(mockPush).toHaveBeenCalledWith(
      `/shop?search=${encodeURIComponent("mystery")}`,
    );
  });

  it("does not navigate on empty submit", async () => {
    renderWithProviders(<MobileSearch />);

    const input = screen.getByPlaceholderText("Search books...");
    await user.click(input);
    await user.keyboard("{enter}");

    expect(mockPush).not.toHaveBeenCalled();
  });

  it("resets form after successful search", async () => {
    renderWithProviders(<MobileSearch />);

    const input = screen.getByPlaceholderText("Search books...");
    await user.type(input, "novels{enter}");

    expect(input).toHaveValue("");
  });
});
