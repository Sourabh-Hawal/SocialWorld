import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { ThemeProvider } from "../app/ThemeProvider";
import { AuthProvider } from "../features/auth/AuthProvider";
import { setSession } from "../features/auth/memory";
import { blockUser, getBlockedAccounts, getSettings, unblockUser, updateSettings } from "../features/privacy/api";
import { getProfile, type Profile } from "../features/profile/api";
import { PersonPage } from "../pages/PersonPage";
import { SettingsPage } from "../pages/SettingsPage";

vi.mock("../features/profile/api", () => ({
  getProfile: vi.fn(),
  fetchAvatarBlob: vi.fn(),
}));
vi.mock("../features/posts/api", () => ({
  listUserPosts: vi.fn(async () => ({ items: [], nextCursor: null, hasMore: false })),
  fetchPostMediaBlob: vi.fn(),
}));
vi.mock("../features/follows/api", () => ({
  followUser: vi.fn(),
  unfollowUser: vi.fn(),
}));
vi.mock("../features/privacy/api", () => ({
  getSettings: vi.fn(),
  updateSettings: vi.fn(),
  getBlockedAccounts: vi.fn(),
  blockUser: vi.fn(),
  unblockUser: vi.fn(),
}));

const session = {
  accessToken: "memory-token",
  expiresAtUtc: "2099-01-01T00:00:00.000Z",
  account: {
    id: "2e9f1d3d-8f6f-44f9-ae5e-0c4d46c5f3dc",
    username: "maya_chen",
    email: "maya@example.test",
    displayName: "Maya Chen",
    emailConfirmed: true,
    role: "User",
  },
};

const ari: Profile = {
  userId: "7b0c0f55-3c1a-4f0e-9b59-2d7a1c4e8f10",
  username: "ari_s",
  displayName: "Ari S",
  bio: "Colors and maps.",
  website: null,
  location: null,
  joinedAtUtc: "2026-02-01T00:00:00.000Z",
  postCount: 0,
  followerCount: 3,
  followingCount: 5,
  avatarUrl: null,
  version: "v",
  isPrivate: false,
  relationship: "none",
  isRestricted: false,
};

function renderPerson(path = "/people/ari_s") {
  return render(<MemoryRouter initialEntries={[path]}><AuthProvider><Routes>
    <Route path="/people/:username" element={<PersonPage />} />
  </Routes></AuthProvider></MemoryRouter>);
}

function renderSettings() {
  return render(<ThemeProvider><MemoryRouter initialEntries={["/settings"]}><AuthProvider><Routes>
    <Route path="/settings" element={<SettingsPage />} />
    <Route path="/profile" element={<p>Own profile page</p>} />
  </Routes></AuthProvider></MemoryRouter></ThemeProvider>);
}

describe("privacy pages", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    setSession(session);
  });

  it("blocks an account after confirmation and can unblock it", async () => {
    const user = userEvent.setup();
    vi.mocked(getProfile).mockResolvedValueOnce(ari)
      .mockResolvedValueOnce({
        ...ari, relationship: "blocked", isRestricted: true, bio: null,
        postCount: null, followerCount: null, followingCount: null, version: null,
      })
      .mockResolvedValueOnce(ari);
    vi.mocked(blockUser).mockResolvedValue(undefined);
    vi.mocked(unblockUser).mockResolvedValue(undefined);
    renderPerson();

    await user.click(await screen.findByRole("button", { name: "Block" }));
    await user.click(screen.getByRole("button", { name: "Confirm block" }));
    expect(blockUser).toHaveBeenCalledWith(ari.userId);
    expect(await screen.findByText(/You blocked this account/)).toBeInTheDocument();
    expect(screen.queryByText("Colors and maps.")).not.toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: "Unblock" }));
    expect(unblockUser).toHaveBeenCalledWith(ari.userId);
    expect(await screen.findByRole("button", { name: "Follow" })).toBeInTheDocument();
  });

  it("hides private details from unauthorized viewers", async () => {
    vi.mocked(getProfile).mockResolvedValue({
      ...ari,
      isPrivate: true,
      isRestricted: true,
      relationship: "none",
      bio: null,
      postCount: null,
      followerCount: null,
      followingCount: null,
      version: null,
    });
    renderPerson();
    expect(await screen.findByText(/This account is private/)).toBeInTheDocument();
    expect(screen.queryByText("Colors and maps.")).not.toBeInTheDocument();
    expect(screen.queryByRole("link", { name: /followers/ })).not.toBeInTheDocument();
    expect(screen.queryByText(/^\d+\s*followers$/)).not.toBeInTheDocument();
  });

  it("saves privacy and theme settings with a current version", async () => {
    const user = userEvent.setup();
    vi.mocked(getSettings).mockResolvedValue({ isPrivate: false, theme: "system", version: "v1" });
    vi.mocked(getBlockedAccounts).mockResolvedValue({ items: [], nextCursor: null, hasMore: false });
    vi.mocked(updateSettings).mockResolvedValue({ isPrivate: true, theme: "dark", version: "v2" });
    renderSettings();

    await user.click(await screen.findByRole("checkbox", { name: "Private account" }));
    await user.click(screen.getByRole("radio", { name: "Dark" }));
    await user.click(screen.getByRole("button", { name: "Save settings" }));
    expect(updateSettings).toHaveBeenCalledWith({ isPrivate: true, theme: "dark" }, "v1");
    expect(await screen.findByText(/Settings saved/)).toBeInTheDocument();
    await waitFor(() => expect(document.documentElement.dataset.theme).toBe("dark"));
  });

  it("lists blocked accounts and unblocks them", async () => {
    const user = userEvent.setup();
    vi.mocked(getSettings).mockResolvedValue({ isPrivate: false, theme: "system", version: "v1" });
    vi.mocked(getBlockedAccounts).mockResolvedValue({
      items: [{ userId: ari.userId, username: ari.username, displayName: ari.displayName, blockedAtUtc: "2026-11-17T00:00:00Z" }],
      nextCursor: null,
      hasMore: false,
    });
    vi.mocked(unblockUser).mockResolvedValue(undefined);
    renderSettings();

    expect(await screen.findByText("@ari_s")).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: "Unblock @ari_s" }));
    expect(unblockUser).toHaveBeenCalledWith(ari.userId);
    await waitFor(() => expect(screen.queryByText("@ari_s")).not.toBeInTheDocument());
  });
});
