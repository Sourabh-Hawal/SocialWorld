import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { ReactionBar } from "../features/engagement/ReactionBar";
import { Comments } from "../features/engagement/Comments";
import { createComment, deleteComment, editComment, getComments, getEngagement, getLikes, getSaved,
  setCommentLike, setPostLike, setSaved, type Comment, type Page } from "../features/engagement/api";
import { SavedPage } from "../pages/SavedPage";
import type { Post } from "../features/posts/api";

vi.mock("../features/engagement/api", () => ({
  getEngagement: vi.fn(), getLikes: vi.fn(), setPostLike: vi.fn(), setSaved: vi.fn(), getComments: vi.fn(),
  createComment: vi.fn(), editComment: vi.fn(), deleteComment: vi.fn(), setCommentLike: vi.fn(), getSaved: vi.fn(),
}));
vi.mock("../features/auth/useAuth", () => ({ useAuth: () => ({ session: { account: { id: "viewer" } } }) }));
vi.mock("../features/posts/usePostMediaPreview", () => ({ usePostMediaPreview: () => "blob:protected-photo" }));

const initial = { likeCount: 0, commentCount: 0, isLiked: false, isSaved: false };
const root: Comment = { id: "root", postId: "post", userId: "viewer", username: "maya", displayName: "Maya",
  parentCommentId: null, body: "A thoughtful comment", createdAtUtc: "2026-11-19T10:00:00Z", updatedAtUtc: "2026-11-19T10:00:00Z",
  version: "version-1", isDeleted: false, likeCount: 0, isLiked: false };
const done = <T,>(items: T[] = []): Page<T> => ({ items, nextCursor: null, hasMore: false });
function mount(element: React.ReactNode) {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(<QueryClientProvider client={client}><MemoryRouter>{element}</MemoryRouter></QueryClientProvider>);
}
function savedPost(id: string): Post {
  return { id, userId: "viewer", username: "maya", displayName: "Maya", kind: "image", caption: `Saved moment ${id}`, location: null,
    createdAtUtc: root.createdAtUtc, updatedAtUtc: root.updatedAtUtc, isArchived: false, version: "v1", engagement: { ...initial, isSaved: true },
    media: [], hashtags: [], userTags: [] };
}

