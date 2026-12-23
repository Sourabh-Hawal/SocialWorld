import { useEffect, useState, type FormEvent } from "react";
import axios from "axios";
import { Link, useNavigate } from "react-router-dom";
import { getApiErrorMessage, getApiFieldErrors } from "../api/client";
import { useAuth } from "../features/auth/useAuth";
import { getSession, setSession } from "../features/auth/memory";
import { setPrivateAccount } from "../features/follows/api";
import { FollowRequestsPanel } from "../features/follows/FollowRequestsPanel";
import { PostComposer } from "../features/posts/PostComposer";
import { PostGallery } from "../features/posts/PostGallery";
import { getProfile, removeAvatar, updateProfile, uploadAvatar, type Profile } from "../features/profile/api";
import { initialsFor, useAvatarPreview } from "../features/profile/useAvatarPreview";
import styles from "./ProfilePage.module.css";
import { validateUploadFile } from "../lib/fileValidation";

const avatarMaxBytes = 10 * 1024 * 1024;
const avatarTypes = ["image/jpeg", "image/png"] as const;

function validate(displayName: string, bio: string, website: string, location: string) {
  const errors: Record<string, string[]> = {};
  const name = displayName.trim();
  if (name.length < 2 || name.length > 80) errors.displayName = ["Display name must be 2 to 80 characters."];
  if (bio.trim().length > 500) errors.bio = ["Bio must be 500 characters or fewer."];
  if (location.trim().length > 100) errors.location = ["Location must be 100 characters or fewer."];
  const site = website.trim();
  if (site) {
    try {
      const uri = new URL(site);
      if (uri.protocol !== "https:" || uri.username || uri.password) {
        errors.website = ["Enter an https website without a username or password."];
      }
    } catch {
      errors.website = ["Enter an https website without a username or password."];
    }
  }
  return errors;
}

