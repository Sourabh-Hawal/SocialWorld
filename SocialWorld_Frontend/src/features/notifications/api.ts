import { apiClient } from "../../api/client";

export interface NotificationActor {
  userId: string;
  username: string;
  displayName: string;
  avatarUrl: string | null;
}

export interface NotificationItem {
  id: string;
  kind: string;
  actor: NotificationActor | null;
  postId: string | null;
  commentId: string | null;
  messageId?: string | null;
  conversationId?: string | null;
  isRead: boolean;
  createdAtUtc: string;
}

export interface NotificationPage {
  items: NotificationItem[];
  nextCursor: string | null;
  hasMore: boolean;
}

export async function getNotifications(cursor: string | null, signal?: AbortSignal) {
  const response = await apiClient.get<NotificationPage>("/notifications", {
    params: { limit: 20, ...(cursor ? { cursor } : {}) },
    signal,
  });
  return response.data;
}

export async function getUnreadCount(signal?: AbortSignal) {
  const response = await apiClient.get<{ count: number }>("/notifications/unread-count", { signal });
  return response.data.count;
}

export async function markNotificationRead(id: string) {
  await apiClient.put(`/notifications/${encodeURIComponent(id)}/read`);
}

export async function markAllNotificationsRead() {
  await apiClient.post("/notifications/read-all");
}
