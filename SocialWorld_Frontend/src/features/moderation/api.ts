import { apiClient } from "../../api/client";

export const reportTargets = { user: 1, post: 2, comment: 3 } as const;
export const reportStatuses = { pending: 0, resolved: 1, dismissed: 2 } as const;
export const moderationActions = { dismiss: 1, removeContent: 2 } as const;

export interface ReportView {
  id: string; reporterId: string; reporterUsername: string; targetType: number; targetId: string;
  reason: string; description: string | null; status: number; createdAtUtc: string; resolvedAtUtc: string | null;
  actionCount: number; version: string;
}
export interface ReportPage { items: ReportView[]; nextCursor: string | null; hasMore: boolean }

export async function createReport(targetType: number, targetId: string, reason: string, description?: string) {
  return (await apiClient.post<{ id: string; status: number }>("/reports", { targetType, targetId, reason: reason.trim(), description: description?.trim() || null })).data;
}
export async function listReports(cursor: string | null = null, status?: number, signal?: AbortSignal) {
  return (await apiClient.get<ReportPage>("/moderation/reports", { params: { limit: 20, ...(cursor ? { cursor } : {}), ...(status === undefined ? {} : { status }) }, signal })).data;
}
export async function actOnReport(id: string, actionType: number, version: string, note?: string) {
  return (await apiClient.post(`/moderation/reports/${encodeURIComponent(id)}/actions`, { actionType, note: note?.trim() || null }, { headers: { "If-Match": version } })).data;
}
