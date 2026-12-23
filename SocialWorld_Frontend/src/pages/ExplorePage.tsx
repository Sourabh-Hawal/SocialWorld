import { useEffect, useRef } from "react";
import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { getApiErrorMessage } from "../api/client";
import { useAuth } from "../features/auth/useAuth";
import { getExplore, type ExploreSuggestion } from "../features/explore/api";
import styles from "../features/explore/Explore.module.css";
import { FeedCard } from "../features/feed/HomeFeed";
import type { HashtagResult } from "../features/search/api";

function Suggestion({ person, viewerId }: { person: ExploreSuggestion; viewerId: string }) {
  return <li>
    <Link className={styles.identity} aria-label={`${person.displayName} @${person.username}`}
      to={person.userId === viewerId ? "/profile" : `/people/${encodeURIComponent(person.username)}`}>
      <strong>{person.displayName}</strong>
      <span>@{person.username} · {person.recentPublicPostCount} recent public post{person.recentPublicPostCount === 1 ? "" : "s"}</span>
    </Link>
  </li>;
}

function Trend({ tag }: { tag: HashtagResult }) {
  return <li>
    <Link className={styles.identity} aria-label={`#${tag.name} ${tag.postCount} public post${tag.postCount === 1 ? "" : "s"}`}
      to={`/hashtags/${encodeURIComponent(tag.name)}`}>
      <strong>#{tag.name}</strong>
      <span>{tag.postCount} public post{tag.postCount === 1 ? "" : "s"} this week</span>
    </Link>
  </li>;
}

export function ExplorePage() {
  const { session } = useAuth();
  const viewerId = session?.account.id ?? "";
  const queryClient = useQueryClient();
  const sentinel = useRef<HTMLDivElement>(null);
  const queryKey = ["explore", viewerId];
  const explore = useInfiniteQuery({
    queryKey,
    initialPageParam: null as string | null,
    queryFn: ({ pageParam, signal }) => getExplore(pageParam, signal),
    getNextPageParam: (lastPage) => lastPage.hasMore ? lastPage.nextCursor ?? undefined : undefined,
    retry: false,
    gcTime: 0,
    staleTime: 0,
    maxPages: 10,
    refetchOnWindowFocus: true,
    enabled: Boolean(viewerId),
  });
  const { fetchNextPage, hasNextPage, isFetching, isError } = explore;
  useEffect(() => {
    const target = sentinel.current;
    if (!target || typeof IntersectionObserver === "undefined" || !hasNextPage || isFetching || isError) return;
    const observer = new IntersectionObserver((entries) => {
      if (entries.some((entry) => entry.isIntersecting)) void fetchNextPage({ cancelRefetch: false });
    }, { rootMargin: "200px" });
    observer.observe(target);
    return () => observer.disconnect();
  }, [fetchNextPage, hasNextPage, isFetching, isError]);

  const firstPage = explore.data?.pages[0];
  const trends = firstPage?.hashtags ?? [];
  const suggestions = firstPage?.suggestions ?? [];
  const posts = [...new Map(explore.data?.pages.flatMap((page) => page.posts).map((post) => [post.id, post])).values()];
  return <section className={styles.page}>
    <div className={styles.intro}>
      <p className={styles.eyebrow}>Explore</p>
      <h1>Discover public posts, trends and people.</h1>
      <p>Popular posts use recent public likes. Trends and suggestions use only currently public content.</p>
    </div>
    <div className={styles.layout}>
      <div className={styles.main}>
        <div className={styles.heading}>
          <h2 id="explore-posts-heading">Popular public posts</h2>
          <button className={styles.button} type="button" disabled={explore.isFetching}
            onClick={() => void queryClient.resetQueries({ queryKey, exact: true })}>Refresh explore</button>
        </div>
        <div aria-labelledby="explore-posts-heading" aria-busy={explore.isFetching}>
          {explore.isPending && <p className={styles.state} role="status">Loading Explore.</p>}
          {explore.isError && <div className={styles.state}>
            <p role="alert">{getApiErrorMessage(explore.error)}</p>
            <button className={styles.button} type="button" disabled={explore.isFetching}
              onClick={() => void (explore.isFetchNextPageError ? explore.fetchNextPage() : explore.refetch())}>
              {explore.isFetchNextPageError ? "Retry loading more" : "Retry Explore"}
            </button>
          </div>}
          {!explore.isPending && !explore.isError && posts.length === 0 && <div className={styles.state}>
            <p>No public posts are popular right now. Share a public photo, or check back after people start liking recent posts.</p>
            <Link to="/profile">Go to your profile</Link>
          </div>}
          {posts.map((post) => <FeedCard key={post.id} post={post} viewerId={viewerId} />)}
          <div ref={sentinel} aria-hidden="true" />
          {explore.isFetchingNextPage && <p className={styles.state} role="status">Loading more posts.</p>}
        </div>
      </div>
      <aside className={styles.rail} aria-label="Trends and suggestions">
        <section className={styles.panel}>
          <h2>Trending hashtags</h2>
          {trends.length === 0
            ? <p className={styles.hint}>Public hashtags will appear here as people post this week.</p>
            : <ul className={styles.list}>{trends.map((tag) => <Trend key={tag.name} tag={tag} />)}</ul>}
        </section>
        <section className={styles.panel}>
          <h2>People to know</h2>
          {suggestions.length === 0
            ? <p className={styles.hint}>Suggestions appear for public accounts with recent public posts that you do not already follow.</p>
            : <ul className={styles.list}>{suggestions.map((person) => <Suggestion key={person.userId} person={person} viewerId={viewerId} />)}</ul>}
        </section>
        <p className={styles.hint}><Link to="/search">Search people, hashtags and public posts</Link></p>
      </aside>
    </div>
  </section>;
}
