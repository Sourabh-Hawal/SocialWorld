import { useState } from "react";
import { useInfiniteQuery, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { getApiErrorMessage } from "../../api/client";
import type { PostEngagement } from "../posts/api";
import { getEngagement, getLikes, setPostLike, setSaved } from "./api";
import styles from "./Engagement.module.css";

export function ReactionBar({ postId, viewerId, initial, readOnly = false }: {
  postId: string; viewerId: string; initial?: PostEngagement; readOnly?: boolean;
}) {
  const client = useQueryClient();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [showLikes, setShowLikes] = useState(false);
  const key = ["engagement", viewerId, postId];
  const summary = useQuery({ queryKey: key, queryFn: () => getEngagement(postId), initialData: initial,
    retry: false, gcTime: 0, staleTime: 30_000 });
  const likes = useInfiniteQuery({ queryKey: ["post-likes", viewerId, postId],
    queryFn: ({ pageParam, signal }) => getLikes(postId, pageParam, signal), initialPageParam: null as string | null,
    getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined,
    enabled: showLikes, retry: false, gcTime: 0, maxPages: 5 });

  async function toggle(kind: "like" | "save") {
    if (!summary.data || busy) return;
    setBusy(true); setError("");
    try {
      if (kind === "like") await setPostLike(postId, !summary.data.isLiked);
      else await setSaved(postId, !summary.data.isSaved);
      client.setQueryData(key, await getEngagement(postId));
      await client.invalidateQueries({ queryKey: ["post-likes", viewerId, postId] });
      await client.invalidateQueries({ queryKey: ["saved", viewerId] });
    } catch (reason) { setError(getApiErrorMessage(reason)); }
    finally { setBusy(false); }
  }
  return <div>
    <div className={styles.bar} aria-label="Post interactions">
      <button className={styles.button} type="button" aria-label="Like post" aria-pressed={summary.data?.isLiked ?? false}
        disabled={busy || readOnly || !summary.data} onClick={() => void toggle("like")}>Like · {summary.data?.likeCount ?? "—"}</button>
      <Link to={`/posts/${encodeURIComponent(postId)}#comments`}>Comments · {summary.data?.commentCount ?? "—"}</Link>
      <button className={styles.button} type="button" aria-label="Save post" aria-pressed={summary.data?.isSaved ?? false}
        disabled={busy || readOnly || !summary.data} onClick={() => void toggle("save")}>{summary.data?.isSaved ? "Saved" : "Save"}</button>
      <button className={styles.button} type="button" aria-expanded={showLikes} onClick={() => setShowLikes(!showLikes)}>View likes</button>
    </div>
    {(error || summary.isError) && <p className={styles.error} role="alert">{error || getApiErrorMessage(summary.error)}
      {summary.isError && <button className={styles.button} type="button" onClick={() => void summary.refetch()}>Retry reactions</button>}</p>}
    {showLikes && <div aria-label="People who liked this post">
      {likes.isPending && <p className={styles.muted}>Loading likes.</p>}
      {likes.isError && <p role="alert">{getApiErrorMessage(likes.error)} <button className={styles.button} type="button"
        onClick={() => void (likes.isFetchNextPageError ? likes.fetchNextPage() : likes.refetch())}>Retry likes</button></p>}
      <ul className={styles.people}>{likes.data?.pages.flatMap((page) => page.items).map((person) => <li key={person.userId}>
        <Link to={person.userId === viewerId ? "/profile" : `/people/${encodeURIComponent(person.username)}`}>{person.displayName} @{person.username}</Link>
      </li>)}</ul>
      {!likes.isPending && !likes.isError && likes.data?.pages.every((page) => page.items.length === 0) && <p className={styles.muted}>No likes yet.</p>}
      {likes.hasNextPage && <button className={styles.button} type="button" disabled={likes.isFetching} onClick={() => void likes.fetchNextPage()}>Load more likes</button>}
    </div>}
  </div>;
}
