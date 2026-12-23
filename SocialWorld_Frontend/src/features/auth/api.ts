import { type AxiosError, type InternalAxiosRequestConfig } from "axios";
import { apiClient } from "../../api/client";
import { getAccessToken, setSession, type AccountSession, type AccountSummary } from "./memory";

declare module "axios" {
  interface AxiosRequestConfig {
    skipAuthRefresh?: boolean;
    authRetried?: boolean;
  }
}

export type { AccountSummary };

export interface RegistrationRequest {
  displayName: string;
  username: string;
  email: string;
  password: string;
  confirmPassword: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAtUtc: string;
  account: AccountSummary;
}

export interface ChangePasswordRequest {
  currentPassword: string;
  newPassword: string;
  confirmPassword: string;
}

interface CsrfTokenResponse {
  token: string;
}

type AuthRequestConfig = InternalAxiosRequestConfig & { skipAuthRefresh?: boolean; authRetried?: boolean };

const anonymousAuthPaths = [
  "/auth/csrf",
  "/auth/login",
  "/auth/register",
  "/auth/refresh",
  "/auth/forgot-password",
  "/auth/reset-password",
  "/auth/verify-email",
  "/auth/send-verification-email",
];

function isAnonymousAuth(url: string | undefined) {
  return anonymousAuthPaths.some((path) => url?.includes(path));
}

let refreshInFlight: Promise<AccountSession | null> | null = null;
let interceptorsInstalled = false;

export function adoptSession(response: AuthResponse): AccountSession {
  const session = {
    accessToken: response.accessToken,
    expiresAtUtc: response.expiresAtUtc,
    account: response.account,
  };
  setSession(session);
  return session;
}

async function readCsrfToken() {
  const csrf = await apiClient.get<CsrfTokenResponse>("/auth/csrf", { skipAuthRefresh: true });
  return csrf.data.token;
}

export async function refreshSession(): Promise<AccountSession | null> {
  if (refreshInFlight) return refreshInFlight;
  const run = async () => {
    try {
      const token = await readCsrfToken();
      const response = await apiClient.post<AuthResponse>("/auth/refresh", null, {
        headers: { "X-CSRF-Token": token },
        skipAuthRefresh: true,
      });
      return adoptSession(response.data);
    } catch {
      setSession(null);
      return null;
    }
  };
  const refresh = async (): Promise<AccountSession | null> => {
    if (typeof navigator !== "undefined" && navigator.locks?.request) {
      return navigator.locks.request("socialworld-auth-refresh", run);
    }
    return run();
  };
  refreshInFlight = refresh().finally(() => {
    refreshInFlight = null;
  });
  return refreshInFlight;
}

export async function restoreSession(): Promise<AccountSession | null> {
  if (import.meta.env.MODE === "test") return null;
  return refreshSession();
}

export async function registerAccount(request: RegistrationRequest): Promise<AccountSummary> {
  const response = await apiClient.post<AccountSummary>("/auth/register", request, { skipAuthRefresh: true });
  return response.data;
}

export async function loginAccount(request: LoginRequest): Promise<AuthResponse> {
  const token = await readCsrfToken();
  const response = await apiClient.post<AuthResponse>("/auth/login", request, {
    headers: { "X-CSRF-Token": token },
    skipAuthRefresh: true,
  });
  return response.data;
}

export async function logoutAccount() {
  const token = await readCsrfToken();
  await apiClient.post("/auth/logout", null, { headers: { "X-CSRF-Token": token } });
}

export async function forgotPassword(email: string) {
  const response = await apiClient.post<{ message: string }>("/auth/forgot-password", { email }, { skipAuthRefresh: true });
  return response.data;
}

export async function resetPassword(request: { email: string; token: string; newPassword: string; confirmPassword: string }) {
  await apiClient.post("/auth/reset-password", request, { skipAuthRefresh: true });
}

export async function changePassword(request: ChangePasswordRequest) {
  await apiClient.post("/auth/change-password", request);
}

export async function sendVerificationEmail(email: string) {
  const response = await apiClient.post<{ message: string }>("/auth/send-verification-email", { email }, { skipAuthRefresh: true });
  return response.data;
}

export async function verifyEmail(request: { email: string; token: string }) {
  await apiClient.post("/auth/verify-email", request, { skipAuthRefresh: true });
}

export function installAuthInterceptors() {
  if (interceptorsInstalled) return;
  interceptorsInstalled = true;

  apiClient.interceptors.request.use((config) => {
    const token = getAccessToken();
    if (token && !isAnonymousAuth(config.url)) {
      config.headers.Authorization = `Bearer ${token}`;
    }
    return config;
  });

  apiClient.interceptors.response.use(undefined, async (error: AxiosError) => {
    const config = error.config as AuthRequestConfig | undefined;
    if (!config || config.skipAuthRefresh || config.authRetried || error.response?.status !== 401 || isAnonymousAuth(config.url)) {
      throw error;
    }
    config.authRetried = true;
    const session = await refreshSession();
    if (!session) throw error;
    config.headers.Authorization = `Bearer ${session.accessToken}`;
    return apiClient.request(config);
  });
}

installAuthInterceptors();
