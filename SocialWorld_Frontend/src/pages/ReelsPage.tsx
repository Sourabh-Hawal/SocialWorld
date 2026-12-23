import { useMemo, useState, type FormEvent } from "react";
import { useInfiniteQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { getApiErrorMessage } from "../api/client";
import { useAuth } from "../features/auth/useAuth";
import { Comments } from "../features/engagement/Comments";
import { ReactionBar } from "../features/engagement/ReactionBar";
import { createReel, listReels, recordReelView } from "../features/reels/api";
import { useReelMediaPreview } from "../features/reels/useReelMediaPreview";
import type { Post } from "../features/posts/api";
import styles from "./Pages.module.css";
import postStyles from "../features/posts/Posts.module.css";
import { validateUploadFile } from "../lib/fileValidation";

const maxBytes = 50 * 1024 * 1024;
const reelTypes = ["video/mp4", "video/webm"] as const;

function ReelCard({ reel, viewerId }: { reel: Post; viewerId: string }) {
  const media = reel.media[0];
  const preview = useReelMediaPreview(media?.url);
  const [viewed, setViewed] = useState(false);
  const [error, setError] = useState("");
  async function onPlay() {
    if (viewed || reel.userId === viewerId) return;
    setViewed(true);
    try { await recordReelView(reel.id); } catch (reason: unknown) { setError(getApiErrorMessage(reason)); setViewed(false); }
  }
  return <article className={postStyles.detail} aria-label={`Reel by @${reel.username}`}>
    <div className={postStyles.meta}><strong>{reel.displayName}</strong><span className={postStyles.hint}>@{reel.username}</span></div>
    <div className={postStyles.mediaFrame}>
      {preview ? <video className={postStyles.reelVideo} src={preview} controls playsInline preload="metadata" onPlay={() => void onPlay()} aria-label={reel.caption || `Reel by @${reel.username}`} /> : <p className={postStyles.status} role="status">Loading reel video.</p>}
    </div>
    {reel.caption && <p className={postStyles.caption}>{reel.caption}</p>}
    <p className={postStyles.hint}>{reel.viewCount ?? 0} view{reel.viewCount === 1 ? "" : "s"}{media?.durationSeconds ? ` · ${media.durationSeconds.toFixed(1)}s` : ""}</p>
    {error && <p className={postStyles.error} role="alert">{error}</p>}
    <ReactionBar postId={reel.id} viewerId={viewerId} initial={reel.engagement} />
    <Comments postId={reel.id} viewerId={viewerId} />
  </article>;
}

export function ReelsPage() {
  const { session } = useAuth();
  const viewerId = session?.account.id ?? "";
  const client = useQueryClient();
  const [file, setFile] = useState<File | null>(null);
  const [caption, setCaption] = useState("");
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const reels = useInfiniteQuery({ queryKey: ["reels", viewerId], initialPageParam: null as string | null, queryFn: ({ pageParam, signal }) => listReels(pageParam, signal), getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined, enabled: Boolean(viewerId), retry: false });
  const upload = useMutation({ mutationFn: () => file ? createReel(file, caption) : Promise.reject(new Error("Choose a video.")), onSuccess: async () => { setFile(null); setCaption(""); setMessage("Reel published."); await client.resetQueries({ queryKey: ["reels", viewerId], exact: true }); }, onError: (reason: unknown) => setError(getApiErrorMessage(reason)) });
  const items = useMemo(() => reels.data?.pages.flatMap((page) => page.items) ?? [], [reels.data]);
  function pick(list: FileList | null) {
    const next = list?.[0]; setError(""); setMessage("");
    if (!next) return;
    const validationError = validateUploadFile(next, { maxBytes, allowedTypes: reelTypes, label: "Reel video" });
    if (validationError) { setFile(null); setError(validationError); return; }
    setFile(next);
  }
  function submit(event: FormEvent) { event.preventDefault(); if (file && !upload.isPending) { setError(""); setMessage(""); upload.mutate(); } }
  return <section className={styles.page}>
    <div className={styles.intro}><p className={styles.eyebrow}>Reels</p><h1>Short videos with room to be heard.</h1><p>Upload an MP4 or WebM up to 50 MiB and 60 seconds. Playback stays behind your visibility policy.</p></div>
    <form className={postStyles.composer} onSubmit={submit} aria-busy={upload.isPending}>
      <h2>New reel</h2>{error && <p className={postStyles.error} role="alert">{error}</p>}{message && <p className={postStyles.notice} role="status">{message}</p>}
      <label>Reel video<input type="file" accept="video/mp4,video/webm" onChange={(event) => pick(event.target.files)} disabled={upload.isPending} /></label>
      <label>Caption<textarea value={caption} onChange={(event) => setCaption(event.target.value)} maxLength={2200} rows={3} /></label>
      {file && <p className={postStyles.status} role="status">{file.name} selected.</p>}
      <button className={postStyles.submit} type="submit" disabled={!file || upload.isPending}>{upload.isPending ? "Publishing..." : "Publish reel"}</button>
    </form>
    {reels.isPending && <p className={postStyles.status} role="status">Loading reels.</p>}
    {reels.isError && <p className={postStyles.error} role="alert">{getApiErrorMessage(reels.error)}</p>}
    {!reels.isPending && !reels.isError && items.length === 0 && <p className={styles.empty}>No reels are available yet.</p>}
    <div className={styles.stack}>{items.map((reel) => <ReelCard key={reel.id} reel={reel} viewerId={viewerId} />)}</div>
    {reels.hasNextPage && <button className={postStyles.secondary} type="button" onClick={() => void reels.fetchNextPage()} disabled={reels.isFetchingNextPage}>{reels.isFetchingNextPage ? "Loading..." : "Load more reels"}</button>}
  </section>;
}
