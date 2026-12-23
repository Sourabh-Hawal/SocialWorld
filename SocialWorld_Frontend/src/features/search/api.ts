import { apiClient } from "../../api/client";
import type { Post, PostPage } from "../posts/api";

export type SearchType = "users" | "hashtags" | "posts";

export interface SearchUser {
  userId: string;
  username: string;
  displayName: string;
  avatarUrl: string | null;
  isPrivate: boolean;
}

export interface HashtagResult {
  name: string;
  postCount: number;
}

export interface SearchResponse {
  type: SearchType;
  query: string;
  users: SearchUser[];
  hashtags: HashtagResult[];
  posts: Post[];
  nextCursor: string | null;
  hasMore: boolean;
}

export function isSearchType(value: string | null): value is SearchType {
  return value === "users" || value === "hashtags" || value === "posts";
}

export async function getSearch(type: SearchType, query: string, cursor: string | null, signal?: AbortSignal) {
  const response = await apiClient.get<SearchResponse>("/search", {
    params: { type, q: query, limit: 20, ...(cursor ? { cursor } : {}) }, signal,
  });
  return response.data;
}

export async function getHashtagPosts(name: string, cursor: string | null, signal?: AbortSignal) {
  const response = await apiClient.get<PostPage>(`/hashtags/${encodeURIComponent(name)}/posts`, {
    params: { limit: 20, ...(cursor ? { cursor } : {}) }, signal,
  });
  return response.data;
}
