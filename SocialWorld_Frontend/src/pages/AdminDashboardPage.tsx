import { useState } from "react";
import { useInfiniteQuery, useQuery, useQueryClient } from "@tanstack/react-query";
import { getApiErrorMessage } from "../api/client";
import { useAuth } from "../features/auth/useAuth";
import { getAdminStatistics, listAdminUsers, reactivateAdminUser, suspendAdminUser, type AdminUser } from "../features/admin/api";
import styles from "../features/admin/Admin.module.css";

function UserRow({ user, currentId }: { user: AdminUser; currentId: string }) {
  const queryClient = useQueryClient();
  const [suspending, setSuspending] = useState(false);
  const [reason, setReason] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const isSelf = user.id === currentId;
  async function refresh() {
    await Promise.all([
      queryClient.invalidateQueries({ queryKey: ["admin-statistics"] }),
      queryClient.invalidateQueries({ queryKey: ["admin-users"] }),
    ]);
  }
  async function suspend() {
    if (!reason.trim() || busy) return;
    setBusy(true); setError("");
    try { await suspendAdminUser(user.id, reason); setReason(""); setSuspending(false); await refresh(); }
    catch (cause: unknown) { setError(getApiErrorMessage(cause)); }
    finally { setBusy(false); }
  }
  async function reactivate() {
    if (busy) return;
    setBusy(true); setError("");
    try { await reactivateAdminUser(user.id); await refresh(); }
    catch (cause: unknown) { setError(getApiErrorMessage(cause)); }
    finally { setBusy(false); }
  }
  return <li className={styles.user}>
    <div className={styles.userHeader}>
      <div className={styles.identity}><strong>{user.displayName} <span>@{user.username}</span></strong><span>{user.email}</span><span className={styles.meta}>Joined {new Date(user.createdAtUtc).toLocaleDateString()} · {user.roles.join(", ") || "User"}</span></div>
      <span className={`${styles.status} ${user.isSuspended ? styles.suspended : ""}`}>{user.isSuspended ? "Suspended" : "Active"}</span>
    </div>
    {error && <p className={styles.error} role="alert">{error}</p>}
    <div className={styles.actions}>
      {user.isSuspended ? <button type="button" className={`${styles.button} ${styles.primary}`} disabled={busy || isSelf} onClick={() => void reactivate()}>{busy ? "Working…" : "Reactivate"}</button>
        : <button type="button" className={`${styles.button} ${styles.danger}`} disabled={busy || isSelf} aria-expanded={suspending} onClick={() => setSuspending((open) => !open)}>{suspending ? "Close suspension form" : "Suspend account"}</button>}
      {isSelf && <span className={styles.hint}>Your own administrator account is protected.</span>}
    </div>
    {suspending && !user.isSuspended && <div className={styles.reason}>
      <div className={styles.field}><label htmlFor={`reason-${user.id}`}>Suspension reason</label><textarea id={`reason-${user.id}`} value={reason} maxLength={500} onChange={(event) => setReason(event.target.value)} placeholder="Explain the administrative decision." /></div>
      <div className={styles.reasonActions}><button type="button" className={`${styles.button} ${styles.danger}`} disabled={busy || !reason.trim()} onClick={() => void suspend()}>{busy ? "Suspending…" : "Confirm suspension"}</button><button type="button" className={styles.button} disabled={busy} onClick={() => setSuspending(false)}>Cancel</button></div>
    </div>}
  </li>;
}

export function AdminDashboardPage() {
  const { session } = useAuth();
  const [searchInput, setSearchInput] = useState("");
  const [query, setQuery] = useState("");
  const isAdmin = session?.account.role === "Admin";
  const stats = useQuery({ queryKey: ["admin-statistics", session?.account.id], queryFn: ({ signal }) => getAdminStatistics(signal), enabled: isAdmin, retry: false });
  const users = useInfiniteQuery({ queryKey: ["admin-users", session?.account.id, query], initialPageParam: null as string | null, queryFn: ({ pageParam, signal }) => listAdminUsers(query, pageParam, signal), getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined, enabled: isAdmin, retry: false });
  if (!isAdmin) return <section className={styles.page}><p className={styles.error} role="alert">Administrator access is required.</p></section>;
  const items = users.data?.pages.flatMap((page) => page.items) ?? [];
  const values = stats.data;
  return <section className={styles.page}>
    <div className={styles.intro}><p className={styles.eyebrow}>Administration</p><h1>Keep SocialWorld healthy.</h1><p>Review account health and apply carefully scoped, audited account controls.</p></div>
    {stats.isPending && <p className={styles.state} role="status">Loading platform statistics.</p>}
    {stats.isError && <p className={styles.error} role="alert">{getApiErrorMessage(stats.error)}</p>}
    {values && <dl className={styles.stats}><div className={styles.stat}><dt>Total accounts</dt><dd>{values.totalUsers}</dd></div><div className={styles.stat}><dt>Active accounts</dt><dd>{values.activeUsers}</dd></div><div className={styles.stat}><dt>Suspended accounts</dt><dd>{values.suspendedUsers}</dd></div><div className={styles.stat}><dt>Total posts</dt><dd>{values.totalPosts}</dd></div><div className={styles.stat}><dt>Total reports</dt><dd>{values.totalReports}</dd></div><div className={styles.stat}><dt>Pending reports</dt><dd>{values.pendingReports}</dd></div></dl>}
    <div className={styles.panel}><div className={styles.heading}><h2>Account management</h2><span className={styles.hint}>Search is limited and results are audited.</span></div>
      <form className={styles.search} onSubmit={(event) => { event.preventDefault(); setQuery(searchInput.trim()); }}><div className={styles.field}><label htmlFor="admin-search">Search accounts</label><input id="admin-search" value={searchInput} maxLength={80} onChange={(event) => setSearchInput(event.target.value)} placeholder="Username, display name or email" /></div><button className={`${styles.button} ${styles.primary}`} type="submit">Search</button></form>
      {users.isPending && <p className={styles.state} role="status">Loading accounts.</p>}{users.isError && <p className={styles.error} role="alert">{getApiErrorMessage(users.error)}</p>}
      {!users.isPending && !users.isError && items.length === 0 && <p className={styles.empty}>No accounts match this search.</p>}
      <ul className={styles.list}>{items.map((user) => <UserRow key={user.id} user={user} currentId={session.account.id} />)}</ul>
      {users.hasNextPage && <button className={styles.button} type="button" disabled={users.isFetchingNextPage} onClick={() => void users.fetchNextPage()}>{users.isFetchingNextPage ? "Loading…" : "Load more accounts"}</button>}
    </div>
  </section>;
}
