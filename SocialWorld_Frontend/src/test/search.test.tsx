import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter, Route, Routes, useLocation } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { getHashtagPosts, getSearch, type SearchResponse, type SearchUser } from "../features/search/api";
import { SearchForm } from "../features/search/SearchForm";
import { SearchPage } from "../pages/SearchPage";
import { HashtagPage } from "../pages/HashtagPage";
import type { Post } from "../features/posts/api";

const auth = vi.hoisted(() => ({ id: "viewer" }));
vi.mock("../features/search/api", async (original) => ({ ...await original<typeof import("../features/search/api")>(),
  getSearch: vi.fn(), getHashtagPosts: vi.fn() }));
vi.mock("../features/auth/useAuth", () => ({ useAuth: () => ({ session: { account: { id: auth.id } } }) }));
vi.mock("../features/posts/usePostMediaPreview", () => ({ usePostMediaPreview: () => "blob:protected-photo" }));
vi.mock("../features/engagement/ReactionBar", () => ({ ReactionBar: () => <div>Post interactions</div> }));

const person = (id = "maya", displayName = "Maya Chen"): SearchUser => ({
  userId: id, username: id, displayName, isPrivate: false, avatarUrl: null,
});
const response = (update: Partial<SearchResponse> = {}): SearchResponse => ({
  type: "users", query: "maya", users: [], hashtags: [], posts: [], nextCursor: null, hasMore: false, ...update,
});
function post(id = "moment"): Post {
  return { id, userId: "maya", username: "maya", displayName: "Maya Chen", kind: "image", caption: "A public morning", location: null,
    createdAtUtc: "2026-11-20T09:00:00Z", updatedAtUtc: "2026-11-20T09:00:00Z", isArchived: false, version: null,
    media: [{ assetId: "asset", position: 0, altText: "Quiet morning", url: "/api/media/asset", contentType: "image/png", width: 1, height: 1 }],
    hashtags: ["旅行"], userTags: [], engagement: { likeCount: 0, commentCount: 0, isLiked: false, isSaved: false } };
}
function Location() { const location = useLocation(); return <span data-testid="location">{location.pathname}{location.search}</span>; }
function wrap(client: QueryClient, entry: string, header = false) {
  return <QueryClientProvider client={client}><MemoryRouter initialEntries={[entry]}>
    {header && <SearchForm compact />}<Location /><Routes>
      <Route path="/" element={<p>Home</p>} /><Route path="/search" element={<SearchPage />} />
      <Route path="/hashtags/:tag" element={<HashtagPage />} />
    </Routes>
  </MemoryRouter></QueryClientProvider>;
}
function mount(entry = "/search", header = false) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return { ...render(wrap(client, entry, header)), client };
}

