import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { MessagesPage } from "../pages/MessagesPage";
import {
  createConversation,
  getConversations,
  getMessages,
  markMessageRead,
  sendMessage,
  type ConversationPage,
  type MessagePage,
} from "../features/messaging/api";

vi.mock("../features/messaging/api", () => ({
  createConversation: vi.fn(),
  getConversations: vi.fn(),
  getMessages: vi.fn(),
  markMessageRead: vi.fn(),
  sendMessage: vi.fn(),
  conversationId: (value: { id: string; conversationId?: string }) => value.conversationId ?? value.id,
  otherParticipant: (value: { otherParticipant?: unknown; participant?: unknown; participants?: unknown[] }, viewerId: string) => value.otherParticipant ?? value.participant ?? value.participants?.find((item) => (item as { userId?: string }).userId !== viewerId) ?? null,
}));
vi.mock("../features/auth/useAuth", () => ({ useAuth: () => ({ session: { account: { id: "viewer" } } }) }));

const conversation = {
  id: "conversation-1",
  otherParticipant: { userId: "other", username: "maya", displayName: "Maya Chen", avatarUrl: null },
  unreadCount: 1,
  updatedAtUtc: "2026-11-23T10:00:00Z",
  lastMessage: { id: "m1", conversationId: "conversation-1", senderId: "other", body: "Hello there", createdAtUtc: "2026-11-23T10:00:00Z" },
};
const message = { id: "m1", conversationId: "conversation-1", senderId: "other", body: "Hello there", createdAtUtc: "2026-11-23T10:00:00Z", isRead: false };

function mount() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(<QueryClientProvider client={client}><MemoryRouter><MessagesPage /></MemoryRouter></QueryClientProvider>);
}

function conversationsPage(overrides: Partial<ConversationPage> = {}): ConversationPage {
  return { items: [conversation], nextCursor: null, hasMore: false, ...overrides };
}

function messagesPage(overrides: Partial<MessagePage> = {}): MessagePage {
  return { items: [message], nextCursor: null, hasMore: false, ...overrides };
}

describe("messaging page", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(getConversations).mockResolvedValue(conversationsPage());
    vi.mocked(getMessages).mockResolvedValue(messagesPage());
    vi.mocked(markMessageRead).mockResolvedValue(undefined);
    vi.mocked(sendMessage).mockResolvedValue({ ...message, id: "m2", senderId: "viewer", body: "A safe reply", isRead: true });
    vi.mocked(createConversation).mockResolvedValue({ ...conversation, id: "conversation-2" });
  });

  it("loads a conversation, marks incoming messages read and sends with a client id", async () => {
    const user = userEvent.setup();
    mount();
    expect(await screen.findByRole("heading", { name: "Maya Chen" })).toBeVisible();
    expect((await screen.findAllByText("Hello there")).length).toBeGreaterThanOrEqual(1);
    await waitFor(() => expect(vi.mocked(markMessageRead).mock.calls[0]?.[0]).toBe("m1"));
    await user.type(screen.getByRole("textbox", { name: "Message" }), "A safe reply");
    await user.click(screen.getByRole("button", { name: "Send" }));
    await waitFor(() => expect(sendMessage).toHaveBeenCalledWith("conversation-1", "A safe reply", expect.any(String)));
  });

  it("starts a new conversation and preserves empty/error states", async () => {
    const user = userEvent.setup();
    vi.mocked(getConversations).mockResolvedValue(conversationsPage({ items: [] }));
    mount();
    expect(await screen.findByText(/no conversations yet/i)).toBeVisible();
    await user.type(screen.getByRole("textbox", { name: /start a conversation/i }), "other-user");
    await user.click(screen.getByRole("button", { name: "Start" }));
    await waitFor(() => expect(vi.mocked(createConversation).mock.calls[0]?.[0]).toBe("other-user"));
  });

  it("offers retry when conversation history fails", async () => {
    vi.mocked(getMessages).mockRejectedValue(new Error("offline"));
    mount();
    expect(await screen.findByRole("alert")).toBeVisible();
    expect(screen.getByRole("button", { name: "Retry" })).toBeVisible();
  });

  it("reuses a client message id when a send is retried", async () => {
    const user = userEvent.setup();
    vi.mocked(sendMessage).mockRejectedValueOnce(new Error("offline"));
    mount();
    await screen.findAllByText("Hello there");
    const composer = screen.getByRole("textbox", { name: "Message" });
    await user.type(composer, "Retry this");
    await user.click(screen.getByRole("button", { name: "Send" }));
    await waitFor(() => expect(screen.getByRole("alert")).toBeVisible());
    vi.mocked(sendMessage).mockResolvedValueOnce({ ...message, id: "m2", senderId: "viewer", body: "Retry this", isRead: true });
    await user.click(screen.getByRole("button", { name: "Send" }));
    await waitFor(() => expect(vi.mocked(sendMessage).mock.calls.length).toBe(2));
    expect(vi.mocked(sendMessage).mock.calls[0]?.[2]).toBe(vi.mocked(sendMessage).mock.calls[1]?.[2]);
  });
});

