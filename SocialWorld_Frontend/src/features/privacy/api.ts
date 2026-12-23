import { apiClient } from "../../api/client";
import type { ThemeMode } from "../../app/theme";
import type { FollowPage } from "../follows/api";

export interface AccountSettings {
  isPrivate: boolean;
  theme: ThemeMode;
  version: string;
}

export interface SettingsChange {
  isPrivate?: boolean;
  theme?: ThemeMode;
}

export interface BlockedAccount {
  userId: string;
  username: string;
  displayName: string;
  blockedAtUtc: string;
}

export async function getSettings() {
  const response = await apiClient.get<AccountSettings>("/settings/me");
  return response.data;
}

export async function updateSettings(change: SettingsChange, version: string) {
  const response = await apiClient.patch<AccountSettings>("/settings/me", change, {
    headers: { "If-Match": `"${version}"` },
  });
  return response.data;
}

export async function getBlockedAccounts(cursor?: string | null) {
  const response = await apiClient.get<FollowPage<BlockedAccount>>("/blocks", {
    params: cursor ? { limit: 20, cursor } : { limit: 20 },
  });
  return response.data;
}

export async function blockUser(userId: string) {
  await apiClient.put(`/blocks/${encodeURIComponent(userId)}`);
}

export async function unblockUser(userId: string) {
  await apiClient.delete(`/blocks/${encodeURIComponent(userId)}`);
}
