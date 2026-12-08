import { Locator, Page, expect } from "@playwright/test";

import { BasePage } from "./BasePage";

/**
 * Dashboard/Overview Page Object
 * Main landing page at /backoffice
 */
export class DashboardPage extends BasePage {
  constructor(page: Page) {
    super(page);
  }

  get portalHeading(): Locator {
    return this.page.getByRole("heading", { name: "Admin Portal", level: 2 });
  }

  get brandHeading(): Locator {
    return this.page.getByRole("heading", { name: "BookWorm", level: 1 });
  }

  get navigationMenu(): Locator {
    return this.page.getByRole("navigation", { name: "Main navigation" });
  }

  get userMenu(): Locator {
    return this.page.getByRole("button", { name: "User menu" });
  }

  get logoutMenuItem(): Locator {
    return this.page.getByRole("menuitem", { name: "Log out" });
  }

  get sidebarLogoutButton(): Locator {
    return this.page.getByRole("button", { name: "Logout from admin portal" });
  }

  /**
   * Navigate to dashboard overview
   */
  async navigate(): Promise<void> {
    await this.goto("/");
  }

  /**
   * Assert dashboard page is loaded
   */
  async assertIsDashboardPage(): Promise<void> {
    await expect(this.brandHeading).toBeVisible();
    await expect(this.portalHeading).toBeVisible();
    await expect(this.navigationMenu).toBeVisible();
  }

  /**
   * Navigate to overview section
   */
  async navigateToOverview(): Promise<void> {
    await this.navigationMenu.getByRole("link", { name: "Overview" }).click();
    await this.waitForNavigation();
  }

  /**
   * Navigate to books section
   */
  async navigateToBooks(): Promise<void> {
    await this.navigationMenu.getByRole("link", { name: "Books" }).click();
    await this.waitForNavigation();
  }

  /**
   * Navigate to categories section
   */
  async navigateToCategories(): Promise<void> {
    await this.navigationMenu.getByRole("link", { name: "Categories" }).click();
    await this.waitForNavigation();
  }

  /**
   * Navigate to authors section
   */
  async navigateToAuthors(): Promise<void> {
    await this.navigationMenu.getByRole("link", { name: "Authors" }).click();
    await this.waitForNavigation();
  }

  /**
   * Navigate to publishers section
   */
  async navigateToPublishers(): Promise<void> {
    await this.navigationMenu.getByRole("link", { name: "Publishers" }).click();
    await this.waitForNavigation();
  }

  /**
   * Navigate to orders section
   */
  async navigateToOrders(): Promise<void> {
    await this.navigationMenu.getByRole("link", { name: "Orders" }).click();
    await this.waitForNavigation();
  }

  /**
   * Navigate to customers section
   */
  async navigateToCustomers(): Promise<void> {
    await this.navigationMenu.getByRole("link", { name: "Customers" }).click();
    await this.waitForNavigation();
  }

  /**
   * Navigate to reviews section
   */
  async navigateToReviews(): Promise<void> {
    await this.navigationMenu.getByRole("link", { name: "Reviews" }).click();
    await this.waitForNavigation();
  }

  /**
   * Open user menu in header
   */
  async openUserMenu(): Promise<void> {
    await this.userMenu.click();
    await expect(this.logoutMenuItem).toBeVisible();
  }

  /**
   * Click "Log out" inside the user dropdown menu
   */
  async clickLogoutMenuItem(): Promise<void> {
    await this.logoutMenuItem.click();
    await this.waitForNavigation();
  }

  /**
   * Logout via user menu
   */
  async logout(): Promise<void> {
    await this.openUserMenu();
    await this.clickLogoutMenuItem();
  }

  /**
   * Logout via sidebar button
   */
  async logoutFromSidebar(): Promise<void> {
    await this.sidebarLogoutButton.click();
    await this.waitForNavigation();
  }

  /**
   * Assert all 4 KPI cards are visible on overview page
   */
  async assertDashboardStatsVisible(): Promise<void> {
    const kpiTitles = [
      "Total Revenue",
      "Total Orders",
      "Registered Customers",
      "Books in Catalog",
    ];
    await Promise.all(
      kpiTitles.map((title) =>
        expect(this.page.getByText(title)).toBeVisible(),
      ),
    );
  }

  /**
   * Get count of visible KPI cards on overview page
   */
  async getStatsCount(): Promise<number> {
    await expect(this.page.getByText("Total Revenue")).toBeVisible();
    const kpiTitles = [
      "Total Revenue",
      "Total Orders",
      "Registered Customers",
      "Books in Catalog",
    ];
    const visibility = await Promise.all(
      kpiTitles.map((title) => this.page.getByText(title).isVisible()),
    );
    return visibility.filter(Boolean).length;
  }

  /**
   * Check if navigation menu is visible
   */
  async isNavigationVisible(): Promise<boolean> {
    return await this.navigationMenu.isVisible();
  }
}
