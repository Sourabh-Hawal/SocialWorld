import { useEffect, useMemo, useState, type FormEvent } from "react";
import { useInfiniteQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { getApiErrorMessage } from "../api/client";
import { useAuth } from "../features/auth/useAuth";
import {
  createStory,
  deleteStory,
  listStories,
  listStoryViewers,
  markStoryViewed,
  type Story,
  type StoryViewer,
} from "../features/stories/api";
import { useStoryMediaPreview } from "../features/stories/useStoryMediaPreview";
import styles from "../features/stories/Stories.module.css";
import { validateUploadFile } from "../lib/fileValidation";

const maxBytes = 50 * 1024 * 1024;
const storyTypes = ["image/jpeg", "image/png", "video/mp4", "video/webm"] as const;

function formatRemaining(expiresAtUtc: string, now: number) {
  const seconds = Math.max(0, Math.floor((new Date(expiresAtUtc).valueOf() - now) / 1000));
  const hours = Math.floor(seconds / 3600);
  const minutes = Math.floor((seconds % 3600) / 60);
  if (hours > 0) return `${hours}h ${minutes}m left`;
  return `${minutes}m left`;
}

function formatTime(value: string) {
  const date = new Date(value);
  return Number.isNaN(date.valueOf()) ? "" : date.toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" });
}

function StoryMediaView({ story }: { story: Story }) {
  const media = story.media[0];
  const preview = useStoryMediaPreview(media?.url);
  if (!media) return <div className={styles.mediaFrame}><p className={styles.mediaPlaceholder}>Media unavailable.</p></div>;
  return <div className={styles.mediaFrame} aria-label="Story media">
    {preview
      ? media.kind === "video"
        ? <video className={styles.media} src={preview} controls playsInline preload="metadata" />
        : <img className={styles.media} src={preview} alt={`Story by @${story.username}`} loading="lazy" decoding="async" />
      : <p className={styles.mediaPlaceholder} role="status">Loading story media.</p>}
  </div>;
}

function StoryViewers({ storyId }: { storyId: string }) {
  const [viewers, setViewers] = useState<StoryViewer[]>([]);
  const [cursor, setCursor] = useState<string | null>(null);
  const [opened, setOpened] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");

  async function load(nextCursor: string | null = null) {
    setLoading(true);
    setError("");
    try {
      const page = await listStoryViewers(storyId, nextCursor);
      setViewers((current) => nextCursor ? [...current, ...page.items] : page.items);
      setCursor(page.nextCursor);
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason));
    } finally {
      setLoading(false);
    }
  }

  return <details className={styles.viewers} onToggle={(event) => {
    const next = event.currentTarget.open;
    setOpened(next);
    if (next && viewers.length === 0 && !loading) void load();
  }}>
    <summary>View viewers</summary>
    {opened && <>
      {loading && <p className={styles.status} role="status">Loading viewers.</p>}
      {error && <p className={styles.error} role="alert">{error}</p>}
      {!loading && !error && viewers.length === 0 && <p className={styles.hint}>No one has viewed this story yet.</p>}
      {viewers.length > 0 && <ul className={styles.viewerList}>{viewers.map((viewer) => <li key={viewer.userId}><span><strong>{viewer.displayName}</strong> @{viewer.username}</span><time dateTime={viewer.viewedAtUtc}>{formatTime(viewer.viewedAtUtc)}</time></li>)}</ul>}
      {cursor && <button className={styles.button} type="button" onClick={() => void load(cursor)} disabled={loading}>Load more viewers</button>}
    </>}
  </details>;
}

function StoryCard({ story, viewerId, now, onViewed, onDeleted }: {
  story: Story;
  viewerId: string;
  now: number;
  onViewed: (story: Story) => void;
  onDeleted: (story: Story) => void;
}) {
  const owner = story.userId === viewerId;
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const remaining = formatRemaining(story.expiresAtUtc, now);

  async function view() {
    if (owner || story.hasViewed || busy) return;
    setBusy(true);
    setError("");
    try {
      await markStoryViewed(story.id);
      onViewed(story);
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason));
    } finally {
      setBusy(false);
    }
  }

  async function remove() {
    if (!owner || busy) return;
    setBusy(true);
    setError("");
    try {
      await deleteStory(story.id);
      onDeleted(story);
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason));
    } finally {
      setBusy(false);
    }
  }

  return <article className={styles.card} aria-label={`Story by @${story.username}`}>
    <header className={styles.cardHeader}>
      <div className={styles.identity}><strong>{story.displayName}</strong><span>@{story.username}</span></div>
      <div className={styles.meta}><time dateTime={story.createdAtUtc}>{formatTime(story.createdAtUtc)}</time><span aria-label="Story expiry">{remaining}</span></div>
    </header>
    <StoryMediaView story={story} />
    {error && <p className={styles.error} role="alert">{error}</p>}
    <div className={styles.actions}>
      {!owner && !story.hasViewed && <button className={styles.button} type="button" onClick={() => void view()} disabled={busy}>{busy ? "Saving..." : "Mark as viewed"}</button>}
      {!owner && story.hasViewed && <span className={styles.notice} role="status">Viewed</span>}
      <span className={styles.hint}>{story.viewerCount} viewer{story.viewerCount === 1 ? "" : "s"}</span>
      {owner && <button className={styles.danger} type="button" onClick={() => void remove()} disabled={busy}>{busy ? "Deleting..." : "Delete story"}</button>}
    </div>
    {owner && <StoryViewers storyId={story.id} />}
  </article>;
}

