import { useEffect, useState, type FormEvent } from "react";
import axios from "axios";
import { Link, useNavigate, useParams } from "react-router-dom";
import { getApiErrorMessage, getApiFieldErrors } from "../api/client";
import { useAuth } from "../features/auth/useAuth";
import { Comments } from "../features/engagement/Comments";
import { ReactionBar } from "../features/engagement/ReactionBar";
import {
  archivePost,
  deletePost,
  getPost,
  restorePost,
  updatePost,
  type Post,
} from "../features/posts/api";
import { usePostMediaPreview } from "../features/posts/usePostMediaPreview";
import styles from "../features/posts/Posts.module.css";
import pageStyles from "./ProfilePage.module.css";
import { ReportDialog } from "../features/moderation/ReportDialog";
import { reportTargets } from "../features/moderation/api";

function Media({ url, alt, contentType }: { url: string; alt: string; contentType: string }) {
  const preview = usePostMediaPreview(url);
  if (!preview) return <div className={styles.mediaFrame}><span className={styles.tilePlaceholder} aria-hidden="true" /></div>;
  return <div className={styles.mediaFrame}>{contentType.startsWith("video/")
    ? <video className={styles.reelVideo} src={preview} controls playsInline preload="metadata" aria-label={alt} />
    : <img src={preview} alt={alt} loading="lazy" decoding="async" />}</div>;
}

