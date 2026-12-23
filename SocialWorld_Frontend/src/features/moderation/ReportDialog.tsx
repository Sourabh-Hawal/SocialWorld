import { useState, type FormEvent } from "react";
import { getApiErrorMessage } from "../../api/client";
import { createReport } from "./api";
import styles from "./Moderation.module.css";

export function ReportDialog({ targetType, targetId, label, onClose }: { targetType: number; targetId: string; label: string; onClose: () => void }) {
  const [reason, setReason] = useState("");
  const [description, setDescription] = useState("");
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [busy, setBusy] = useState(false);
  async function submit(event: FormEvent) {
    event.preventDefault();
    if (!reason.trim() || busy) return;
    setBusy(true); setError("");
    try { await createReport(targetType, targetId, reason, description); setMessage("Report submitted privately."); }
    catch (cause: unknown) { setError(getApiErrorMessage(cause)); }
    finally { setBusy(false); }
  }
  return <div className={styles.backdrop} role="presentation" onMouseDown={(event) => { if (event.target === event.currentTarget) onClose(); }}>
    <section className={styles.dialog} role="dialog" aria-modal="true" aria-labelledby="report-heading">
      <div className={styles.dialogHeader}><h2 id="report-heading">Report {label}</h2><button className={styles.close} type="button" onClick={onClose} aria-label="Close report dialog">×</button></div>
      {message ? <><p className={styles.notice} role="status">{message}</p><button className={styles.submit} type="button" onClick={onClose}>Done</button></> : <form onSubmit={(event) => void submit(event)}>
        {error && <p className={styles.error} role="alert">{error}</p>}
        <label>Reason<input required maxLength={50} value={reason} onChange={(event) => setReason(event.target.value)} /></label>
        <label>Details <span className={styles.hint}>(optional)</span><textarea maxLength={1000} rows={4} value={description} onChange={(event) => setDescription(event.target.value)} /></label>
        <p className={styles.hint}>Reports are visible only to authorized moderators and administrators.</p>
        <div className={styles.actions}><button className={styles.submit} type="submit" disabled={busy}>{busy ? "Submitting..." : "Submit report"}</button><button className={styles.cancel} type="button" disabled={busy} onClick={onClose}>Cancel</button></div>
      </form>}
    </section>
  </div>;
}
