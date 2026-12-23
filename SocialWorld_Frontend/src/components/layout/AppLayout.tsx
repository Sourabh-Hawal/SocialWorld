import { NavLink, Outlet, useNavigate } from "react-router-dom";
import { useEffect, useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { useLocation } from "react-router-dom";
import { useTheme } from "../../app/theme";
import { useAuth } from "../../features/auth/useAuth";
import { getUnreadCount } from "../../features/notifications/api";
import styles from "../../features/notifications/Notifications.module.css";
import { getSettings } from "../../features/privacy/api";
import { isSearchType } from "../../features/search/api";
import { SearchForm } from "../../features/search/SearchForm";
import { SocialWorldLogo } from "../branding";
import layout from "./AppLayout.module.css";

const links = [
  { to: "/", label: "Home", icon: "⌂" },
  { to: "/stories", label: "Stories", icon: "◌" },
  { to: "/reels", label: "Reels", icon: "▶" },
  { to: "/explore", label: "Explore", icon: "✦" },
  { to: "/messages", label: "Messages", icon: "↗" },
  { to: "/notifications", label: "Notifications", icon: "♡" },
  { to: "/profile", label: "Profile", icon: "◎" },
  { to: "/saved", label: "Saved", icon: "◇" },
];

export function AppLayout() {
  const { mode, setMode } = useTheme();
  const { status, session, signOut } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const searchParams = new URLSearchParams(location.search);
  const searchType = searchParams.get("type");
  const [isSigningOut, setIsSigningOut] = useState(false);
  const accountId = status === "authenticated" ? session?.account.id : undefined;
  const navLinks = session?.account.role === "Admin"
    ? [...links, { to: "/moderation/reports", label: "Moderation", icon: "⚑" }, { to: "/admin", label: "Admin", icon: "▣" }]
    : session && session.account.role === "Moderator"
      ? [...links, { to: "/moderation/reports", label: "Moderation", icon: "⚑" }]
      : links;
  const unread = useQuery({
    queryKey: ["notifications-unread", accountId],
    queryFn: ({ signal }) => getUnreadCount(signal),
    enabled: Boolean(accountId),
    refetchOnWindowFocus: true,
    retry: false,
  });
  useEffect(() => {
    if (!accountId) return undefined;
    let active = true;
    // The header button is a quick per-device switch; the saved theme applies again at each sign-in.
    getSettings()
      .then((saved) => {
        if (active) setMode(saved.theme);
      })
      .catch(() => undefined);
    return () => {
      active = false;
    };
  }, [accountId, setMode]);
  const nextMode = mode === "system" ? "light" : mode === "light" ? "dark" : "system";
  async function onSignOut() {
    setIsSigningOut(true);
    await signOut();
    navigate("/login", { replace: true });
  }
  function labelFor(link: (typeof links)[number]) {
    if (link.to !== "/notifications" || !unread.data) return link.label;
    return <>{link.label} <span className={styles.badge} aria-label={`${unread.data} unread`}>{unread.data}</span></>;
  }
  return <div className={layout.appShell}>
    <header className={layout.header}>
      <NavLink to="/" aria-label="SocialWorld home" className={layout.brand}><SocialWorldLogo size="small" /></NavLink>
      <div className={layout.headerTools}>
        {status === "authenticated" && <SearchForm key={`${location.pathname}${location.search}`} compact
          initialQuery={location.pathname === "/search" ? searchParams.get("q") ?? "" : ""}
          type={isSearchType(searchType) ? searchType : "users"} />}
        <span className={layout.headerHint}>{status === "authenticated" ? session?.account.displayName : "A thoughtful place to connect"}</span>
        <button type="button" className={layout.themeButton} onClick={() => setMode(nextMode)} aria-label={`Theme: ${mode}. Switch to ${nextMode}`}>
          {mode === "system" ? "System" : mode === "light" ? "Light" : "Dark"}
        </button>
        {status === "authenticated" ? <>
          <NavLink className={layout.themeButton} to="/settings">Settings</NavLink>
          <NavLink className={layout.themeButton} to="/account/password">Password</NavLink>
          <button type="button" className={layout.themeButton} onClick={() => void onSignOut()} disabled={isSigningOut}>Sign out</button>
        </> : <NavLink className={layout.themeButton} to="/login">Sign in</NavLink>}
      </div>
    </header>
    <div className={layout.body}>
      <aside className={layout.sidebar}>
        <nav aria-label="Primary navigation">{navLinks.map((link) => <NavLink key={link.to} to={link.to} end className={({ isActive }) => isActive ? layout.activeLink : layout.link}>
          <span aria-hidden="true" className={layout.linkIcon}>{link.icon}</span><span>{labelFor(link)}</span>
        </NavLink>)}</nav>
      </aside>
      <main className={layout.main}><Outlet /></main>
    </div>
    <nav className={layout.mobileNav} aria-label="Mobile navigation">
      {navLinks.map((link) => <NavLink key={link.to} to={link.to} end className={({ isActive }) => isActive ? layout.mobileActive : layout.mobileLink}>
        <span aria-hidden="true">{link.icon}</span><span>{labelFor(link)}</span>
      </NavLink>)}
    </nav>
  </div>;
}