export function ProfilePage() {
  const { session } = useAuth();
  const username = session?.account.username ?? "";
  const [profile, setProfile] = useState<Profile | null>(null);
  const [reloadKey, setReloadKey] = useState(0);
  const [displayName, setDisplayName] = useState("");
  const [bio, setBio] = useState("");
  const [website, setWebsite] = useState("");
  const [location, setLocation] = useState("");
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [uploading, setUploading] = useState(false);
  const [privacySaving, setPrivacySaving] = useState(false);
  const [requestsKey, setRequestsKey] = useState(0);
  const [person, setPerson] = useState("");
  const [postsKey, setPostsKey] = useState(0);
  const [personError, setPersonError] = useState("");
  const navigate = useNavigate();
  const preview = useAvatarPreview(profile?.avatarUrl);

  useEffect(() => {
    if (!username) return;
    let active = true;
    setLoading(true);
    setError("");
    getProfile(username)
      .then((next) => {
        if (!active) return;
        setProfile(next);
        setDisplayName(next.displayName);
        setBio(next.bio ?? "");
        setWebsite(next.website ?? "");
        setLocation(next.location ?? "");
        setLoading(false);
      })
      .catch((reason: unknown) => {
        if (!active) return;
        setError(getApiErrorMessage(reason));
        setLoading(false);
      });
    return () => {
      active = false;
    };
  }, [username, reloadKey]);

  function rememberDisplayName(next: Profile) {
    const current = getSession();
    if (!current || current.account.displayName === next.displayName) return;
    setSession({ ...current, account: { ...current.account, displayName: next.displayName } });
  }

  async function onSave(event: FormEvent) {
    event.preventDefault();
    if (!profile?.version) return;
    const errors = validate(displayName, bio, website, location);
    setFieldErrors(errors);
    if (Object.keys(errors).length > 0) return;
    setSaving(true);
    setError("");
    setMessage("");
    try {
      const saved = await updateProfile(
        { displayName, bio, website, location },
        profile.version,
      );
      setProfile(saved);
      setDisplayName(saved.displayName);
      setBio(saved.bio ?? "");
      setWebsite(saved.website ?? "");
      setLocation(saved.location ?? "");
      rememberDisplayName(saved);
      setMessage("Profile saved.");
    } catch (reason: unknown) {
      const status = axios.isAxiosError(reason) ? reason.response?.status : undefined;
      if (status === 412) setError("This profile changed. Reload it and try again.");
      else {
        const nextErrors = getApiFieldErrors(reason);
        if (Object.keys(nextErrors).length > 0) setFieldErrors(nextErrors);
        else setError(getApiErrorMessage(reason));
      }
    } finally {
      setSaving(false);
    }
  }

  async function onUpload(file: File | undefined) {
    if (!file) return;
    const validationError = validateUploadFile(file, { maxBytes: avatarMaxBytes, allowedTypes: avatarTypes, label: "Profile picture" });
    if (validationError) {
      setError(validationError);
      return;
    }
    setUploading(true);
    setError("");
    setMessage("");
    try {
      const saved = await uploadAvatar(file);
      setProfile(saved);
      setMessage("Profile picture saved.");
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason));
    } finally {
      setUploading(false);
    }
  }

  async function onRemove() {
    setUploading(true);
    setError("");
    setMessage("");
    try {
      await removeAvatar();
      if (username) setProfile(await getProfile(username));
      setMessage("Profile picture removed.");
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason));
    } finally {
      setUploading(false);
    }
  }

  async function refreshCounts() {
    if (!username) return;
    try {
      const next = await getProfile(username);
      setProfile((current) => current ? { ...current, followerCount: next.followerCount, followingCount: next.followingCount, isPrivate: next.isPrivate } : next);
    } catch {
      // The counts stay as they were; the next full load corrects them.
    }
  }

  async function onPrivacy(isPrivate: boolean) {
    setPrivacySaving(true);
    setError("");
    setMessage("");
    try {
      await setPrivateAccount(isPrivate);
      await refreshCounts();
      setRequestsKey((value) => value + 1);
      setMessage(isPrivate
        ? "Your account is private. New followers need your approval."
        : "Your account is public. Pending follow requests were approved.");
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason));
    } finally {
      setPrivacySaving(false);
    }
  }

  function onFindPerson(event: FormEvent) {
    event.preventDefault();
    const target = person.trim();
    if (!/^[A-Za-z0-9_]{3,30}$/.test(target)) {
      setPersonError("Enter a username of 3 to 30 letters, numbers, or underscores.");
      return;
    }
    setPersonError("");
    navigate(`/people/${encodeURIComponent(target)}`);
  }

  if (loading && !profile) return <p className={styles.status} role="status">Loading your profile.</p>;
  if (!profile) {
    return <section className={styles.page}><p className={styles.error} role="alert">{error || "Your profile could not be loaded."}</p>
      <button type="button" className={styles.secondary} onClick={() => setReloadKey((value) => value + 1)}>Try again</button></section>;
  }

  const joined = new Date(profile.joinedAtUtc).toLocaleDateString(undefined, { dateStyle: "long" });
  return <section className={styles.page}>
    <div className={styles.intro}>
      <p className={styles.eyebrow}>Your profile</p>
      <h1>{profile.displayName}</h1>
      <p>Joined {joined}. Publish photos below and manage them from your gallery.</p>
    </div>
    <div className={styles.layout}>
      <aside className={styles.identity}>
        <div className={styles.avatarFrame}>
          {preview
            ? <img className={styles.avatar} src={preview} alt="Profile picture" />
            : <span className={styles.initials} aria-hidden="true">{initialsFor(profile.displayName)}</span>}
        </div>
        <p className={styles.handle}>@{profile.username}</p>
        <ul className={styles.counts}>
          <li><strong>{profile.postCount ?? 0}</strong> posts</li>
          <li><Link to={`/people/${encodeURIComponent(profile.username)}/following`}><strong>{profile.followingCount ?? 0}</strong> following</Link></li>
          <li><Link to={`/people/${encodeURIComponent(profile.username)}/followers`}><strong>{profile.followerCount ?? 0}</strong> followers</Link></li>
        </ul>
        <label className={styles.checkbox}>
          <input type="checkbox" checked={profile.isPrivate} disabled={privacySaving} onChange={(event) => void onPrivacy(event.target.checked)} />
          Private account
        </label>
        <p className={styles.hint}>{profile.isPrivate ? "Only followers you approve can see your bio, counts, and follower lists." : "Anyone can follow you and see your follower lists."}</p>
        <Link className={styles.secondary} to="/settings">Privacy, theme, and blocked accounts</Link>
        <label className={styles.fileLabel}>Profile picture
          <input type="file" accept="image/png,image/jpeg" onChange={(event) => void onUpload(event.target.files?.[0])} disabled={uploading} />
        </label>
        {profile.avatarUrl && <button type="button" className={styles.secondary} onClick={() => void onRemove()} disabled={uploading}>Remove picture</button>}
      </aside>
      <form className={styles.form} onSubmit={(event) => void onSave(event)} aria-busy={saving}>
        {message && <p className={styles.notice} role="status">{message}</p>}
        {error && <p className={styles.error} role="alert">{error}</p>}
        <label>Display name
          <input value={displayName} onChange={(event) => setDisplayName(event.target.value)} maxLength={80} autoComplete="name" required aria-invalid={Boolean(fieldErrors.displayName)} />
          {fieldErrors.displayName && <span className={styles.fieldError}>{fieldErrors.displayName[0]}</span>}
        </label>
        <label>Bio
          <textarea value={bio} onChange={(event) => setBio(event.target.value)} maxLength={500} rows={5} aria-invalid={Boolean(fieldErrors.bio)} />
          {fieldErrors.bio && <span className={styles.fieldError}>{fieldErrors.bio[0]}</span>}
        </label>
        <label>Website
          <input value={website} onChange={(event) => setWebsite(event.target.value)} maxLength={2048} inputMode="url" autoComplete="url" placeholder="https://" aria-invalid={Boolean(fieldErrors.website)} />
          {fieldErrors.website && <span className={styles.fieldError}>{fieldErrors.website[0]}</span>}
        </label>
        <label>Location
          <input value={location} onChange={(event) => setLocation(event.target.value)} maxLength={100} autoComplete="address-level2" aria-invalid={Boolean(fieldErrors.location)} />
          {fieldErrors.location && <span className={styles.fieldError}>{fieldErrors.location[0]}</span>}
        </label>
        <p className={styles.hint}>Your username stays @{profile.username}.</p>
        <button className={styles.submit} type="submit" disabled={saving || !profile.version}>{saving ? "Saving..." : "Save profile"}</button>
      </form>
    </div>
    <PostComposer onCreated={(post) => {
      setPostsKey((value) => value + 1);
      setProfile((current) => current ? { ...current, postCount: (current.postCount ?? 0) + (post.isArchived ? 0 : 1) } : current);
      setMessage("Post published.");
    }} />
    <section aria-label="Your posts">
      <h2 className={styles.sectionTitle}>Your posts</h2>
      <PostGallery userId={profile.userId} refreshKey={postsKey} emptyLabel="You have not published a post yet." />
    </section>
    <div className={styles.connections}>
      <FollowRequestsPanel refreshKey={requestsKey} onHandled={() => void refreshCounts()} />
      <form className={styles.requests} onSubmit={onFindPerson}>
        <h2>Find people</h2>
        <label className={styles.fieldLabel}>Username
          <input value={person} onChange={(event) => setPerson(event.target.value)} maxLength={30} autoComplete="off" aria-invalid={Boolean(personError)} />
          {personError && <span className={styles.fieldError}>{personError}</span>}
        </label>
        <button className={styles.follow} type="submit">Open profile</button>
      </form>
    </div>
  </section>;
}
