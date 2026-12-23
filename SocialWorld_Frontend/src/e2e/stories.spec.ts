import { expect, test } from "@playwright/test";
import { readFile, readdir } from "node:fs/promises";
import os from "node:os";
import path from "node:path";

const password = "S0cialWorld!123";
const png = Buffer.from(
  "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==",
  "base64",
);

test("stories composer publishes protected media and exposes the expiry state", async ({ page }) => {
  test.setTimeout(120_000);
  page.setDefaultTimeout(30_000);
  const suffix = Date.now().toString(36);
  const username = `st_${suffix}`.slice(0, 30);
  const email = `${username}@example.test`;

  await page.goto("/login");
  await page.getByRole("tab", { name: "Create account" }).click();
  await page.getByLabel("Display name").fill("Stories Playwright");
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

  await page.goto("/stories");
  await expect(page.getByRole("heading", { name: /share a moment that lasts a day/i })).toBeVisible();
  await page.getByLabel("Story media").setInputFiles({ name: "story.png", mimeType: "image/png", buffer: png });
  await page.getByRole("button", { name: "Publish story" }).click();
  await expect(page.getByRole("status").filter({ hasText: /story published/i })).toBeVisible();
  const ownStory = page.getByRole("article", { name: new RegExp(`story by @${username}`, "i") });
  await expect(ownStory).toBeVisible();
  await expect(ownStory.getByLabel("Story expiry")).toContainText(/left/i);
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
    try { names = await readdir(root); } catch { names = []; }
    for (const name of names.filter((value) => value.endsWith(".json"))) {
      const message = JSON.parse(await readFile(path.join(root, name), "utf8")) as {
        to?: string; To?: string; subject?: string; Subject?: string; textBody?: string; TextBody?: string;
      };
      const to = message.to ?? message.To ?? "";
      const currentSubject = message.subject ?? message.Subject ?? "";
      if (to === recipient && currentSubject === subject)
        return { textBody: message.textBody ?? message.TextBody ?? "" };
    }
    await new Promise((resolve) => setTimeout(resolve, 250));
  }
  throw new Error(`No development message for ${recipient} with subject ${subject}`);
}
