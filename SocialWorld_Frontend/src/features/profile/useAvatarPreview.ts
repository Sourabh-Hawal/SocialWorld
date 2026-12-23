import { useEffect, useState } from "react";
import { fetchAvatarBlob } from "./api";

export function initialsFor(name: string) {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return "?";
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0]}${parts[1][0]}`.toUpperCase();
}

export function useAvatarPreview(avatarUrl: string | null | undefined) {
  const [loaded, setLoaded] = useState<{ source: string; url: string } | null>(null);

  useEffect(() => {
    if (!avatarUrl) return;
    let cancelled = false;
    let objectUrl: string | null = null;
    fetchAvatarBlob(avatarUrl)
      .then((blob) => {
        const url = URL.createObjectURL(blob);
        if (cancelled) {
          URL.revokeObjectURL(url);
          return;
        }
        objectUrl = url;
        setLoaded({ source: avatarUrl, url });
      })
      .catch(() => {
        if (!cancelled) setLoaded(null);
      });
    return () => {
      cancelled = true;
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [avatarUrl]);

  return avatarUrl && loaded?.source === avatarUrl ? loaded.url : null;
}
