import { apiClient } from "../../api/client";

export interface AdminStatistics {
  totalUsers: number;
  activeUsers: number;
  suspendedUsers: number;
  totalPosts: number;
  totalReports: number;
  pendingReports: number;
}

export interface AdminUser {
  id: string;
  username: string;
  displayName: string;
  email: string;
  createdAtUtc: string;
  isSuspended: boolean;
  roles: string[];
}

export interface AdminUserPage {
  items: AdminUser[];
  nextCursor: string | null;
  hasMore: boolean;
}

export async function getAdminStatistics(signal?: AbortSignal) {
  return (await apiClient.get<AdminStatistics>("/admin/statistics", { signal })).data;
}

export async function listAdminUsers(query = "", cursor: string | null = null, signal?: AbortSignal) {
  return (await apiClient.get<AdminUserPage>("/admin/users", {
    params: { limit: 20, ...(query ? { q: query } : {}), ...(cursor ? { cursor } : {}) },
    signal,
  })).data;
}

export async function suspendAdminUser(id: string, reason: string) {
  await apiClient.put(`/admin/users/${encodeURIComponent(id)}/suspension`, { reason: reason.trim() });
}

export async function reactivateAdminUser(id: string) {
  await apiClient.delete(`/admin/users/${encodeURIComponent(id)}/suspension`);
}
