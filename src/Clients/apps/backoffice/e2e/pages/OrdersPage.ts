import { Locator, Page, expect } from "@playwright/test";

import { BasePage } from "./BasePage";

/**
 * Orders Management Page Object
 * Handles /backoffice/orders and /backoffice/orders/[id]
 */
export class OrdersPage extends BasePage {
  constructor(page: Page) {
    super(page);
  }

  get pageHeading(): Locator {
    return this.page.getByRole("heading", { name: "Orders Management" });
  }

  get ordersTable(): Locator {
    return this.page.getByRole("table");
  }

  get tableRows(): Locator {
    return this.ordersTable.locator("tbody tr");
  }

  get emptyStateCell(): Locator {
    return this.ordersTable.getByRole("cell", { name: "No data found" });
  }

  get viewOrderLinks(): Locator {
    return this.page.locator('a[aria-label^="View order details "]');
  }

  get completeButtons(): Locator {
    return this.page.locator('button[aria-label^="Complete order "]');
  }

  get cancelOrderButtons(): Locator {
    return this.page.locator('button[aria-label^="Cancel order "]');
  }

  get confirmDialog(): Locator {
    return this.page.getByRole("alertdialog");
  }

  get confirmCompleteButton(): Locator {
    return this.confirmDialog.getByRole("button", { name: "Complete" });
  }

  get confirmCancelButton(): Locator {
    return this.confirmDialog.getByRole("button").last();
  }

  /**
   * Navigate to orders page
   */
  async navigate(): Promise<void> {
    await this.goto("/orders");
    await expect(this.pageHeading).toBeVisible();
  }

  /**
   * Assert orders page is loaded
   */
  async assertIsOrdersPage(): Promise<void> {
    await expect(this.pageHeading).toBeVisible();
    await expect(this.ordersTable).toBeVisible();
  }

  /**
   * Filter orders by status using StatusFilter buttons
   */
  async filterByStatus(
    status: "All Orders" | "New" | "Completed" | "Cancelled",
  ): Promise<void> {
    const button = this.page.getByRole("button", { name: status, exact: true });
    await button.click();
    await expect(button).toHaveAttribute("aria-pressed", "true");
    await expect(this.tableRows.first()).toBeVisible();
  }

  /**
   * Get orders count
   */
  async getOrdersCount(): Promise<number> {
    await expect(this.tableRows.first()).toBeVisible();
    if (await this.emptyStateCell.isVisible()) {
      return 0;
    }
    return await this.tableRows.count();
  }

  /**
   * View first order details
   */
  async viewFirstOrder(): Promise<void> {
    await this.viewOrderLinks.first().click();
    await this.waitForPageLoad();
  }

  /**
   * Complete the first New order
   */
  async completeFirstOrder(): Promise<void> {
    await this.completeButtons.first().click();
    await expect(this.confirmDialog).toBeVisible();
    await this.confirmCompleteButton.click();
    await expect(this.confirmDialog).toBeHidden();
  }

  /**
   * Cancel the first New order
   */
  async cancelFirstOrder(): Promise<void> {
    await this.cancelOrderButtons.first().click();
    await expect(this.confirmDialog).toBeVisible();
    await this.confirmCancelButton.click();
    await expect(this.confirmDialog).toBeHidden();
  }
}