export function PostDetailPage() {
  const { postId = "" } = useParams();
  const { session } = useAuth();
  const navigate = useNavigate();
  const [post, setPost] = useState<Post | null>(null);
  const [missing, setMissing] = useState(false);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [editing, setEditing] = useState(false);
  const [caption, setCaption] = useState("");
  const [location, setLocation] = useState("");
  const [hashtags, setHashtags] = useState("");
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});
  const [reportTarget, setReportTarget] = useState<{ type: number; id: string; label: string } | null>(null);
  const isOwner = Boolean(session && post && session.account.id === post.userId);

  useEffect(() => {
    let active = true;
    setLoading(true);
    setMissing(false);
    setError("");
    getPost(postId)
      .then((next) => {
        if (!active) return;
        setPost(next);
        setCaption(next.caption ?? "");
        setLocation(next.location ?? "");
        setHashtags(next.hashtags.join(" "));
        setLoading(false);
      })
      .catch((reason: unknown) => {
        if (!active) return;
        if (axios.isAxiosError(reason) && reason.response?.status === 404) setMissing(true);
        else setError(getApiErrorMessage(reason));
        setPost(null);
        setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [postId]);

  async function run(action: () => Promise<void>, success: string) {
    setBusy(true);
    setError("");
    setMessage("");
    try {
      await action();
      setMessage(success);
    } catch (reason: unknown) {
      setFieldErrors(getApiFieldErrors(reason));
      setError(getApiErrorMessage(reason));
    } finally {
      setBusy(false);
    }
  }

  async function onSave(event: FormEvent) {
    event.preventDefault();
    if (!post?.version) return;
    setBusy(true);
    setError("");
    setFieldErrors({});
    try {
      const tags = hashtags.split(/[\s,]+/).map((tag) => tag.trim().replace(/^#/, "")).filter(Boolean);
      const next = await updatePost(post.id, {
        caption: caption.trim() || null,
        location: location.trim() || null,
        hashtags: tags,
        taggedUserIds: post.userTags.map((tag) => tag.userId),
      }, post.version);
      setPost(next);
      setEditing(false);
      setMessage("Post updated.");
    } catch (reason: unknown) {
      setFieldErrors(getApiFieldErrors(reason));
      setError(getApiErrorMessage(reason));
    } finally {
      setBusy(false);
    }
  }

  if (loading && !post) return <p className={pageStyles.status} role="status">Loading post.</p>;
  if (missing) {
    return <section className={pageStyles.page}><div className={pageStyles.intro}><p className={pageStyles.eyebrow}>Posts</p><h1>Post not found</h1>
      <p>This post is unavailable or was removed.</p></div><Link className={pageStyles.secondary} to="/profile">Back to profile</Link></section>;
  }
  if (!post) return <section className={pageStyles.page}><p className={pageStyles.error} role="alert">{error || "This post could not be loaded."}</p></section>;

  const when = new Date(post.createdAtUtc).toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" });
  return <section className={pageStyles.page}>
    <div className={pageStyles.intro}>
      <p className={pageStyles.eyebrow}>Posts</p>
      <h1>Post by @{post.username}</h1>
      <p>{when}{post.location ? ` · ${post.location}` : ""}{post.isArchived ? " · Archived" : ""}</p>
    </div>
    <article className={styles.detail}>
      {message && <p className={styles.notice} role="status">{message}</p>}
      {error && <p className={styles.error} role="alert">{error}</p>}
      <div className={styles.meta}>
        <Link to={isOwner ? "/profile" : `/people/${encodeURIComponent(post.username)}`}>{post.displayName}</Link>
        <span className={styles.hint}>@{post.username}</span>
      </div>
      {post.media.map((item) => <Media key={item.assetId} url={item.url} contentType={item.contentType} alt={item.altText || post.caption || `${post.kind === "reel" ? "Reel" : "Photo"} by @${post.username}`} />)}
      {!editing && post.caption && <p className={styles.caption}>{post.caption}</p>}
      {!editing && post.hashtags.length > 0 && <ul className={styles.tags}>{post.hashtags.map((tag) => <li key={tag}>
        <Link to={`/hashtags/${encodeURIComponent(tag)}`}>#{tag}</Link></li>)}</ul>}
      {!editing && post.userTags.length > 0 && <p className={styles.hint}>With {post.userTags.map((tag) => `@${tag.username}`).join(", ")}</p>}
      {isOwner && editing && <form className={styles.composer} onSubmit={(event) => void onSave(event)}>
        <label>Post caption
          <textarea value={caption} onChange={(event) => setCaption(event.target.value)} maxLength={2200} rows={3} aria-invalid={Boolean(fieldErrors.caption)} />
          {fieldErrors.caption && <span className={styles.fieldError}>{fieldErrors.caption[0]}</span>}
        </label>
        <label>Post location
          <input value={location} onChange={(event) => setLocation(event.target.value)} maxLength={100} aria-invalid={Boolean(fieldErrors.location)} />
          {fieldErrors.location && <span className={styles.fieldError}>{fieldErrors.location[0]}</span>}
        </label>
        <label>Post hashtags
          <input value={hashtags} onChange={(event) => setHashtags(event.target.value)} aria-invalid={Boolean(fieldErrors.hashtags)} />
          {fieldErrors.hashtags && <span className={styles.fieldError}>{fieldErrors.hashtags[0]}</span>}
        </label>
        <div className={styles.actions}>
          <button className={styles.submit} type="submit" disabled={busy}>{busy ? "Saving..." : "Save changes"}</button>
          <button className={styles.secondary} type="button" disabled={busy} onClick={() => setEditing(false)}>Cancel</button>
        </div>
      </form>}
      {isOwner && !editing && <div className={styles.actions}>
        <button type="button" className={styles.secondary} disabled={busy} onClick={() => setEditing(true)}>Edit</button>
        {post.isArchived
          ? <button type="button" className={styles.secondary} disabled={busy} onClick={() => void run(async () => {
            await restorePost(post.id);
            setPost(await getPost(post.id));
          }, "Post restored.")}>Restore</button>
          : <button type="button" className={styles.secondary} disabled={busy} onClick={() => void run(async () => {
            await archivePost(post.id);
            setPost(await getPost(post.id));
          }, "Post archived.")}>Archive</button>}
        <button type="button" className={styles.danger} disabled={busy} onClick={() => void run(async () => {
          await deletePost(post.id);
          navigate("/profile", { replace: true });
        }, "Post deleted.")}>Delete</button>
      </div>}
      {session && <ReactionBar key={post.id} postId={post.id} viewerId={session.account.id} initial={post.engagement} readOnly={post.isArchived} />}
      {session && <Comments key={`${post.id}-${session.account.id}`} postId={post.id} viewerId={session.account.id} readOnly={post.isArchived}
        onReportComment={(commentId) => setReportTarget({ type: reportTargets.comment, id: commentId, label: "comment" })} />}
      {session && post.userId !== session.account.id && <button type="button" className={styles.secondary} onClick={() => setReportTarget({ type: reportTargets.post, id: post.id, label: "post" })}>Report post</button>}
    </article>
    {reportTarget && <ReportDialog targetType={reportTarget.type} targetId={reportTarget.id} label={reportTarget.label} onClose={() => setReportTarget(null)} />}
  </section>;
}
