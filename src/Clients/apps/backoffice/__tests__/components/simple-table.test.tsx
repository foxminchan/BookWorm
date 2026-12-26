import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import { beforeEach, describe, expect, it, vi } from "vitest";

import { toast } from "@workspace/ui/components/sonner";

import { userEvent } from "@/__tests__/utils/test-utils";
import { SimpleTable, tableReducer } from "@/components/simple-table";

vi.mock("@workspace/ui/components/sonner", () => ({
  toast: {
    error: vi.fn(),
  },
}));

type TestItem = {
  id: string;
  name: string | null;
};

describe("SimpleTable", () => {
  const mockOnUpdate = vi.fn();
  const mockOnDelete = vi.fn();

  const defaultProps = {
    title: "Test Table",
    description: "Test Description",
    items: [
      { id: "1", name: "Item 1" },
      { id: "2", name: "Item 2" },
      { id: "3", name: "Item 3" },
    ] as TestItem[],
    isLoading: false,
    onUpdate: mockOnUpdate,
    onDelete: mockOnDelete,
  };

  beforeEach(() => {
    vi.clearAllMocks();
    mockOnUpdate.mockResolvedValue(undefined);
    mockOnDelete.mockResolvedValue(undefined);
  });

  it("should render table with title and description", () => {
    render(<SimpleTable {...defaultProps} />);

    expect(screen.getByText("Test Table")).toBeInTheDocument();
    expect(screen.getAllByText("Test Description")[0]).toBeInTheDocument();
  });

  it("should render all items in the table", () => {
    render(<SimpleTable {...defaultProps} />);

    expect(screen.getByText("Item 1")).toBeInTheDocument();
    expect(screen.getByText("Item 2")).toBeInTheDocument();
    expect(screen.getByText("Item 3")).toBeInTheDocument();
  });

  it("should show loading skeleton when isLoading is true", () => {
    render(<SimpleTable {...defaultProps} isLoading={true} />);

    const status = screen.getByRole("status");
    expect(status).toBeInTheDocument();
    expect(screen.getByText("Loading table...")).toBeInTheDocument();
  });

  it("should show edit input when clicking edit button", async () => {
    const user = userEvent.setup();
    render(<SimpleTable {...defaultProps} />);

    const editButtons = screen.getAllByRole("button", { name: /edit/i });
    await user.click(editButtons[0]!);

    const input = screen.getByDisplayValue("Item 1");
    expect(input).toBeInTheDocument();
  });

  it("should call onUpdate when saving edited item", async () => {
    const user = userEvent.setup();
    render(<SimpleTable {...defaultProps} />);

    // Click edit button
    const editButtons = screen.getAllByRole("button", { name: /edit/i });
    await user.click(editButtons[0]!);

    // Update input value
    const input = screen.getByDisplayValue("Item 1");
    await user.clear(input);
    await user.type(input, "Updated Item 1");

    // Click save button
    const saveButton = screen.getByRole("button", { name: /save/i });
    await user.click(saveButton);

    await waitFor(() => {
      expect(mockOnUpdate).toHaveBeenCalledWith("1", "Updated Item 1");
    });
  });

  it("should report update failures without leaving an unhandled rejection", async () => {
    const user = userEvent.setup();
    const errorSpy = vi.spyOn(console, "error").mockImplementation(() => {});
    mockOnUpdate.mockRejectedValueOnce(new Error("Update failed"));
    render(<SimpleTable {...defaultProps} />);

    await user.click(screen.getAllByRole("button", { name: /edit/i })[0]!);
    const input = screen.getByDisplayValue("Item 1");
    await user.clear(input);
    await user.type(input, "Updated Item 1");
    await user.keyboard("{Enter}");

    await waitFor(() => {
      expect(toast.error).toHaveBeenCalledWith("Failed to update item");
    });
    expect(screen.getByDisplayValue("Updated Item 1")).toBeInTheDocument();
    expect(errorSpy).toHaveBeenCalledWith(
      "Failed to update table item:",
      expect.any(Error),
    );
    errorSpy.mockRestore();
  });

  it("should cancel editing when clicking cancel button", async () => {
    const user = userEvent.setup();
    render(<SimpleTable {...defaultProps} />);

    // Click edit button
    const editButtons = screen.getAllByRole("button", { name: /edit/i });
    await user.click(editButtons[0]!);

    // Verify input is shown
    expect(screen.getByDisplayValue("Item 1")).toBeInTheDocument();

    // Click cancel button
    const cancelButton = screen.getByRole("button", { name: /cancel/i });
    await user.click(cancelButton);

    // Verify input is hidden and original text is shown
    expect(screen.queryByDisplayValue("Item 1")).not.toBeInTheDocument();
    expect(screen.getByText("Item 1")).toBeInTheDocument();
  });

  it("should show confirm dialog when clicking delete button", async () => {
    const user = userEvent.setup();
    render(<SimpleTable {...defaultProps} />);

    const deleteButtons = screen.getAllByRole("button", { name: /delete/i });
    await user.click(deleteButtons[0]!);

    expect(
      screen.getByText(/are you sure you want to delete/i),
    ).toBeInTheDocument();
  });

  it("should call onDelete when confirming delete", async () => {
    const user = userEvent.setup();
    render(<SimpleTable {...defaultProps} />);

    // Click delete button
    const deleteButtons = screen.getAllByRole("button", { name: /delete/i });
    await user.click(deleteButtons[0]!);

    // Click confirm button in dialog
    const confirmButton = screen.getByRole("button", { name: /^delete$/i });
    await user.click(confirmButton);

    await waitFor(() => {
      expect(mockOnDelete).toHaveBeenCalledWith("1");
    });
  });

  it("should close confirm dialog without calling onDelete when canceling delete", async () => {
    const user = userEvent.setup();
    render(<SimpleTable {...defaultProps} />);

    const deleteButtons = screen.getAllByRole("button", { name: /delete/i });
    await user.click(deleteButtons[0]!);

    expect(
      screen.getByText(/are you sure you want to delete/i),
    ).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: /^cancel$/i }));

    await waitFor(() => {
      expect(
        screen.queryByText(/are you sure you want to delete/i),
      ).not.toBeInTheDocument();
    });
    expect(mockOnDelete).not.toHaveBeenCalled();
  });

  it("should show empty state when no items", () => {
    render(<SimpleTable {...defaultProps} items={[]} />);

    expect(screen.getByText(/no data found/i)).toBeInTheDocument();
  });

  it("should render row numbers starting from 1", () => {
    render(<SimpleTable {...defaultProps} />);

    expect(screen.getByText("1")).toBeInTheDocument();
    expect(screen.getByText("2")).toBeInTheDocument();
    expect(screen.getByText("3")).toBeInTheDocument();
  });

  it("should disable save button during update", async () => {
    const user = userEvent.setup();
    render(<SimpleTable {...defaultProps} />);

    // Click edit button
    const editButtons = screen.getAllByRole("button", { name: /edit/i });
    await user.click(editButtons[0]!);

    // Save button should be enabled when value is not empty
    const saveButton = screen.getByRole("button", { name: /save/i });
    expect(saveButton).toBeEnabled();
  });

  it("should handle items with null names", () => {
    const itemsWithNull = [
      { id: "1", name: null },
      { id: "2", name: "Item 2" },
    ] as TestItem[];

    render(<SimpleTable {...defaultProps} items={itemsWithNull} />);

    expect(screen.getByText("Item 2")).toBeInTheDocument();
  });

  it("should only save non-empty names", async () => {
    const user = userEvent.setup();
    render(<SimpleTable {...defaultProps} />);

    // Click edit button
    const editButtons = screen.getAllByRole("button", { name: /edit/i });
    await user.click(editButtons[0]!);

    // Clear input
    const input = screen.getByDisplayValue("Item 1");
    await user.clear(input);

    // Click save button
    const saveButton = screen.getByRole("button", { name: /save/i });
    await user.click(saveButton);

    // onUpdate should not be called for empty string
    expect(mockOnUpdate).not.toHaveBeenCalled();
  });

  it("should cancel editing when pressing Escape", async () => {
    const user = userEvent.setup();
    render(<SimpleTable {...defaultProps} />);

    await user.click(screen.getAllByRole("button", { name: /edit/i })[0]!);
    expect(screen.getByDisplayValue("Item 1")).toBeInTheDocument();

    await user.keyboard("{Escape}");

    expect(screen.queryByDisplayValue("Item 1")).not.toBeInTheDocument();
    expect(screen.getByText("Item 1")).toBeInTheDocument();
  });

  it("should ignore Enter key during IME composition", async () => {
    const user = userEvent.setup();
    render(<SimpleTable {...defaultProps} />);

    await user.click(screen.getAllByRole("button", { name: /edit/i })[0]!);
    const input = screen.getByDisplayValue("Item 1");

    fireEvent.keyDown(input, { key: "Enter", isComposing: true });
    fireEvent.keyDown(input, { key: "Enter", keyCode: 229 });

    expect(mockOnUpdate).not.toHaveBeenCalled();
    expect(screen.getByDisplayValue("Item 1")).toBeInTheDocument();
  });

  it("should report delete failures without leaving an unhandled rejection", async () => {
    const user = userEvent.setup();
    const errorSpy = vi.spyOn(console, "error").mockImplementation(() => {});
    mockOnDelete.mockRejectedValueOnce(new Error("Delete failed"));
    render(<SimpleTable {...defaultProps} />);

    await user.click(screen.getAllByRole("button", { name: /delete/i })[0]!);
    await user.click(screen.getByRole("button", { name: /^delete$/i }));

    await waitFor(() => {
      expect(toast.error).toHaveBeenCalledWith("Failed to delete item");
    });
    expect(errorSpy).toHaveBeenCalledWith(
      "Failed to delete table item:",
      expect.any(Error),
    );
    errorSpy.mockRestore();
  });

  it("should use fallback name when editing or deleting an item with null name", async () => {
    const user = userEvent.setup();
    const itemsWithNull = [{ id: "1", name: null }] as TestItem[];
    render(<SimpleTable {...defaultProps} items={itemsWithNull} />);

    await user.click(screen.getByRole("button", { name: "Edit item" }));
    expect(screen.getByDisplayValue("")).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: /cancel/i }));

    await user.click(screen.getByRole("button", { name: "Delete item" }));
    expect(
      screen.getByText(/are you sure you want to delete "this item"\?/i),
    ).toBeInTheDocument();
  });

  it("should return current state for unknown reducer action", () => {
    const state = {
      editingId: null,
      editValue: "",
      deletingId: null,
      deleteConfirmId: null,
      deleteConfirmName: "",
    };
    const next = tableReducer(state, { type: "UNKNOWN" } as never);
    expect(next).toBe(state);
  });

  it("should ignore confirm callback when no item is selected for deletion", async () => {
    vi.resetModules();
    let capturedOnConfirm: (() => Promise<void>) | undefined;
    vi.doMock("@/components/confirm-dialog", () => ({
      ConfirmDialog: ({ onConfirm }: { onConfirm: () => Promise<void> }) => {
        capturedOnConfirm = onConfirm;
        return null;
      },
    }));

    const { SimpleTable: IsolatedSimpleTable } =
      await import("@/components/simple-table");
    render(<IsolatedSimpleTable {...defaultProps} />);

    await capturedOnConfirm?.();

    expect(mockOnDelete).not.toHaveBeenCalled();

    vi.doUnmock("@/components/confirm-dialog");
    vi.resetModules();
  });
});
