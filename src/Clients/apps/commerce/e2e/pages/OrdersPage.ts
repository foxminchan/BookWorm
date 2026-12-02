import { Locator, Page, expect } from "@playwright/test";

import { BasePage } from "./BasePage";

/**
 * Orders Page Object Model
 * Represents the order history/list page at '/account/orders'
 */
export class OrdersPage extends BasePage {
  readonly path = "/account/orders";

  constructor(page: Page) {
    super(page);
  }

  get pageTitle(): Locator {
    return this.page.locator('h1:has-text("Order History")');
  }

  get orderCards(): Locator {
    return this.page.locator('main a[href^="/account/orders/"]');
  }

  get emptyState(): Locator {
    return this.page.locator('h2:has-text("No Orders Found")');
  }

  get filterDropdown(): Locator {
    return this.page.locator("#order-status-filter");
  }

  get pagination(): Locator {
    return this.page.locator('nav[aria-label="Pagination navigation"]');
  }

  async navigate(): Promise<void> {
    await this.goto(this.path);
  }

  async getOrdersCount(): Promise<number> {
    return await this.orderCards.count();
  }

  async getOrderId(index: number): Promise<string> {
    const order = this.orderCards.nth(index);
    const text = await order.locator("h3").textContent();
    return text?.trim() || "";
  }

  async getOrderDate(index: number): Promise<string> {
    const order = this.orderCards.nth(index);
    const text = await order
      .locator('div:has(> p:text-is("Order Date")) p.font-medium')
      .textContent();
    return text?.trim() || "";
  }

  async getOrderStatus(index: number): Promise<string> {
    const order = this.orderCards.nth(index);
    const text = await order.locator("span").first().textContent();
    return text?.trim() || "";
  }

  async getOrderTotal(index: number): Promise<number> {
    const order = this.orderCards.nth(index);
    const text = await order
      .locator('div:has(> p:text-is("Total Amount")) p.font-serif')
      .textContent();
    const match = text?.match(/\$?([\d,]+\.?\d*)/);
    return match ? Number.parseFloat(match[1]!.replaceAll(",", "")) : 0;
  }

  async clickOrder(index: number): Promise<void> {
    const order = this.orderCards.nth(index);
    await order.click();
    await this.waitForPageLoad();
  }

  async filterByStatus(status: string): Promise<void> {
    await this.filterDropdown.click();
    await this.page.locator(`[role="option"]:has-text("${status}")`).click();
    await this.waitForPageLoad();
  }

  async goToPage(pageNumber: number): Promise<void> {
    const pageButton = this.pagination.locator(
      `button[aria-label*="page ${pageNumber} of"]`,
    );
    await pageButton.click();
    await this.waitForPageLoad();
  }

  async assertEmpty(): Promise<void> {
    await expect(this.emptyState).toBeVisible();
  }

  async assertNotEmpty(): Promise<void> {
    await expect(this.orderCards.first()).toBeVisible();
  }
}
