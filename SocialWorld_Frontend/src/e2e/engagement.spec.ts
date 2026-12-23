import { expect, test, type APIRequestContext } from "@playwright/test";
import { readFile, readdir } from "node:fs/promises";
import os from "node:os";
import path from "node:path";

test("likes, comments, replies and private saved posts use the real API", async ({ page, request }) => {
  test.setTimeout(150_000);
  page.setDefaultTimeout(20_000);
  const username = "en_" + Date.now().toString(36);
  const email = username + "@example.test";
  const password = "S0cialWorld!123";
  const register = await request.post("/api/auth/register", { data: { username, email, displayName: "Interaction Browser", password, confirmPassword: password } });
  expect(register.status()).toBe(201);
  await confirmEmail(request, email);
  const login = await request.post("/api/auth/login", { data: { email, password } });
  expect(login.status()).toBe(200);
  const { accessToken } = await login.json() as { accessToken: string };
  const png = Buffer.from("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==", "base64");
  const created = await request.post("/api/posts", { headers: { Authorization: `Bearer ${accessToken}` },
    multipart: { caption: "A moment worth keeping", images: { name: "moment.png", mimeType: "image/png", buffer: png } } });
  expect(created.status()).toBe(201);
  const post = await created.json() as { id: string };
  await page.goto("/login");
  await page.getByLabel("Email address").fill(email); await page.getByLabel(/^Password/).fill(password);
  await page.getByRole("button", { name: /sign in to socialworld/i }).click();
  await expect(page.getByRole("heading", { name: /make room/i })).toBeVisible();
  await page.goto(`/posts/${post.id}`);
  await page.getByRole("button", { name: "Like post", exact: true }).click();
  await expect(page.getByRole("button", { name: "Like post", exact: true })).toHaveAttribute("aria-pressed", "true");
  await page.getByRole("button", { name: "Save post", exact: true }).click();
  await expect(page.getByRole("button", { name: "Save post", exact: true })).toHaveAttribute("aria-pressed", "true");
  await page.getByRole("button", { name: "View likes" }).click();
  await expect(page.locator('[aria-label="People who liked this post"]').getByRole("link")).toContainText(username);
  const comments = page.getByRole("region", { name: "Comments", exact: true });
  await comments.getByLabel("Your comment", { exact: true }).fill("A thoughtful comment");
  await comments.getByRole("button", { name: "Post comment", exact: true }).click();
  let parent = comments.locator("li").filter({ hasText: "A thoughtful comment" });
  await expect(parent).toBeVisible();
  const parentId = await parent.getAttribute("id");
  expect(parentId).toMatch(/^comment-[\da-f-]+$/);
  parent = comments.locator(`#${parentId}`);
  await parent.getByRole("button", { name: `Reply to @${username}` }).click();
  await comments.getByLabel("Your reply", { exact: true }).fill("A reply that stays");
  await comments.getByRole("button", { name: "Post reply", exact: true }).click();
  const reply = comments.getByRole("listitem").filter({ hasText: "A reply that stays" });
  await expect(reply).toBeVisible();
  await expect(comments.getByRole("textbox", { name: "Your comment", exact: true })).toBeEnabled();
  await parent.getByRole("button", { name: "Edit comment", exact: true }).click();
  await parent.getByRole("textbox", { name: "Edit comment", exact: true }).fill("An edited thought");
  await parent.getByRole("button", { name: "Save comment" }).click();
  const edited = parent;
  await expect(edited).toContainText("An edited thought");
  await edited.getByRole("button", { name: `Like comment by @${username}` }).click();
  await expect(edited.getByRole("button", { name: `Like comment by @${username}` })).toHaveAttribute("aria-pressed", "true");
  await edited.getByRole("button", { name: "Delete comment" }).click();
  await expect(comments.getByText("Comment unavailable.", { exact: true })).toBeVisible();
  await expect(comments.getByText("A reply that stays", { exact: true })).toBeVisible();
  await page.getByRole("link", { name: "Saved", exact: true }).click();
  await expect(page.getByRole("heading", { name: "Saved posts", exact: true })).toBeVisible();
  await expect(page.getByText("A moment worth keeping", { exact: true })).toBeVisible();
  await page.getByRole("button", { name: "Save post", exact: true }).click();
  await expect(page.getByText(/no saved posts yet/i)).toBeVisible();
  await page.reload();
  await expect(page.getByText(/no saved posts yet/i)).toBeVisible();
});

async function confirmEmail(request: APIRequestContext, email: string) {
  const mailRoot = path.join(os.tmpdir(), "SocialWorld", "mail");
  let verificationLink: string | undefined;
  await expect.poll(async () => {
    const names = await readdir(mailRoot).catch(() => [] as string[]);
    for (const name of names.filter((value) => value.endsWith(".json"))) {
      const message = JSON.parse(await readFile(path.join(mailRoot, name), "utf8")) as {
        to?: string; To?: string; subject?: string; Subject?: string; textBody?: string; TextBody?: string;
      };
      if ((message.to ?? message.To) !== email || (message.subject ?? message.Subject) !== "Verify your SocialWorld email") continue;
      verificationLink = (message.textBody ?? message.TextBody ?? "").split("\n").map((line) => line.trim()).find((line) => line.includes("verify-email?"));
      if (verificationLink) return true;
    }
    return false;
  }, { timeout: 20_000, message: "Development verification mail is delivered" }).toBe(true);
  const link = new URL(verificationLink!);
  const verified = await request.post("/api/auth/verify-email", { data: { email, token: link.searchParams.get("token") } });
  expect(verified.status()).toBe(204);
}
