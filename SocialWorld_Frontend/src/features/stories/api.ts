import { apiClient } from "../../api/client";
import { protectedMediaPath } from "../../lib/safeUrl";

export interface StoryMedia {
  assetId: string;
  kind: "image" | "video" | string;
  url: string;
  contentType: string;
  byteLength: number;
  width: number | null;
  height: number | null;
  durationSeconds: number | null;
}

export interface Story {
  id: string;
  userId: string;
  username: string;
  displayName: string;
  createdAtUtc: string;
  expiresAtUtc: string;
  media: StoryMedia[];
  viewerCount: number;
  hasViewed: boolean;
}

export interface StoryViewer {
  userId: string;
  username: string;
  displayName: string;
  viewedAtUtc: string;
}

export interface StoryPage<T> {
  items: T[];
  nextCursor: string | null;
  hasMore: boolean;
}

function pageParams(cursor: string | null, limit = 20) {
  return cursor ? { limit, cursor } : { limit };
}

export async function listStories(cursor: string | null = null, signal?: AbortSignal) {
  const response = await apiClient.get<StoryPage<Story>>("/stories", {
    params: pageParams(cursor),
    signal,
  });
  return response.data;
}

export async function createStory(file: File) {
  const body = new FormData();
  body.append("file", file);
  const response = await apiClient.post<Story>("/stories", body, { timeout: 90_000 });
  return response.data;
}

export async function getStory(storyId: string) {
  const response = await apiClient.get<Story>(`/stories/${encodeURIComponent(storyId)}`);
  return response.data;
}

export async function deleteStory(storyId: string) {
  await apiClient.delete(`/stories/${encodeURIComponent(storyId)}`);
}

export async function markStoryViewed(storyId: string) {
  await apiClient.put(`/stories/${encodeURIComponent(storyId)}/views/me`);
}

export async function listStoryViewers(storyId: string, cursor: string | null = null, signal?: AbortSignal) {
  const response = await apiClient.get<StoryPage<StoryViewer>>(
    `/stories/${encodeURIComponent(storyId)}/viewers`,
    { params: pageParams(cursor), signal },
  );
  return response.data;
}

export async function fetchStoryMediaBlob(mediaUrl: string) {
  const path = protectedMediaPath(mediaUrl);
  if (!path) throw new Error("The story media URL is invalid.");
  const response = await apiClient.get<Blob>(path, { responseType: "blob" });
  return response.data;
}
