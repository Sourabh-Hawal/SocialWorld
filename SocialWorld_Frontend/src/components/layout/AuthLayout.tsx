import { Link, Outlet } from "react-router-dom";
import { SocialWorldLogo } from "../branding";
import styles from "./AuthLayout.module.css";

export function AuthLayout() {
  return <div className={styles.shell}>
    <header className={styles.header}><Link to="/login" aria-label="SocialWorld sign in"><SocialWorldLogo size="small" /></Link><Link className={styles.homeLink} to="/login">Sign in</Link></header>
    <main className={styles.main}><Outlet /></main>
    <footer className={styles.footer}>SocialWorld · A little more human.</footer>
  </div>;
}


