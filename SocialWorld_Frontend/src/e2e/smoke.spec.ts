import { expect, test } from "@playwright/test";

test("home shell is reachable and the backend health contract responds", async ({ page, request }) => {
  const health = await request.get("/api/health/ready");
  expect([200, 503]).toContain(health.status());
  const payload = await health.json();
  expect(["Healthy", "Unhealthy", "Unknown"]).toContain(payload.status);

  await page.goto("/login");
  await expect(page.getByRole("heading", { name: /come back to the moments/i })).toBeVisible();
  await expect(page.getByRole("img", { name: "SocialWorld" })).toBeVisible();
  await page.goto("/health");
  await expect(page.getByRole("heading", { name: /system status/i })).toBeVisible();
});
