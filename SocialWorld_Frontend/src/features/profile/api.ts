import { apiClient } from "../../api/client";
import { protectedMediaPath } from "../../lib/safeUrl";

export interface Profile {
  userId: string;
  username: string;
  displayName: string;
  bio: string | null;
  website: string | null;
  location: string | null;
  joinedAtUtc: string;
  /** Counts are null when the viewer may only see the minimal public profile. */
  postCount: number | null;
  followerCount: number | null;
  followingCount: number | null;
  avatarUrl: string | null;
  version: string | null;
  isPrivate: boolean;
  relationship: "self" | "following" | "requested" | "none" | "blocked" | null;
  isRestricted: boolean;
}

export interface ProfileUpdate {
  displayName: string;
  bio: string;
  website: string;
  location: string;
}

export async function getProfile(username: string) {
  const response = await apiClient.get<Profile>(`/profiles/${encodeURIComponent(username)}`);
  return response.data;
}

export async function updateProfile(update: ProfileUpdate, version: string) {
  const response = await apiClient.patch<Profile>("/profiles/me", update, {
    headers: { "If-Match": version },
  });
  return response.data;
}

export async function uploadAvatar(file: File) {
  const body = new FormData();
  body.append("file", file);
  const response = await apiClient.post<Profile>("/profiles/me/avatar", body);
  return response.data;
}

export async function removeAvatar() {
  await apiClient.delete("/profiles/me/avatar");
}

export async function fetchAvatarBlob(avatarUrl: string) {
  const path = protectedMediaPath(avatarUrl);
  if (!path) throw new Error("The profile picture URL is invalid.");
  const response = await apiClient.get<Blob>(path, { responseType: "blob" });
  return response.data;
}
