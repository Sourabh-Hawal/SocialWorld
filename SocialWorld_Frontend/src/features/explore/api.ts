import { apiClient } from "../../api/client";
import type { Post } from "../posts/api";
import type { HashtagResult } from "../search/api";

export interface ExploreSuggestion {
  userId: string;
  username: string;
  displayName: string;
  avatarUrl: string | null;
  recentPublicPostCount: number;
}

export interface ExplorePage {
  posts: Post[];
  hashtags: HashtagResult[];
  suggestions: ExploreSuggestion[];
  nextCursor: string | null;
  hasMore: boolean;
}

export async function getExplore(cursor: string | null, signal?: AbortSignal) {
  const response = await apiClient.get<ExplorePage>("/explore", {
    params: { limit: 20, ...(cursor ? { cursor } : {}) },
    signal,
  });
  return response.data;
}
