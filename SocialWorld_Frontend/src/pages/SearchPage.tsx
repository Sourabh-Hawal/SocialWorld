import { Link, useSearchParams } from "react-router-dom";
import { useAuth } from "../features/auth/useAuth";
import { FeedCard } from "../features/feed/HomeFeed";
import { getSearch, isSearchType, type HashtagResult, type SearchUser } from "../features/search/api";
import { PagedResults } from "../features/search/PagedResults";
import { SearchForm } from "../features/search/SearchForm";
import styles from "../features/search/Search.module.css";

function PersonResult({ person, viewerId }: { person: SearchUser; viewerId: string }) {
  return <div className={styles.row}>
    <Link className={styles.identity} aria-label={`${person.displayName} @${person.username}`}
      to={person.userId === viewerId ? "/profile" : `/people/${encodeURIComponent(person.username)}`}>
      <strong>{person.displayName}</strong><span>@{person.username}</span>
    </Link>
    {person.isPrivate && <p className={styles.hint}>Private account</p>}
  </div>;
}

function TagResult({ tag }: { tag: HashtagResult }) {
  return <div className={styles.row}><Link className={styles.identity}
    aria-label={`#${tag.name} ${tag.postCount} public post${tag.postCount === 1 ? "" : "s"}`} to={`/hashtags/${encodeURIComponent(tag.name)}`}>
    <strong>#{tag.name}</strong><span>{tag.postCount} public post{tag.postCount === 1 ? "" : "s"}</span>
  </Link></div>;
}

export function SearchPage() {
  const [params] = useSearchParams();
  const { session } = useAuth();
  const viewerId = session?.account.id ?? "";
  const query = (params.get("q") ?? "").trim();
  const requestedType = params.get("type");
  const type = isSearchType(requestedType) ? requestedType : "users";
  // Match the server's length preview; the API remains authoritative for normalization and validation.
  const normalized = query.normalize("NFKC").replace(/\s+/gu, " ").trim();
  const prefix = type === "users" ? "@" : "#";
  const canonical = normalized.startsWith(prefix) ? normalized.slice(1).trim() : normalized;
  const validQuery = canonical.length >= 2 && canonical.length <= 80;
  const invalidType = requestedType !== null && !isSearchType(requestedType);
  const key = ["search", viewerId, type, query];
  return <div className={styles.page}>
    <div className={styles.intro}><p className={styles.eyebrow}>Find your next connection</p><h1>Search</h1>
      <p>Find people, hashtags and public posts. Enter 2–80 characters; results appear after you search.</p></div>
    <SearchForm key={`${query}-${type}`} initialQuery={query} type={type} />
    <nav className={styles.categories} aria-label="Search categories">
      {([ ["users", "People"], ["hashtags", "Hashtags"], ["posts", "Public posts"] ] as const).map(([value, label]) =>
        <Link className={styles.category} key={value} aria-current={type === value ? "page" : undefined}
          to={`/search?${new URLSearchParams({ q: query, type: value })}`}>{label}</Link>)}
    </nav>
    {invalidType && <p className={styles.state} role="alert">Choose People, Hashtags or Public posts to search.</p>}
    {!invalidType && !validQuery && <p className={styles.state} role={query ? "alert" : undefined}>
      {query ? "Enter a search term of 2–80 characters." : "Search for a name, username, hashtag or a phrase in a public post."}</p>}
    {!invalidType && validQuery && viewerId && (type === "users"
      ? <PagedResults key={key.join("|")} queryKey={key} label="People results" empty="No people found. Try another name or username."
        fetchPage={async (cursor, signal) => { const page = await getSearch("users", query, cursor, signal); return { ...page, items: page.users }; }}
        itemKey={(person) => person.userId}>{(person) => <PersonResult person={person} viewerId={viewerId} />}</PagedResults>
      : type === "hashtags"
        ? <PagedResults key={key.join("|")} queryKey={key} label="Hashtag results" empty="No hashtags found in available public posts."
          fetchPage={async (cursor, signal) => { const page = await getSearch("hashtags", query, cursor, signal); return { ...page, items: page.hashtags }; }}
          itemKey={(tag) => tag.name}>{(tag) => <TagResult tag={tag} />}</PagedResults>
        : <PagedResults key={key.join("|")} queryKey={key} label="Public post results" empty="No public posts found. Try another phrase or hashtag."
          fetchPage={async (cursor, signal) => { const page = await getSearch("posts", query, cursor, signal); return { ...page, items: page.posts }; }}
          itemKey={(post) => post.id}>{(post) => <FeedCard post={post} viewerId={viewerId} />}</PagedResults>)}
  </div>;
}
