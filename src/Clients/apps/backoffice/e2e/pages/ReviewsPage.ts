import { Locator, Page, expect } from "@playwright/test";

import { BasePage } from "./BasePage";

/**
 * Reviews Management Page Object
 * Handles /backoffice/reviews
 */
export class ReviewsPage extends BasePage {
  constructor(page: Page) {
    super(page);
  }

  get pageHeading(): Locator {
    return this.page.getByRole("heading", { name: "Reviews Management" });
  }

  get bookSelectTrigger(): Locator {
    return this.page.locator("#book-select");
  }

  get reviewsTable(): Locator {
    return this.page.getByRole("table");
  }

  get tableRows(): Locator {
    return this.reviewsTable.locator("tbody tr");
  }

  get emptyStateCell(): Locator {
    return this.reviewsTable.getByRole("cell", { name: "No data found" });
  }

  get deleteButtons(): Locator {
    return this.page.locator('button[aria-label^="Delete review "]');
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
   * Navigate to reviews page
   */
  async navigate(): Promise<void> {
    await this.goto("/reviews");
    await expect(this.pageHeading).toBeVisible();
  }

  /**
   * Assert reviews page is loaded
   */
  async assertIsReviewsPage(): Promise<void> {
    await expect(this.pageHeading).toBeVisible();
  }

  /**
   * Select the first available book in BookSelector
   */
  async selectFirstBook(): Promise<void> {
    await this.bookSelectTrigger.click();
    await this.page.getByRole("option").first().click();
    await expect(this.reviewsTable).toBeVisible();
  }

  /**
   * Get reviews count
   */
  async getReviewsCount(): Promise<number> {
    await expect(this.reviewsTable).toBeVisible();
    await expect(this.tableRows.first()).toBeVisible();
    if (await this.emptyStateCell.isVisible()) {
      return 0;
    }
    return await this.tableRows.count();
  }

  /**
   * Delete first review in table
   */
  async deleteFirstReview(): Promise<void> {
    await this.deleteButtons.first().click();
    await expect(this.confirmDialog).toBeVisible();
  }

  /**
   * Confirm review deletion
   */
  async confirmDelete(): Promise<void> {
    await this.confirmDeleteButton.click();
    await expect(this.confirmDialog).toBeHidden();
  }

  /**
   * Cancel review deletion
   */
  async cancelDelete(): Promise<void> {
    await this.cancelDialogButton.click();
    await expect(this.confirmDialog).toBeHidden();
  }
}
