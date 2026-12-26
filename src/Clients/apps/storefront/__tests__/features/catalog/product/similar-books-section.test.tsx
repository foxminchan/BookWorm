import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";

import { SimilarBooksSection } from "@/features/catalog/product/similar-books-section";

const pushMock = vi.fn();
vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: pushMock }),
}));

const mockUseSimilarBooks = vi.fn();
vi.mock("@workspace/api-hooks/catalog/books/useSimilarBooks", () => ({
  default: (...args: unknown[]) => mockUseSimilarBooks(...args),
}));

describe("SimilarBooksSection", () => {
  it("renders nothing when query errors", () => {
    mockUseSimilarBooks.mockReturnValue({
      data: undefined,
      isLoading: false,
      isError: true,
    });

    const { container } = render(<SimilarBooksSection bookId="book-1" />);
    expect(container.firstChild).toBeNull();
  });

  it("renders nothing when there are no similar books", () => {
    mockUseSimilarBooks.mockReturnValue({
      data: [],
      isLoading: false,
      isError: false,
    });

    const { container } = render(<SimilarBooksSection bookId="book-1" />);
    expect(container.firstChild).toBeNull();
  });

  it("renders loading skeletons while loading", () => {
    mockUseSimilarBooks.mockReturnValue({
      data: undefined,
      isLoading: true,
      isError: false,
    });

    render(<SimilarBooksSection bookId="book-1" limit={4} />);
    expect(screen.getByLabelText("Loading similar books")).toBeInTheDocument();
  });

  it("renders similar book cards and navigates on click", async () => {
    const user = userEvent.setup();
    mockUseSimilarBooks.mockReturnValue({
      data: [
        {
          id: "book-2",
          name: "Clean Code",
          price: 39.99,
          authors: [{ id: "a1", name: "Robert C. Martin" }],
          averageRating: 4.8,
          totalReviews: 120,
          status: "InStock",
        },
      ],
      isLoading: false,
      isError: false,
    });

    render(<SimilarBooksSection bookId="book-1" />);
    expect(screen.getByText("You may also like")).toBeInTheDocument();
    expect(screen.getByText("Clean Code")).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: /Clean Code/i }));
    expect(pushMock).toHaveBeenCalledWith("/shop/book-2");
  });
});
