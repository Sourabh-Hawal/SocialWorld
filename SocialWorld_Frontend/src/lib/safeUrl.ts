/**
 * Keep links rendered from API data inside the URL schemes that the UI
 * explicitly supports. The API validates profile websites too, but this is a
 * second boundary for stale or compromised response data.
 */
export function safeExternalUrl(value: string | null | undefined): string | null {
  const candidate = value?.trim();
  if (!candidate) return null;
  try {
    const url = new URL(candidate);
    if (url.protocol !== "https:" || url.username || url.password) return null;
    return url.href;
  } catch {
    return null;
  }
}

/**
 * Protected media URLs are returned as same-origin `/api/media/...` paths.
 * Never let a response value turn an authenticated Axios request into an
 * arbitrary cross-origin request.
 */
export function protectedMediaPath(value: string | null | undefined): string | null {
  const candidate = value?.trim();
  if (!candidate || !candidate.startsWith("/api/media/")) return null;
  try {
    const url = new URL(candidate, "https://socialworld.invalid");
    if (url.origin !== "https://socialworld.invalid" || !url.pathname.startsWith("/api/media/")) return null;
    return `${url.pathname.slice("/api".length)}${url.search}`;
  } catch {
    return null;
  }
}
