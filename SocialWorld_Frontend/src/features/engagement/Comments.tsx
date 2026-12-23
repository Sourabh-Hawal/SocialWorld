import { useState, type FormEvent } from "react";
import axios from "axios";
import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { getApiErrorMessage, getApiFieldErrors } from "../../api/client";
import { createComment, deleteComment, editComment, getComments, setCommentLike, type Comment } from "./api";
import styles from "./Engagement.module.css";

function failure(reason: unknown) {
  if (axios.isAxiosError(reason) && reason.response?.status === 412) return "This comment changed. Reload comments before saving your edit.";
  return Object.values(getApiFieldErrors(reason)).flat().join(" ") || getApiErrorMessage(reason);
}

function CommentItem({ comment, viewerId, readOnly, reply, refresh, onReport }: {
  comment: Comment; viewerId: string; readOnly: boolean; reply: (comment: Comment) => void; refresh: () => Promise<unknown>; onReport?: (commentId: string) => void;
}) {
  const [editing, setEditing] = useState(false);
  const [body, setBody] = useState(comment.body ?? "");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  async function run(action: () => Promise<unknown>) {
    if (busy) return;
    setBusy(true); setError("");
    try { await action(); await refresh(); setEditing(false); }
    catch (reason) { setError(failure(reason)); }
    finally { setBusy(false); }
  }
  return <li id={`comment-${comment.id}`} className={`${styles.comment} ${comment.parentCommentId ? styles.reply : ""}`}>
    {comment.isDeleted ? <p className={styles.muted}>Comment unavailable.</p> : <>
      <div className={styles.meta}><Link to={comment.userId === viewerId ? "/profile" : `/people/${encodeURIComponent(comment.username ?? "")}`}>
        {comment.displayName} @{comment.username}</Link><time dateTime={comment.createdAtUtc}>{new Date(comment.createdAtUtc).toLocaleString()}</time></div>
      {comment.parentCommentId && <p className={styles.muted}>Reply to a comment on this post.</p>}
      {editing ? <form className={styles.form} onSubmit={(event) => {
        event.preventDefault();
        if (body.trim() && comment.version) void run(() => editComment(comment.id, body, comment.version!));
      }}>
        <label>Edit comment<textarea required maxLength={2000} rows={3} value={body} onChange={(event) => setBody(event.target.value)} /></label>
        <div className={styles.actions}><button className={styles.button} type="submit" disabled={busy || !body.trim()}>Save comment</button>
          <button className={styles.button} type="button" disabled={busy} onClick={() => setEditing(false)}>Cancel edit</button></div>
      </form> : <p>{comment.body}</p>}
      <div className={styles.actions}>
        <button className={styles.button} type="button" aria-label={`Like comment by @${comment.username}`} aria-pressed={comment.isLiked}
          disabled={busy || readOnly} onClick={() => void run(() => setCommentLike(comment.id, !comment.isLiked))}>Like · {comment.likeCount}</button>
        {!comment.parentCommentId && <button className={styles.button} type="button" disabled={busy || readOnly} onClick={() => reply(comment)}>Reply to @{comment.username}</button>}
        {comment.userId === viewerId && !readOnly && <>
          <button className={styles.button} type="button" disabled={busy} onClick={() => { setBody(comment.body ?? ""); setEditing(true); }}>Edit comment</button>
          <button className={styles.button} type="button" disabled={busy} onClick={() => void run(() => deleteComment(comment.id))}>Delete comment</button>
        </>}
        {comment.userId !== viewerId && onReport && <button className={styles.button} type="button" disabled={busy} onClick={() => onReport(comment.id)}>Report comment</button>}
      </div>
    </>}
    {error && <p className={styles.error} role="alert">{error}</p>}
  </li>;
}

export function Comments({ postId, viewerId, readOnly = false, onReportComment }: { postId: string; viewerId: string; readOnly?: boolean; onReportComment?: (commentId: string) => void }) {
  const client = useQueryClient();
  const key = ["comments", viewerId, postId];
  const [body, setBody] = useState("");
  const [parent, setParent] = useState<Comment | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const comments = useInfiniteQuery({ queryKey: key, initialPageParam: null as string | null,
    queryFn: ({ pageParam, signal }) => getComments(postId, pageParam, signal),
    getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined,
    retry: false, gcTime: 0, maxPages: 10, refetchOnWindowFocus: true });
  const items = [...new Map(comments.data?.pages.flatMap((page) => page.items).map((item) => [item.id, item])).values()];
  async function refresh() {
    await client.invalidateQueries({ queryKey: key, exact: true });
    await client.invalidateQueries({ queryKey: ["engagement", viewerId, postId], exact: true });
  }
  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!body.trim() || busy) return;
    setBusy(true); setError(""); setNotice("");
    try {
      await createComment(postId, body, parent?.id ?? null);
      setBody(""); setParent(null); setNotice("Comment posted.");
      await client.resetQueries({ queryKey: key, exact: true });
      await client.invalidateQueries({ queryKey: ["engagement", viewerId, postId], exact: true });
    } catch (reason) { setError(failure(reason)); }
    finally { setBusy(false); }
  }
  return <section id="comments" className={styles.section} aria-label="Comments">
    <div className={styles.actions}><h2>Comments</h2><button className={styles.button} type="button" disabled={comments.isFetching}
      onClick={() => void client.resetQueries({ queryKey: key, exact: true })}>Reload comments</button></div>
    {!readOnly && <form className={styles.form} onSubmit={(event) => void submit(event)}>
      {parent && <p className={styles.muted}>Replying to @{parent.username} <button className={styles.button} type="button" onClick={() => setParent(null)}>Cancel reply</button></p>}
      <label>{parent ? "Your reply" : "Your comment"}<textarea required rows={3} maxLength={2000} value={body} disabled={busy} onChange={(event) => setBody(event.target.value)} /></label>
      <button className={styles.button} type="submit" disabled={busy || !body.trim()}>{busy ? "Posting..." : parent ? "Post reply" : "Post comment"}</button>
    </form>}
    {readOnly && <p className={styles.muted}>Restore the post to interact with it.</p>}
    {notice && <p className={styles.notice} role="status">{notice}</p>}
    {error && <p className={styles.error} role="alert">{error}</p>}
    {comments.isPending && <p className={styles.muted}>Loading comments.</p>}
    {comments.isError && <p className={styles.error} role="alert">{failure(comments.error)} <button className={styles.button} type="button" disabled={comments.isFetching}
      onClick={() => void (comments.isFetchNextPageError ? comments.fetchNextPage() : comments.refetch())}>Retry comments</button></p>}
    {!comments.isPending && !comments.isError && items.length === 0 && <p className={styles.muted}>No comments yet. Start the conversation.</p>}
    <ul className={styles.list}>{items.map((comment) => <CommentItem key={comment.id} comment={comment} viewerId={viewerId} readOnly={readOnly} refresh={refresh} reply={setParent} onReport={onReportComment} />)}</ul>
    {comments.hasNextPage && <button className={styles.button} type="button" disabled={comments.isFetching} onClick={() => void comments.fetchNextPage()}>Load more comments</button>}
  </section>;
}
