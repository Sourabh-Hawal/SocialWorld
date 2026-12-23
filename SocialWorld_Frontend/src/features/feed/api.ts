import { apiClient } from "../../api/client";
import type { PostPage } from "../posts/api";

export const feedLimit = 20;

export async function getFeed(cursor: string | null, signal?: AbortSignal) {
  const response = await apiClient.get<PostPage>("/feed", {
    params: { limit: feedLimit, ...(cursor ? { cursor } : {}) }, signal,
  });
  return response.data;
}