describe("search and hashtag discovery", () => {
  beforeEach(() => {
    vi.resetAllMocks(); auth.id = "viewer";
    vi.mocked(getSearch).mockResolvedValue(response());
    vi.mocked(getHashtagPosts).mockResolvedValue({ items: [], nextCursor: null, hasMore: false });
  });

  it("submits an accessible header search without requesting on every keystroke", async () => {
    vi.mocked(getSearch).mockResolvedValue(response({ users: [person()] }));
    const user = userEvent.setup(); mount("/", true);
    const input = screen.getByRole("searchbox", { name: "Search SocialWorld" });
    await user.type(input, "maya & friends");
    expect(getSearch).not.toHaveBeenCalled();
    await user.type(input, "{Enter}");
    expect(await screen.findByRole("link", { name: "Maya Chen @maya" })).toBeVisible();
    expect(screen.getByTestId("location")).toHaveTextContent("/search?q=maya+%26+friends&type=users");
    expect(getSearch).toHaveBeenCalledWith("users", "maya & friends", null, expect.any(AbortSignal));
  });

  it("keeps a blank page idle until a valid search is submitted", async () => {
    const user = userEvent.setup(); mount();
    expect(screen.getByText(/Search for a name, username/)).toBeVisible();
    await user.type(screen.getByRole("searchbox", { name: "Search terms" }), "maya");
    expect(getSearch).not.toHaveBeenCalled();
    await user.click(screen.getByRole("button", { name: "Search" }));
    expect(await screen.findByText(/No people found/)).toBeVisible();
  });

  it.each(["a", "@a", "ａ".repeat(81)])("rejects canonical queries outside 2–80 units: %s", async (query) => {
    mount(`/search?${new URLSearchParams({ q: query })}`);
    expect(screen.getByRole("alert")).toHaveTextContent("2–80");
    expect(getSearch).not.toHaveBeenCalled();
  });

  it("displays authoritative API validation for Unicode input", async () => {
    vi.mocked(getSearch).mockRejectedValueOnce({ isAxiosError: true,
      response: { status: 400, data: { errors: { q: ["Search with 2 to 80 characters."] } } } });
    mount("/search?q=%E6%97%85%E8%A1%8C%E2%80%8B&type=hashtags");
    expect(await screen.findByRole("alert")).toHaveTextContent("Search with 2 to 80 characters.");
    expect(getSearch).toHaveBeenCalledWith("hashtags", "旅行\u200b", null, expect.any(AbortSignal));
  });

  it("rejects invalid categories without silently searching a different collection", () => {
    mount("/search?q=maya&type=messages");
    expect(screen.getByRole("alert")).toHaveTextContent("Choose People, Hashtags or Public posts");
    expect(getSearch).not.toHaveBeenCalled();
  });

  it("switches categories with the submitted query and links tags to their public collection", async () => {
    vi.mocked(getSearch).mockResolvedValueOnce(response({ users: [{ ...person(), isPrivate: true }] }))
      .mockResolvedValueOnce(response({ type: "hashtags", hashtags: [{ name: "旅行", postCount: 2 }] }));
    const user = userEvent.setup(); mount("/search?q=maya");
    expect(await screen.findByText("Private account")).toBeVisible();
    await user.click(screen.getByRole("link", { name: "Hashtags" }));
    expect(await screen.findByRole("link", { name: "#旅行 2 public posts" })).toHaveAttribute("href", "/hashtags/%E6%97%85%E8%A1%8C");
    expect(screen.queryByText("Maya Chen")).not.toBeInTheDocument();
    expect(getSearch).toHaveBeenLastCalledWith("hashtags", "maya", null, expect.any(AbortSignal));
    expect(screen.getByRole("link", { name: "Hashtags" })).toHaveAttribute("aria-current", "page");
  });

  it("keeps loaded people after a page failure and retries the same opaque cursor", async () => {
    vi.mocked(getSearch).mockResolvedValueOnce(response({ users: [person()], hasMore: true, nextCursor: "cursor-one" }))
      .mockRejectedValueOnce(new Error("offline"))
      .mockResolvedValueOnce(response({ users: [person(), person("ravi", "Ravi")] }));
    const user = userEvent.setup(); mount("/search?q=maya");
    await user.click(await screen.findByRole("button", { name: "Load more results" }));
    expect(await screen.findByRole("alert")).toBeVisible();
    expect(screen.getByRole("link", { name: "Maya Chen @maya" })).toBeVisible();
    await user.click(screen.getByRole("button", { name: "Retry loading more" }));
    expect(await screen.findByRole("link", { name: "Ravi @ravi" })).toBeVisible();
    expect(getSearch).toHaveBeenLastCalledWith("users", "maya", "cursor-one", expect.any(AbortSignal));
    expect(screen.getAllByRole("link", { name: "Maya Chen @maya" })).toHaveLength(1);
    expect(screen.queryByRole("button", { name: "Load more results" })).not.toBeInTheDocument();
  });

  it("recovers from an initial failure and refreshes from the first page", async () => {
    vi.mocked(getSearch).mockRejectedValueOnce(new Error("offline"))
      .mockResolvedValueOnce(response({ users: [person()] })).mockResolvedValueOnce(response());
    const user = userEvent.setup(); mount("/search?q=maya");
    await user.click(await screen.findByRole("button", { name: "Retry search" }));
    expect(await screen.findByRole("link", { name: "Maya Chen @maya" })).toBeVisible();
    await user.click(screen.getByRole("button", { name: "Refresh results" }));
    expect(await screen.findByText(/No people found/)).toBeVisible();
    expect(getSearch).toHaveBeenLastCalledWith("users", "maya", null, expect.any(AbortSignal));
  });

  it("discards the previous submitted query's pages when a new query is searched", async () => {
    vi.mocked(getSearch).mockResolvedValueOnce(response({ users: [person()], hasMore: true, nextCursor: "old-cursor" }))
      .mockResolvedValueOnce(response({ users: [person("ravi", "Ravi")] }));
    const user = userEvent.setup(); mount("/search?q=maya");
    await screen.findByRole("link", { name: "Maya Chen @maya" });
    const input = screen.getByRole("searchbox", { name: "Search terms" });
    await user.clear(input); await user.type(input, "ravi{Enter}");
    expect(await screen.findByRole("link", { name: "Ravi @ravi" })).toBeVisible();
    expect(screen.queryByText("Maya Chen")).not.toBeInTheDocument();
    expect(getSearch).toHaveBeenLastCalledWith("users", "ravi", null, expect.any(AbortSignal));
  });

  it("does not display another account's cached results", async () => {
    vi.mocked(getSearch).mockResolvedValueOnce(response({ users: [person()] })).mockResolvedValueOnce(response());
    const view = mount("/search?q=maya");
    await screen.findByRole("link", { name: "Maya Chen @maya" });
    auth.id = "second-viewer";
    view.rerender(wrap(view.client, "/search?q=maya"));
    expect(await screen.findByText(/No people found/)).toBeVisible();
    expect(screen.queryByText("Maya Chen")).not.toBeInTheDocument();
    expect(getSearch).toHaveBeenCalledTimes(2);
  });

  it("renders public post text safely and links its hashtag to a protected route", async () => {
    vi.mocked(getSearch).mockResolvedValue(response({ type: "posts", posts: [{ ...post(), caption: "<img src=x onerror=alert(1)>" }] }));
    mount("/search?q=morning&type=posts");
    expect(await screen.findByText("<img src=x onerror=alert(1)>")).toBeVisible();
    expect(screen.getAllByRole("img")).toHaveLength(1);
    expect(screen.getByRole("img")).toHaveAttribute("src", "blob:protected-photo");
    expect(screen.getByRole("link", { name: "#旅行" })).toHaveAttribute("href", "/hashtags/%E6%97%85%E8%A1%8C");
    expect(screen.getByRole("link", { name: "Open post by @maya" })).toHaveAttribute("href", "/posts/moment");
  });

  it("loads a decoded Unicode hashtag, retains posts on page errors and retries", async () => {
    vi.mocked(getHashtagPosts).mockResolvedValueOnce({ items: [post()], nextCursor: "tag-cursor", hasMore: true })
      .mockRejectedValueOnce(new Error("offline"))
      .mockResolvedValueOnce({ items: [{ ...post("second"), caption: "Second morning" }], nextCursor: null, hasMore: false });
    const user = userEvent.setup(); mount("/hashtags/%E6%97%85%E8%A1%8C");
    expect(screen.getByRole("heading", { name: "#旅行" })).toBeVisible();
    await user.click(await screen.findByRole("button", { name: "Load more results" }));
    expect(await screen.findByRole("alert")).toBeVisible();
    expect(screen.getByText("A public morning")).toBeVisible();
    await user.click(screen.getByRole("button", { name: "Retry loading more" }));
    expect(await screen.findByText("Second morning")).toBeVisible();
    expect(getHashtagPosts).toHaveBeenLastCalledWith("旅行", "tag-cursor", expect.any(AbortSignal));
  });

  it("shows the same empty message for an unknown or unavailable hashtag", async () => {
    mount("/hashtags/unknown");
    expect(await screen.findByText("No public posts are available with this hashtag.")).toBeVisible();
    expect(screen.queryByRole("article")).not.toBeInTheDocument();
  });

  it("announces loading while a submitted query is unresolved", async () => {
    let finish!: (page: SearchResponse) => void;
    vi.mocked(getSearch).mockReturnValueOnce(new Promise((resolve) => { finish = resolve; }));
    mount("/search?q=maya");
    expect(screen.getByRole("status")).toHaveTextContent("Loading results");
    await act(async () => finish(response()));
    expect(await screen.findByText(/No people found/)).toBeVisible();
  });

  it("bounds retained search pages to ten while permitting further paging", async () => {
    vi.mocked(getSearch).mockImplementation(async (_type, _query, cursor) => {
      const index = Number(cursor ?? 0);
      return response({ users: [person(`person${index}`, `Person ${index}`)], nextCursor: String(index + 1), hasMore: true });
    });
    const user = userEvent.setup(); mount("/search?q=person");
    await screen.findByRole("link", { name: "Person 0 @person0" });
    for (let index = 1; index <= 10; index++) {
      await user.click(screen.getByRole("button", { name: "Load more results" }));
      await screen.findByRole("link", { name: `Person ${index} @person${index}` });
    }
    await waitFor(() => expect(screen.queryByRole("link", { name: "Person 0 @person0" })).not.toBeInTheDocument());
    expect(screen.getAllByRole("link", { name: /^Person / })).toHaveLength(10);
  });
});
