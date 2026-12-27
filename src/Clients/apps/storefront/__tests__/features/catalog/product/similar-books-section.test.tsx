import * as nextNavigation from "next/navigation";

import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import booksApiClient from "@workspace/api-client/catalog/books";
import type { Book } from "@workspace/types/catalog/books";

import {
  renderWithProviders,
  screen,
  waitForElementToBeRemoved,
} from "@/__tests__/utils/test-utils";
import { SimilarBooksSection } from "@/features/catalog/product/similar-books-section";

const pushMock = vi.fn();

describe("SimilarBooksSection", () => {
  beforeEach(() => {
    pushMock.mockReset();
    vi.spyOn(nextNavigation, "useRouter").mockReturnValue({
      push: pushMock,
    } as unknown as ReturnType<typeof nextNavigation.useRouter>);
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("renders nothing when query errors", async () => {
    vi.spyOn(booksApiClient, "similar").mockRejectedValueOnce(
      new Error("Server error"),
    );

    const { container } = renderWithProviders(
      <SimilarBooksSection bookId="book-error" />,
    );

    await waitForElementToBeRemoved(() =>
      screen.getByLabelText("Loading similar books"),
    );
    expect(container.firstChild).toBeNull();
  });

  it("renders nothing when there are no similar books", async () => {
    vi.spyOn(booksApiClient, "similar").mockResolvedValueOnce([]);

    const { container } = renderWithProviders(
      <SimilarBooksSection bookId="book-empty" />,
    );

    await waitForElementToBeRemoved(() =>
      screen.getByLabelText("Loading similar books"),
    );
    expect(container.firstChild).toBeNull();
  });

  it("renders loading skeletons while loading", () => {
    vi.spyOn(booksApiClient, "similar").mockImplementationOnce(
      () => new Promise(() => {}),
    );

    renderWithProviders(
      <SimilarBooksSection bookId="book-loading" limit={4} />,
    );
    expect(screen.getByLabelText("Loading similar books")).toBeInTheDocument();
  });

  it("renders similar book cards and navigates on click", async () => {
    const user = userEvent.setup();
    vi.spyOn(booksApiClient, "similar").mockResolvedValueOnce([
      {
        id: "book-2",
        name: "Clean Code",
        price: 39.99,
        authors: [{ id: "a1", name: "Robert C. Martin" }],
        averageRating: 4.8,
        totalReviews: 120,
        status: "InStock",
      } as Book,
    ]);

    renderWithProviders(<SimilarBooksSection bookId="book-success" />);

    expect(await screen.findByText("Clean Code")).toBeInTheDocument();
    expect(screen.getByText("You may also like")).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: /Clean Code/i }));
    expect(pushMock).toHaveBeenCalledWith("/shop/book-2");
  });
});
