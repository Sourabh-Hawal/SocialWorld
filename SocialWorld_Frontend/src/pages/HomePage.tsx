import { useQuery, useQueryClient } from "@tanstack/react-query";
import { Link } from "react-router-dom";
import { useAuth } from "../features/auth/useAuth";
import { HomeFeed } from "../features/feed/HomeFeed";
import { PostComposer } from "../features/posts/PostComposer";
import { getProfile } from "../features/profile/api";
import styles from "./HomePage.module.css";

export function HomePage() {
  const { session } = useAuth();
  const queryClient = useQueryClient();
  const account = session?.account;
  const profile = useQuery({
    queryKey: ["home-profile", account?.id],
    queryFn: () => getProfile(account!.username),
    enabled: Boolean(account), retry: false, gcTime: 0,
  });
  if (!account) return null;
  return <section className={styles.page}>
    <div className={styles.pageIntro}><div><p className={styles.eyebrow}>Your SocialWorld</p>
      <h1>Make room for meaningful moments.</h1>
      <p className={styles.lede}>Photos and moments from you and the people you follow, newest first.</p>
    </div></div>
    <div className={styles.contentGrid}>
      <div className={styles.feedColumn}>
        <PostComposer onCreated={() => {
          void queryClient.resetQueries({ queryKey: ["home-feed", account.id], exact: true });
          void queryClient.invalidateQueries({ queryKey: ["home-profile", account.id] });
        }} />
        <HomeFeed key={account.id} viewerId={account.id} />
      </div>
      <aside className={styles.rightRail} aria-label="Your profile summary">
        <article className={styles.sideCard}><div className={styles.sideCardHeader}><h2>Your profile</h2><Link to="/profile">View profile</Link></div>
          <div className={styles.profileSummary}><div><strong>{account.displayName}</strong><span>@{account.username}</span></div></div>
          {profile.data && <div className={styles.profileStats}>
            <span><strong>{profile.data.postCount}</strong> posts</span>
            <span><strong>{profile.data.followingCount}</strong> following</span>
            <span><strong>{profile.data.followerCount}</strong> followers</span>
          </div>}
          {profile.isError && <p className={styles.sideHint}>Profile counts are unavailable. <Link to="/profile">Open profile</Link></p>}
        </article>
        <article className={styles.sideCard}><div className={styles.sideCardHeader}><h2>Stories</h2><Link to="/stories">Open stories</Link></div>
          <p className={styles.sideHint}>Share a protected photo or short video that expires after 24 hours.</p>
        </article>
        <p className={styles.footerNote}>SocialWorld · A little more human.</p>
      </aside>
    </div>
  </section>;
}
