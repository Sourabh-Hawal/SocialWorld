import { expect, test } from "@playwright/test";
import { readFile, readdir } from "node:fs/promises";
import os from "node:os";
import path from "node:path";

const password = "S0cialWorld!123";
const replacement = "N3wSocialWorld!456";

test("authentication lifecycle uses the real API", async ({ page, request }) => {
  test.setTimeout(120_000);
  const health = await request.get("/api/health/ready");
  expect([200, 503]).toContain(health.status());

  const suffix = Date.now().toString(36);
  const username = `pw_${suffix}`.slice(0, 30);
  const email = `${username}@example.test`;

  await page.goto("/login");
  await expect(page.getByRole("img", { name: "SocialWorld" })).toBeVisible();
  await page.goto("/");
  await expect(page).toHaveURL(/\/login$/);
  await expect(page.getByRole("heading", { name: /come back to the moments/i })).toBeVisible();

  await page.getByRole("tab", { name: "Create account" }).click();
  await page.getByLabel("Display name").fill("Playwright User");
  await page.getByLabel(/^Username/).fill(username);
  await page.getByLabel("Email address").fill(email);
  await page.getByLabel(/^Password/).fill(password);
  await page.getByLabel("Confirm password").fill(password);
  await page.getByRole("button", { name: /create my account/i }).click();
  await expect(page.getByRole("status")).toContainText(/account was created/i);

  const verification = await readMail(email, "Verify your SocialWorld email");
  await page.goto(linkPath(verification.textBody, "verify-email?"));
  await page.getByRole("button", { name: /verify email/i }).click();
  await expect(page.getByRole("status")).toContainText(/email is verified/i);

  await page.goto("/login");
  await page.getByLabel("Email address").fill(email);
  await page.getByLabel(/^Password/).fill(password);
  await page.getByRole("button", { name: /sign in to socialworld/i }).click();
  await expect(page.getByRole("heading", { name: /make room for meaningful moments/i })).toBeVisible();

  await page.reload();
  await expect(page.getByRole("heading", { name: /make room for meaningful moments/i })).toBeVisible();
  await page.goto("/account/password");
  await expect(page.getByRole("heading", { name: /change your password/i })).toBeVisible();

  await page.getByRole("button", { name: "Sign out" }).click();
  await expect(page).toHaveURL(/\/login$/);

  await page.goto("/forgot-password");
  await page.getByLabel("Email address").fill(email);
  await page.getByRole("button", { name: /send reset instructions/i }).click();
  await expect(page.getByRole("status")).toContainText(/password reset instructions/i);

  const recovery = await readMail(email, "Reset your SocialWorld password");
  await page.goto(linkPath(recovery.textBody, "reset-password?"));
  await page.getByLabel("New password").fill(replacement);
  await page.getByLabel("Confirm password").fill(replacement);
  await page.getByRole("button", { name: /update password/i }).click();
  await expect(page.getByRole("status")).toContainText(/password was reset/i);

  await page.goto("/login");
  await page.getByLabel("Email address").fill(email);
  await page.getByLabel(/^Password/).fill(replacement);
  await page.getByRole("button", { name: /sign in to socialworld/i }).click();
  await expect(page.getByRole("heading", { name: /make room for meaningful moments/i })).toBeVisible();

  await page.goto("/account/password");
  await page.getByLabel("Current password").fill(replacement);
  await page.getByLabel("New password").fill(password);
  await page.getByLabel("Confirm password").fill(password);
  await page.getByRole("button", { name: /change password/i }).click();
  await expect(page).toHaveURL(/\/login$/);
  await expect(page.getByRole("status")).toContainText(/password was changed/i);

  await page.getByLabel("Email address").fill(email);
  await page.getByLabel(/^Password/).fill(password);
  await page.getByRole("button", { name: /sign in to socialworld/i }).click();
  await expect(page.getByRole("heading", { name: /make room for meaningful moments/i })).toBeVisible();
});

function linkPath(body: string, marker: string) {
  const line = body.split("\n").map((value) => value.trim()).find((value) => value.includes(marker));
  if (!line) throw new Error(`The development message did not contain ${marker}`);
  const url = new URL(line);
  return `${url.pathname}${url.search}`;
}

async function readMail(recipient: string, subject: string) {
  const root = path.join(os.tmpdir(), "SocialWorld", "mail");
  const started = Date.now();
  while (Date.now() - started < 20_000) {
    let names: string[] = [];
    try {
      names = await readdir(root);
    } catch {
      names = [];
    }
    const matches = [];
    for (const name of names.filter((value) => value.endsWith(".json"))) {
      const message = JSON.parse(await readFile(path.join(root, name), "utf8")) as {
        to?: string; To?: string; subject?: string; Subject?: string; textBody?: string; TextBody?: string;
      };
      const normalized = {
        to: message.to ?? message.To ?? "",
        subject: message.subject ?? message.Subject ?? "",
        textBody: message.textBody ?? message.TextBody ?? "",
      };
      if (normalized.to === recipient && normalized.subject === subject) matches.push(normalized);
    }
    if (matches.length > 0) return matches[matches.length - 1];
    await new Promise((resolve) => setTimeout(resolve, 250));
  }
  throw new Error(`No development message for ${recipient} with subject ${subject}`);
}
