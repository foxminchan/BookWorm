import { Locator, Page, expect } from "@playwright/test";

import { BasePage } from "./BasePage";

/**
 * Customers Management Page Object
 * Handles /backoffice/customers
 */
export class CustomersPage extends BasePage {
  constructor(page: Page) {
    super(page);
  }

  get pageHeading(): Locator {
    return this.page.getByRole("heading", { name: "Customers Management" });
  }

  get customersTable(): Locator {
    return this.page.getByRole("table");
  }

  get tableRows(): Locator {
    return this.customersTable.locator("tbody tr");
  }

  get emptyStateCell(): Locator {
    return this.customersTable.getByRole("cell", { name: "No data found" });
  }

  get deleteButtons(): Locator {
    return this.page.locator('button[aria-label^="Delete "]');
  }

  get confirmDialog(): Locator {
    return this.page.getByRole("alertdialog");
  }

  get confirmDeleteButton(): Locator {
    return this.confirmDialog.getByRole("button", { name: "Delete" });
  }

  get cancelDialogButton(): Locator {
    return this.confirmDialog.getByRole("button", { name: "Cancel" });
  }

  /**
   * Navigate to customers page
   */
  async navigate(): Promise<void> {
    await this.goto("/customers");
    await expect(this.pageHeading).toBeVisible();
  }

  /**
   * Assert customers page is loaded
   */
  async assertIsCustomersPage(): Promise<void> {
    await expect(this.pageHeading).toBeVisible();
    await expect(this.customersTable).toBeVisible();
  }

  /**
   * Get customers count
   */
  async getCustomersCount(): Promise<number> {
    await expect(this.tableRows.first()).toBeVisible();
    if (await this.emptyStateCell.isVisible()) {
      return 0;
    }
    return await this.tableRows.count();
  }

  /**
   * Click delete button on the first customer
   */
  async deleteFirstCustomer(): Promise<void> {
    await this.deleteButtons.first().click();
    await expect(this.confirmDialog).toBeVisible();
  }

  /**
   * Confirm customer deletion
   */
  async confirmDelete(): Promise<void> {
    await this.confirmDeleteButton.click();
    await expect(this.confirmDialog).toBeHidden();
  }

  /**
   * Cancel customer deletion
   */
  async cancelDelete(): Promise<void> {
    await this.cancelDialogButton.click();
    await expect(this.confirmDialog).toBeHidden();
  }
}
