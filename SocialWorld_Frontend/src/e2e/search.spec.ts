import { expect, test, type APIRequestContext } from "@playwright/test";
import { readFile, readdir } from "node:fs/promises";
import os from "node:os";
import path from "node:path";

const password = "S0cialWorld!123";

test("search finds people and Unicode hashtags while discovery rechecks public visibility", async ({ page, request }) => {
  test.setTimeout(180_000);
  page.setDefaultTimeout(20_000);
  const suffix = Date.now().toString(36);
  const viewer = await account(request, "sv_" + suffix, "Search Viewer");
  const author = await account(request, "sa_" + suffix, "Search Author");
  const tag = "Café_" + suffix;
  const caption = "A discovery moment " + suffix + " #" + tag;
  const image = Buffer.from("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==", "base64");
  const created = await request.post("/api/posts", { headers: { Authorization: `Bearer ${author.token}` },
    multipart: { caption, images: { name: "discovery.png", mimeType: "image/png", buffer: image } } });
  expect(created.status()).toBe(201);
  const followed = await request.put(`/api/follows/${author.id}`, { headers: { Authorization: `Bearer ${viewer.token}` } });
  expect(followed.ok()).toBeTruthy();

  await page.goto("/login");
  await page.getByLabel("Email address").fill(viewer.email);
  await page.getByLabel(/^Password/).fill(password);
  await page.getByRole("button", { name: /sign in to socialworld/i }).click();
  await expect(page.getByRole("heading", { name: /make room/i })).toBeVisible();
  const header = page.getByRole("search", { name: "Search SocialWorld", exact: true });
  await header.getByRole("searchbox").fill(author.username);
  await header.getByRole("button", { name: "Search", exact: true }).click();
  await expect(page.getByRole("region", { name: "People results" }).getByRole("link", { name: `Search Author @${author.username}` })).toBeVisible();
  const form = page.getByRole("search", { name: "Search results", exact: true });
  await form.getByRole("searchbox").fill(suffix);
  await form.getByRole("button", { name: "Search", exact: true }).click();
  await page.getByRole("navigation", { name: "Search categories" }).getByRole("link", { name: "Public posts", exact: true }).click();
  const results = page.getByRole("region", { name: "Public post results", exact: true });
  await expect(results.getByText(caption, { exact: true })).toBeVisible();
  await expect(results.getByRole("img", { name: `Photo by @${author.username}` })).toHaveAttribute("src", /^blob:/);
  await results.getByRole("link", { name: "#" + tag, exact: true }).click();
  await expect(page.getByRole("heading", { name: "#" + tag, exact: true })).toBeVisible();
  const tagged = page.getByRole("region", { name: `Posts tagged #${tag}`, exact: true });
  await expect(tagged.getByText(caption, { exact: true })).toBeVisible();
  await page.getByRole("link", { name: "Search hashtags", exact: true }).click();
  const tags = page.getByRole("region", { name: "Hashtag results", exact: true });
  await expect(tags.getByRole("link", { name: `#${tag} 1 public post`, exact: true })).toBeVisible();

  const privacy = await request.put("/api/settings/me/private", { headers: { Authorization: `Bearer ${author.token}` } });
  expect(privacy.ok()).toBeTruthy();
  await tags.getByRole("button", { name: "Refresh results", exact: true }).click();
  await expect(tags.getByText("No hashtags found in available public posts.", { exact: true })).toBeVisible();
  await page.goto(`/hashtags/${encodeURIComponent(tag)}`);
  await expect(page.getByText("No public posts are available with this hashtag.", { exact: true })).toBeVisible();
  await page.setViewportSize({ width: 390, height: 844 });
  expect(await page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")).toBeTruthy();
});

async function account(request: APIRequestContext, username: string, displayName: string) {
  const email = username + "@example.test";
  const registered = await request.post("/api/auth/register", { data: { username, email, displayName, password, confirmPassword: password } });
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
  const verified = await request.post("/api/auth/verify-email", { data: { email, token: new URL(link!).searchParams.get("token") } });
  expect(verified.status()).toBe(204);
  const login = await request.post("/api/auth/login", { data: { email, password } });
  expect(login.status()).toBe(200);
  const session = await login.json() as { accessToken: string };
  return { id: user.id, username, email, token: session.accessToken };
}
