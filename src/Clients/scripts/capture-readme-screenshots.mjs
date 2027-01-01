import { spawn } from "node:child_process";
import { createRequire } from "node:module";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const clientsDir = path.resolve(__dirname, "..");
const repoRoot = path.resolve(clientsDir, "..", "..");
const assetsDir = path.join(repoRoot, "assets");

const requireFromStorefront = createRequire(
  path.join(clientsDir, "apps", "storefront", "package.json"),
);
const { chromium } = requireFromStorefront("@playwright/test");

const STOREFRONT_PORT = Number(process.env.STOREFRONT_PORT || 3100);
const BACKOFFICE_PORT = Number(process.env.BACKOFFICE_PORT || 3101);
const WAIT_TIMEOUT_MS = Number(process.env.WAIT_TIMEOUT_MS || 90_000);
const VIEWPORT = { width: 1920, height: 1200 };
const COLOR_SCHEME = process.env.SCREENSHOT_THEME === "dark" ? "dark" : "light";

function startDevServer(appName, port) {
  const isWindows = process.platform === "win32";
  const child = spawn(
    isWindows ? "bun.exe" : "bun",
    ["run", "--cwd", `apps/${appName}`, "dev", "--", "--port", String(port)],
    {
      cwd: clientsDir,
      stdio: ["ignore", "pipe", "pipe"],
      env: { ...process.env },
      detached: !isWindows,
    },
  );

  let logs = "";
  child.stdout?.on("data", (chunk) => {
    logs += chunk.toString();
  });
  child.stderr?.on("data", (chunk) => {
    logs += chunk.toString();
  });

  return { child, getLogs: () => logs };
}

function stopDevServer(child) {
  if (child?.exitCode !== null) {
    return;
  }

  if (process.platform === "win32") {
    const taskkillPath = path.join(
      process.env.SystemRoot || "C:\\Windows",
      "System32",
      "taskkill.exe",
    );
    spawn(taskkillPath, ["/pid", String(child.pid), "/T", "/F"], {
      stdio: "ignore",
    });
  } else {
    try {
      process.kill(-child.pid, "SIGTERM");
    } catch (error) {
      if (error?.code !== "ESRCH") {
        child.kill("SIGTERM");
      }
    }
  }
}

async function waitForUrl(url, server, timeoutMs = WAIT_TIMEOUT_MS) {
  const startedAt = Date.now();
  while (Date.now() - startedAt < timeoutMs) {
    if (server.child.exitCode !== null) {
      throw new Error(
        `Dev server for ${url} exited early (code ${server.child.exitCode}):\n${server.getLogs()}`,
      );
    }

    const response = await fetch(url, {
      signal: AbortSignal.timeout(2_000),
    }).catch(() => null);
    if (response?.ok) {
      return;
    }

    await new Promise((resolve) => setTimeout(resolve, 1_000));
  }

  throw new Error(
    `Timed out waiting for ${url} after ${timeoutMs}ms:\n${server.getLogs()}`,
  );
}

async function hideDevOverlays(page) {
  await page.addStyleTag({
    content: [
      "nextjs-portal,",
      "[data-nextjs-dev-overlay],",
      ".tsqd-parent-container,",
      "[aria-label*='TanStack' i],",
      "[aria-label*='query devtools' i],",
      ".jotai-devtools-trigger-button,",
      ".jotai-devtools-panel,",
      "[class*='jotai-devtools'] {",
      "  display: none !important;",
      "}",
    ].join("\n"),
  });
}

async function waitForVisualStability(page) {
  await hideDevOverlays(page);
  await page.evaluate(async () => {
    await document.fonts.ready;
    await Promise.all(
      Array.from(document.images).map((img) =>
        img.complete
          ? Promise.resolve()
          : new Promise((resolve) => {
              img.addEventListener("load", resolve, { once: true });
              img.addEventListener("error", resolve, { once: true });
            }),
      ),
    );
  });
  await page.waitForTimeout(2_000);
}

