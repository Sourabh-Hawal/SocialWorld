import { useEffect, useRef } from "react";
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { getApiErrorMessage } from "../api/client";
import { useAuth } from "../features/auth/useAuth";
import {
  getNotifications,
  getUnreadCount,
  markAllNotificationsRead,
  markNotificationRead,
  type NotificationItem,
} from "../features/notifications/api";
import styles from "../features/notifications/Notifications.module.css";

function describe(item: NotificationItem) {
  const who = item.actor ? `${item.actor.displayName} (@${item.actor.username})` : "Someone";
  switch (item.kind) {
    case "follow": return `${who} started following you.`;
    case "followRequest": return `${who} requested to follow you.`;
    case "followApproved": return `${who} approved your follow request.`;
    case "postLike": return `${who} liked your post.`;
    case "comment": return `${who} commented on your post.`;
    case "reply": return `${who} replied to your comment.`;
    case "postTag": return `${who} tagged you in a post.`;
    case "message": return `${who} sent you a message.`;
    default: return `${who} sent a notification.`;
  }
}

export function NotificationsPage() {
  const { session } = useAuth();
  const viewerId = session?.account.id ?? "";
  const queryClient = useQueryClient();
  const sentinel = useRef<HTMLDivElement>(null);
  const listKey = ["notifications", viewerId];
  const unreadKey = ["notifications-unread", viewerId];
  const list = useInfiniteQuery({
    queryKey: listKey,
    initialPageParam: null as string | null,
    queryFn: ({ pageParam, signal }) => getNotifications(pageParam, signal),
    getNextPageParam: (lastPage) => lastPage.hasMore ? lastPage.nextCursor ?? undefined : undefined,
    retry: false, gcTime: 0, staleTime: 0, maxPages: 10, enabled: Boolean(viewerId),
  });
  const unread = useQuery({
    queryKey: unreadKey,
    queryFn: ({ signal }) => getUnreadCount(signal),
    retry: false, enabled: Boolean(viewerId), refetchOnWindowFocus: true,
  });
  const markOne = useMutation({
    mutationFn: markNotificationRead,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: listKey });
      await queryClient.invalidateQueries({ queryKey: unreadKey });
    },
  });
  const markAll = useMutation({
    mutationFn: markAllNotificationsRead,
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: listKey });
      await queryClient.invalidateQueries({ queryKey: unreadKey });
    },
  });
  const { fetchNextPage, hasNextPage, isFetching, isError } = list;
  useEffect(() => {
    const target = sentinel.current;
    if (!target || typeof IntersectionObserver === "undefined" || !hasNextPage || isFetching || isError) return;
    const observer = new IntersectionObserver((entries) => {
      if (entries.some((entry) => entry.isIntersecting)) void fetchNextPage({ cancelRefetch: false });
    }, { rootMargin: "200px" });
    observer.observe(target);
    return () => observer.disconnect();
  }, [fetchNextPage, hasNextPage, isFetching, isError]);

  const items = [...new Map(list.data?.pages.flatMap((page) => page.items).map((item) => [item.id, item])).values()];
  return <section className={styles.page}>
    <div className={styles.intro}>
      <p className={styles.eyebrow}>Notifications</p>
      <h1>Stay current with people who interact with you.</h1>
      <p>Follows, likes, comments, replies and tags arrive here. Only you can see your notifications.</p>
    </div>
    <div className={styles.heading}>
      <p role="status">{typeof unread.data === "number" ? `${unread.data} unread` : "Checking unread count."}</p>
      <div className={styles.actions}>
        <button className={styles.button} type="button" disabled={list.isFetching}
          onClick={() => void queryClient.resetQueries({ queryKey: listKey })}>Refresh</button>
        <button className={styles.button} type="button" disabled={markAll.isPending || unread.data === 0 || unread.data == null}
          onClick={() => void markAll.mutateAsync()}>Mark all read</button>
      </div>
    </div>
    {list.isPending && <p className={styles.state} role="status">Loading notifications.</p>}
    {list.isError && <div className={styles.state}>
      <p role="alert">{getApiErrorMessage(list.error)}</p>
      <button className={styles.button} type="button" onClick={() => void list.refetch()}>Retry</button>
    </div>}
    {!list.isPending && !list.isError && items.length === 0 && <div className={styles.state}>
      <p>No notifications yet. When people follow you or react to your posts, those updates appear here.</p>
      <Link to="/explore">Explore public posts</Link>
    </div>}
    <ul className={styles.list}>
      {items.map((item) => <li key={item.id} className={`${styles.item} ${item.isRead ? "" : styles.itemUnread}`}>
        <div className={styles.meta}>
          <strong>{item.actor?.displayName ?? "Someone"}</strong>
          <time dateTime={item.createdAtUtc}>{new Date(item.createdAtUtc).toLocaleString(undefined, { dateStyle: "medium", timeStyle: "short" })}</time>
        </div>
        <p className={styles.body}>{describe(item)}</p>
        <div className={styles.linkRow}>
          {item.actor && <Link to={`/people/${encodeURIComponent(item.actor.username)}`}>View profile</Link>}
          {item.postId && <Link to={`/posts/${encodeURIComponent(item.postId)}`}>Open post</Link>}
          {item.messageId && <Link to={item.conversationId ? `/messages?conversation=${encodeURIComponent(item.conversationId)}` : "/messages"}>Open message</Link>}
          {!item.isRead && <button className={styles.button} type="button" disabled={markOne.isPending}
            onClick={() => void markOne.mutateAsync(item.id)}>Mark read</button>}
        </div>
      </li>)}
    </ul>
    <div ref={sentinel} aria-hidden="true" />
    {list.isFetchingNextPage && <p className={styles.state} role="status">Loading more notifications.</p>}
  </section>;
}
