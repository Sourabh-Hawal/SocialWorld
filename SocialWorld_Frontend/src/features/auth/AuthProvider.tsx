import { useEffect, useState, type ReactNode } from "react";
import type { QueryClient } from "@tanstack/react-query";
import { AuthContext, type AuthContextValue, type AuthStatus } from "./useAuth";
import {
  changePassword as changePasswordRequest,
  loginAccount,
  logoutAccount,
  registerAccount,
  restoreSession,
} from "./api";
import { getSession, setSession, setSignInNotice, subscribe, type AccountSession } from "./memory";

export function AuthProvider({ children, queryClient }: { children: ReactNode; queryClient?: QueryClient }) {
  const [session, setLocalSession] = useState<AccountSession | null>(getSession());
  const [ready, setReady] = useState(false);
  const status: AuthStatus = ready ? (session ? "authenticated" : "anonymous") : "loading";

  useEffect(() => subscribe(() => setLocalSession(getSession())), []);

  useEffect(() => {
    let active = true;
    restoreSession()
      .catch(() => setSession(null))
      .finally(() => {
        if (active) setReady(true);
      });
    return () => {
      active = false;
    };
  }, []);

  const value: AuthContextValue = {
    status,
    session,
    async signIn(request) {
      const response = await loginAccount(request);
      // Query keys are account-scoped, but clearing before a new identity is
      // adopted also removes sensitive data from the previous account's cache.
      queryClient?.clear();
      setSession({
        accessToken: response.accessToken,
        expiresAtUtc: response.expiresAtUtc,
        account: response.account,
      });
    },
    async signOut() {
      try {
        await logoutAccount();
      } catch {
        // The browser session still ends when the server cannot be reached.
      } finally {
        setSession(null);
        queryClient?.clear();
      }
    },
    async register(request) {
      await registerAccount(request);
    },
    async changePassword(request) {
      await changePasswordRequest(request);
      setSignInNotice("Your password was changed. Sign in again.");
      setSession(null);
      queryClient?.clear();
    },
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
