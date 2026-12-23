import { expect, test, type APIRequestContext } from "@playwright/test";
import { readFile, readdir } from "node:fs/promises";
import os from "node:os";
import path from "node:path";

const password = "S0cialWorld!123";
const png = Buffer.from(
  "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==",
  "base64",
);

test("notifications list likes and follows, then mark read", async ({ page, request }) => {
  test.setTimeout(180_000);
  page.setDefaultTimeout(20_000);
  const suffix = Date.now().toString(36);
  const author = await account(request, "na_" + suffix, "Notify Author");
  const actor = await account(request, "nf_" + suffix, "Notify Friend");
  const created = await request.post("/api/posts", {
    headers: { Authorization: `Bearer ${author.token}` },
    multipart: { caption: "Notify moment " + suffix, images: { name: "n.png", mimeType: "image/png", buffer: png } },
  });
  expect(created.status()).toBe(201);
  const post = await created.json() as { id: string };
  expect((await request.put(`/api/posts/${post.id}/likes/me`, { headers: { Authorization: `Bearer ${actor.token}` } })).status()).toBe(204);
  expect((await request.put(`/api/follows/${author.id}`, { headers: { Authorization: `Bearer ${actor.token}` } })).ok()).toBeTruthy();

  await page.goto("/login");
  await page.getByLabel("Email address").fill(author.email);
  await page.getByLabel(/^Password/).fill(password);
  await page.getByRole("button", { name: /sign in to socialworld/i }).click();
  await expect(page.getByRole("heading", { name: /make room/i })).toBeVisible();
  await page.getByRole("link", { name: /Notifications/i }).first().click();
  await expect(page.getByRole("heading", { name: /stay current/i })).toBeVisible();
  await expect(page.getByText(/Notify Friend .* liked your post/i)).toBeVisible();
  await expect(page.getByText(/Notify Friend .* started following you/i)).toBeVisible();
  await page.getByRole("button", { name: "Mark all read" }).click();
  await expect(page.getByText(/0 unread/i)).toBeVisible();
});

async function account(request: APIRequestContext, username: string, displayName: string) {
  const email = username + "@example.test";
  const registered = await request.post("/api/auth/register", {
    data: { username, email, displayName, password, confirmPassword: password },
  });
  expect(registered.status()).toBe(201);
  const user = await registered.json() as { id: string };
  let link: string | undefined;
  const root = path.join(os.tmpdir(), "SocialWorld", "mail");
  await expect.poll(async () => {
    for (const name of (await readdir(root)).filter((value) => value.endsWith(".json"))) {
      const mail = JSON.parse(await readFile(path.join(root, name), "utf8")) as {
        to?: string; To?: string; subject?: string; Subject?: string; textBody?: string; TextBody?: string;
      };
      if ((mail.to ?? mail.To) !== email || (mail.subject ?? mail.Subject) !== "Verify your SocialWorld email") continue;
      link = (mail.textBody ?? mail.TextBody ?? "").split("\n").map((line) => line.trim()).find((line) => line.includes("verify-email?"));
      if (link) return true;
    }
    return false;
  }, { timeout: 20_000 }).toBe(true);
  const verified = await request.post("/api/auth/verify-email", {
    data: { email, token: new URL(link!).searchParams.get("token") },
  });
  expect(verified.status()).toBe(204);
  const login = await request.post("/api/auth/login", { data: { email, password } });
  expect(login.status()).toBe(200);
  const session = await login.json() as { accessToken: string };
  return { id: user.id, username, email, token: session.accessToken };
}
