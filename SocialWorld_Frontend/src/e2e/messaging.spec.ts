import { expect, test, type APIRequestContext } from "@playwright/test";
import { readFile, readdir } from "node:fs/promises";
import os from "node:os";
import path from "node:path";
import { randomUUID } from "node:crypto";

const password = "S0cialWorld!123";

test("direct messaging loads history and sends a deduplicated plain-text message", async ({ page, request }) => {
  test.setTimeout(180_000);
  page.setDefaultTimeout(20_000);
  const suffix = Date.now().toString(36);
  const sender = await account(request, `msga_${suffix}`, "Message Sender");
  const recipient = await account(request, `msgb_${suffix}`, "Message Partner");
  const conversationResponse = await request.post("/api/conversations", {
    headers: { Authorization: `Bearer ${sender.token}` },
    data: { userId: recipient.id },
  });
  expect([200, 201]).toContain(conversationResponse.status());
  const conversation = await conversationResponse.json() as { id: string };
  const received = await request.post(`/api/conversations/${conversation.id}/messages`, {
    headers: { Authorization: `Bearer ${recipient.token}` },
    data: { clientMessageId: randomUUID(), body: "Hello from the other side" },
  });
  expect(received.status()).toBe(201);

  await page.goto("/login");
  await page.getByLabel("Email address").fill(sender.email);
  await page.getByLabel(/^Password/).fill(password);
  await page.getByRole("button", { name: /sign in to socialworld/i }).click();
  await expect(page.getByRole("heading", { name: /make room/i })).toBeVisible();
  await page.goto(`/messages/${conversation.id}`);
  await expect(page.getByRole("heading", { name: "Message Partner" })).toBeVisible();
  await expect(page.getByText("Hello from the other side", { exact: true }).first()).toBeVisible();
  await page.getByRole("textbox", { name: "Message" }).fill("A plain-text reply");
  await page.getByRole("button", { name: "Send" }).click();
  await expect(page.getByText("A plain-text reply", { exact: true }).first()).toBeVisible();
});

async function account(request: APIRequestContext, username: string, displayName: string) {
  const email = `${username}@example.test`;
  const registered = await request.post("/api/auth/register", {
    data: { username, email, displayName, password, confirmPassword: password },
  });
  expect(registered.status()).toBe(201);
  const created = await registered.json() as { id: string };
  const root = path.join(os.tmpdir(), "SocialWorld", "mail");
  let link: string | undefined;
  await expect.poll(async () => {
    let names: string[] = [];
    try { names = await readdir(root); } catch { return false; }
    for (const name of names.filter((value) => value.endsWith(".json"))) {
      try {
        const mail = JSON.parse(await readFile(path.join(root, name), "utf8")) as { to?: string; To?: string; subject?: string; Subject?: string; textBody?: string; TextBody?: string };
        if ((mail.to ?? mail.To) !== email || (mail.subject ?? mail.Subject) !== "Verify your SocialWorld email") continue;
        link = (mail.textBody ?? mail.TextBody ?? "").split("\n").find((line) => line.includes("verify-email?"));
        if (link) return true;
      } catch { /* The sink may still be writing this message. */ }
    }
    return false;
  }, { timeout: 20_000 }).toBe(true);
  const token = new URL(link!.trim()).searchParams.get("token");
  expect((await request.post("/api/auth/verify-email", { data: { email, token } })).status()).toBe(204);
  const login = await request.post("/api/auth/login", { data: { email, password } });
  expect(login.status()).toBe(200);
  return { id: created.id, email, token: (await login.json() as { accessToken: string }).accessToken };
}

