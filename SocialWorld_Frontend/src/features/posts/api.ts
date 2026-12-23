import { apiClient } from "../../api/client";
import { protectedMediaPath } from "../../lib/safeUrl";

export interface PostMedia {
  assetId: string;
  position: number;
  altText: string | null;
  url: string;
  contentType: string;
  width: number | null;
  height: number | null;
  durationSeconds?: number | null;
}

export interface PostTag {
  userId: string;
  username: string;
  displayName: string;
}

export interface Post {
  id: string;
  userId: string;
  username: string;
  displayName: string;
  kind: string;
  caption: string | null;
  location: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  isArchived: boolean;
  version: string | null;
  media: PostMedia[];
  hashtags: string[];
  userTags: PostTag[];
  engagement?: PostEngagement;
  viewCount?: number;
}

export interface PostEngagement {
  likeCount: number;
  commentCount: number;
  isLiked: boolean;
  isSaved: boolean;
}

export interface PostPage {
  items: Post[];
  nextCursor: string | null;
  hasMore: boolean;
}

export interface CreatePostInput {
  files: File[];
  caption?: string;
  location?: string;
  hashtags?: string[];
  taggedUserIds?: string[];
  altTexts?: string[];
}

export interface UpdatePostInput {
  caption: string | null;
  location: string | null;
  hashtags: string[];
  taggedUserIds: string[];
}

export async function createPost(input: CreatePostInput) {
  const body = new FormData();
  for (const file of input.files) body.append("images", file);
  if (input.caption?.trim()) body.append("caption", input.caption.trim());
  if (input.location?.trim()) body.append("location", input.location.trim());
  if (input.hashtags && input.hashtags.length > 0) body.append("hashtags", JSON.stringify(input.hashtags));
  if (input.taggedUserIds && input.taggedUserIds.length > 0) {
    body.append("taggedUserIds", JSON.stringify(input.taggedUserIds));
  }
  for (const alt of input.altTexts ?? []) body.append("altText", alt);
  const response = await apiClient.post<Post>("/posts", body, { timeout: 60_000 });
  return response.data;
}

export async function getPost(postId: string) {
  const response = await apiClient.get<Post>(`/posts/${encodeURIComponent(postId)}`);
  return response.data;
}

export async function listUserPosts(userId: string, cursor?: string | null) {
  const response = await apiClient.get<PostPage>(`/users/${encodeURIComponent(userId)}/posts`, {
    params: cursor ? { cursor } : undefined,
  });
  return response.data;
}

export async function updatePost(postId: string, update: UpdatePostInput, version: string) {
  const response = await apiClient.patch<Post>(`/posts/${encodeURIComponent(postId)}`, update, {
    headers: { "If-Match": version },
  });
  return response.data;
}

export async function deletePost(postId: string) {
  await apiClient.delete(`/posts/${encodeURIComponent(postId)}`);
}

export async function archivePost(postId: string) {
  await apiClient.put(`/posts/${encodeURIComponent(postId)}/archive`);
}

export async function restorePost(postId: string) {
  await apiClient.delete(`/posts/${encodeURIComponent(postId)}/archive`);
}

export async function fetchPostMediaBlob(mediaUrl: string) {
  const path = protectedMediaPath(mediaUrl);
  if (!path) throw new Error("The post media URL is invalid.");
  const response = await apiClient.get<Blob>(path, { responseType: "blob" });
  return response.data;
}
