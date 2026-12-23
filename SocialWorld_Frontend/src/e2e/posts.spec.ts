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

test("composer publishes a post and owner can open detail", async ({ page }) => {
  test.setTimeout(120_000);
  page.setDefaultTimeout(30_000);
  const suffix = Date.now().toString(36);
  const username = `ps_${suffix}`.slice(0, 30);
  const email = `${username}@example.test`;

  await page.goto("/login");
  await page.getByRole("tab", { name: "Create account" }).click();
  await page.getByLabel("Display name").fill("Posts Playwright");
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
  await expect(page.getByRole("heading", { name: "New post" })).toBeVisible();
  await page.getByLabel("Photos").setInputFiles({ name: "post.png", mimeType: "image/png", buffer: png });
  await page.getByLabel("Post caption").fill("A quiet morning frame.");
  await page.getByLabel("Post location").fill("Pune");
  await page.getByLabel("Post hashtags").fill("Quiet");
  await page.getByRole("button", { name: "Publish post" }).click();
  await expect(page.getByRole("status").filter({ hasText: /post published/i })).toBeVisible();
  await expect(page.getByRole("link", { name: /a quiet morning frame/i })).toBeVisible();
  await page.getByRole("link", { name: /a quiet morning frame/i }).click();
  await expect(page.getByRole("heading", { name: new RegExp(`post by @${username}`, "i") })).toBeVisible();
  await expect(page.getByText("A quiet morning frame.")).toBeVisible();
  await expect(page.getByText("#Quiet")).toBeVisible();
  await page.getByRole("button", { name: "Archive" }).click();
  await expect(page.getByRole("status")).toContainText(/post archived/i);
  await page.getByRole("button", { name: "Restore" }).click();
  await expect(page.getByRole("status")).toContainText(/post restored/i);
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
