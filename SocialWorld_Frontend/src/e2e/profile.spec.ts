import { expect as baseExpect, test } from "@playwright/test";
import { readFile, readdir } from "node:fs/promises";
import os from "node:os";
import path from "node:path";

const expect = baseExpect.configure({ timeout: 20_000 });

const password = "S0cialWorld!123";
const png = Buffer.from(
  "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==",
  "base64",
);

test("profile edit and avatar use the real API", async ({ page }) => {
  test.setTimeout(120_000);
  page.setDefaultTimeout(30_000);
  const suffix = Date.now().toString(36);
  const username = `pf_${suffix}`.slice(0, 30);
  const email = `${username}@example.test`;

  await page.goto("/register");
  await page.getByLabel("Display name").fill("Profile Playwright");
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

  await page.getByRole("link", { name: "Profile", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Profile Playwright" })).toBeVisible();
  await expect(page.getByText(`@${username}`, { exact: true })).toBeVisible();
  await expect(page.getByText("0", { exact: true }).first()).toBeVisible();

  await page.getByLabel("Bio").fill("A quiet profile note.");
  await page.getByLabel("Website").fill("https://example.com/profile");
  await page.getByLabel("Location", { exact: true }).fill("Pune");
  await page.getByRole("button", { name: "Save profile" }).click();
  await expect(page.getByRole("status")).toContainText(/profile saved/i);
  await page.reload();
  await expect(page.getByLabel("Bio")).toHaveValue("A quiet profile note.");

  await page.getByLabel("Profile picture").setInputFiles({
    name: "avatar.png",
    mimeType: "image/png",
    buffer: png,
  });
  await expect(page.getByRole("img", { name: "Profile picture" })).toBeVisible();
  await page.getByRole("button", { name: "Remove picture" }).click();
  await expect(page.getByRole("img", { name: "Profile picture" })).toHaveCount(0);
  await expect(page.getByRole("status")).toContainText(/picture removed/i);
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
