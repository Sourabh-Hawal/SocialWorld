import { apiClient } from "../../api/client";
import type { PostEngagement, PostPage } from "../posts/api";

export interface Page<T> { items: T[]; nextCursor: string | null; hasMore: boolean }
export interface Liker { userId: string; username: string; displayName: string; createdAtUtc: string }
export interface Comment {
  id: string; postId: string; userId: string | null; username: string | null; displayName: string | null;
  parentCommentId: string | null; body: string | null; createdAtUtc: string; updatedAtUtc: string;
  version: string | null; isDeleted: boolean; likeCount: number; isLiked: boolean;
}
export const interactionLimit = 20;
const postPath = (id: string) => `/posts/${encodeURIComponent(id)}`;
const commentPath = (id: string) => `/comments/${encodeURIComponent(id)}`;
const params = (cursor: string | null) => ({ limit: interactionLimit, ...(cursor ? { cursor } : {}) });

export async function getEngagement(postId: string) {
  return (await apiClient.get<PostEngagement>(`${postPath(postId)}/engagement`)).data;
}
export async function setPostLike(postId: string, like: boolean) {
  await apiClient.request({ method: like ? "PUT" : "DELETE", url: `${postPath(postId)}/likes/me` });
}
export async function setSaved(postId: string, saved: boolean) {
  await apiClient.request({ method: saved ? "PUT" : "DELETE", url: `${postPath(postId)}/saved/me` });
}
export async function getLikes(postId: string, cursor: string | null, signal?: AbortSignal) {
  return (await apiClient.get<Page<Liker>>(`${postPath(postId)}/likes`, { params: params(cursor), signal })).data;
}
export async function getComments(postId: string, cursor: string | null, signal?: AbortSignal) {
  return (await apiClient.get<Page<Comment>>(`${postPath(postId)}/comments`, { params: params(cursor), signal })).data;
}
export async function createComment(postId: string, body: string, parentCommentId: string | null) {
  return (await apiClient.post<Comment>(`${postPath(postId)}/comments`, { body: body.trim(), parentCommentId })).data;
}
export async function editComment(commentId: string, body: string, version: string) {
  return (await apiClient.patch<Comment>(commentPath(commentId), { body: body.trim() }, { headers: { "If-Match": version } })).data;
}
export async function deleteComment(commentId: string) { await apiClient.delete(commentPath(commentId)); }
export async function setCommentLike(commentId: string, like: boolean) {
  await apiClient.request({ method: like ? "PUT" : "DELETE", url: `${commentPath(commentId)}/likes/me` });
}
export async function getSaved(cursor: string | null, signal?: AbortSignal) {
  return (await apiClient.get<PostPage>("/saved", { params: params(cursor), signal })).data;
}
