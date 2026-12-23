import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { AuthProvider } from "../features/auth/AuthProvider";
import { setSession } from "../features/auth/memory";
import { createPost, listUserPosts, type Post } from "../features/posts/api";
import { getProfile, type Profile } from "../features/profile/api";
import { getFollowRequests, setPrivateAccount } from "../features/follows/api";
import { ProfilePage } from "../pages/ProfilePage";

vi.mock("../features/profile/api", () => ({
  getProfile: vi.fn(),
  updateProfile: vi.fn(),
  uploadAvatar: vi.fn(),
  removeAvatar: vi.fn(),
  fetchAvatarBlob: vi.fn(),
}));
vi.mock("../features/follows/api", () => ({
  getFollowRequests: vi.fn(),
  approveFollowRequest: vi.fn(),
  declineFollowRequest: vi.fn(),
  setPrivateAccount: vi.fn(),
}));
vi.mock("../features/posts/api", () => ({
  createPost: vi.fn(),
  listUserPosts: vi.fn(),
  fetchPostMediaBlob: vi.fn(),
  getPost: vi.fn(),
  updatePost: vi.fn(),
  deletePost: vi.fn(),
  archivePost: vi.fn(),
  restorePost: vi.fn(),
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

const profile: Profile = {
  userId: session.account.id,
  username: "maya_chen",
  displayName: "Maya Chen",
  bio: null,
  website: null,
  location: null,
  joinedAtUtc: "2026-01-15T00:00:00.000Z",
  postCount: 0,
  followerCount: 0,
  followingCount: 0,
  avatarUrl: null,
  version: "version-1",
  isPrivate: false,
  relationship: "self",
  isRestricted: false,
};

const created: Post = {
  id: "7a0f1d3d-8f6f-44f9-ae5e-0c4d46c5f3dc",
  userId: session.account.id,
  username: "maya_chen",
  displayName: "Maya Chen",
  kind: "image",
  caption: "Morning light",
  location: "Pune",
  createdAtUtc: "2026-11-18T10:00:00.000Z",
  updatedAtUtc: "2026-11-18T10:00:00.000Z",
  isArchived: false,
  version: "post-v1",
  media: [{
    assetId: "a10f1d3d-8f6f-44f9-ae5e-0c4d46c5f3dc",
    position: 0,
    altText: null,
    url: "/api/media/a10f1d3d-8f6f-44f9-ae5e-0c4d46c5f3dc",
    contentType: "image/png",
    width: 1,
    height: 1,
  }],
  hashtags: ["Dawn"],
  userTags: [],
};

describe("posts composer", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    setSession(session);
    vi.mocked(getProfile).mockResolvedValue(profile);
    vi.mocked(getFollowRequests).mockResolvedValue({ items: [], nextCursor: null, hasMore: false });
    vi.mocked(setPrivateAccount).mockResolvedValue(undefined);
    vi.mocked(listUserPosts).mockResolvedValue({ items: [], nextCursor: null, hasMore: false });
    vi.mocked(createPost).mockResolvedValue(created);
  });

  it("publishes a selected image through the posts API", async () => {
    const user = userEvent.setup();
    render(<MemoryRouter initialEntries={["/profile"]}><AuthProvider><Routes>
      <Route path="/profile" element={<ProfilePage />} />
    </Routes></AuthProvider></MemoryRouter>);

    const heading = await screen.findByRole("heading", { name: "New post" });
    const composer = heading.closest("form");
    expect(composer).not.toBeNull();
    expect(await screen.findByText(/you have not published a post yet/i)).toBeInTheDocument();
    const form = within(composer!);
    const file = new File([Uint8Array.from([137, 80, 78, 71])], "dawn.png", { type: "image/png" });
    await user.upload(form.getByLabelText("Photos"), file);
    await user.type(form.getByLabelText("Post caption"), "Morning light");
    await user.type(form.getByLabelText("Post location"), "Pune");
    await user.type(form.getByLabelText("Post hashtags"), "Dawn");
    await user.click(form.getByRole("button", { name: "Publish post" }));

    expect(createPost).toHaveBeenCalledWith(expect.objectContaining({
      caption: "Morning light",
      location: "Pune",
      hashtags: ["Dawn"],
    }));
    expect(await screen.findByText("Post published.")).toBeInTheDocument();
  });
});
