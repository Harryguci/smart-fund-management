/**
 * Capture UI screenshots for docs/final_report (Playwright).
 * Usage: node etc/scripts/capture-report-screenshots.mjs
 */
import { chromium } from "playwright";
import fs from "fs";
import path from "path";
import { fileURLToPath } from "url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const OUT_DIR = path.resolve(__dirname, "../../docs/final_report/screenshots");
const BASE_URL = "http://152.42.254.211:3000";
const ADMIN = { username: "admin", password: "1q2w3E*" };
const INVESTOR = { username: "huyquang0028@gmail.com", password: "1q2w3E*" };

fs.mkdirSync(OUT_DIR, { recursive: true });

async function shot(page, name) {
  const file = path.join(OUT_DIR, `${name}.png`);
  await page.screenshot({ path: file, fullPage: true });
  console.log(`Saved ${file}`);
}

async function dismissNgrokWarning(page) {
  const visitBtn = page.getByRole("button", { name: /visit site/i });
  if (await visitBtn.isVisible().catch(() => false)) {
    await visitBtn.click();
    await page.waitForLoadState("networkidle");
    await page.waitForTimeout(1500);
  }
}

async function login(page, credentials) {
  await page.goto(`${BASE_URL}/auth/signin`, { waitUntil: "networkidle", timeout: 60000 });
  await page.waitForTimeout(2000);
  await dismissNgrokWarning(page);

  // ABP / OIDC login form (Account/Login)
  const userInput =
    page.locator('input[name="LoginInput.UserNameOrEmailAddress"], input[name="UserName"], input[type="email"], input[name="username"]').first();
  const passInput =
    page.locator('input[name="LoginInput.Password"], input[name="Password"], input[type="password"]').first();

  await userInput.waitFor({ state: "visible", timeout: 45000 });
  await userInput.fill(credentials.username);
  await passInput.fill(credentials.password);

  const submit = page
    .locator('button[type="submit"], input[type="submit"], button:has-text("Log in"), button:has-text("Sign in")')
    .first();
  await submit.click();
  await page.waitForURL((url) => url.href.includes(BASE_URL), { timeout: 90000 });
  await page.waitForLoadState("networkidle");
  await page.waitForTimeout(2500);
}

async function capturePublic(page) {
  await page.goto(BASE_URL, { waitUntil: "networkidle", timeout: 60000 });
  await page.waitForTimeout(1500);
  await shot(page, "01-landing");

  await page.goto(`${BASE_URL}/auth/signin`, { waitUntil: "networkidle", timeout: 60000 });
  await page.waitForTimeout(3000);
  await dismissNgrokWarning(page);
  await page.waitForTimeout(2000);
  await shot(page, "02-signin-oidc");

  await page.goto(`${BASE_URL}/auth/register`, { waitUntil: "networkidle", timeout: 60000 });
  await page.waitForTimeout(1500);
  await shot(page, "03-register");
}

async function captureInvestor(page) {
  await login(page, INVESTOR);

  await page.goto(`${BASE_URL}/dashboard`, { waitUntil: "networkidle", timeout: 60000 });
  await page.waitForTimeout(2000);
  await shot(page, "04-investor-dashboard");

  await page.goto(`${BASE_URL}/balances`, { waitUntil: "networkidle", timeout: 60000 });
  await page.waitForTimeout(2000);
  await shot(page, "05-investor-balances");

  await page.goto(`${BASE_URL}/ekyc`, { waitUntil: "networkidle", timeout: 60000 });
  await page.waitForTimeout(2000);
  await shot(page, "06-ekyc");

  await page.goto(`${BASE_URL}/sentiment`, { waitUntil: "networkidle", timeout: 60000 });
  await page.waitForTimeout(2500);
  await shot(page, "07-investor-sentiment");
}

async function captureAdmin(page) {
  await login(page, ADMIN);

  const adminRoutes = [
    ["08-admin-wallets", "/admin/wallets"],
    ["09-admin-nav", "/admin/accounting/nav"],
    ["10-admin-nav-reports", "/admin/accounting/nav/reports"],
    ["11-admin-rag", "/admin/ai/rag"],
    ["12-admin-sentiment", "/admin/ai/sentiment"],
    ["13-admin-forecast", "/admin/ai/forecast"],
    ["14-admin-flows", "/admin/flows"],
    ["15-admin-audit", "/admin/audit"],
    ["16-admin-dashboard", "/admin"],
    ["17-admin-ekyc", "/admin/investors/ekyc"],
    ["18-admin-payments", "/admin/payments"],
    ["19-admin-orders", "/admin/orders"],
    ["20-admin-portfolio", "/admin/funds/portfolio"],
    ["21-admin-liabilities", "/admin/accounting/liabilities"],
  ];

  for (const [name, route] of adminRoutes) {
    try {
      await page.goto(`${BASE_URL}${route}`, { waitUntil: "domcontentloaded", timeout: 90000 });
      await page.waitForLoadState("networkidle", { timeout: 20000 }).catch(() => {});
      await page.waitForTimeout(3000);
      await shot(page, name);
    } catch (err) {
      console.warn(`Warning on ${route}: ${err.message}`);
      await shot(page, name);
    }
  }
}

function newContext(browser) {
  return browser.newContext({
    viewport: { width: 1440, height: 900 },
    ignoreHTTPSErrors: true,
    extraHTTPHeaders: {
      "ngrok-skip-browser-warning": "1",
    },
    userAgent:
      "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/122.0.0.0 Safari/537.36 SmartFundReportCapture/1.0",
  });
}

const browser = await chromium.launch({ headless: true });

try {
  const publicCtx = await newContext(browser);
  const publicPage = await publicCtx.newPage();
  await capturePublic(publicPage);
  await publicCtx.close();

  const investorCtx = await newContext(browser);
  const investorPage = await investorCtx.newPage();
  await captureInvestor(investorPage);
  await investorCtx.close();

  const adminCtx = await newContext(browser);
  const adminPage = await adminCtx.newPage();
  await captureAdmin(adminPage);
  await adminCtx.close();

  console.log("\nDone. Screenshots in:", OUT_DIR);
} catch (err) {
  console.error("Failed:", err);
  process.exitCode = 1;
} finally {
  await browser.close();
}
