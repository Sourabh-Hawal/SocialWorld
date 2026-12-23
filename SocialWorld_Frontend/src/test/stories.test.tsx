import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { MemoryRouter } from "react-router-dom";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { StoriesPage } from "../pages/StoriesPage";
import type { Story } from "../features/stories/api";

vi.mock("../features/auth/useAuth", () => ({
  useAuth: () => ({ session: { account: { id: "viewer-1" } } }),
}));
vi.mock("../features/stories/useStoryMediaPreview", () => ({
  useStoryMediaPreview: () => "blob:story-preview",
}));
vi.mock("../features/stories/api", () => ({
  createStory: vi.fn(),
  deleteStory: vi.fn(),
  listStories: vi.fn(),
  listStoryViewers: vi.fn(),
  markStoryViewed: vi.fn(),
  fetchStoryMediaBlob: vi.fn(),
}));

import { createStory, deleteStory, listStories, listStoryViewers, markStoryViewed } from "../features/stories/api";

const story: Story = {
  id: "story-1",
  userId: "owner-1",
  username: "mira_vale",
  displayName: "Mira Vale",
  createdAtUtc: "2026-11-25T08:00:00.000Z",
  expiresAtUtc: "2099-11-26T08:00:00.000Z",
  media: [{ assetId: "asset-1", kind: "image", url: "/api/media/asset-1", contentType: "image/png", byteLength: 4, width: 1, height: 1, durationSeconds: null }],
  viewerCount: 0,
  hasViewed: false,
};

function mount() {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  return render(<QueryClientProvider client={client}><MemoryRouter><StoriesPage /></MemoryRouter></QueryClientProvider>);
}

describe("stories page", () => {
  beforeEach(() => {
    vi.resetAllMocks();
    vi.mocked(listStories).mockResolvedValue({ items: [story], nextCursor: null, hasMore: false });
    vi.mocked(createStory).mockResolvedValue({ ...story, id: "story-2", userId: "viewer-1", username: "viewer", displayName: "Viewer" });
    vi.mocked(markStoryViewed).mockResolvedValue(undefined);
    vi.mocked(deleteStory).mockResolvedValue(undefined);
    vi.mocked(listStoryViewers).mockResolvedValue({ items: [{ userId: "viewer-2", username: "viewer_two", displayName: "Viewer Two", viewedAtUtc: "2026-11-25T09:00:00.000Z" }], nextCursor: null, hasMore: false });
  });

  it("shows active stories and records a distinct view", async () => {
    const user = userEvent.setup();
    mount();
    expect(await screen.findByRole("article", { name: "Story by @mira_vale" })).toBeVisible();
    await user.click(screen.getByRole("button", { name: "Mark as viewed" }));
    await waitFor(() => expect(markStoryViewed).toHaveBeenCalledWith("story-1"));
    expect(await screen.findByText("Viewed", { selector: "span" })).toBeVisible();
  });

  it("uploads one bounded story media file", async () => {
    const user = userEvent.setup();
    mount();
    const file = new File([Uint8Array.from([137, 80, 78, 71])], "moment.png", { type: "image/png" });
    await user.upload(screen.getByLabelText("Story media"), file);
    await user.click(screen.getByRole("button", { name: "Publish story" }));
    await waitFor(() => expect(vi.mocked(createStory).mock.calls[0]?.[0]).toBe(file));
    expect(await screen.findByRole("status")).toHaveTextContent(/story published/i);
  });
});
