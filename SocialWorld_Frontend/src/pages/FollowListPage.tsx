import { useCallback, useEffect, useState } from "react";
import axios from "axios";
import { Link, useParams } from "react-router-dom";
import { getApiErrorMessage } from "../api/client";
import { getFollowList, type FollowListItem, type FollowListKind } from "../features/follows/api";
import { getProfile, type Profile } from "../features/profile/api";
import styles from "./ProfilePage.module.css";

export function FollowListPage({ kind }: { kind: FollowListKind }) {
  const { username = "" } = useParams();
  const [profile, setProfile] = useState<Profile | null>(null);
  const [items, setItems] = useState<FollowListItem[]>([]);
  const [cursor, setCursor] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [hidden, setHidden] = useState(false);
  const [error, setError] = useState("");

  const load = useCallback(async (owner: Profile, next: string | null) => {
    setLoading(true);
    setError("");
    try {
      const page = await getFollowList(owner.userId, kind, next);
      setItems((current) => next ? [...current, ...page.items] : page.items);
      setCursor(page.hasMore ? page.nextCursor : null);
    } catch (reason: unknown) {
      if (axios.isAxiosError(reason) && reason.response?.status === 404) setHidden(true);
      else setError(getApiErrorMessage(reason));
    } finally {
      setLoading(false);
    }
  }, [kind]);

  useEffect(() => {
    let active = true;
    setProfile(null);
    setItems([]);
    setCursor(null);
    setHidden(false);
    setError("");
    setLoading(true);
    getProfile(username)
      .then((owner) => {
        if (!active) return;
        setProfile(owner);
        void load(owner, null);
      })
      .catch((reason: unknown) => {
        if (!active) return;
        if (axios.isAxiosError(reason) && reason.response?.status === 404) setHidden(true);
        else setError(getApiErrorMessage(reason));
        setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [username, load]);

  const title = kind === "followers" ? "Followers" : "Following";
  const ownerPath = profile?.relationship === "self" ? "/profile" : `/people/${encodeURIComponent(username)}`;
  return <section className={styles.page}>
    <div className={styles.intro}>
      <p className={styles.eyebrow}>@{username}</p>
      <h1>{title}</h1>
      <p><Link to={ownerPath}>Back to profile</Link></p>
    </div>
    <div className={styles.form} aria-busy={loading}>
      {hidden && <p className={styles.notice}>This list is private or the account was not found.</p>}
      {error && <p className={styles.error} role="alert">{error}</p>}
      {!hidden && !error && !loading && items.length === 0 &&
        <p className={styles.hint}>{kind === "followers" ? "No followers yet." : "Not following anyone yet."}</p>}
      {items.length > 0 && <ul className={styles.people} aria-label={title}>
        {items.map((item) => <li key={item.userId} className={styles.personRow}>
          <Link to={`/people/${encodeURIComponent(item.username)}`} className={styles.personLink}>
            <strong>{item.displayName}</strong><span>@{item.username}</span>
          </Link>
        </li>)}
      </ul>}
      {cursor && profile && <button type="button" className={styles.secondary} disabled={loading} onClick={() => void load(profile, cursor)}>Show more</button>}
    </div>
  </section>;
}
