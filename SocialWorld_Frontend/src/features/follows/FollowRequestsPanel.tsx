import { useCallback, useEffect, useState } from "react";
import axios from "axios";
import { Link } from "react-router-dom";
import { getApiErrorMessage } from "../../api/client";
import { approveFollowRequest, declineFollowRequest, getFollowRequests, type FollowRequestItem } from "./api";
import styles from "../../pages/ProfilePage.module.css";

export function FollowRequestsPanel({ refreshKey, onHandled }: { refreshKey: number; onHandled: () => void }) {
  const [items, setItems] = useState<FollowRequestItem[]>([]);
  const [cursor, setCursor] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [error, setError] = useState("");

  const load = useCallback(async (next: string | null) => {
    setLoading(true);
    setError("");
    try {
      const page = await getFollowRequests(next);
      setItems((current) => next ? [...current, ...page.items] : page.items);
      setCursor(page.hasMore ? page.nextCursor : null);
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    void load(null);
  }, [load, refreshKey]);

  async function handle(item: FollowRequestItem, approve: boolean) {
    setBusyId(item.id);
    setError("");
    try {
      if (approve) await approveFollowRequest(item.id);
      else await declineFollowRequest(item.id);
      setItems((current) => current.filter((entry) => entry.id !== item.id));
      onHandled();
    } catch (reason: unknown) {
      if (axios.isAxiosError(reason) && reason.response?.status === 404) {
        setItems((current) => current.filter((entry) => entry.id !== item.id));
        setError("That request was already handled.");
      } else {
        setError(getApiErrorMessage(reason));
      }
    } finally {
      setBusyId(null);
    }
  }

  return <div className={styles.requests} aria-busy={loading}>
    <h2>Follow requests</h2>
    {error && <p className={styles.error} role="alert">{error}</p>}
    {!loading && items.length === 0 && !error && <p className={styles.hint}>No one is waiting for approval.</p>}
    {items.length > 0 && <ul className={styles.people}>
      {items.map((item) => <li key={item.id} className={styles.personRow}>
        <Link to={`/people/${encodeURIComponent(item.username)}`} className={styles.personLink}>
          <strong>{item.displayName}</strong><span>@{item.username}</span>
        </Link>
        <span className={styles.rowActions}>
          <button type="button" className={styles.follow} disabled={busyId === item.id} onClick={() => void handle(item, true)} aria-label={`Approve @${item.username}`}>Approve</button>
          <button type="button" className={styles.secondary} disabled={busyId === item.id} onClick={() => void handle(item, false)} aria-label={`Decline @${item.username}`}>Decline</button>
        </span>
      </li>)}
    </ul>}
    {cursor && <button type="button" className={styles.secondary} disabled={loading} onClick={() => void load(cursor)}>Show more requests</button>}
  </div>;
}
