import { useId, useState, type FormEvent } from "react";
import { useNavigate } from "react-router-dom";
import type { SearchType } from "./api";
import styles from "./Search.module.css";

export function SearchForm({ initialQuery = "", type = "users", compact = false }: {
  initialQuery?: string; type?: SearchType; compact?: boolean;
}) {
  const [draft, setDraft] = useState(initialQuery);
  const navigate = useNavigate();
  const id = useId();
  function submit(event: FormEvent) {
    event.preventDefault();
    navigate(`/search?${new URLSearchParams({ q: draft.trim(), type })}`);
  }
  return <form role="search" aria-label={compact ? "Search SocialWorld" : "Search results"}
    className={`${styles.form} ${compact ? styles.compact : ""}`} onSubmit={submit}>
    <label className={styles.field} htmlFor={id}>
      <span className={compact ? styles.srOnly : undefined}>{compact ? "Search SocialWorld" : "Search terms"}</span>
      <input id={id} type="search" value={draft} onChange={(event) => setDraft(event.target.value)}
        placeholder={compact ? "Search SocialWorld" : "People, hashtags or public posts"} autoComplete="off" />
    </label>
    <button className={styles.button} type="submit">Search</button>
  </form>;
}
