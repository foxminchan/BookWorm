import React from "react";

import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import imageCompression from "browser-image-compression";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { toast } from "@workspace/ui/components/sonner";

import { ImageCard } from "@/features/catalog/books/image-card";

const mockImageCompression = vi.mocked(imageCompression);

// Mock next/image to avoid URL validation issues in test environment
vi.mock("next/image", () => ({
  __esModule: true,
  default: (props: Record<string, unknown>) => {
    const { src, alt, ...rest } = props;
    const resolvedSrc = typeof src === "string" ? src : "";
    return React.createElement("img", {
      src: resolvedSrc,
      alt: (alt as string) ?? "",
      ...rest,
    });
  },
}));

describe("ImageCard", () => {
  const defaultProps = {
    imagePreview: null,
    onImageSelect: vi.fn(),
    onImageRemove: vi.fn(),
    onImageError: vi.fn(),
  };

  beforeEach(() => {
    vi.clearAllMocks();
    mockImageCompression.mockImplementation(async (file: File) => file);
  });

  it("renders the card title and description", () => {
    render(<ImageCard {...defaultProps} />);

    expect(screen.getByText("Image")).toBeInTheDocument();
    expect(
      screen.getByText("Upload a book cover image (optional)"),
    ).toBeInTheDocument();
  });

  it("renders dropzone file input when no image preview", () => {
    render(<ImageCard {...defaultProps} imagePreview={null} />);

    const fileInput = screen.getByLabelText(/Upload book cover/i);
    expect(fileInput).toBeInTheDocument();
    expect(fileInput).toHaveAttribute("type", "file");
    expect(
      screen.getByText(/Drag & drop a cover image, or click to select/i),
    ).toBeInTheDocument();
  });

  it("renders image preview when imagePreview is set", () => {
    render(
      <ImageCard
        {...defaultProps}
        imagePreview="https://example.com/book.jpg"
      />,
    );

    const image = screen.getByRole("img");
    expect(image).toBeInTheDocument();
    expect(image.getAttribute("src")).toContain("example.com");
    expect(image).toHaveAttribute("alt", "Book cover preview");
  });

  it("renders image with book name in alt text when provided", () => {
    render(
      <ImageCard
        {...defaultProps}
        imagePreview="https://example.com/book.jpg"
        bookName="The Great Gatsby"
      />,
    );

    const image = screen.getByRole("img");
    expect(image).toHaveAttribute("alt", "Cover image for The Great Gatsby");
  });

  it("renders change image button and input when preview exists", () => {
    render(
      <ImageCard
        {...defaultProps}
        imagePreview="https://example.com/book.jpg"
      />,
    );

    expect(
      screen.getByRole("button", { name: /Change Image/i }),
    ).toBeInTheDocument();
    expect(screen.getByLabelText(/Change book cover/i)).toBeInTheDocument();
  });

  it("renders remove button when bookId is provided with preview", () => {
    render(
      <ImageCard
        {...defaultProps}
        bookId="book-123"
        imagePreview="https://example.com/book.jpg"
      />,
    );

    const removeButton = screen.getByRole("button", {
      name: /Remove current book cover/i,
    });
    expect(removeButton).toBeInTheDocument();
  });

  it("does not render remove button when no bookId", () => {
    render(
      <ImageCard
        {...defaultProps}
        imagePreview="https://example.com/book.jpg"
      />,
    );

    expect(
      screen.queryByRole("button", { name: /Remove/i }),
    ).not.toBeInTheDocument();
  });

  it("calls onImageRemove when remove button is clicked", async () => {
    const onImageRemove = vi.fn();
    const user = userEvent.setup();

    render(
      <ImageCard
        {...defaultProps}
        bookId="book-123"
        imagePreview="https://example.com/book.jpg"
        onImageRemove={onImageRemove}
      />,
    );

    await user.click(
      screen.getByRole("button", { name: /Remove current book cover/i }),
    );
    expect(onImageRemove).toHaveBeenCalledOnce();
  });

  it("compresses and calls onImageSelect when file is uploaded", async () => {
    const onImageSelect = vi.fn();
    const user = userEvent.setup();

    render(<ImageCard {...defaultProps} onImageSelect={onImageSelect} />);

    const fileInput = screen.getByLabelText(/Upload book cover/i);
    const file = new File(["test"], "test.png", { type: "image/png" });
    await user.upload(fileInput, file);

    await waitFor(() => {
      expect(mockImageCompression).toHaveBeenCalledWith(
        file,
        expect.objectContaining({ maxSizeMB: 1, maxWidthOrHeight: 1600 }),
      );
      expect(onImageSelect).toHaveBeenCalledWith(file);
    });
  });

  it("calls onImageError when image fails to load", () => {
    const onImageError = vi.fn();

    render(
      <ImageCard
        {...defaultProps}
        imagePreview="https://example.com/broken.jpg"
        onImageError={onImageError}
      />,
    );

    const image = screen.getByRole("img");
    image.dispatchEvent(new Event("error"));

    expect(onImageError).toHaveBeenCalled();
  });

  it("normalizes Blob result from imageCompression into a File", async () => {
    const onImageSelect = vi.fn();
    const user = userEvent.setup();
    mockImageCompression.mockResolvedValueOnce(
      new Blob(["compressed"], { type: "image/webp" }) as unknown as File,
    );

    render(<ImageCard {...defaultProps} onImageSelect={onImageSelect} />);

    const fileInput = screen.getByLabelText(/Upload book cover/i);
    const file = new File(["test"], "cover.png", { type: "image/png" });
    await user.upload(fileInput, file);

    await waitFor(() => {
      expect(onImageSelect).toHaveBeenCalledOnce();
    });
    const selected = onImageSelect.mock.calls[0]?.[0] as File;
    expect(selected).toBeInstanceOf(File);
    expect(selected.name).toBe("cover.png");
  });

  it("falls back to original file when imageCompression throws", async () => {
    const onImageSelect = vi.fn();
    const warnSpy = vi.spyOn(console, "warn").mockImplementation(() => {});
    const user = userEvent.setup();
    mockImageCompression.mockRejectedValueOnce(new Error("Compression failed"));

    render(<ImageCard {...defaultProps} onImageSelect={onImageSelect} />);

    const fileInput = screen.getByLabelText(/Upload book cover/i);
    const file = new File(["test"], "fallback.png", { type: "image/png" });
    await user.upload(fileInput, file);

    await waitFor(() => {
      expect(onImageSelect).toHaveBeenCalledWith(file);
    });
    expect(warnSpy).toHaveBeenCalled();
    warnSpy.mockRestore();
  });

  it("shows error toast when dropped file is too large or invalid type", async () => {
    const errorSpy = vi.spyOn(toast, "error").mockImplementation(() => "");

    render(<ImageCard {...defaultProps} />);

    const fileInput = screen.getByLabelText(/Upload book cover/i);

    const largeFile = new File(["x"], "huge.png", { type: "image/png" });
    Object.defineProperty(largeFile, "size", { value: 6 * 1024 * 1024 });
    fireEvent.change(fileInput, { target: { files: [largeFile] } });

    await waitFor(() => {
      expect(errorSpy).toHaveBeenCalledWith(
        "Image size must be 5 MB or smaller",
      );
    });

    const invalidFile = new File(["x"], "doc.txt", { type: "text/plain" });
    fireEvent.change(fileInput, { target: { files: [invalidFile] } });

    await waitFor(() => {
      expect(errorSpy).toHaveBeenCalledWith("Please select a valid image file");
    });

    const firstFile = new File(["x"], "a.png", { type: "image/png" });
    const secondFile = new File(["y"], "b.png", { type: "image/png" });
    fireEvent.change(fileInput, {
      target: { files: [firstFile, secondFile] },
    });

    await waitFor(() => {
      expect(errorSpy).toHaveBeenCalledWith("Too many files");
    });

    errorSpy.mockRestore();
  });

  it("defaults normalized file type to image/jpeg when original file type is empty", async () => {
    const onImageSelect = vi.fn();
    const user = userEvent.setup();
    mockImageCompression.mockImplementationOnce(async (f: File) => {
      Object.defineProperty(f, "type", { value: "" });
      return new Blob(["compressed"]) as unknown as File;
    });

    render(<ImageCard {...defaultProps} onImageSelect={onImageSelect} />);

    const fileInput = screen.getByLabelText(/Upload book cover/i);
    const file = new File(["test"], "cover.png", { type: "image/png" });
    await user.upload(fileInput, file);

    await waitFor(() => {
      expect(onImageSelect).toHaveBeenCalledOnce();
    });
    const selected = onImageSelect.mock.calls[0]?.[0] as File;
    expect(selected.type).toBe("image/jpeg");
  });

  it("shows optimizing state while compressing without and with preview", async () => {
    const user = userEvent.setup();
    let resolveFirst: (file: File) => void = () => {};
    mockImageCompression.mockImplementationOnce(
      () =>
        new Promise<File>((resolve) => {
          resolveFirst = resolve;
        }),
    );

    const { rerender } = render(<ImageCard {...defaultProps} />);

    const uploadInput = screen.getByLabelText(/Upload book cover/i);
    const file1 = new File(["test"], "cover1.png", { type: "image/png" });
    await user.upload(uploadInput, file1);

    expect(await screen.findByText("Optimizing image...")).toBeInTheDocument();
    resolveFirst(file1);
    await waitFor(() => {
      expect(defaultProps.onImageSelect).toHaveBeenCalledWith(file1);
    });

    let resolveSecond: (file: File) => void = () => {};
    mockImageCompression.mockImplementationOnce(
      () =>
        new Promise<File>((resolve) => {
          resolveSecond = resolve;
        }),
    );

    rerender(
      <ImageCard
        {...defaultProps}
        bookId="book-123"
        imagePreview="https://example.com/book.jpg"
      />,
    );

    const changeInput = screen.getByLabelText(/Change book cover/i);
    const file2 = new File(["test"], "cover2.png", { type: "image/png" });
    await user.upload(changeInput, file2);

    expect(await screen.findByText("Optimizing...")).toBeInTheDocument();
    expect(
      screen.getByRole("button", { name: /Remove current book cover/i }),
    ).toBeDisabled();

    resolveSecond(file2);
    await waitFor(() => {
      expect(defaultProps.onImageSelect).toHaveBeenCalledWith(file2);
    });
  });

  it("shows active drop message when dragging a file over the dropzone", async () => {
    render(<ImageCard {...defaultProps} />);

    const dropzone = screen
      .getByLabelText(/Upload book cover/i)
      .closest("div") as HTMLElement;

    fireEvent.dragEnter(dropzone, {
      dataTransfer: {
        items: [{ kind: "file", type: "image/png" }],
        types: ["Files"],
      },
    });

    expect(
      await screen.findByText("Drop the cover image here"),
    ).toBeInTheDocument();
  });
});
