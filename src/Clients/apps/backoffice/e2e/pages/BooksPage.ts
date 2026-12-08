import { Locator, Page, expect } from "@playwright/test";

import { BasePage } from "./BasePage";

/**
 * Books Management Page Object
 * Handles /backoffice/books, /backoffice/books/new, and /backoffice/books/[id]
 */
export class BooksPage extends BasePage {
  constructor(page: Page) {
    super(page);
  }

  get pageHeading(): Locator {
    return this.page.getByRole("heading", { name: "Books Management" });
  }

  get addBookLink(): Locator {
    return this.page.getByRole("link", { name: "Add New Book" });
  }

  get expandFiltersButton(): Locator {
    return this.page.getByRole("button", { name: "Expand filters" });
  }

  get searchInput(): Locator {
    return this.page.getByLabel("Search books by title or author");
  }

  get booksTable(): Locator {
    return this.page.getByRole("table");
  }

  get tableRows(): Locator {
    return this.booksTable.locator("tbody tr");
  }

  get emptyStateCell(): Locator {
    return this.booksTable.getByRole("cell", { name: "No data found" });
  }

  get editLinks(): Locator {
    return this.page.locator('a[aria-label^="Edit "]');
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

  get nameInput(): Locator {
    return this.page.locator("#book-name");
  }

  get descriptionInput(): Locator {
    return this.page.locator("#book-description");
  }

  get priceInput(): Locator {
    return this.page.locator("#book-price");
  }

  get submitButton(): Locator {
    return this.page.locator('button[type="submit"]');
  }

  /**
   * Navigate to books page
   */
  async navigate(): Promise<void> {
    await this.goto("/books");
    await expect(this.pageHeading).toBeVisible();
  }

  /**
   * Assert books page is loaded
   */
  async assertIsBooksPage(): Promise<void> {
    await expect(this.pageHeading).toBeVisible();
    await expect(this.booksTable).toBeVisible();
  }

  /**
   * Click Add New Book link
   */
  async clickAddBook(): Promise<void> {
    await this.addBookLink.click();
    await this.waitForNavigation();
  }

  /**
   * Expand the collapsible filter panel if collapsed
   */
  async expandFilters(): Promise<void> {
    if (!(await this.searchInput.isVisible())) {
      await this.expandFiltersButton.click();
      await expect(this.searchInput).toBeVisible();
    }
  }

  /**
   * Search for books (expands filters if needed, then fills debounced search input and waits for API response)
   */
  async searchBooks(query: string): Promise<void> {
    await expect(this.tableRows.first()).toBeVisible();
    await this.expandFilters();
    const searchResponsePromise = this.page.waitForResponse(
      (response) =>
        response.url().includes("/catalog/api/v1/books") && response.ok(),
    );
    await this.searchInput.fill(query);
    await searchResponsePromise;
    await expect(this.tableRows.first()).toBeVisible();
  }

  /**
   * Get number of book data rows in table (excludes "No data found" empty state row)
   */
  async getBooksCount(): Promise<number> {
    await expect(this.tableRows.first()).toBeVisible();
    if (await this.emptyStateCell.isVisible()) {
      return 0;
    }
    return await this.tableRows.count();
  }

  /**
   * Fill book form with valid data (selects first available category, publisher, and author)
   */
  async fillBookForm(bookData: {
    name: string;
    price: string;
    description: string;
  }): Promise<void> {
    await this.nameInput.fill(bookData.name);
    await this.descriptionInput.fill(bookData.description);
    await this.priceInput.fill(bookData.price);

    const visibleOptions = this.page.locator('[role="option"]:visible');

    // Select first category
    await this.page.locator("#book-category").click();
    await visibleOptions.first().click();
    await expect(visibleOptions).toHaveCount(0);

    // Select first publisher
    await this.page.locator("#book-publisher").click();
    await visibleOptions.first().click();
    await expect(visibleOptions).toHaveCount(0);

    // Select first author checkbox
    const firstAuthor = this.page.getByRole("checkbox").first();
    if (!(await firstAuthor.isChecked())) {
      await firstAuthor.click();
    }
  }

  /**
   * Submit book form (Create Book / Update Book)
   */
  async submitBookForm(): Promise<void> {
    await this.submitButton.click();
    await this.waitForNavigation();
  }

  /**
   * Edit first book in table
   */
  async editFirstBook(): Promise<void> {
    await this.editLinks.first().click();
    await this.waitForPageLoad();
  }

  /**
   * Delete first book in table
   */
  async deleteFirstBook(): Promise<void> {
    await this.deleteButtons.first().click();
    await expect(this.confirmDialog).toBeVisible();
  }

  /**
   * Confirm deletion dialog
   */
  async confirmDelete(): Promise<void> {
    await this.confirmDeleteButton.click();
    await expect(this.confirmDialog).toBeHidden();
  }

  /**
   * Cancel deletion dialog
   */
  async cancelDelete(): Promise<void> {
    await this.cancelDialogButton.click();
    await expect(this.confirmDialog).toBeHidden();
  }

  /**
   * Locator for a book cell matching the title
   */
  bookCell(title: string): Locator {
    return this.booksTable.getByRole("cell", { name: title }).first();
  }

  /**
   * Assert that a book with the given title is visible in the table
   */
  async assertBookVisible(title: string): Promise<void> {
    await expect(this.bookCell(title)).toBeVisible();
  }
}
