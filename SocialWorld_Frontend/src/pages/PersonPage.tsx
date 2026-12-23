import { useEffect, useState } from "react";
import axios from "axios";
import { Link, Navigate, useParams } from "react-router-dom";
import { getApiErrorMessage } from "../api/client";
import { useAuth } from "../features/auth/useAuth";
import { followUser, unfollowUser } from "../features/follows/api";
import { blockUser, unblockUser } from "../features/privacy/api";
import { PostGallery } from "../features/posts/PostGallery";
import { getProfile, type Profile } from "../features/profile/api";
import { initialsFor, useAvatarPreview } from "../features/profile/useAvatarPreview";
import styles from "./ProfilePage.module.css";
import { ReportDialog } from "../features/moderation/ReportDialog";
import { reportTargets } from "../features/moderation/api";
import { safeExternalUrl } from "../lib/safeUrl";

export function PersonPage() {
  const { username = "" } = useParams();
  const { session } = useAuth();
  const [profile, setProfile] = useState<Profile | null>(null);
  const [missing, setMissing] = useState(false);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [confirmBlock, setConfirmBlock] = useState(false);
  const [reporting, setReporting] = useState(false);
  const preview = useAvatarPreview(profile?.avatarUrl);
  const isOwn = Boolean(session) && username.toLowerCase() === session?.account.username.toLowerCase();

  useEffect(() => {
    if (isOwn) return;
    let active = true;
    setLoading(true);
    setMissing(false);
    setError("");
    getProfile(username)
      .then((next) => {
        if (!active) return;
        setProfile(next);
        setLoading(false);
      })
      .catch((reason: unknown) => {
        if (!active) return;
        if (axios.isAxiosError(reason) && reason.response?.status === 404) setMissing(true);
        else setError(getApiErrorMessage(reason));
        setProfile(null);
        setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [username, isOwn]);

  if (isOwn || profile?.relationship === "self") return <Navigate to="/profile" replace />;
  if (loading && !profile) return <p className={styles.status} role="status">Loading profile.</p>;
  if (missing) {
    return <section className={styles.page}><div className={styles.intro}><p className={styles.eyebrow}>People</p><h1>Profile not found</h1>
      <p>No active SocialWorld account uses @{username}.</p></div><Link className={styles.secondary} to="/profile">Back to your profile</Link></section>;
  }
  if (!profile) return <section className={styles.page}><p className={styles.error} role="alert">{error || "This profile could not be loaded."}</p></section>;

  const current = profile;
  const websiteUrl = safeExternalUrl(current.website);
  async function run(action: () => Promise<void>) {
    setBusy(true);
    setError("");
    try {
      await action();
      setProfile(await getProfile(current.username));
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason));
    } finally {
      setBusy(false);
      setConfirmBlock(false);
    }
  }

  const toggleFollow = () => run(() => current.relationship === "none" || current.relationship === null
    ? followUser(current.userId).then(() => undefined)
    : unfollowUser(current.userId));

  const blocked = current.relationship === "blocked";
  const canSeeLists = !current.isRestricted && (!current.isPrivate || current.relationship === "following");
  const joined = new Date(current.joinedAtUtc).toLocaleDateString(undefined, { dateStyle: "long" });
  const base = `/people/${encodeURIComponent(current.username)}`;
  return <section className={styles.page}>
    <div className={styles.intro}>
      <p className={styles.eyebrow}>People</p>
      <h1>{current.displayName}</h1>
      <p>Joined {joined}.</p>
    </div>
    <div className={styles.layout}>
      <aside className={styles.identity}>
        <div className={styles.avatarFrame}>
          {preview
            ? <img className={styles.avatar} src={preview} alt={`${current.displayName}'s profile picture`} />
            : <span className={styles.initials} aria-hidden="true">{initialsFor(current.displayName)}</span>}
        </div>
        <p className={styles.handle}>@{current.username}</p>
        {!current.isRestricted && <ul className={styles.counts}>
          <li><strong>{current.postCount ?? 0}</strong> posts</li>
          <li>{canSeeLists ? <Link to={`${base}/following`}><strong>{current.followingCount ?? 0}</strong> following</Link> : <><strong>{current.followingCount ?? 0}</strong> following</>}</li>
          <li>{canSeeLists ? <Link to={`${base}/followers`}><strong>{current.followerCount ?? 0}</strong> followers</Link> : <><strong>{current.followerCount ?? 0}</strong> followers</>}</li>
        </ul>}
        {error && <p className={styles.error} role="alert">{error}</p>}
        {current.relationship === "following" && <button type="button" className={styles.secondary} disabled={busy} onClick={() => void toggleFollow()}>Unfollow</button>}
        {current.relationship === "requested" && <>
          <p className={styles.notice} role="status">Request sent</p>
          <button type="button" className={styles.secondary} disabled={busy} onClick={() => void toggleFollow()}>Cancel request</button>
        </>}
        {(current.relationship === "none" || current.relationship === null) &&
          <button type="button" className={styles.follow} disabled={busy} onClick={() => void toggleFollow()}>Follow</button>}
        {!blocked && <Link className={styles.secondary} to={`/messages?user=${encodeURIComponent(current.userId)}`}>Message</Link>}
        {!blocked && <button type="button" className={styles.secondary} disabled={busy} onClick={() => setReporting(true)}>Report account</button>}
        {blocked && <button type="button" className={styles.follow} disabled={busy} onClick={() => void run(() => unblockUser(current.userId))}>Unblock</button>}
        {!blocked && current.relationship !== null && !confirmBlock &&
          <button type="button" className={styles.secondary} disabled={busy} onClick={() => setConfirmBlock(true)}>Block</button>}
        {confirmBlock && <div className={styles.confirm} role="group" aria-label={`Block @${current.username}`}>
          <p className={styles.hint}>Blocking removes follows and follow requests between you and @{current.username}. Neither of you will see the other.</p>
          <span className={styles.rowActions}>
            <button type="button" className={styles.follow} disabled={busy} onClick={() => void run(() => blockUser(current.userId))}>Confirm block</button>
            <button type="button" className={styles.secondary} disabled={busy} onClick={() => setConfirmBlock(false)}>Cancel</button>
          </span>
        </div>}
      </aside>
      <div className={styles.form}>
        {blocked && <p className={styles.notice} role="status">You blocked this account. Unblocking does not restore earlier follows.</p>}
        {!blocked && current.isRestricted && <p className={styles.notice}>This account is private. Follow requests need their approval before you can see their profile details, followers, and following.</p>}
        {!blocked && !current.isRestricted && current.isPrivate && !canSeeLists && <p className={styles.notice}>This account is private. Follow requests need their approval before you can see their followers and following.</p>}
        {current.bio ? <p className={styles.bio}>{current.bio}</p> : !current.isRestricted && <p className={styles.hint}>No bio yet.</p>}
        {current.website && <p className={styles.hint}>{websiteUrl
          ? <a href={websiteUrl} target="_blank" rel="noopener noreferrer nofollow">{current.website}</a>
          : current.website}</p>}
        {current.location && <p className={styles.hint}>{current.location}</p>}
      </div>
    </div>
    {!current.isRestricted && <section aria-label={`${current.displayName}'s posts`}>
      <h2 className={styles.sectionTitle}>Posts</h2>
      <PostGallery userId={current.userId} emptyLabel={`@${current.username} has not published a visible post yet.`} />
    </section>}
    {reporting && <ReportDialog targetType={reportTargets.user} targetId={current.userId} label="account" onClose={() => setReporting(false)} />}
  </section>;
}
