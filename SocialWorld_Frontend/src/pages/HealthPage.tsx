import { HealthStatus } from "../features/health/HealthStatus";
import styles from "./Pages.module.css";

export function HealthPage() {
  return <section className={styles.page}>
    <p className={styles.eyebrow}>Foundation diagnostics</p>
    <h1>System status</h1>
    <p className={styles.lede}>This screen calls the real SocialWorld API readiness endpoint.</p>
    <article className={styles.card}><h2>API readiness</h2><HealthStatus /><p className={styles.muted}>The backend checks its SQL Server LocalDB connection and installed migration state.</p></article>
  </section>;
}
