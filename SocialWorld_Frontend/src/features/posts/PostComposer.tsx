import { useState, type FormEvent } from "react";
import { getApiErrorMessage, getApiFieldErrors } from "../../api/client";
import { createPost, type Post } from "./api";
import styles from "./Posts.module.css";
import { validateUploadFile } from "../../lib/fileValidation";

const maxFiles = 10;
const maxBytes = 10 * 1024 * 1024;
const imageTypes = ["image/jpeg", "image/png"] as const;

export function PostComposer({ onCreated }: { onCreated: (post: Post) => void }) {
  const [files, setFiles] = useState<File[]>([]);
  const [caption, setCaption] = useState("");
  const [location, setLocation] = useState("");
  const [hashtags, setHashtags] = useState("");
  const [error, setError] = useState("");
  const [fieldErrors, setFieldErrors] = useState<Record<string, string[]>>({});
  const [busy, setBusy] = useState(false);

  function onPick(list: FileList | null) {
    if (!list || list.length === 0) return;
    const next = [...files, ...Array.from(list)].slice(0, maxFiles);
    const invalid = next.map((file) => validateUploadFile(file, { maxBytes, allowedTypes: imageTypes, label: "Each image" })).find(Boolean);
    if (invalid) {
      setError(invalid);
      return;
    }
    setError("");
    setFiles(next);
  }

  async function onSubmit(event: FormEvent) {
    event.preventDefault();
    if (files.length === 0) {
      setError("Add at least one JPEG or PNG image.");
      return;
    }
    setBusy(true);
    setError("");
    setFieldErrors({});
    try {
      const tags = hashtags
        .split(/[\s,]+/)
        .map((tag) => tag.trim().replace(/^#/, ""))
        .filter(Boolean);
      const post = await createPost({
        files,
        caption: caption.trim() || undefined,
        location: location.trim() || undefined,
        hashtags: tags.length > 0 ? tags : undefined,
      });
      setFiles([]);
      setCaption("");
      setLocation("");
      setHashtags("");
      onCreated(post);
    } catch (reason: unknown) {
      setFieldErrors(getApiFieldErrors(reason));
      setError(getApiErrorMessage(reason));
    } finally {
      setBusy(false);
    }
  }

  return <form className={styles.composer} onSubmit={(event) => void onSubmit(event)} aria-busy={busy}>
    <h2>New post</h2>
    <p className={styles.hint}>Share up to {maxFiles} JPEG or PNG images. Captions, places, and hashtags are optional.</p>
    {error && <p className={styles.error} role="alert">{error}</p>}
    <label className={styles.fileLabel}>Photos
      <input type="file" accept="image/png,image/jpeg" multiple onChange={(event) => onPick(event.target.files)} disabled={busy} />
    </label>
    {files.length > 0 && <p className={styles.hint} role="status">{files.length} image{files.length === 1 ? "" : "s"} selected.</p>}
    <label>Post caption
      <textarea value={caption} onChange={(event) => setCaption(event.target.value)} maxLength={2200} rows={3} aria-invalid={Boolean(fieldErrors.caption)} />
      {fieldErrors.caption && <span className={styles.fieldError}>{fieldErrors.caption[0]}</span>}
    </label>
    <label>Post location
      <input value={location} onChange={(event) => setLocation(event.target.value)} maxLength={100} aria-invalid={Boolean(fieldErrors.location)} />
      {fieldErrors.location && <span className={styles.fieldError}>{fieldErrors.location[0]}</span>}
    </label>
    <label>Post hashtags
      <input value={hashtags} onChange={(event) => setHashtags(event.target.value)} placeholder="sunrise quiet_walk" aria-invalid={Boolean(fieldErrors.hashtags)} />
      {fieldErrors.hashtags && <span className={styles.fieldError}>{fieldErrors.hashtags[0]}</span>}
    </label>
    <button className={styles.submit} type="submit" disabled={busy || files.length === 0}>{busy ? "Publishing..." : "Publish post"}</button>
  </form>;
}
