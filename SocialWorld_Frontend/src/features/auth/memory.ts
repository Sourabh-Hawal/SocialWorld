export interface AccountSummary {
  id: string;
  username: string;
  email: string;
  displayName: string;
  emailConfirmed: boolean;
  role: string;
}

export interface AccountSession {
  accessToken: string;
  expiresAtUtc: string;
  account: AccountSummary;
}

type Listener = () => void;

let current: AccountSession | null = null;
let signInNotice: string | null = null;
const listeners = new Set<Listener>();

export function setSignInNotice(message: string) {
  signInNotice = message;
}

export function peekSignInNotice() {
  return signInNotice;
}

export function clearSignInNotice() {
  signInNotice = null;
}

export function getSession(): AccountSession | null {
  return current;
}

export function getAccessToken(): string | null {
  return current?.accessToken ?? null;
}

export function setSession(session: AccountSession | null) {
  current = session;
  listeners.forEach((listener) => listener());
}

export function subscribe(listener: Listener) {
  listeners.add(listener);
  return () => {
    listeners.delete(listener);
  };
}
