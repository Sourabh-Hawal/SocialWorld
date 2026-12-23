import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { fireEvent, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { ReelsPage } from "../pages/ReelsPage";
import type { Post } from "../features/posts/api";

vi.mock("../features/auth/useAuth", () => ({ useAuth: () => ({ session: { account: { id: "viewer-1" } } }) }));
vi.mock("../features/reels/useReelMediaPreview", () => ({ useReelMediaPreview: () => "blob:reel-preview" }));
vi.mock("../features/reels/api", () => ({ listReels: vi.fn(), createReel: vi.fn(), recordReelView: vi.fn() }));
vi.mock("../features/engagement/ReactionBar", () => ({ ReactionBar: () => <div>reactions</div> }));
vi.mock("../features/engagement/Comments", () => ({ Comments: () => <div>comments</div> }));

import { createReel, listReels, recordReelView } from "../features/reels/api";

const reel: Post = {
  id: "reel-1", userId: "owner-1", username: "mira", displayName: "Mira Vale", kind: "reel",
  caption: "A small moment", location: null, createdAtUtc: "2026-11-27T08:00:00.000Z", updatedAtUtc: "2026-11-27T08:00:00.000Z",
  isArchived: false, version: null, media: [{ assetId: "asset-1", position: 0, altText: null, url: "/api/media/asset-1", contentType: "video/mp4", width: null, height: null, durationSeconds: 12 }], hashtags: [], userTags: [], engagement: { likeCount: 0, commentCount: 0, isLiked: false, isSaved: false }, viewCount: 0,
};

function mount() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(<QueryClientProvider client={client}><MemoryRouter><ReelsPage /></MemoryRouter></QueryClientProvider>);
}

describe("reels page", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(listReels).mockResolvedValue({ items: [reel], nextCursor: null, hasMore: false });
    vi.mocked(createReel).mockResolvedValue({ ...reel, id: "reel-2", userId: "viewer-1" });
    vi.mocked(recordReelView).mockResolvedValue(undefined);
  });

  it("renders the protected video player and records a distinct play view", async () => {
    mount();
    expect(await screen.findByRole("article", { name: "Reel by @mira" })).toBeVisible();
    const video = screen.getByRole("article", { name: "Reel by @mira" }).querySelector("video");
    expect(video).not.toBeNull();
    fireEvent.play(video!);
    await waitFor(() => expect(recordReelView).toHaveBeenCalledWith("reel-1"));
  });

  it("validates an upload and sends the caption to the API", async () => {
    const user = userEvent.setup();
    mount();
    const file = new File([Uint8Array.from([0, 1, 2])], "clip.mp4", { type: "video/mp4" });
    await user.upload(screen.getByLabelText("Reel video"), file);
    await user.type(screen.getByLabelText("Caption"), "A new clip");
    await user.click(screen.getByRole("button", { name: "Publish reel" }));
    await waitFor(() => expect(vi.mocked(createReel)).toHaveBeenCalledWith(file, "A new clip"));
    expect(await screen.findByRole("status")).toHaveTextContent("Reel published.");
  });
});
