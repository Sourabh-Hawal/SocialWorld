import { expect, test, type APIRequestContext } from "@playwright/test";

const password = "S0cialWorld!123";
const png = Buffer.from("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==", "base64");

test("home feed shows followed photos, scrolls through pages, and rechecks unfollow", async ({ page, request }) => {
  test.setTimeout(180_000);
  const suffix = Date.now().toString(36);
  const viewer = await account(request, `fv_${suffix}`);
  const author = await account(request, `fp_${suffix}`);
  // Real uploads and bearer requests; UI reads the real feed and protected image endpoints.
  for (let index = 0; index < 21; index++) {
    const response = await request.post("/api/posts", {
      headers: { Authorization: `Bearer ${author.token}` },
      multipart: { caption: `Feed frame ${index}`, images: { name: "feed.png", mimeType: "image/png", buffer: png } },
    });
    expect(response.status()).toBe(201);
  }
  const followed = await request.put(`/api/follows/${author.id}`, { headers: { Authorization: `Bearer ${viewer.token}` } });
  expect(followed.ok()).toBeTruthy();

  await page.goto("/login");
  await page.getByLabel("Email address").fill(viewer.email);
  await page.getByLabel(/^Password/).fill(password);
  await page.getByRole("button", { name: /sign in to socialworld/i }).click();
  const feed = page.getByRole("region", { name: "Home feed" });
  await expect(feed.getByRole("article").first()).toContainText("Feed frame 20");
  const image = feed.getByRole("img", { name: `Photo by @${author.username}` }).first();
  await expect(image).toHaveAttribute("src", /^blob:/);
  await feed.getByRole("button", { name: "Load more posts" }).scrollIntoViewIfNeeded();
  await expect(feed.getByText("Feed frame 0", { exact: true })).toBeVisible({ timeout: 20_000 });
  await expect(feed.getByRole("article")).toHaveCount(21);
  await expect(feed.getByRole("status")).toContainText("all caught up");
  await page.setViewportSize({ width: 390, height: 844 });
  expect(await page.evaluate("document.documentElement.scrollWidth <= window.innerWidth")).toBeTruthy();

  const unfollowed = await request.delete(`/api/follows/${author.id}`, { headers: { Authorization: `Bearer ${viewer.token}` } });
  expect(unfollowed.ok()).toBeTruthy();
  await feed.getByRole("button", { name: "Refresh feed" }).click();
  await expect(feed.getByRole("heading", { name: /first moment/i })).toBeVisible();
  await expect(feed.getByRole("article")).toHaveCount(0);
});

async function account(request: APIRequestContext, username: string) {
  const email = username + "@example.test";
  const created = await request.post("/api/auth/register", { data: { username, email, displayName: "Feed Browser", password, confirmPassword: password } });
  expect(created.status()).toBe(201);
  const user = await created.json() as { id: string };
  const login = await request.post("/api/auth/login", { data: { email, password } });
  expect(login.status()).toBe(200);
  const auth = await login.json() as { accessToken: string };
  return { id: user.id, username, email, token: auth.accessToken };
}
