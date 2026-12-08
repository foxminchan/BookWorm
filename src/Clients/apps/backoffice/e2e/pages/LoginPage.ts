import { Locator, Page, expect } from "@playwright/test";

import { BasePage } from "./BasePage";

/**
 * Auth Guard / Entra ID OAuth Page Object
 * Backoffice uses better-auth with Microsoft Entra ID OAuth via AuthGuard.
 */
export class LoginPage extends BasePage {
  constructor(page: Page) {
    super(page);
  }

  get authStatusHeading(): Locator {
    return this.page.getByRole("heading", { name: "Authentication Required" });
  }

  get authRedirectDescription(): Locator {
    return this.page.getByText("Redirecting to secure login...");
  }

  /**
   * Assert AuthGuard authentication required card is displayed
   */
  async assertAuthRequiredDisplayed(): Promise<void> {
    await expect(this.authStatusHeading).toBeVisible({ timeout: 15000 });
    await expect(this.authRedirectDescription).toBeVisible();
  }

  /**
   * Wait for redirect to Microsoft Entra ID OAuth provider or social sign-in call
   */
  async waitForOAuthRedirect(): Promise<void> {
    await this.waitForUrl(
      /login\.microsoftonline\.com|\/backoffice\/api\/auth/,
      10000,
    );
  }
}
