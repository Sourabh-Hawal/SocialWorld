import { apiClient } from "../../api/client";
import { protectedMediaPath } from "../../lib/safeUrl";
import type { Post, PostPage } from "../posts/api";

export async function listReels(cursor: string | null = null, signal?: AbortSignal) {
  return (await apiClient.get<PostPage>("/reels", { params: { limit: 20, ...(cursor ? { cursor } : {}) }, signal })).data;
}

export async function createReel(file: File, caption?: string, location?: string) {
  const body = new FormData();
  body.append("video", file);
  if (caption?.trim()) body.append("caption", caption.trim());
  if (location?.trim()) body.append("location", location.trim());
  return (await apiClient.post<Post>("/reels", body, { timeout: 120_000 })).data;
}

export async function getReel(id: string) {
  return (await apiClient.get<Post>(`/reels/${encodeURIComponent(id)}`)).data;
}

export async function recordReelView(id: string) {
  await apiClient.post(`/reels/${encodeURIComponent(id)}/views`);
}

export async function fetchReelMediaBlob(mediaUrl: string) {
  const path = protectedMediaPath(mediaUrl);
  if (!path) throw new Error("The reel media URL is invalid.");
  return (await apiClient.get<Blob>(path, { responseType: "blob", timeout: 120_000 })).data;
}
