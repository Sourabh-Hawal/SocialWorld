import { useEffect, useRef } from "react";
import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { getApiErrorMessage } from "../../api/client";
import type { Post, PostMedia } from "../posts/api";
import { usePostMediaPreview } from "../posts/usePostMediaPreview";
import { getFeed } from "./api";
import { ReactionBar } from "../engagement/ReactionBar";
import styles from "./HomeFeed.module.css";

function Photo({ media, author }: { media: PostMedia; author: string }) {
  const preview = usePostMediaPreview(media.url);
  const alt = media.altText || `${media.contentType.startsWith("video/") ? "Reel" : "Photo"} by @${author}`;
  return preview
    ? media.contentType.startsWith("video/")
      ? <video className={styles.photo} src={preview} controls playsInline preload="metadata" aria-label={alt} />
      : <img className={styles.photo} src={preview} loading="lazy" decoding="async" alt={alt} />
    : <div className={styles.placeholder} role="img" aria-label={`Photo by @${author} is loading or unavailable`} />;
}

export function FeedCard({ post, viewerId }: { post: Post; viewerId: string }) {
  return <article className={styles.card} aria-label={`Post by @${post.username}`}>
    <header className={styles.header}>
      <Link className={styles.author} to={post.userId === viewerId ? "/profile" : `/people/${encodeURIComponent(post.username)}`}>
        <strong>{post.displayName}</strong><span>@{post.username}</span>
      </Link>
      <time dateTime={post.createdAtUtc}>{new Date(post.createdAtUtc).toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" })}</time>
    </header>
    {post.location && <p className={styles.location}>{post.location}</p>}
    <div className={styles.photos} aria-label={`${post.kind === "reel" ? "Reel" : "Photos"} by @${post.username}`}>
      {post.media.map((media) => <Photo key={media.assetId} media={media} author={post.username} />)}
    </div>
    {post.caption && <p className={styles.caption}>{post.caption}</p>}
    {post.hashtags.length > 0 && <ul className={styles.tags}>{post.hashtags.map((tag) => <li key={tag}>
      <Link to={`/hashtags/${encodeURIComponent(tag)}`}>#{tag}</Link></li>)}</ul>}
    {post.userTags.length > 0 && <p className={styles.location}>With {post.userTags.map((tag, index) => <span key={tag.userId}>
      {index > 0 && ", "}<Link to={`/people/${encodeURIComponent(tag.username)}`}>@{tag.username}</Link>
    </span>)}</p>}
    <ReactionBar postId={post.id} viewerId={viewerId} initial={post.engagement} readOnly={post.isArchived} />
    <Link className={styles.detail} aria-label={`Open post by @${post.username}`} to={`/posts/${encodeURIComponent(post.id)}`}>Open post<span className={styles.srOnly}> by @{post.username}</span></Link>
  </article>;
}

export function HomeFeed({ viewerId }: { viewerId: string }) {
  const queryClient = useQueryClient();
  const sentinel = useRef<HTMLDivElement>(null);
  const queryKey = ["home-feed", viewerId];
  const feed = useInfiniteQuery({
    queryKey,
    initialPageParam: null as string | null,
    queryFn: ({ pageParam, signal }) => getFeed(pageParam, signal),
    getNextPageParam: (lastPage) => lastPage.hasMore ? lastPage.nextCursor ?? undefined : undefined,
    retry: false, gcTime: 0, staleTime: 0, maxPages: 10, refetchOnWindowFocus: true,
  });
  const { fetchNextPage, hasNextPage, isFetching, isError } = feed;
  useEffect(() => {
    const target = sentinel.current;
    if (!target || typeof IntersectionObserver === "undefined" || !hasNextPage || isFetching || isError) return;
    const observer = new IntersectionObserver((entries) => {
      if (entries.some((entry) => entry.isIntersecting)) void fetchNextPage({ cancelRefetch: false });
    }, { rootMargin: "200px" });
    observer.observe(target);
    return () => observer.disconnect();
  }, [fetchNextPage, hasNextPage, isFetching, isError]);

  const posts = [...new Map(feed.data?.pages.flatMap((page) => page.items).map((post) => [post.id, post])).values()];
  return <section className={styles.feed} aria-labelledby="home-feed-heading" aria-busy={feed.isFetching}>
    <div className={styles.heading}><div><p className={styles.eyebrow}>Your circle, newest first</p><h2 id="home-feed-heading">Home feed</h2></div>
      <button className={styles.button} type="button" disabled={feed.isFetching}
        onClick={() => void queryClient.resetQueries({ queryKey, exact: true })}>Refresh feed</button>
    </div>
    {feed.isPending && <p className={styles.state} role="status">Loading your feed.</p>}
    {feed.isError && <div className={styles.state}>
      <p role="alert">{getApiErrorMessage(feed.error)}</p>
      <button className={styles.button} type="button" disabled={feed.isFetching} onClick={() => void (feed.isFetchNextPageError ? feed.fetchNextPage() : feed.refetch())}>
        {feed.isFetchNextPageError ? "Retry loading more" : "Retry feed"}
      </button>
      <p>Use Refresh feed to start again if your feed has changed.</p>
    </div>}
    {!feed.isPending && !feed.isError && posts.length === 0 && <div className={styles.state}>
      <h3>Your feed is ready for its first moment.</h3><p>Share a photo above, or follow someone from their profile to see their posts here.</p>
      <Link to="/profile">Go to your profile</Link>
    </div>}
    {posts.map((post) => <FeedCard key={post.id} post={post} viewerId={viewerId} />)}
    <div ref={sentinel} aria-hidden="true" />
    {feed.hasNextPage && <button className={styles.button} type="button" disabled={feed.isFetching}
      onClick={() => void feed.fetchNextPage()}>{feed.isFetchingNextPage ? "Loading more posts..." : "Load more posts"}</button>}
    {feed.isFetchingNextPage && <p className={styles.state} role="status">Loading more posts.</p>}
    {!feed.hasNextPage && posts.length > 0 && !feed.isError && <p className={styles.state} role="status">Youâ€™re all caught up.</p>}
  </section>;
}

