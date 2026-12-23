import { expect as baseExpect, test, type Browser, type Page } from "@playwright/test";
import { readFile, readdir } from "node:fs/promises";
import os from "node:os";
import path from "node:path";

const expect = baseExpect.configure({ timeout: 20_000 });
const password = "S0cialWorld!123";

test("blocking hides a profile and saving a theme persists through settings", async ({ browser }) => {
  test.setTimeout(180_000);
  const suffix = Date.now().toString(36);
  const bob = await signUp(browser, `pb_${suffix}`, "Bob Privacy");
  const alice = await signUp(browser, `pa_${suffix}`, "Alice Privacy");

  await alice.page.goto("/profile");
  await alice.page.getByLabel("Username", { exact: true }).fill(bob.username);
  await alice.page.getByRole("button", { name: "Open profile" }).click();
  await expect(alice.page.getByRole("heading", { name: "Bob Privacy" })).toBeVisible();
  await alice.page.getByRole("button", { name: "Follow", exact: true }).click();
  await expect(alice.page.getByRole("button", { name: "Unfollow" })).toBeVisible();

  await bob.page.goto(`/people/${alice.username}`);
  await bob.page.getByRole("button", { name: "Block" }).click();
  await bob.page.getByRole("button", { name: "Confirm block" }).click();
  await expect(bob.page.getByText(/you blocked this account/i)).toBeVisible();
  await expect(bob.page.getByRole("button", { name: "Unblock" })).toBeVisible();

  await alice.page.reload();
  await expect(alice.page.getByRole("heading", { name: "Profile not found" })).toBeVisible();

  await bob.page.goto("/settings");
  await expect(bob.page.getByRole("heading", { name: "Privacy and display" })).toBeVisible();
  await expect(bob.page.getByText(`@${alice.username}`)).toBeVisible();
  await bob.page.getByRole("radio", { name: "Dark" }).check();
  await bob.page.getByRole("button", { name: "Save settings" }).click();
  await expect(bob.page.getByText(/settings saved/i)).toBeVisible();
  await expect(bob.page.getByRole("button", { name: /theme: dark/i })).toBeVisible();

  await bob.page.getByRole("button", { name: `Unblock @${alice.username}` }).click();
  await expect(bob.page.getByText(/you haven't blocked anyone/i)).toBeVisible();

  await alice.page.goto(`/people/${bob.username}`);
  await expect(alice.page.getByRole("heading", { name: "Bob Privacy" })).toBeVisible();
  await expect(alice.page.getByRole("button", { name: "Follow", exact: true })).toBeVisible();

  await alice.page.context().close();
  await bob.page.context().close();
});

async function signUp(browser: Browser, prefix: string, displayName: string): Promise<{ page: Page; username: string }> {
  const context = await browser.newContext({ baseURL: test.info().project.use.baseURL, ignoreHTTPSErrors: true });
  const page = await context.newPage();
  page.setDefaultTimeout(30_000);
  const username = prefix.slice(0, 30);
  const email = `${username}@example.test`;

  await page.goto("/register");
  await page.getByLabel("Display name").fill(displayName);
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
  return { page, username };
}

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
