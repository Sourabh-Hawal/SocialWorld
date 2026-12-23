import { useEffect, useState } from "react";
import { fetchStoryMediaBlob } from "./api";

/** Loads protected story bytes through the authenticated API client. */
export function useStoryMediaPreview(mediaUrl: string | null | undefined) {
  const [loaded, setLoaded] = useState<{ source: string; url: string } | null>(null);

  useEffect(() => {
    if (!mediaUrl) {
      return;
    }
    let cancelled = false;
    let objectUrl: string | null = null;
    fetchStoryMediaBlob(mediaUrl)
      .then((blob) => {
        const url = URL.createObjectURL(blob);
        if (cancelled) {
          URL.revokeObjectURL(url);
          return;
        }
        objectUrl = url;
        setLoaded({ source: mediaUrl, url });
      })
      .catch(() => {
        if (!cancelled) setLoaded(null);
      });
    return () => {
      cancelled = true;
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [mediaUrl]);

  return mediaUrl && loaded?.source === mediaUrl ? loaded.url : null;
}
