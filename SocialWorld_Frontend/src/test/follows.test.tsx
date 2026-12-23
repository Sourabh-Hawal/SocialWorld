import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { AxiosError, AxiosHeaders } from "axios";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { AuthProvider } from "../features/auth/AuthProvider";
import { setSession } from "../features/auth/memory";
import { followUser, getFollowList, unfollowUser } from "../features/follows/api";
import { getProfile, type Profile } from "../features/profile/api";
import { FollowListPage } from "../pages/FollowListPage";
import { PersonPage } from "../pages/PersonPage";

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
  getFollowList: vi.fn(),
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

function notFound() {
  return new AxiosError("Not found", "ERR_BAD_REQUEST", undefined, undefined, {
    status: 404,
    statusText: "Not Found",
    headers: {},
    config: { headers: new AxiosHeaders() },
    data: { status: 404, title: "Account was not found." },
  });
}

function renderAt(path: string) {
  return render(<MemoryRouter initialEntries={[path]}><AuthProvider><Routes>
    <Route path="/profile" element={<p>Own profile page</p>} />
    <Route path="/people/:username" element={<PersonPage />} />
    <Route path="/people/:username/followers" element={<FollowListPage kind="followers" />} />
    <Route path="/people/:username/following" element={<FollowListPage kind="following" />} />
  </Routes></AuthProvider></MemoryRouter>);
}

describe("follow pages", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    setSession(session);
  });

  it("follows and unfollows a public account", async () => {
    const user = userEvent.setup();
    vi.mocked(getProfile).mockResolvedValueOnce(ari)
      .mockResolvedValueOnce({ ...ari, relationship: "following", followerCount: 4 })
      .mockResolvedValueOnce({ ...ari, relationship: "none", followerCount: 3 });
    vi.mocked(followUser).mockResolvedValue({ userId: ari.userId, status: "following" });
    vi.mocked(unfollowUser).mockResolvedValue(undefined);
    renderAt("/people/ari_s");

    await user.click(await screen.findByRole("button", { name: "Follow" }));
    expect(followUser).toHaveBeenCalledWith(ari.userId);
    expect(await screen.findByRole("link", { name: /4\s*followers/ })).toHaveAttribute("href", "/people/ari_s/followers");
    await user.click(screen.getByRole("button", { name: "Unfollow" }));
    expect(unfollowUser).toHaveBeenCalledWith(ari.userId);
    expect(await screen.findByRole("button", { name: "Follow" })).toBeInTheDocument();
  });

  it("shows a pending request on a private account and lets the requester cancel it", async () => {
    const user = userEvent.setup();
    vi.mocked(getProfile).mockResolvedValueOnce({
      ...ari, isPrivate: true, isRestricted: true, relationship: "requested",
      bio: null, postCount: null, followerCount: null, followingCount: null, version: null,
    }).mockResolvedValueOnce({
      ...ari, isPrivate: true, isRestricted: true, relationship: "none",
      bio: null, postCount: null, followerCount: null, followingCount: null, version: null,
    });
    vi.mocked(unfollowUser).mockResolvedValue(undefined);
    renderAt("/people/ari_s");

    expect(await screen.findByText("Request sent")).toBeInTheDocument();
    expect(screen.getByText(/This account is private/)).toBeInTheDocument();
    expect(screen.queryByRole("link", { name: /followers/ })).not.toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: "Cancel request" }));
    expect(unfollowUser).toHaveBeenCalledWith(ari.userId);
    expect(await screen.findByRole("button", { name: "Follow" })).toBeInTheDocument();
  });

  it("sends people to their own profile", async () => {
    renderAt("/people/Maya_Chen");
    expect(await screen.findByText("Own profile page")).toBeInTheDocument();
    expect(getProfile).not.toHaveBeenCalled();
  });

  it("explains a missing account", async () => {
    vi.mocked(getProfile).mockRejectedValue(notFound());
    renderAt("/people/nobody_here");
    expect(await screen.findByRole("heading", { name: "Profile not found" })).toBeInTheDocument();
  });

  it("pages through a follower list and hides a private list", async () => {
    const user = userEvent.setup();
    vi.mocked(getProfile).mockResolvedValue(ari);
    vi.mocked(getFollowList)
      .mockResolvedValueOnce({
        items: [{ userId: "a", username: "first_one", displayName: "First One", followedAtUtc: "2026-11-12T09:00:00Z" }],
        nextCursor: "next-page",
        hasMore: true,
      })
      .mockResolvedValueOnce({
        items: [{ userId: "b", username: "second_one", displayName: "Second One", followedAtUtc: "2026-11-11T09:00:00Z" }],
        nextCursor: null,
        hasMore: false,
      });
    const view = renderAt("/people/ari_s/followers");

    expect(await screen.findByRole("link", { name: /First One/ })).toHaveAttribute("href", "/people/first_one");
    await user.click(screen.getByRole("button", { name: "Show more" }));
    expect(getFollowList).toHaveBeenLastCalledWith(ari.userId, "followers", "next-page");
    expect(await screen.findByRole("link", { name: /Second One/ })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Show more" })).not.toBeInTheDocument();
    view.unmount();

    vi.mocked(getFollowList).mockRejectedValueOnce(notFound());
    renderAt("/people/ari_s/following");
    expect(await screen.findByText(/This list is private/)).toBeInTheDocument();
  });
});
