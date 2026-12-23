import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { AuthProvider } from "../features/auth/AuthProvider";
import { setSession } from "../features/auth/memory";
import { approveFollowRequest, getFollowRequests, setPrivateAccount } from "../features/follows/api";
import { getProfile, updateProfile, type Profile } from "../features/profile/api";
import { ProfilePage } from "../pages/ProfilePage";

vi.mock("../features/profile/api", () => ({
  getProfile: vi.fn(),
  updateProfile: vi.fn(),
  uploadAvatar: vi.fn(),
  removeAvatar: vi.fn(),
  fetchAvatarBlob: vi.fn(),
}));
vi.mock("../features/posts/api", () => ({
  createPost: vi.fn(),
  listUserPosts: vi.fn(async () => ({ items: [], nextCursor: null, hasMore: false })),
  fetchPostMediaBlob: vi.fn(),
}));
vi.mock("../features/follows/api", () => ({
  getFollowRequests: vi.fn(),
  approveFollowRequest: vi.fn(),
  declineFollowRequest: vi.fn(),
  setPrivateAccount: vi.fn(),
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
  bio: "Notes from the studio.",
  website: "https://example.com/maya",
  location: "Pune",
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

function renderPage() {
  return render(<MemoryRouter initialEntries={["/profile"]}><AuthProvider><Routes>
    <Route path="/profile" element={<ProfilePage />} />
    <Route path="/settings" element={<p>Settings page</p>} />
    <Route path="/people/:username" element={<p>Person page for opened profile</p>} />
  </Routes></AuthProvider></MemoryRouter>);
}

describe("profile page", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    setSession(session);
    vi.mocked(getProfile).mockResolvedValue(profile);
    vi.mocked(updateProfile).mockResolvedValue({ ...profile, bio: "Quiet notes." });
    vi.mocked(getFollowRequests).mockResolvedValue({ items: [], nextCursor: null, hasMore: false });
    vi.mocked(setPrivateAccount).mockResolvedValue(undefined);
    vi.mocked(approveFollowRequest).mockResolvedValue(undefined);
  });

  it("shows the signed-in profile and saves with its version", async () => {
    const user = userEvent.setup();
    renderPage();

    expect(await screen.findByRole("heading", { name: "Maya Chen" })).toBeInTheDocument();
    expect(screen.getByText("@maya_chen")).toBeInTheDocument();
    expect(screen.queryByText("maya@example.test")).not.toBeInTheDocument();
    expect(screen.getAllByText("0")).toHaveLength(3);
    expect(screen.getByRole("link", { name: /followers/ })).toHaveAttribute("href", "/people/maya_chen/followers");
    expect(screen.getByRole("link", { name: /privacy, theme, and blocked accounts/i })).toHaveAttribute("href", "/settings");
    const bio = screen.getByLabelText("Bio");
    expect(bio).toHaveValue("Notes from the studio.");
    await user.clear(bio);
    await user.type(bio, "Quiet notes.");
    await user.click(screen.getByRole("button", { name: "Save profile" }));

    expect(updateProfile).toHaveBeenCalledWith(
      {
        displayName: "Maya Chen",
        bio: "Quiet notes.",
        website: "https://example.com/maya",
        location: "Pune",
      },
      "version-1",
    );
    expect(await screen.findByText("Profile saved.")).toBeInTheDocument();
  });

  it("stops an unsafe website before calling the API", async () => {
    const user = userEvent.setup();
    renderPage();
    const website = await screen.findByLabelText("Website");
    await user.clear(website);
    await user.type(website, "http://example.com");
    await user.click(screen.getByRole("button", { name: "Save profile" }));

    expect(updateProfile).not.toHaveBeenCalled();
    expect(screen.getByText(/https website/i)).toBeInTheDocument();
  });

  it("makes the account private and approves a waiting request", async () => {
    const user = userEvent.setup();
    vi.mocked(getFollowRequests).mockResolvedValue({
      items: [{ id: "req-1", userId: "u-2", username: "ari_s", displayName: "Ari S", requestedAtUtc: "2026-11-12T09:00:00Z" }],
      nextCursor: null,
      hasMore: false,
    });
    renderPage();

    const toggle = await screen.findByRole("checkbox", { name: "Private account" });
    expect(toggle).not.toBeChecked();
    vi.mocked(getProfile).mockResolvedValue({ ...profile, isPrivate: true });
    await user.click(toggle);
    expect(setPrivateAccount).toHaveBeenCalledWith(true);
    expect(await screen.findByText(/New followers need your approval/)).toBeInTheDocument();
    expect(screen.getByRole("checkbox", { name: "Private account" })).toBeChecked();

    vi.mocked(getProfile).mockResolvedValue({ ...profile, isPrivate: true, followerCount: 1 });
    await user.click(await screen.findByRole("button", { name: "Approve @ari_s" }));
    expect(approveFollowRequest).toHaveBeenCalledWith("req-1");
    expect(await screen.findByRole("link", { name: /1\s*followers/ })).toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Approve @ari_s" })).not.toBeInTheDocument();
  });

  it("opens another person's profile by exact username", async () => {
    const user = userEvent.setup();
    renderPage();
    const field = await screen.findByLabelText("Username");
    await user.type(field, "no");
    await user.click(screen.getByRole("button", { name: "Open profile" }));
    expect(screen.getByText(/3 to 30 letters/)).toBeInTheDocument();

    await user.clear(field);
    await user.type(field, "ari_s");
    await user.click(screen.getByRole("button", { name: "Open profile" }));
    expect(await screen.findByText("Person page for opened profile")).toBeInTheDocument();
  });
});
