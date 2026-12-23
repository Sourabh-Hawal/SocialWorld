import { useState } from "react";
import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query";
import { getApiErrorMessage } from "../api/client";
import { useAuth } from "../features/auth/useAuth";
import { actOnReport, listReports, moderationActions, reportStatuses, type ReportView } from "../features/moderation/api";
import styles from "./Pages.module.css";
import moderation from "../features/moderation/Moderation.module.css";

function statusLabel(status: number) { return status === reportStatuses.pending ? "Pending" : status === reportStatuses.resolved ? "Resolved" : "Dismissed"; }
function targetLabel(report: ReportView) { return report.targetType === 1 ? "user" : report.targetType === 2 ? "post" : "comment"; }

function ReportCard({ report }: { report: ReportView }) {
  const client = useQueryClient();
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  async function action(actionType: number) {
    if (busy) return;
    setBusy(true); setError("");
    try { await actOnReport(report.id, actionType, report.version, actionType === moderationActions.dismiss ? "Reviewed by moderator." : "Content removed after review."); await client.invalidateQueries({ queryKey: ["moderation-reports"] }); }
    catch (cause: unknown) { setError(getApiErrorMessage(cause)); }
    finally { setBusy(false); }
  }
  return <article className={moderation.card} aria-label={`Report ${report.id}`}>
    <div className={moderation.cardHeader}><strong>{statusLabel(report.status)} · {targetLabel(report)}</strong><time dateTime={report.createdAtUtc}>{new Date(report.createdAtUtc).toLocaleString()}</time></div>
    <p><strong>Reason:</strong> {report.reason}</p>{report.description && <p>{report.description}</p>}
    <p className={moderation.hint}>Reported by @{report.reporterUsername} · target {report.targetId}</p>
    {error && <p className={moderation.error} role="alert">{error}</p>}
    {report.status === reportStatuses.pending && <div className={moderation.actions}><button className={moderation.cancel} type="button" disabled={busy} onClick={() => void action(moderationActions.dismiss)}>Dismiss</button><button className={moderation.submit} type="button" disabled={busy || report.targetType === 1} onClick={() => void action(moderationActions.removeContent)}>Remove content</button></div>}
  </article>;
}

export function ModerationReportsPage() {
  const { session } = useAuth();
  const reports = useInfiniteQuery({ queryKey: ["moderation-reports", session?.account.id], initialPageParam: null as string | null, queryFn: ({ pageParam, signal }) => listReports(pageParam, reportStatuses.pending, signal), getNextPageParam: (page) => page.hasMore ? page.nextCursor ?? undefined : undefined, enabled: Boolean(session), retry: false });
  const items = reports.data?.pages.flatMap((page) => page.items) ?? [];
  if (!session || !["Moderator", "Admin"].includes(session.account.role)) return <section className={styles.page}><p className={styles.error} role="alert">Moderator access is required.</p></section>;
  return <section className={styles.page}><div className={styles.intro}><p className={styles.eyebrow}>Moderation</p><h1>Review reports with care.</h1><p>Report details are confidential. Every action is version-checked and audited.</p></div>
    {reports.isPending && <p className={styles.status} role="status">Loading reports.</p>}{reports.isError && <p className={styles.error} role="alert">{getApiErrorMessage(reports.error)}</p>}
    {!reports.isPending && !reports.isError && items.length === 0 && <p className={styles.empty}>There are no pending reports.</p>}
    <div className={styles.stack}>{items.map((report) => <ReportCard key={report.id} report={report} />)}</div>
    {reports.hasNextPage && <button className={moderation.cancel} type="button" disabled={reports.isFetchingNextPage} onClick={() => void reports.fetchNextPage()}>{reports.isFetchingNextPage ? "Loading..." : "Load more reports"}</button>}
  </section>;
}
