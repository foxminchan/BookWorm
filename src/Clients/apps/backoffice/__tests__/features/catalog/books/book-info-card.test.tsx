import { Form, setInput, useForm } from "@formisch/react";
import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";

import { createBookSchema } from "@workspace/validations/catalog/books";

import { BookInfoCard } from "@/features/catalog/books/book-info-card";

function BookInfoCardWrapper({
  omitInitialInput = false,
  invalidSalePrice = false,
}: {
  omitInitialInput?: boolean;
  invalidSalePrice?: boolean;
} = {}) {
  const form = useForm({
    schema: createBookSchema,
    initialInput: omitInitialInput
      ? {}
      : {
          name: "",
          description: "",
          price: undefined,
          priceSale: null,
          categoryId: "",
          publisherId: "",
          authorIds: [],
        },
  });

  return (
    <Form of={form} onSubmit={vi.fn()}>
      <BookInfoCard form={form} />
      {invalidSalePrice && (
        <button
          type="button"
          onClick={() =>
            setInput(form, {
              path: ["priceSale"],
              input: "invalid" as unknown as number,
            })
          }
        >
          Invalidate Sale Price
        </button>
      )}
    </Form>
  );
}

describe("BookInfoCard", () => {
  it("renders the card title and description", () => {
    render(<BookInfoCardWrapper />);

    expect(screen.getByText("Book Information")).toBeInTheDocument();
    expect(
      screen.getByText("Enter the basic details about the book"),
    ).toBeInTheDocument();
  });

  it("renders the book name input field", () => {
    render(<BookInfoCardWrapper />);

    const nameInput = screen.getByPlaceholderText("Enter book name");
    expect(nameInput).toBeInTheDocument();
    expect(nameInput.tagName).toBe("INPUT");
  });

  it("renders the description textarea", () => {
    render(<BookInfoCardWrapper />);

    const descriptionField = screen.getByPlaceholderText(
      "Enter book description",
    );
    expect(descriptionField).toBeInTheDocument();
    expect(descriptionField.tagName).toBe("TEXTAREA");
  });

  it("renders price and sale price inputs with number type", () => {
    render(<BookInfoCardWrapper />);

    const priceInputs = screen.getAllByPlaceholderText("0.00");
    expect(priceInputs).toHaveLength(2);

    for (const input of priceInputs) {
      expect(input).toHaveAttribute("type", "number");
      expect(input).toHaveAttribute("step", "0.01");
      expect(input).toHaveAttribute("min", "0");
    }
  });

  it("renders the sale price label as optional", () => {
    render(<BookInfoCardWrapper />);

    expect(screen.getByText("Sale Price (Optional)")).toBeInTheDocument();
  });

  it("handles book name input changes", async () => {
    const user = userEvent.setup();
    render(<BookInfoCardWrapper />);

    const nameInput = screen.getByPlaceholderText("Enter book name");
    await user.type(nameInput, "Test Book");

    expect(nameInput).toHaveValue("Test Book");
  });

  it("handles description input changes", async () => {
    const user = userEvent.setup();
    render(<BookInfoCardWrapper />);

    const descriptionField = screen.getByPlaceholderText(
      "Enter book description",
    );
    await user.type(descriptionField, "A test description");

    expect(descriptionField).toHaveValue("A test description");
  });

  it("handles price input with decimal values", async () => {
    const user = userEvent.setup();
    render(<BookInfoCardWrapper />);

    const priceInputs = screen.getAllByPlaceholderText("0.00");
    const priceInput = priceInputs[0] as HTMLInputElement;

    await user.type(priceInput, "29.99");

    expect(priceInput).toHaveValue(29.99);

    await user.clear(priceInput);

    expect(priceInput).toHaveValue(null);
  });

  it("handles sale price input clearing to null", async () => {
    const user = userEvent.setup();
    render(<BookInfoCardWrapper />);

    const priceInputs = screen.getAllByPlaceholderText("0.00");
    const salePriceInput = priceInputs[1] as HTMLInputElement;

    await user.type(salePriceInput, "19.99");
    await user.clear(salePriceInput);

    expect(salePriceInput).toHaveValue(null);
  });

  it("renders form labels for all fields", () => {
    render(<BookInfoCardWrapper />);

    expect(screen.getByText("Book Name")).toBeInTheDocument();
    expect(screen.getByText("Description")).toBeInTheDocument();
    expect(screen.getByText("Price")).toBeInTheDocument();
    expect(screen.getByText("Sale Price (Optional)")).toBeInTheDocument();
  });

  it("renders field validation errors when submitted with invalid values", async () => {
    const user = userEvent.setup();
    const { container } = render(<BookInfoCardWrapper />);

    const priceInputs = screen.getAllByPlaceholderText("0.00");
    await user.type(priceInputs[1] as HTMLInputElement, "-5");

    fireEvent.submit(container.querySelector("form")!);

    expect(await screen.findAllByRole("alert")).not.toHaveLength(0);
  });

  it("renders with omitted initial input and shows sale price validation error", async () => {
    const user = userEvent.setup();
    const { container } = render(
      <BookInfoCardWrapper omitInitialInput={true} invalidSalePrice={true} />,
    );

    expect(screen.getByPlaceholderText("Enter book name")).toHaveValue("");
    expect(screen.getByPlaceholderText("Enter book description")).toHaveValue(
      "",
    );

    await user.click(
      screen.getByRole("button", { name: "Invalidate Sale Price" }),
    );
    fireEvent.submit(container.querySelector("form")!);

    expect(await screen.findAllByRole("alert")).not.toHaveLength(0);
  });
});
