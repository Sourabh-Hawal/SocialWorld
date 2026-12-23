import { Link, useParams } from "react-router-dom";
import { useAuth } from "../features/auth/useAuth";
import { FeedCard } from "../features/feed/HomeFeed";
import { getHashtagPosts } from "../features/search/api";
import { PagedResults } from "../features/search/PagedResults";
import styles from "../features/search/Search.module.css";

export function HashtagPage() {
  const { tag = "" } = useParams();
  const { session } = useAuth();
  const viewerId = session?.account.id ?? "";
  const key = ["hashtag-posts", viewerId, tag];
  return <div className={styles.page}>
    <div className={styles.intro}><p className={styles.eyebrow}>Shared interests</p><h1>#{tag}</h1>
      <p>Available public posts with this hashtag, newest first.</p></div>
    <Link to={`/search?${new URLSearchParams({ q: tag, type: "hashtags" })}`}>Search hashtags</Link>
    {viewerId && <PagedResults key={key.join("|")} queryKey={key} label={`Posts tagged #${tag}`} empty="No public posts are available with this hashtag."
      fetchPage={(cursor, signal) => getHashtagPosts(tag, cursor, signal)} itemKey={(post) => post.id}>
      {(post) => <FeedCard post={post} viewerId={viewerId} />}
    </PagedResults>}
  </div>;
}