describe("post interactions", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(getEngagement).mockResolvedValue(initial);
    vi.mocked(getComments).mockResolvedValue(done([root]));
    vi.mocked(getLikes).mockResolvedValue(done());
    vi.mocked(getSaved).mockResolvedValue(done());
    vi.mocked(setPostLike).mockResolvedValue(undefined); vi.mocked(setSaved).mockResolvedValue(undefined);
    vi.mocked(setCommentLike).mockResolvedValue(undefined); vi.mocked(deleteComment).mockResolvedValue(undefined);
  });

  it("toggles real post likes and saves only after successful writes", async () => {
    const user = userEvent.setup();
    vi.mocked(getEngagement).mockResolvedValueOnce({ ...initial, isLiked: true, likeCount: 1 })
      .mockResolvedValueOnce({ ...initial, isLiked: true, likeCount: 1, isSaved: true });
    mount(<ReactionBar postId="post" viewerId="viewer" initial={initial} />);
    await user.click(screen.getByRole("button", { name: "Like post" }));
    expect(setPostLike).toHaveBeenCalledWith("post", true);
    expect(await screen.findByRole("button", { name: "Like post", pressed: true })).toHaveTextContent("1");
    await user.click(screen.getByRole("button", { name: "Save post" }));
    expect(setSaved).toHaveBeenCalledWith("post", true);
    expect(await screen.findByRole("button", { name: "Save post", pressed: true })).toHaveTextContent("Saved");
  });

  it("keeps reaction state unchanged when a write fails", async () => {
    vi.mocked(setPostLike).mockRejectedValueOnce(new Error("offline"));
    const user = userEvent.setup(); mount(<ReactionBar postId="post" viewerId="viewer" initial={initial} />);
    await user.click(screen.getByRole("button", { name: "Like post" }));
    expect(await screen.findByRole("alert")).toBeVisible();
    expect(screen.getByRole("button", { name: "Like post", pressed: false })).toBeEnabled();
  });

  it("loads the paginated liker list through its opaque cursor", async () => {
    vi.mocked(getLikes).mockResolvedValueOnce({ items: [{ userId: "a", username: "alice", displayName: "Alice", createdAtUtc: root.createdAtUtc }], nextCursor: "likes-cursor", hasMore: true })
      .mockResolvedValueOnce(done([{ userId: "b", username: "bob", displayName: "Bob", createdAtUtc: root.createdAtUtc }]));
    const user = userEvent.setup(); mount(<ReactionBar postId="post" viewerId="viewer" initial={initial} />);
    await user.click(screen.getByRole("button", { name: "View likes" }));
    expect(await screen.findByRole("link", { name: "Alice @alice" })).toHaveAttribute("href", "/people/alice");
    await user.click(screen.getByRole("button", { name: "Load more likes" }));
    expect(await screen.findByRole("link", { name: "Bob @bob" })).toBeVisible();
    expect(getLikes).toHaveBeenLastCalledWith("post", "likes-cursor", expect.any(AbortSignal));
  });

  it("creates a same-post reply through the selected parent", async () => {
    const reply = { ...root, id: "reply", parentCommentId: root.id, body: "A reply" };
    vi.mocked(createComment).mockResolvedValue(reply);
    const user = userEvent.setup(); mount(<Comments postId="post" viewerId="viewer" />);
    await user.click(await screen.findByRole("button", { name: "Reply to @maya" }));
    await user.type(screen.getByRole("textbox", { name: "Your reply" }), "A reply");
    vi.mocked(getComments).mockResolvedValue(done([reply, root]));
    await user.click(screen.getByRole("button", { name: "Post reply" }));
    expect(createComment).toHaveBeenCalledWith("post", "A reply", "root");
    expect(await screen.findByText("A reply", { exact: true })).toBeVisible();
    expect(screen.getByRole("textbox", { name: "Your comment" })).toHaveValue("");
  });

  it("edits an owned comment using its current row version", async () => {
    const changed = { ...root, body: "Updated comment", version: "version-2" };
    vi.mocked(editComment).mockResolvedValue(changed);
    const user = userEvent.setup(); mount(<Comments postId="post" viewerId="viewer" />);
    await user.click(await screen.findByRole("button", { name: "Edit comment" }));
    const input = screen.getByRole("textbox", { name: "Edit comment" }); await user.clear(input); await user.type(input, "Updated comment");
    vi.mocked(getComments).mockResolvedValue(done([changed]));
    await user.click(screen.getByRole("button", { name: "Save comment" }));
    expect(editComment).toHaveBeenCalledWith("root", "Updated comment", "version-1");
    expect(await screen.findByText("Updated comment", { exact: true })).toBeVisible();
  });

  it("preserves an edit draft on a stale-version failure", async () => {
    vi.mocked(editComment).mockRejectedValueOnce({ isAxiosError: true, response: { status: 412, data: {} } });
    const user = userEvent.setup(); mount(<Comments postId="post" viewerId="viewer" />);
    await user.click(await screen.findByRole("button", { name: "Edit comment" }));
    const input = screen.getByRole("textbox", { name: "Edit comment" }); await user.clear(input); await user.type(input, "Keep this draft");
    await user.click(screen.getByRole("button", { name: "Save comment" }));
    expect(await screen.findByRole("alert")).toHaveTextContent("This comment changed");
    expect(input).toHaveValue("Keep this draft");
  });

  it("deletes an owned parent while preserving its visible reply", async () => {
    const reply = { ...root, id: "reply", userId: "other", username: "other", parentCommentId: root.id, body: "Reply stays" };
    vi.mocked(getComments).mockResolvedValue(done([reply, root]));
    const user = userEvent.setup(); mount(<Comments postId="post" viewerId="viewer" />);
    await screen.findByText("Reply stays");
    vi.mocked(getComments).mockResolvedValue(done([reply, { ...root, body: null, userId: null, username: null, displayName: null, version: null, isDeleted: true }]));
    await user.click(screen.getByRole("button", { name: "Delete comment" }));
    expect(deleteComment).toHaveBeenCalledWith("root");
    expect(await screen.findByText("Comment unavailable.")).toBeVisible();
    expect(screen.getByText("Reply stays")).toBeVisible();
    expect(screen.queryByRole("button", { name: "Delete comment" })).not.toBeInTheDocument();
  });

  it("likes a comment and refreshes its server count", async () => {
    const user = userEvent.setup(); mount(<Comments postId="post" viewerId="viewer" />);
    await screen.findByText(root.body!);
    vi.mocked(getComments).mockResolvedValue(done([{ ...root, isLiked: true, likeCount: 1 }]));
    await user.click(screen.getByRole("button", { name: "Like comment by @maya" }));
    expect(setCommentLike).toHaveBeenCalledWith("root", true);
    expect(await screen.findByRole("button", { name: "Like comment by @maya", pressed: true })).toHaveTextContent("1");
  });

  it("retains loaded comments on page errors and retries the same cursor", async () => {
    vi.mocked(getComments).mockResolvedValueOnce({ items: [root], nextCursor: "comments-cursor", hasMore: true })
      .mockRejectedValueOnce(new Error("offline")).mockResolvedValueOnce(done([{ ...root, id: "older", userId: "other", body: "Earlier comment" }]));
    const user = userEvent.setup(); mount(<Comments postId="post" viewerId="viewer" />);
    await user.click(await screen.findByRole("button", { name: "Load more comments" }));
    expect(await screen.findByRole("alert")).toBeVisible(); expect(screen.getByText(root.body!)).toBeVisible();
    await user.click(screen.getByRole("button", { name: "Retry comments" }));
    expect(await screen.findByText("Earlier comment")).toBeVisible();
    expect(getComments).toHaveBeenLastCalledWith("post", "comments-cursor", expect.any(AbortSignal));
    expect(within(screen.getByText("Earlier comment").closest("li")!).queryByRole("button", { name: "Edit comment" })).not.toBeInTheDocument();
  });

  it("shows an owner-only saved empty state", async () => {
    mount(<SavedPage />);
    expect(await screen.findByText(/no saved posts yet/i)).toBeVisible();
    expect(screen.getByText("Only you")).toBeVisible();
  });

  it("renders comment markup as text without executing user HTML", async () => {
    vi.mocked(getComments).mockResolvedValue(done([{ ...root, body: "<script>alert('unsafe')</script>" }]));
    const view = mount(<Comments postId="post" viewerId="viewer" />);
    expect(await screen.findByText("<script>alert('unsafe')</script>")).toBeVisible();
    expect(view.container.querySelector("script")).toBeNull();
  });

  it("keeps archived interactions read-only", async () => {
    mount(<><ReactionBar postId="post" viewerId="viewer" initial={initial} readOnly /><Comments postId="post" viewerId="viewer" readOnly /></>);
    await screen.findByText(root.body!);
    expect(screen.getByRole("button", { name: "Like post" })).toBeDisabled();
    expect(screen.getByRole("button", { name: "Save post" })).toBeDisabled();
    expect(screen.queryByRole("textbox", { name: "Your comment" })).not.toBeInTheDocument();
    expect(screen.queryByRole("button", { name: "Edit comment" })).not.toBeInTheDocument();
  });

  it("paginates saved posts and removes unsaved posts after server refresh", async () => {
    const first = savedPost("one"); const second = savedPost("two");
    vi.mocked(getSaved).mockResolvedValueOnce({ items: [first], nextCursor: "saved-cursor", hasMore: true })
      .mockResolvedValueOnce(done([second]));
    const user = userEvent.setup(); mount(<SavedPage />);
    await user.click(await screen.findByRole("button", { name: "Load more saved posts" }));
    expect(await screen.findByText("Saved moment two")).toBeVisible();
    expect(getSaved).toHaveBeenLastCalledWith("saved-cursor", expect.any(AbortSignal));
    vi.mocked(getSaved).mockResolvedValue(done());
    vi.mocked(getEngagement).mockResolvedValue(initial);
    const card = screen.getByText("Saved moment one").closest("article")!;
    await user.click(within(card).getByRole("button", { name: "Save post" }));
    expect(setSaved).toHaveBeenCalledWith("one", false);
    expect(await screen.findByText(/no saved posts yet/i)).toBeVisible();
  });
});
