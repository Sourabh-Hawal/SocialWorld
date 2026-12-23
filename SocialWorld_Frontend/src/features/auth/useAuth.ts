import { createContext, useContext } from "react";
import type { ChangePasswordRequest, LoginRequest, RegistrationRequest } from "./api";
import type { AccountSession } from "./memory";

export type AuthStatus = "loading" | "anonymous" | "authenticated";

export interface AuthContextValue {
  status: AuthStatus;
  session: AccountSession | null;
  signIn: (request: LoginRequest) => Promise<void>;
  signOut: () => Promise<void>;
  register: (request: RegistrationRequest) => Promise<void>;
  changePassword: (request: ChangePasswordRequest) => Promise<void>;
}

export const AuthContext = createContext<AuthContextValue | null>(null);

export function useAuth() {
  const value = useContext(AuthContext);
  if (!value) throw new Error("useAuth must be used within AuthProvider.");
  return value;
}
