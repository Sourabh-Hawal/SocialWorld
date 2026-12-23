import axios from "axios";

type ApiErrorPayload = {
  detail?: unknown;
  errors?: unknown;
};

export const apiClient = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL ?? "/api",
  timeout: 8_000,
  headers: { Accept: "application/json" },
  withCredentials: true,
});

export function getApiErrorMessage(error: unknown): string {
  if (axios.isAxiosError(error)) {
    const payload = error.response?.data as ApiErrorPayload | undefined;
    const detail = payload?.detail;
    if (typeof detail === "string") return detail;
    if (error.code === "ECONNABORTED") return "The request took too long. Try again.";
  }
  return "SocialWorld could not reach the API. Try again shortly.";
}

export function getApiFieldErrors(error: unknown): Record<string, string[]> {
  if (!axios.isAxiosError(error)) return {};

  const payload = error.response?.data as ApiErrorPayload | undefined;
  if (!payload?.errors || typeof payload.errors !== "object") return {};

  return Object.entries(payload.errors as Record<string, unknown>).reduce<Record<string, string[]>>(
    (fieldErrors, [field, messages]) => {
      if (Array.isArray(messages)) {
        const strings = messages.filter((message): message is string => typeof message === "string");
        if (strings.length > 0) fieldErrors[field] = strings;
      }
      return fieldErrors;
    }, {});
}
