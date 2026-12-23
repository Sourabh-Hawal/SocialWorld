import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { getExplore, type ExplorePage } from "../features/explore/api";
import { ExplorePage as ExploreScreen } from "../pages/ExplorePage";
import type { Post } from "../features/posts/api";

vi.mock("../features/explore/api", () => ({ getExplore: vi.fn() }));
vi.mock("../features/auth/useAuth", () => ({ useAuth: () => ({ session: { account: { id: "viewer" } } }) }));
vi.mock("../features/posts/usePostMediaPreview", () => ({ usePostMediaPreview: () => "blob:protected-photo" }));
vi.mock("../features/engagement/ReactionBar", () => ({ ReactionBar: () => <div>Post interactions</div> }));

function post(id = "hot"): Post {
  return {
    id, userId: "maya", username: "maya", displayName: "Maya Chen", kind: "image", caption: "A popular public morning",
    location: null, createdAtUtc: "2026-11-23T09:00:00Z", updatedAtUtc: "2026-11-23T09:00:00Z", isArchived: false, version: null,
    media: [{ assetId: "asset", position: 0, altText: null, url: "/api/media/asset", contentType: "image/png", width: 1, height: 1 }],
    hashtags: ["Sunrise"], userTags: [], engagement: { likeCount: 3, commentCount: 0, isLiked: false, isSaved: false },
  };
}

function page(update: Partial<ExplorePage> = {}): ExplorePage {
  return {
    posts: [post()],
    hashtags: [{ name: "Sunrise", postCount: 2 }],
    suggestions: [{ userId: "maya", username: "maya", displayName: "Maya Chen", avatarUrl: null, recentPublicPostCount: 1 }],
    nextCursor: null,
    hasMore: false,
    ...update,
  };
}

function mount() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(<QueryClientProvider client={client}><MemoryRouter initialEntries={["/explore"]}>
    <Routes><Route path="/explore" element={<ExploreScreen />} /><Route path="/profile" element={<p>Profile</p>} /></Routes>
  </MemoryRouter></QueryClientProvider>);
}

describe("explore page", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(getExplore).mockResolvedValue(page());
  });

  it("loads popular posts, trends and suggestions from the explore API", async () => {
    const user = userEvent.setup();
    mount();
    expect(await screen.findByRole("heading", { name: "Discover public posts, trends and people." })).toBeVisible();
    expect(await screen.findByText("A popular public morning")).toBeVisible();
    expect(screen.getByRole("link", { name: "#Sunrise 2 public posts" })).toHaveAttribute("href", "/hashtags/Sunrise");
    expect(screen.getByRole("link", { name: "Maya Chen @maya" })).toHaveAttribute("href", "/people/maya");
    expect(getExplore).toHaveBeenCalledWith(null, expect.anything());
    await user.click(screen.getByRole("button", { name: "Refresh explore" }));
    expect(vi.mocked(getExplore).mock.calls.length).toBeGreaterThan(1);
  });

  it("shows an empty public state when explore has no posts", async () => {
    vi.mocked(getExplore).mockResolvedValue(page({ posts: [], hashtags: [], suggestions: [] }));
    mount();
    expect(await screen.findByText(/no public posts are popular right now/i)).toBeVisible();
  });
});
