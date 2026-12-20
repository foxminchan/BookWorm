import { expect, Locator, Page } from "@playwright/test";

import { forEachSequentially } from "../utils/forEachSequentially";
import { BasePage } from "./BasePage";

/**
 * Shop Page Object Model
 * Represents the main catalog/shop page at '/shop'
 */
export class ShopPage extends BasePage {
  readonly path = "/shop";

  constructor(page: Page) {
    super(page);
  }

  // Locators
  get bookGrid(): Locator {
    return this.page.locator('ul[aria-label="Book catalog"], main');
  }

  get bookCards(): Locator {
    return this.page.locator('ul[aria-label="Book catalog"] article');
  }

  get searchButton(): Locator {
    return this.page.locator('header button[aria-label="Search books"]');
  }

  get searchInput(): Locator {
    return this.page.locator(
      '[data-testid="header-search-input"]:visible, #mobile-search-input:visible',
    );
  }

  get sortDropdown(): Locator {
    return this.page.locator('button[aria-label="Sort options"]');
  }

  get filterSection(): Locator {
    return this.page.locator('aside[aria-label="Filters"]');
  }

  get categoryFilters(): Locator {
    return this.filterSection.locator('button[role="checkbox"]');
  }

  get priceRangeSlider(): Locator {
    return this.filterSection.getByRole("slider");
  }

  get clearFiltersButton(): Locator {
    return this.page.locator(
      'button[aria-label="Clear all filters"], button:has-text("Clear Filters")',
    );
  }

  get pagination(): Locator {
    return this.page.locator('nav[aria-label="Pagination navigation"]');
  }

  get nextPageButton(): Locator {
    return this.pagination.locator('[aria-label="Go to next page"]');
  }

  get previousPageButton(): Locator {
    return this.pagination.locator('[aria-label="Go to previous page"]');
  }

  get emptyState(): Locator {
    return this.page.locator('h2:has-text("No Books Found")');
  }

  get loadingSkeleton(): Locator {
    return this.page.locator('output[aria-label="Loading books"]');
  }

  // Actions
  async navigate(): Promise<void> {
    await this.goto(this.path);
    await expect(this.bookCards.first()).toBeVisible();
  }

  async search(query: string): Promise<void> {
    await expect(async () => {
      if (!(await this.searchInput.first().isVisible())) {
        await this.searchButton.click();
      }
      await expect(this.searchInput.first()).toBeVisible({ timeout: 1000 });
    }).toPass({ timeout: 10_000 });
    await this.searchInput.first().fill(query);
    await this.searchInput.first().press("Enter");
    await expect(this.page).toHaveURL(/\/shop\?search=/);
    await expect(this.loadingSkeleton).toBeHidden();
    await this.waitForPageLoad();
  }

  async sortBy(option: string): Promise<void> {
    await this.sortDropdown.click();
    await this.page.locator(`[role="option"]:has-text("${option}")`).click();
    await this.waitForPageLoad();
  }

  async selectCategoryFilter(categoryName: string): Promise<void> {
    const checkbox = this.filterSection
      .getByRole("checkbox", { name: categoryName })
      .first();
    if (!(await checkbox.isVisible())) {
      const showMore = this.filterSection
        .getByRole("button", { name: "Show More" })
        .first();
      if (await showMore.isVisible()) {
        await showMore.click();
      }
    }
    await checkbox.click();
    await expect(checkbox).toBeChecked();
    await expect(this.page).toHaveURL(/category=/);
  }

  async selectPublisherFilter(publisherName: string): Promise<void> {
    const checkbox = this.filterSection
      .getByRole("checkbox", { name: publisherName })
      .first();
    await checkbox.click();
    await expect(checkbox).toBeChecked();
    await expect(this.page).toHaveURL(/publisher=/);
  }

  async setPriceRange(min: number, max: number): Promise<void> {
    await this.priceRangeSlider.first().waitFor({ state: "attached" });
    const sliders = await this.priceRangeSlider.all();

    if (sliders.length < 2) {
      throw new Error(
        `Expected 2 price range sliders but found ${sliders.length}. ` +
          `Verify the price filter UI is properly loaded.`,
      );
    }

    const minSlider = sliders[0]!;
    const maxSlider = sliders[1]!;

    const currentMin = Number.parseInt(
      (await minSlider.getAttribute("aria-valuenow")) ?? "0",
      10,
    );
    const minSteps = min - currentMin;
    await minSlider.focus();
    const minKey = minSteps >= 0 ? "ArrowRight" : "ArrowLeft";
    await forEachSequentially(Array.from({ length: Math.abs(minSteps) }), () =>
      this.page.keyboard.press(minKey),
    );

    const currentMax = Number.parseInt(
      (await maxSlider.getAttribute("aria-valuenow")) ?? "100",
      10,
    );
    const maxSteps = max - currentMax;
    await maxSlider.focus();
    const maxKey = maxSteps >= 0 ? "ArrowRight" : "ArrowLeft";
    await forEachSequentially(Array.from({ length: Math.abs(maxSteps) }), () =>
      this.page.keyboard.press(maxKey),
    );

    await this.waitForPageLoad();
  }

