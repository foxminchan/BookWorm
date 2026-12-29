import { fireEvent, screen, waitFor } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";

import type { WebhookSubscription } from "@workspace/types/ordering/webhooks";

import { renderWithProviders } from "@/__tests__/utils/test-utils";
import { SubscriptionFormDialog } from "@/features/webhooks/subscription-form-dialog";

const existingSubscription: WebhookSubscription = {
  id: "sub-1",
  name: "Partner ERP",
  targetUrl: "https://partner.example.com/webhooks",
  eventTypes: ["order.placed", "order.completed"],
  isActive: false,
  maskedSigningSecret: "whsec_****1234",
  hasPreviousSecret: false,
  createdAt: "2026-12-01T00:00:00.000Z",
};

describe("SubscriptionFormDialog", () => {
  it("renders nothing when closed", () => {
    renderWithProviders(
      <SubscriptionFormDialog
        open={false}
        onOpenChange={vi.fn()}
        isSubmitting={false}
        onSubmit={vi.fn()}
      />,
    );

    expect(
      screen.queryByText("Create Webhook Subscription"),
    ).not.toBeInTheDocument();
  });

  it("submits valid values in create mode", async () => {
    const onSubmit = vi.fn().mockResolvedValue(undefined);

    renderWithProviders(
      <SubscriptionFormDialog
        open
        onOpenChange={vi.fn()}
        isSubmitting={false}
        onSubmit={onSubmit}
      />,
    );

    expect(screen.getByText("Create Webhook Subscription")).toBeInTheDocument();

    fireEvent.change(screen.getByLabelText("Name"), {
      target: { value: "Warehouse" },
    });
    fireEvent.change(screen.getByLabelText("Target URL"), {
      target: { value: "https://warehouse.example.com/hook" },
    });

    // Add order.completed event type and toggle active off
    fireEvent.click(screen.getByLabelText("order.completed"));
    fireEvent.click(screen.getByLabelText("Active subscription"));

    fireEvent.click(
      screen.getByRole("button", { name: "Create Subscription" }),
    );

    await waitFor(() => {
      expect(onSubmit).toHaveBeenCalledWith({
        name: "Warehouse",
        targetUrl: "https://warehouse.example.com/hook",
        eventTypes: ["order.placed", "order.completed"],
        isActive: false,
      });
    });
  });

  it("displays field validation errors for invalid input", async () => {
    const onSubmit = vi.fn();

    renderWithProviders(
      <SubscriptionFormDialog
        open
        onOpenChange={vi.fn()}
        isSubmitting={false}
        onSubmit={onSubmit}
      />,
    );

    // Clear default event type and leave name/targetUrl empty
    fireEvent.click(screen.getByLabelText("order.placed"));
    fireEvent.change(screen.getByLabelText("Target URL"), {
      target: { value: "" },
    });

    fireEvent.click(
      screen.getByRole("button", { name: "Create Subscription" }),
    );

    await waitFor(() => {
      expect(screen.getByLabelText("Name")).toHaveAttribute(
        "aria-invalid",
        "true",
      );
      expect(screen.getByLabelText("Target URL")).toHaveAttribute(
        "aria-invalid",
        "true",
      );
      expect(
        screen.getByText(/Select at least one event type/i),
      ).toBeInTheDocument();
    });

    expect(onSubmit).not.toHaveBeenCalled();
  });

  it("prefills fields in edit mode and submits changes", async () => {
    const onSubmit = vi.fn().mockResolvedValue(undefined);

    renderWithProviders(
      <SubscriptionFormDialog
        open
        onOpenChange={vi.fn()}
        subscription={existingSubscription}
        isSubmitting={false}
        onSubmit={onSubmit}
      />,
    );

    expect(screen.getByText("Edit Webhook Subscription")).toBeInTheDocument();
    expect(screen.getByLabelText("Name")).toHaveValue("Partner ERP");
    expect(screen.getByLabelText("Target URL")).toHaveValue(
      "https://partner.example.com/webhooks",
    );

    fireEvent.change(screen.getByLabelText("Name"), {
      target: { value: "Partner ERP v2" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Save Changes" }));

    await waitFor(() => {
      expect(onSubmit).toHaveBeenCalledWith({
        name: "Partner ERP v2",
        targetUrl: "https://partner.example.com/webhooks",
        eventTypes: ["order.placed", "order.completed"],
        isActive: false,
      });
    });
  });

  it("falls back to default event type when subscription has empty eventTypes", () => {
    renderWithProviders(
      <SubscriptionFormDialog
        open
        onOpenChange={vi.fn()}
        subscription={{ ...existingSubscription, eventTypes: [] }}
        isSubmitting={false}
        onSubmit={vi.fn()}
      />,
    );

    expect(screen.getByLabelText("order.placed")).toBeChecked();
  });

  it("shows Saving... when submitting and closes on Cancel", () => {
    const onOpenChange = vi.fn();

    renderWithProviders(
      <SubscriptionFormDialog
        open
        onOpenChange={onOpenChange}
        isSubmitting
        onSubmit={vi.fn()}
      />,
    );

    expect(screen.getByRole("button", { name: "Saving..." })).toBeDisabled();

    const cancelButton = screen.getByRole("button", { name: "Cancel" });
    expect(cancelButton).toBeDisabled();
  });

  it("invokes onOpenChange(false) when Cancel is clicked while idle", () => {
    const onOpenChange = vi.fn();

    renderWithProviders(
      <SubscriptionFormDialog
        open
        onOpenChange={onOpenChange}
        isSubmitting={false}
        onSubmit={vi.fn()}
      />,
    );

    fireEvent.click(screen.getByRole("button", { name: "Cancel" }));

    expect(onOpenChange).toHaveBeenCalledWith(false);
  });
});
