import type { ReactNode } from "react";
import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { getApiErrorMessage, getApiFieldErrors } from "../../api/client";
import styles from "./Search.module.css";

interface Page<T> { items: T[]; nextCursor: string | null; hasMore: boolean }

export function PagedResults<T>({ queryKey, fetchPage, itemKey, children, label, empty }: {
  queryKey: string[];
  fetchPage: (cursor: string | null, signal: AbortSignal) => Promise<Page<T>>;
  itemKey: (item: T) => string;
  children: (item: T) => ReactNode;
  label: string;
  empty: string;
}) {
  const client = useQueryClient();
  const results = useInfiniteQuery({ queryKey, initialPageParam: null as string | null,
    queryFn: ({ pageParam, signal }) => fetchPage(pageParam, signal),
    getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined,
    retry: false, gcTime: 0, maxPages: 10, refetchOnWindowFocus: true });
  const items = [...new Map(results.data?.pages.flatMap((page) => page.items).map((item) => [itemKey(item), item])).values()];
  const fields = getApiFieldErrors(results.error);
  const details = fields.q ?? fields.type ?? fields.name ?? fields.cursor ?? fields.limit;
  return <section className={styles.results} aria-label={label} aria-busy={results.isFetching}>
    <div><button className={styles.button} type="button" disabled={results.isFetching}
      onClick={() => void client.resetQueries({ queryKey, exact: true })}>Refresh results</button></div>
    {results.isPending && <p className={styles.state} role="status">Loading results.</p>}
    {results.isError && <div className={styles.state}>
      <p className={styles.error} role="alert">{details?.[0] ?? getApiErrorMessage(results.error)}</p>
      <div><button className={styles.button} type="button" disabled={results.isFetching}
        onClick={() => void (results.isFetchNextPageError ? results.fetchNextPage() : results.refetch())}>
        {results.isFetchNextPageError ? "Retry loading more" : "Retry search"}</button></div>
      {results.isFetchNextPageError && <p>Refresh results to start again if the collection has changed.</p>}
    </div>}
    {!results.isPending && !results.isError && items.length === 0 && <p className={styles.state}>{empty}</p>}
    {items.length > 0 && <ul className={styles.resultList}>{items.map((item) => <li key={itemKey(item)}>{children(item)}</li>)}</ul>}
    {results.hasNextPage && <button className={styles.button} type="button" disabled={results.isFetching}
      onClick={() => void results.fetchNextPage()}>{results.isFetchingNextPage ? "Loading more results..." : "Load more results"}</button>}
    {!results.hasNextPage && items.length > 0 && !results.isError && <p className={styles.hint} role="status">End of results.</p>}
  </section>;
}