export function StoriesPage() {
  const { session } = useAuth();
  const viewerId = session?.account.id ?? "";
  const queryClient = useQueryClient();
  const [file, setFile] = useState<File | null>(null);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [now, setNow] = useState(() => Date.now());
  const stories = useInfiniteQuery({
    queryKey: ["stories", viewerId],
    initialPageParam: null as string | null,
    queryFn: ({ pageParam, signal }) => listStories(pageParam, signal),
    getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined,
    enabled: Boolean(viewerId), retry: false, staleTime: 15_000, maxPages: 10,
  });
  const items = useMemo(() => {
    const byId = new Map<string, Story>();
    stories.data?.pages.flatMap((page) => page.items).forEach((story) => byId.set(story.id, story));
    return [...byId.values()].filter((story) => new Date(story.expiresAtUtc).valueOf() > now);
  }, [now, stories.data]);
  const upload = useMutation({
    mutationFn: createStory,
    onSuccess: async () => {
      setFile(null);
      setMessage("Story published. It will be visible for 24 hours.");
      await queryClient.resetQueries({ queryKey: ["stories", viewerId], exact: true });
    },
    onError: (reason: unknown) => setError(getApiErrorMessage(reason)),
  });

  useEffect(() => {
    const timer = window.setInterval(() => setNow(Date.now()), 1_000);
    return () => window.clearInterval(timer);
  }, []);

  function pick(list: FileList | null) {
    const next = list?.[0];
    if (!next) return;
    setMessage("");
    setError("");
    const validationError = validateUploadFile(next, { maxBytes, allowedTypes: storyTypes, label: "Story media" });
    if (validationError) { setError(validationError); setFile(null); return; }
    setFile(next);
  }

  function submit(event: FormEvent) {
    event.preventDefault();
    if (!file || upload.isPending) return;
    setError("");
    setMessage("");
    upload.mutate(file);
  }

  function markViewed(story: Story) {
    queryClient.setQueryData(["stories", viewerId], (data: typeof stories.data) => {
      if (!data) return data;
      return { ...data, pages: data.pages.map((page) => ({ ...page, items: page.items.map((item) => item.id === story.id ? { ...item, hasViewed: true, viewerCount: item.viewerCount + 1 } : item) })) };
    });
  }

  function remove(story: Story) {
    queryClient.setQueryData(["stories", viewerId], (data: typeof stories.data) => {
      if (!data) return data;
      return { ...data, pages: data.pages.map((page) => ({ ...page, items: page.items.filter((item) => item.id !== story.id) })) };
    });
  }

  return <section className={styles.page}>
    <div className={styles.intro}><p className={styles.eyebrow}>Stories</p><h1>Share a moment that lasts a day.</h1><p>Stories are visible to the people your privacy settings allow and expire at their exact UTC boundary.</p></div>
    <form className={styles.composer} onSubmit={submit} aria-busy={upload.isPending}>
      <h2>New story</h2><p className={styles.hint}>Add one JPEG, PNG, MP4, or WebM file up to 50 MiB. The server keeps the original protected behind your story access policy.</p>
      {error && <p className={styles.error} role="alert">{error}</p>}
      {message && <p className={styles.notice} role="status">{message}</p>}
      <label>Story media<input className={styles.fileInput} type="file" accept="image/jpeg,image/png,video/mp4,video/webm" onChange={(event) => pick(event.target.files)} disabled={upload.isPending} /></label>
      {file && <p className={styles.status} role="status">{file.name} selected.</p>}
      <button className={styles.submit} type="submit" disabled={!file || upload.isPending}>{upload.isPending ? "Publishing..." : "Publish story"}</button>
    </form>
    {stories.isPending && <p className={styles.status} role="status">Loading stories.</p>}
    {stories.isError && <div className={styles.card}><p className={styles.error} role="alert">{getApiErrorMessage(stories.error)}</p><button className={styles.button} type="button" onClick={() => void stories.refetch()}>Retry</button></div>}
    {!stories.isPending && !stories.isError && items.length === 0 && <p className={styles.empty}>No active stories are available yet. Share the first moment.</p>}
    {items.length > 0 && <div className={styles.list}>{items.map((story) => <StoryCard key={story.id} story={story} viewerId={viewerId} now={now} onViewed={markViewed} onDeleted={remove} />)}</div>}
    {stories.hasNextPage && <button className={styles.button} type="button" onClick={() => void stories.fetchNextPage()} disabled={stories.isFetchingNextPage}>{stories.isFetchingNextPage ? "Loading..." : "Load more stories"}</button>}
  </section>;
}
