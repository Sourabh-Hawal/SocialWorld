import { Link } from "react-router-dom";
import styles from "./CommunityPage.module.css";

type CommunityKind = "explore" | "messages" | "notifications";

const content: Record<CommunityKind, { eyebrow: string; title: string; description: string; action: string }> = {
  explore: {
    eyebrow: "Explore",
    title: "Find the corners of SocialWorld that feel like you.",
    description: "Curated conversations, thoughtful creators, and fresh ideas will live here as the community grows.",
    action: "Return to your feed",
  },
  messages: {
    eyebrow: "Messages",
    title: "Make space for a real conversation.",
    description: "Your conversations will appear here. For now, the feed is ready whenever you want to share a moment.",
    action: "Open your feed",
  },
  notifications: {
    eyebrow: "Notifications",
    title: "Stay close to the moments that matter.",
    description: "When people respond to your work or invite you into their world, you will find it here.",
    action: "See your feed",
  },
};

export function CommunityPage({ kind }: { kind: CommunityKind }) {
  const page = content[kind];
  return (
    <section className={styles.page}>
      <div className={styles.header}>
        <p className={styles.eyebrow}>{page.eyebrow}</p>
        <span className={styles.status}>Coming together</span>
      </div>
      <div className={styles.card}>
        <div className={styles.icon} aria-hidden="true">{kind === "explore" ? "✦" : kind === "messages" ? "↗" : "♡"}</div>
        <h1>{page.title}</h1>
        <p>{page.description}</p>
        <Link className={styles.action} to="/">{page.action}</Link>
      </div>
    </section>
  );
}
