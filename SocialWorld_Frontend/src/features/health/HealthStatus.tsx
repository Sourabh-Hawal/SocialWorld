import { useQuery } from "@tanstack/react-query";
import { getApiErrorMessage } from "../../api/client";
import { getReadyHealth } from "./api";

export function HealthStatus() {
  const health = useQuery({
    queryKey: ["health", "ready"],
    queryFn: ({ signal }) => getReadyHealth(signal),
    retry: 1,
    staleTime: 15_000,
  });

  if (health.isPending) return <p className="status statusPending" role="status">Checking API readiness...</p>;
  if (health.isError) return <p className="status statusError" role="alert">{getApiErrorMessage(health.error)}</p>;
  const ready = health.data.status === "Healthy";
  return <p className={`status ${ready ? "statusHealthy" : "statusError"}`} role="status">
    <span aria-hidden="true" className="statusDot" /> API {ready ? "ready" : "not ready"}
  </p>;
}
