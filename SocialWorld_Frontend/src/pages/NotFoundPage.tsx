import { Link } from "react-router-dom";
import styles from "./Pages.module.css";

export function NotFoundPage() {
  return <section className={styles.page}><p className={styles.eyebrow}>404</p><h1>That page has wandered off.</h1><p className={styles.lede}>Return to the SocialWorld home.</p><Link className={styles.primaryAction} to="/">Back home</Link></section>;
}
