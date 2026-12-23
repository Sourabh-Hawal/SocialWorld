import { useCallback, useEffect, useState, type FormEvent } from "react";
import axios from "axios";
import { Link } from "react-router-dom";
import { getApiErrorMessage } from "../api/client";
import { useTheme, type ThemeMode } from "../app/theme";
import {
  getBlockedAccounts,
  getSettings,
  unblockUser,
  updateSettings,
  type AccountSettings,
  type BlockedAccount,
} from "../features/privacy/api";
import styles from "./ProfilePage.module.css";

const themes: { value: ThemeMode; label: string }[] = [
  { value: "system", label: "Match my device" },
  { value: "light", label: "Light" },
  { value: "dark", label: "Dark" },
];

export function SettingsPage() {
  const { setMode } = useTheme();
  const [saved, setSaved] = useState<AccountSettings | null>(null);
  const [isPrivate, setIsPrivate] = useState(false);
  const [theme, setTheme] = useState<ThemeMode>("system");
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  const load = useCallback(async () => {
    const next = await getSettings();
    setSaved(next);
    setIsPrivate(next.isPrivate);
    setTheme(next.theme);
  }, []);

  useEffect(() => {
    load().catch((reason: unknown) => setError(getApiErrorMessage(reason)));
  }, [load]);

  async function onSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!saved) return;
    setSaving(true);
    setMessage("");
    setError("");
    try {
      const next = await updateSettings({ isPrivate, theme }, saved.version);
      setSaved(next);
      setMode(next.theme);
      setMessage(next.isPrivate && !saved.isPrivate
        ? "Settings saved. New followers now need your approval."
        : "Settings saved.");
    } catch (reason: unknown) {
      if (axios.isAxiosError(reason) && reason.response?.status === 412) {
        setError("Your settings changed somewhere else. The latest values are shown; review them and save again.");
        await load().catch(() => undefined);
      } else {
        setError(getApiErrorMessage(reason));
      }
    } finally {
      setSaving(false);
    }
  }

  const dirty = saved !== null && (saved.isPrivate !== isPrivate || saved.theme !== theme);
  return <section className={styles.page}>
    <div className={styles.intro}>
      <p className={styles.eyebrow}>Settings</p>
      <h1>Privacy and display</h1>
      <p>Choose who can follow you, how SocialWorld looks, and who you have blocked.</p>
    </div>
    <div className={styles.connections}>
      <form className={styles.requests} onSubmit={(event) => void onSubmit(event)} aria-busy={!saved || saving}>
        <h2>Account</h2>
        {!saved && !error && <p className={styles.status} role="status">Loading settings.</p>}
        <label className={styles.checkbox}>
          <input type="checkbox" checked={isPrivate} disabled={!saved || saving} onChange={(event) => setIsPrivate(event.target.checked)} />
          Private account
        </label>
        <p className={styles.hint}>
          People who don't follow you see only your name and picture. Making the account public approves every pending request.
        </p>
        <fieldset className={styles.choices} disabled={!saved || saving}>
          <legend>Theme</legend>
          {themes.map((option) => <label key={option.value} className={styles.checkbox}>
            <input type="radio" name="theme" value={option.value} checked={theme === option.value} onChange={() => setTheme(option.value)} />
            {option.label}
          </label>)}
        </fieldset>
        {error && <p className={styles.error} role="alert">{error}</p>}
        {message && <p className={styles.notice} role="status">{message}</p>}
        <div className={styles.settingsActions}>
          <button type="submit" className={styles.follow} disabled={!dirty || saving}>{saving ? "Saving" : "Save settings"}</button>
          <Link className={styles.secondary} to="/profile">Back to your profile</Link>
        </div>
      </form>
      <BlockedAccounts />
    </div>
  </section>;
}

function BlockedAccounts() {
  const [items, setItems] = useState<BlockedAccount[]>([]);
  const [cursor, setCursor] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [error, setError] = useState("");

  const load = useCallback(async (next: string | null) => {
    setLoading(true);
    setError("");
    try {
      const page = await getBlockedAccounts(next);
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
  }, [load]);

  async function unblock(item: BlockedAccount) {
    setBusyId(item.userId);
    setError("");
    try {
      await unblockUser(item.userId);
      setItems((current) => current.filter((entry) => entry.userId !== item.userId));
    } catch (reason: unknown) {
      setError(getApiErrorMessage(reason));
    } finally {
      setBusyId(null);
    }
  }

  return <div className={styles.requests} aria-busy={loading}>
    <h2>Blocked accounts</h2>
    {error && <p className={styles.error} role="alert">{error}</p>}
    {!loading && items.length === 0 && !error && <p className={styles.hint}>You haven't blocked anyone.</p>}
    {items.length > 0 && <ul className={styles.people}>
      {items.map((item) => <li key={item.userId} className={styles.personRow}>
        <span className={styles.personLink}><strong>{item.displayName}</strong><span>@{item.username}</span></span>
        <button type="button" className={styles.secondary} disabled={busyId === item.userId} onClick={() => void unblock(item)} aria-label={`Unblock @${item.username}`}>Unblock</button>
      </li>)}
    </ul>}
    {cursor && <button type="button" className={styles.secondary} disabled={loading} onClick={() => void load(cursor)}>Show more blocked accounts</button>}
  </div>;
}
