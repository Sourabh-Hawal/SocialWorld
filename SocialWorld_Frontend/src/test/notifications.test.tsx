import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import {
  getNotifications,
  getUnreadCount,
  markAllNotificationsRead,
  markNotificationRead,
  type NotificationPage,
} from "../features/notifications/api";
import { NotificationsPage } from "../pages/NotificationsPage";

vi.mock("../features/notifications/api", () => ({
  getNotifications: vi.fn(),
  getUnreadCount: vi.fn(),
  markNotificationRead: vi.fn(),
  markAllNotificationsRead: vi.fn(),
}));
vi.mock("../features/auth/useAuth", () => ({ useAuth: () => ({ session: { account: { id: "viewer" } } }) }));

function page(update: Partial<NotificationPage> = {}): NotificationPage {
  return {
    items: [{
      id: "n1", kind: "follow", actor: { userId: "a", username: "maya", displayName: "Maya Chen", avatarUrl: null },
      postId: null, commentId: null, isRead: false, createdAtUtc: "2026-11-23T10:00:00Z",
    }],
    nextCursor: null,
    hasMore: false,
    ...update,
  };
}

function mount() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(<QueryClientProvider client={client}><MemoryRouter><NotificationsPage /></MemoryRouter></QueryClientProvider>);
}

describe("notifications page", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(getNotifications).mockResolvedValue(page());
    vi.mocked(getUnreadCount).mockResolvedValue(1);
    vi.mocked(markNotificationRead).mockResolvedValue(undefined);
    vi.mocked(markAllNotificationsRead).mockResolvedValue(undefined);
  });

  it("lists notifications and marks them read", async () => {
    const user = userEvent.setup();
    mount();
    expect(await screen.findByRole("heading", { name: /stay current/i })).toBeVisible();
    expect(await screen.findByText(/maya chen \(@maya\) started following you/i)).toBeVisible();
    await user.click(screen.getByRole("button", { name: "Mark read" }));
    expect(vi.mocked(markNotificationRead).mock.calls[0]?.[0]).toBe("n1");
    await user.click(screen.getByRole("button", { name: "Mark all read" }));
    expect(vi.mocked(markAllNotificationsRead).mock.calls.length).toBeGreaterThan(0);
  });

  it("shows an empty state", async () => {
    vi.mocked(getNotifications).mockResolvedValue(page({ items: [] }));
    vi.mocked(getUnreadCount).mockResolvedValue(0);
    mount();
    expect(await screen.findByText(/no notifications yet/i)).toBeVisible();
  });
});
