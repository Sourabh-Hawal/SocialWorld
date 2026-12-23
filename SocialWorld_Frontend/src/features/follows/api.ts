import { apiClient } from "../../api/client";

export type FollowStatus = "following" | "requested";

export interface FollowStatusView {
  userId: string;
  status: FollowStatus;
}

export interface FollowPage<T> {
  items: T[];
  nextCursor: string | null;
  hasMore: boolean;
}

export interface FollowListItem {
  userId: string;
  username: string;
  displayName: string;
  followedAtUtc: string;
}

export interface FollowRequestItem {
  id: string;
  userId: string;
  username: string;
  displayName: string;
  requestedAtUtc: string;
}

export type FollowListKind = "followers" | "following";

function pageParams(cursor?: string | null, limit = 20) {
  return cursor ? { limit, cursor } : { limit };
}

export async function followUser(userId: string) {
  const response = await apiClient.put<FollowStatusView>(`/follows/${encodeURIComponent(userId)}`);
  return response.data;
}

export async function unfollowUser(userId: string) {
  await apiClient.delete(`/follows/${encodeURIComponent(userId)}`);
}

export async function getFollowList(userId: string, kind: FollowListKind, cursor?: string | null) {
  const response = await apiClient.get<FollowPage<FollowListItem>>(
    `/users/${encodeURIComponent(userId)}/${kind}`,
    { params: pageParams(cursor) },
  );
  return response.data;
}

export async function getFollowRequests(cursor?: string | null) {
  const response = await apiClient.get<FollowPage<FollowRequestItem>>("/follow-requests", { params: pageParams(cursor) });
  return response.data;
}

export async function approveFollowRequest(requestId: string) {
  await apiClient.post(`/follow-requests/${encodeURIComponent(requestId)}/approve`);
}

export async function declineFollowRequest(requestId: string) {
  await apiClient.delete(`/follow-requests/${encodeURIComponent(requestId)}`);
}

export async function setPrivateAccount(isPrivate: boolean) {
  if (isPrivate) await apiClient.put("/settings/me/private");
  else await apiClient.delete("/settings/me/private");
}