async function createThemedContext(browser) {
  const context = await browser.newContext({
    viewport: VIEWPORT,
    colorScheme: COLOR_SCHEME,
    deviceScaleFactor: 1,
  });
  await context.addInitScript((theme) => {
    if (location.protocol.startsWith("http")) {
      localStorage.setItem("theme", theme);
    }
  }, COLOR_SCHEME);
  return context;
}

async function captureStorefront(browser, url) {
  const context = await createThemedContext(browser);
  const page = await context.newPage();

  try {
    await page.goto(url, { waitUntil: "load", timeout: 60_000 });
    await page.locator("main").waitFor({ state: "visible", timeout: 30_000 });
    const featuredSection = page
      .locator('[data-testid="featured-books"], section:has-text("Featured")')
      .first();
    await featuredSection.waitFor({ state: "visible", timeout: 30_000 });
    await waitForVisualStability(page);

    const box = await featuredSection.boundingBox();
    const outputPath = path.join(assetsDir, "Storefront.png");
    if (box) {
      const clipHeight = Math.ceil(box.y + box.height);
      await page.screenshot({
        path: outputPath,
        fullPage: true,
        clip: { x: 0, y: 0, width: VIEWPORT.width, height: clipHeight },
      });
    } else {
      await page.screenshot({ path: outputPath, fullPage: false });
    }
    console.log(`Saved ${outputPath}`);
  } finally {
    await context.close();
  }
}

async function captureBackoffice(browser, url) {
  const context = await createThemedContext(browser);
  const page = await context.newPage();

  try {
    await context.addCookies([
      {
        name: "mock-auth-state",
        value: "authenticated",
        domain: "localhost",
        path: "/",
      },
    ]);

    await page.route(
      /\/backoffice\/(api\/auth\/)?get-session/,
      async (route) => {
        await route.fulfill({
          status: 200,
          contentType: "application/json",
          body: JSON.stringify({
            session: {
              id: "screenshot-session-id",
              userId: "admin-screenshot-user",
              expiresAt: new Date(Date.now() + 3600 * 1000).toISOString(),
              token: "screenshot-session-token",
            },
            user: {
              id: "admin-screenshot-user",
              name: "Admin User",
              email: "admin@bookworm.local",
              emailVerified: true,
            },
          }),
        });
      },
    );

    await page.goto(url, { waitUntil: "load", timeout: 60_000 });
    await page
      .getByRole("heading", { name: "Admin Portal", level: 2 })
      .waitFor({ state: "visible", timeout: 30_000 });
    await page
      .getByRole("navigation", { name: "Main navigation" })
      .waitFor({ state: "visible", timeout: 30_000 });
    await page
      .getByText("Total Revenue")
      .waitFor({ state: "visible", timeout: 30_000 });
    await waitForVisualStability(page);

    const outputPath = path.join(assetsDir, "Backoffice.png");
    await page.screenshot({ path: outputPath, fullPage: false });
    console.log(`Saved ${outputPath}`);
  } finally {
    await context.close();
  }
}

async function main() {
  const storefrontUrl = `http://localhost:${STOREFRONT_PORT}/`;
  const backofficeUrl = `http://localhost:${BACKOFFICE_PORT}/backoffice`;

  console.log("Starting Storefront and Backoffice dev servers...");
  const storefrontServer = startDevServer("storefront", STOREFRONT_PORT);
  const backofficeServer = startDevServer("backoffice", BACKOFFICE_PORT);

  let browser;
  try {
    await Promise.all([
      waitForUrl(storefrontUrl, storefrontServer),
      waitForUrl(backofficeUrl, backofficeServer),
    ]);
    console.log("Dev servers ready. Launching Chromium...");

    browser = await chromium.launch({ headless: true });
    await captureStorefront(browser, storefrontUrl);
    await captureBackoffice(browser, backofficeUrl);
    console.log("README screenshots updated successfully.");
  } finally {
    if (browser) {
      await browser.close();
    }
    stopDevServer(storefrontServer.child);
    stopDevServer(backofficeServer.child);
  }
}

try {
  await main();
} catch (error) {
  console.error(error);
  process.exit(1);
}
