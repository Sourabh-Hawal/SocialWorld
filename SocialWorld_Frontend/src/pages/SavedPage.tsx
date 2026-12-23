import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { getApiErrorMessage } from "../api/client";
import { useAuth } from "../features/auth/useAuth";
import { getSaved } from "../features/engagement/api";
import { FeedCard } from "../features/feed/HomeFeed";
import styles from "./ProfilePage.module.css";

export function SavedPage() {
  const { session } = useAuth();
  const client = useQueryClient();
  const viewerId = session?.account.id ?? "";
  const key = ["saved", viewerId];
  const saved = useInfiniteQuery({ queryKey: key, enabled: Boolean(viewerId), initialPageParam: null as string | null,
    queryFn: ({ pageParam, signal }) => getSaved(pageParam, signal),
    getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined,
    retry: false, gcTime: 0, maxPages: 10, refetchOnWindowFocus: true });
  const posts = [...new Map(saved.data?.pages.flatMap((page) => page.items).map((post) => [post.id, post])).values()];
  return <section className={styles.page}>
    <div className={styles.intro}><p className={styles.eyebrow}>Only you</p><h1>Saved posts</h1><p>Your private collection. Unavailable posts are hidden automatically.</p></div>
    <button className={styles.secondary} type="button" disabled={saved.isFetching} onClick={() => void client.resetQueries({ queryKey: key, exact: true })}>Refresh saved posts</button>
    {saved.isPending && <p className={styles.status} role="status">Loading saved posts.</p>}
    {saved.isError && <p className={styles.error} role="alert">{getApiErrorMessage(saved.error)} <button type="button" className={styles.secondary}
      onClick={() => void (saved.isFetchNextPageError ? saved.fetchNextPage() : saved.refetch())}>Retry saved posts</button></p>}
    {!saved.isPending && !saved.isError && posts.length === 0 && <p className={styles.hint}>No saved posts yet. Save a post from your feed or its detail page.</p>}
    {posts.map((post) => <FeedCard key={post.id} post={post} viewerId={viewerId} />)}
    {saved.hasNextPage && <button type="button" className={styles.secondary} disabled={saved.isFetching} onClick={() => void saved.fetchNextPage()}>Load more saved posts</button>}
  </section>;
}
