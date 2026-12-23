import { apiClient } from "../../api/client";

export type HealthStatus = "Healthy" | "Unhealthy" | "Unknown";

export interface HealthResponse { status: HealthStatus; }

function isHealthResponse(value: unknown): value is HealthResponse {
  if (!value || typeof value !== "object") return false;
  const status = (value as { status?: unknown }).status;
  return status === "Healthy" || status === "Unhealthy" || status === "Unknown";
}

export async function getLiveHealth(signal?: AbortSignal): Promise<HealthResponse> {
  const response = await apiClient.get<unknown>("/health/live", { signal });
  if (!isHealthResponse(response.data)) throw new Error("The live health response was invalid.");
  return response.data;
}

export async function getReadyHealth(signal?: AbortSignal): Promise<HealthResponse> {
  const response = await apiClient.get<unknown>("/health/ready", {
    signal,
    validateStatus: (status) => status === 200 || status === 503,
  });
  if (!isHealthResponse(response.data)) throw new Error("The readiness response was invalid.");
  return response.data;
}
