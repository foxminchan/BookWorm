import { Locator, Page, expect } from "@playwright/test";

import { BasePage } from "./BasePage";

export type TaxonomyKind = "Author" | "Category" | "Publisher";

const TAXONOMY_CONFIG: Record<
  TaxonomyKind,
  {
    route: string;
    heading: string;
    createButton: string;
    placeholder: string;
  }
> = {
  Author: {
    route: "/authors",
    heading: "Authors Management",
    createButton: "Create Author",
    placeholder: "Author name",
  },
  Category: {
    route: "/categories",
    heading: "Categories Management",
    createButton: "Create Category",
    placeholder: "Category name",
  },
  Publisher: {
    route: "/publishers",
    heading: "Publishers Management",
    createButton: "Create Publisher",
    placeholder: "Publisher name",
  },
};

/**
 * Shared Page Object for Backoffice taxonomy listings
 * Handles /backoffice/authors, /backoffice/categories, and /backoffice/publishers
 */
export class SimpleCatalogPage extends BasePage {
  constructor(page: Page) {
    super(page);
  }

  get table(): Locator {
    return this.page.getByRole("table");
  }

  get tableRows(): Locator {
    return this.table.locator("tbody tr");
  }

  get emptyStateCell(): Locator {
    return this.table.getByRole("cell", { name: "No data found" });
  }

  get dialog(): Locator {
    return this.page.getByRole("dialog");
  }

  get dialogInput(): Locator {
    return this.dialog.getByRole("textbox");
  }

  get dialogCreateButton(): Locator {
    return this.dialog.getByRole("button", { name: "Create" });
  }

  get dialogCancelButton(): Locator {
    return this.dialog.getByRole("button", { name: "Cancel" });
  }

  get confirmDialog(): Locator {
    return this.page.getByRole("alertdialog");
  }

  get confirmDeleteButton(): Locator {
    return this.confirmDialog.getByRole("button", { name: "Delete" });
  }

  get cancelDeleteButton(): Locator {
    return this.confirmDialog.getByRole("button", { name: "Cancel" });
  }

  get editButtons(): Locator {
    return this.table.getByRole("button", { name: /^Edit / });
  }

  get deleteButtons(): Locator {
    return this.table.getByRole("button", { name: /^Delete / });
  }

  get inlineEditInput(): Locator {
    return this.table.getByRole("textbox", { name: /^Edit .* name$/ });
  }

  get inlineSaveButton(): Locator {
    return this.table.getByRole("button", { name: "Save", exact: true });
  }

  get inlineCancelButton(): Locator {
    return this.table.getByRole("button", { name: "Cancel", exact: true });
  }

  async navigateTo(kind: TaxonomyKind): Promise<void> {
    const config = TAXONOMY_CONFIG[kind];
    await this.goto(config.route);
    await expect(
      this.page.getByRole("heading", { name: config.heading }),
    ).toBeVisible();
    await expect(this.table).toBeVisible();
  }

  async openCreateDialog(kind: TaxonomyKind): Promise<void> {
    const config = TAXONOMY_CONFIG[kind];
    await this.page.getByRole("button", { name: config.createButton }).click();
    await expect(this.dialog).toBeVisible();
    await expect(
      this.dialog.getByPlaceholder(config.placeholder),
    ).toBeVisible();
  }

  async submitCreate(name: string): Promise<void> {
    await this.dialogInput.fill(name);
    await expect(this.dialogCreateButton).toBeEnabled();
    await this.dialogCreateButton.click();
    await expect(this.dialog).toBeHidden();
  }

  async getFirstRowName(): Promise<string> {
    await expect(this.tableRows.first()).toBeVisible();
    const firstRowNameCell = this.tableRows.first().locator("td").nth(1);
    return ((await firstRowNameCell.textContent()) ?? "").trim();
  }

  async startEditingFirstItem(): Promise<string> {
    const originalName = await this.getFirstRowName();
    await this.editButtons.first().click();
    await expect(this.inlineEditInput).toBeVisible();
    return originalName;
  }

  async saveInlineEdit(newName: string): Promise<void> {
    await this.inlineEditInput.fill(newName);
    await this.inlineSaveButton.click();
    await expect(this.inlineEditInput).toBeHidden();
  }

  async cancelInlineEdit(): Promise<void> {
    await this.inlineCancelButton.click();
    await expect(this.inlineEditInput).toBeHidden();
  }

  async requestDeleteFirstItem(): Promise<string> {
    const targetName = await this.getFirstRowName();
    await this.deleteButtons.first().click();
    await expect(this.confirmDialog).toBeVisible();
    return targetName;
  }

  async confirmDelete(): Promise<void> {
    await this.confirmDeleteButton.click();
    await expect(this.confirmDialog).toBeHidden();
  }

  async cancelDelete(): Promise<void> {
    await this.cancelDeleteButton.click();
    await expect(this.confirmDialog).toBeHidden();
  }

  itemCell(name: string): Locator {
    return this.table.getByRole("cell", { name, exact: true }).first();
  }
}
