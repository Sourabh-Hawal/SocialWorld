import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { getApiErrorMessage } from "../../api/client";
import { listUserPosts, type Post } from "./api";
import { usePostMediaPreview } from "./usePostMediaPreview";
import styles from "./Posts.module.css";

function Tile({ post }: { post: Post }) {
  const preview = usePostMediaPreview(post.media[0]?.url);
  return <Link className={styles.tile} to={`/posts/${encodeURIComponent(post.id)}`} aria-label={post.caption || `Post by @${post.username}`}>
    {preview ? <img src={preview} alt="" loading="lazy" decoding="async" /> : <span className={styles.tilePlaceholder} aria-hidden="true" />}
    {post.isArchived && <span className={styles.badge}>Archived</span>}
  </Link>;
}

export function PostGallery({ userId, refreshKey = 0, emptyLabel }: { userId: string; refreshKey?: number; emptyLabel: string }) {
  const [posts, setPosts] = useState<Post[]>([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const [nextCursor, setNextCursor] = useState<string | null>(null);
  const [loadingMore, setLoadingMore] = useState(false);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setError("");
    listUserPosts(userId)
      .then((page) => {
        if (!active) return;
        setPosts(page.items);
        setNextCursor(page.nextCursor);
        setLoading(false);
      })
      .catch((reason: unknown) => {
        if (!active) return;
        setPosts([]);
        setNextCursor(null);
        setError(getApiErrorMessage(reason));
        setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [userId, refreshKey]);

  async function loadMore() {
    if (!nextCursor) return;
    setLoadingMore(true);
    try {
      const page = await listUserPosts(userId, nextCursor);
      setPosts((current) => [...current, ...page.items]);
      setNextCursor(page.nextCursor);
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason));
    } finally {
      setLoadingMore(false);
    }
  }

  if (loading) return <p className={styles.status} role="status">Loading posts.</p>;
  if (error) return <p className={styles.error} role="alert">{error}</p>;
  if (posts.length === 0) return <p className={styles.hint}>{emptyLabel}</p>;

  return <div className={styles.galleryBlock}>
    <div className={styles.gallery}>{posts.map((post) => <Tile key={post.id} post={post} />)}</div>
    {nextCursor && <button type="button" className={styles.secondary} disabled={loadingMore} onClick={() => void loadMore()}>
      {loadingMore ? "Loading..." : "Load more"}
    </button>}
  </div>;
}
