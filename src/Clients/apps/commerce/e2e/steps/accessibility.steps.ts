import AxeBuilder from "@axe-core/playwright";
import { expect } from "@playwright/test";

import { Then } from "./fixtures";

Then(
  "the page should have no critical or serious accessibility violations",
  async ({ page }) => {
    const results = await new AxeBuilder({ page })
      .withTags(["wcag2a", "wcag2aa", "wcag21a", "wcag21aa"])
      .analyze();

    const blockingViolations = results.violations.filter(
      (v) => v.impact === "critical" || v.impact === "serious",
    );

    expect(
      blockingViolations,
      JSON.stringify(
        blockingViolations.map((v) => ({
          id: v.id,
          impact: v.impact,
          description: v.description,
          nodes: v.nodes.length,
        })),
        null,
        2,
      ),
    ).toHaveLength(0);
  },
);
