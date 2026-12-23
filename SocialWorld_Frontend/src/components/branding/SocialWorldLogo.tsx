import styles from "./SocialWorldLogo.module.css";

export interface SocialWorldLogoProps {
  /** Full-logo widths: 96, 128, 169px; icon widths: 32, 48, 72px. */
  size?: "small" | "medium" | "large";
  showText?: boolean;
  /** Use an empty alt when adjacent text already provides the brand name. */
  alt?: string;
  className?: string;
  /** Override for deployments beneath a URL subpath. */
  assetBasePath?: string;
}

/** The approved raster artwork, always static and proportionally sized. */
export function SocialWorldLogo({
  size = "medium",
  showText = true,
  alt = "SocialWorld",
  className,
  assetBasePath = "/branding",
}: SocialWorldLogoProps) {
  const asset = showText ? "socialworld-approved-logo.png" : "socialworld-icon.svg";
  const basePath = assetBasePath.replace(/\/$/, "");
  const classes = [
    styles.logo,
    styles[size],
    !showText && styles.iconOnly,
    className,
  ].filter(Boolean).join(" ");

  return (
    <span className={classes}>
      <img
        className={styles.image}
        src={`${basePath}/${asset}`}
        alt={alt}
        width={showText ? 169 : 84}
        height={showText ? 111 : 82}
        decoding="async"
        draggable={false}
      />
    </span>
  );
}
