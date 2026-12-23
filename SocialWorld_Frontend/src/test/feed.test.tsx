import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { act, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { HomeFeed } from "../features/feed/HomeFeed";
import { getFeed } from "../features/feed/api";
import type { Post, PostPage } from "../features/posts/api";

vi.mock("../features/feed/api", () => ({ getFeed: vi.fn() }));
vi.mock("../features/posts/usePostMediaPreview", () => ({ usePostMediaPreview: () => "blob:protected-photo" }));
vi.mock("../features/engagement/ReactionBar", () => ({ ReactionBar: () => <div>Post interactions</div> }));

function post(id: string, caption: string): Post {
  return { id, userId: "author", username: "maya", displayName: "Maya", kind: "image", caption,
    location: "Pune", createdAtUtc: "2026-11-19T10:00:00Z", updatedAtUtc: "2026-11-19T10:00:00Z", isArchived: false,
    version: "v1", media: [{ assetId: id, url: "/api/media/" + id, position: 0, altText: "Morning light", contentType: "image/png", width: 1, height: 1 }],
    hashtags: ["Dawn"], userTags: [] };
}
const first = post("first", "Newest moment");
const second = post("second", "Earlier moment");
const last = (items: Post[] = []): PostPage => ({ items, nextCursor: null, hasMore: false });

function mount(viewerId = "viewer") {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  const view = render(<QueryClientProvider client={client}><MemoryRouter><HomeFeed viewerId={viewerId} /></MemoryRouter></QueryClientProvider>);
  return { ...view, client };
}

describe("home feed", () => {
  beforeEach(() => { vi.clearAllMocks(); });
  afterEach(() => { vi.unstubAllGlobals(); });

  it("announces loading, then a useful empty state without demo posts", async () => {
    let finish!: (page: PostPage) => void;
    vi.mocked(getFeed).mockReturnValue(new Promise((resolve) => { finish = resolve; }));
    mount();
    expect(screen.getByRole("status")).toHaveTextContent("Loading your feed");
    await act(async () => { finish(last()); });
    expect(await screen.findByRole("heading", { name: /first moment/i })).toBeVisible();
    expect(screen.queryByRole("article")).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: /load more/i })).not.toBeInTheDocument();
  });

  it("retains API order, renders protected media, and follows links to real posts", async () => {
    vi.mocked(getFeed).mockResolvedValue(last([first, second]));
    mount();
    expect(await screen.findByText("Newest moment")).toBeVisible();
    expect(screen.getAllByRole("article").map((item) => item.textContent)).toEqual([
      expect.stringContaining("Newest moment"), expect.stringContaining("Earlier moment"),
    ]);
    expect(screen.getAllByRole("img")[0]).toHaveAttribute("src", "blob:protected-photo");
    expect(screen.getAllByRole("link", { name: /open post/i })[0]).toHaveAttribute("href", "/posts/first");
    expect(screen.getByRole("status")).toHaveTextContent("all caught up");
    expect(screen.queryByRole("button", { name: /like|save/i })).not.toBeInTheDocument();
  });

  it("loads the next cursor, prevents duplicate cards, and ends pagination", async () => {
    vi.mocked(getFeed).mockResolvedValueOnce({ items: [first], nextCursor: "opaque-cursor", hasMore: true })
      .mockResolvedValueOnce(last([first, second]));
    const user = userEvent.setup();
    mount();
    await user.click(await screen.findByRole("button", { name: "Load more posts" }));
    expect(await screen.findByText("Earlier moment")).toBeVisible();
    expect(getFeed).toHaveBeenNthCalledWith(2, "opaque-cursor", expect.any(AbortSignal));
    expect(screen.getAllByRole("article")).toHaveLength(2);
    expect(screen.queryByRole("button", { name: "Load more posts" })).not.toBeInTheDocument();
  });

  it("keeps previous posts after a page failure and retries the same cursor", async () => {
    vi.mocked(getFeed).mockResolvedValueOnce({ items: [first], nextCursor: "retry-cursor", hasMore: true })
      .mockRejectedValueOnce(new Error("offline")).mockResolvedValueOnce(last([second]));
    const user = userEvent.setup();
    mount();
    await user.click(await screen.findByRole("button", { name: "Load more posts" }));
    expect(await screen.findByRole("alert")).toBeVisible();
    expect(screen.getByText("Newest moment")).toBeVisible();
    await user.click(screen.getByRole("button", { name: "Retry loading more" }));
    expect(await screen.findByText("Earlier moment")).toBeVisible();
    expect(getFeed).toHaveBeenNthCalledWith(3, "retry-cursor", expect.any(AbortSignal));
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  it("recovers from an initial failure and refresh discards stale pages", async () => {
    vi.mocked(getFeed).mockRejectedValueOnce(new Error("offline"))
      .mockResolvedValueOnce(last([first])).mockResolvedValueOnce(last());
    const user = userEvent.setup();
    mount();
    await user.click(await screen.findByRole("button", { name: "Retry feed" }));
    expect(await screen.findByText("Newest moment")).toBeVisible();
    await user.click(screen.getByRole("button", { name: "Refresh feed" }));
    expect(await screen.findByRole("heading", { name: /first moment/i })).toBeVisible();
    expect(screen.queryByText("Newest moment")).not.toBeInTheDocument();
    expect(getFeed).toHaveBeenLastCalledWith(null, expect.any(AbortSignal));
  });

  it("automatically loads when the sentinel enters the viewport and disconnects observers", async () => {
    let intersect!: IntersectionObserverCallback;
    const disconnect = vi.fn();
    vi.stubGlobal("IntersectionObserver", class {
      constructor(callback: IntersectionObserverCallback) { intersect = callback; }
      observe = vi.fn();
      disconnect = disconnect;
    });
    vi.mocked(getFeed).mockResolvedValueOnce({ items: [first], nextCursor: "scroll-cursor", hasMore: true })
      .mockResolvedValueOnce(last([second]));
    const view = mount();
    await screen.findByText("Newest moment");
    await waitFor(() => expect(intersect).toBeDefined());
    act(() => { intersect([{ isIntersecting: true } as IntersectionObserverEntry], {} as IntersectionObserver); });
    expect(await screen.findByText("Earlier moment")).toBeVisible();
    view.unmount();
    expect(disconnect).toHaveBeenCalled();
  });

  it("does not reuse another account's cached feed", async () => {
    vi.mocked(getFeed).mockResolvedValueOnce(last([first])).mockResolvedValueOnce(last());
    const view = mount("account-a");
    await screen.findByText("Newest moment");
    view.unmount();
    render(<QueryClientProvider client={view.client}><MemoryRouter><HomeFeed viewerId="account-b" /></MemoryRouter></QueryClientProvider>);
    expect(await screen.findByRole("heading", { name: /first moment/i })).toBeVisible();
    expect(screen.queryByText("Newest moment")).not.toBeInTheDocument();
    expect(getFeed).toHaveBeenCalledTimes(2);
  });

  it("bounds retained pages to ten while allowing continued scrolling", async () => {
    vi.mocked(getFeed).mockImplementation(async (cursor) => {
      const index = cursor ? Number(cursor) : 0;
      return { items: [post(String(index), `Moment ${index}`)], nextCursor: String(index + 1), hasMore: true };
    });
    const user = userEvent.setup();
    mount();
    await screen.findByText("Moment 0");
    for (let index = 1; index <= 11; index++) {
      await user.click(screen.getByRole("button", { name: "Load more posts" }));
      await screen.findByText(`Moment ${index}`);
    }
    expect(screen.getAllByRole("article")).toHaveLength(10);
    expect(screen.queryByText("Moment 0")).not.toBeInTheDocument();
    expect(screen.queryByText("Moment 1")).not.toBeInTheDocument();
    expect(screen.getByText("Moment 2")).toBeVisible();
  });
});