  async clearFilters(): Promise<void> {
    if (await this.clearFiltersButton.isVisible()) {
      await this.clearFiltersButton.click();
      await expect(this.page).not.toHaveURL(/category=|publisher=/);
    }
  }

  async clickBook(index: number = 0): Promise<void> {
    await expect(this.bookCards.first()).toBeVisible();
    const count = await this.bookCards.count();
    if (count <= index) {
      throw new Error(
        `Book card at index ${index} not found. Total cards: ${count}.`,
      );
    }

    await expect(async () => {
      if (/\/shop\/.+/.test(this.page.url())) {
        return;
      }
      const card = this.bookCards.nth(index);
      await expect(card).toBeVisible({ timeout: 2000 });
      await card.scrollIntoViewIfNeeded();
      await card.click();
      await expect(this.page).toHaveURL(/\/shop\/.+/, { timeout: 5000 });
    }).toPass({ timeout: 20_000 });

    await expect(this.page.locator("main h1").first()).toBeVisible();
  }

  async clickBookByTitle(title: string): Promise<void> {
    await expect(this.bookCards.first()).toBeVisible();
    const initialBook = this.bookCards.filter({ hasText: title }).first();
    if (!(await initialBook.isVisible())) {
      const searchPath = `/shop?search=${encodeURIComponent(title)}`;
      try {
        await this.page.goto(searchPath);
      } catch {
        await this.page.goto(searchPath);
      }
    }

    await expect(async () => {
      if (/\/shop\/.+/.test(this.page.url())) {
        return;
      }
      const book = this.bookCards.filter({ hasText: title }).first();
      await expect(book).toBeVisible({ timeout: 2000 });
      await book.scrollIntoViewIfNeeded();
      await book.click();
      await expect(this.page).toHaveURL(/\/shop\/.+/, { timeout: 5000 });
    }).toPass({ timeout: 20_000 });

    await expect(this.page.locator("main h1").first()).toBeVisible();
  }

  async goToNextPage(): Promise<void> {
    await this.nextPageButton.click();
    await expect(this.loadingSkeleton).toBeHidden();
    await expect(this.bookCards.first()).toBeVisible();
  }

  async goToPreviousPage(): Promise<void> {
    await this.previousPageButton.click();
    await expect(this.loadingSkeleton).toBeHidden();
    await expect(this.bookCards.first()).toBeVisible();
  }

  async goToPage(pageNumber: number): Promise<void> {
    const pageButton = this.pagination.locator(
      `[aria-label*="page ${pageNumber} of"]`,
    );
    await pageButton.click();
    await expect(this.loadingSkeleton).toBeHidden();
    await expect(this.bookCards.first()).toBeVisible();
  }

  async getBooksCount(): Promise<number> {
    return await this.bookCards.count();
  }

  async getBookTitles(): Promise<string[]> {
    const titles = await this.bookCards.locator("h3").allTextContents();
    return titles.map((title) => title.trim());
  }

  async getBookPrices(): Promise<number[]> {
    const cards = await this.bookCards.all();
    const priceTexts = await Promise.all(
      cards.map((card) =>
        card.locator("div.pt-1 span.font-bold").first().textContent(),
      ),
    );
    return priceTexts.map((priceText) => {
      const cleaned = priceText?.replaceAll(/[$,]/g, "") || "0";
      return Number.parseFloat(cleaned);
    });
  }

  getCurrentPage(): number {
    const url = new URL(this.getCurrentUrl());
    const page = url.searchParams.get("page");
    return page ? Number.parseInt(page) : 1;
  }

  // Assertions
  async assertBooksDisplayed(): Promise<void> {
    await expect(this.bookCards.first()).toBeVisible();
  }

  async assertEmptyState(): Promise<void> {
    await expect(this.emptyState).toBeVisible();
  }

  assertUrlHasFilter(filterType: string, value: string): void {
    const url = this.getCurrentUrl();
    expect(url).toContain(`${filterType}=${value}`);
  }

  assertUrlHasSearchQuery(query: string): void {
    const url = this.getCurrentUrl();
    expect(url).toContain(`search=${query}`);
  }

  async assertSortedByPrice(ascending: boolean = true): Promise<void> {
    const prices = await this.getBookPrices();
    const sorted = [...prices].sort((a, b) => (ascending ? a - b : b - a));
    expect(prices).toEqual(sorted);
  }
}
