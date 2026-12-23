import { expect, test, type APIRequestContext } from "@playwright/test";
import { readFile, readdir } from "node:fs/promises";
import os from "node:os";
import path from "node:path";

const password = "S0cialWorld!123";
const png = Buffer.from(
  "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==",
  "base64",
);

test("explore ranks public posts and hides private content after a refresh", async ({ page, request }) => {
  test.setTimeout(180_000);
  page.setDefaultTimeout(20_000);
  const suffix = Date.now().toString(36);
  const viewer = await account(request, "ev_" + suffix, "Explore Viewer");
  const author = await account(request, "ea_" + suffix, "Explore Author");
  const fan = await account(request, "ef_" + suffix, "Explore Fan");
  const caption = "Explore moment " + suffix + " #Dawn_" + suffix;
  const created = await request.post("/api/posts", {
    headers: { Authorization: `Bearer ${author.token}` },
    multipart: { caption, images: { name: "explore.png", mimeType: "image/png", buffer: png } },
  });
  expect(created.status()).toBe(201);
  const post = await created.json() as { id: string };
  const liked = await request.put(`/api/posts/${post.id}/likes/me`, { headers: { Authorization: `Bearer ${fan.token}` } });
  expect(liked.status()).toBe(204);

  await page.goto("/login");
  await page.getByLabel("Email address").fill(viewer.email);
  await page.getByLabel(/^Password/).fill(password);
  await page.getByRole("button", { name: /sign in to socialworld/i }).click();
  await expect(page.getByRole("heading", { name: /make room/i })).toBeVisible();
  await page.getByRole("link", { name: "Explore", exact: true }).click();
  await expect(page.getByRole("heading", { name: /discover public posts/i })).toBeVisible();
  await expect(page.getByText(caption, { exact: true })).toBeVisible();
  const tag = `Dawn_${suffix}`;
  const rail = page.getByRole("complementary", { name: "Trends and suggestions" });
  await expect(rail.getByRole("link", { name: `#${tag} 1 public post`, exact: true })).toBeVisible();

  const privacy = await request.put("/api/settings/me/private", { headers: { Authorization: `Bearer ${author.token}` } });
  expect(privacy.ok()).toBeTruthy();
  await page.getByRole("button", { name: "Refresh explore", exact: true }).click();
  await expect(page.getByText(caption, { exact: true })).toHaveCount(0);
  await expect(rail.getByRole("link", { name: `#${tag} 1 public post`, exact: true })).toHaveCount(0);
  await page.setViewportSize({ width: 390, height: 844 });
  expect(await page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")).toBeTruthy();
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
