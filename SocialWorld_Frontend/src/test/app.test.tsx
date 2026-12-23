import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { App } from "../app/App";
import { logoutAccount } from "../features/auth/api";
import { setSession } from "../features/auth/memory";
import { getSettings } from "../features/privacy/api";

vi.mock("../features/health/HealthStatus", () => ({ HealthStatus: () => <p role="status">API ready</p> }));
vi.mock("../features/feed/api", () => ({ getFeed: vi.fn(async () => ({ items: [], nextCursor: null, hasMore: false })) }));
vi.mock("../features/profile/api", () => ({
  getProfile: vi.fn(async () => ({ postCount: 0, followerCount: 4, followingCount: 2 })),
  updateProfile: vi.fn(),
  uploadAvatar: vi.fn(),
  removeAvatar: vi.fn(),
  fetchAvatarBlob: vi.fn(),
}));
vi.mock("../features/privacy/api", () => ({
  getSettings: vi.fn(async () => ({ isPrivate: false, theme: "system", version: "v1" })),
}));
vi.mock("../features/auth/api", () => ({
  loginAccount: vi.fn(),
  registerAccount: vi.fn(),
  logoutAccount: vi.fn().mockResolvedValue(undefined),
  changePassword: vi.fn(),
  forgotPassword: vi.fn(),
  resetPassword: vi.fn(),
  verifyEmail: vi.fn(),
  sendVerificationEmail: vi.fn(),
  restoreSession: vi.fn(async () => null),
  refreshSession: vi.fn(),
  installAuthInterceptors: vi.fn(),
}));

const session = {
  accessToken: "memory-token",
  expiresAtUtc: "2099-01-01T00:00:00.000Z",
  account: {
    id: "2e9f1d3d-8f6f-44f9-ae5e-0c4d46c5f3dc",
    username: "maya_chen",
    email: "maya@example.test",
    displayName: "Maya Chen",
    emailConfirmed: true,
    role: "User",
  },
};

describe("frontend foundation", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    setSession(null);
  });

  it("renders the static brand and accessible home shell for a signed-in session", async () => {
    setSession(session);
    render(<App />);
    expect(await screen.findByRole("banner")).toBeInTheDocument();
    expect(screen.getByRole("img", { name: "SocialWorld" })).toBeInTheDocument();
    expect(screen.getByRole("heading", { name: /make room for meaningful moments/i })).toBeInTheDocument();
    expect(screen.getByRole("navigation", { name: /primary navigation/i })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /theme: system/i })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Sign out" })).toBeInTheDocument();
    expect(screen.getByRole("link", { name: "Settings" })).toHaveAttribute("href", "/settings");
  });

  it("applies the theme saved in account settings after sign-in", async () => {
    vi.mocked(getSettings).mockResolvedValueOnce({ isPrivate: false, theme: "dark", version: "v2" });
    setSession(session);
    render(<App />);
    expect(await screen.findByRole("button", { name: /theme: dark/i })).toBeInTheDocument();
    expect(document.documentElement.dataset.theme).toBe("dark");
  });

  it("sends a guest from the home shell to sign in", async () => {
    render(<App />);
    expect(await screen.findByRole("heading", { name: /come back to the moments/i })).toBeInTheDocument();
  });

  it("signs out through the account API and returns to sign in", async () => {
    const user = userEvent.setup();
    setSession(session);
    render(<App />);
    await user.click(await screen.findByRole("button", { name: "Sign out" }));
    expect(logoutAccount).toHaveBeenCalled();
    expect(await screen.findByRole("heading", { name: /come back to the moments/i })).toBeInTheDocument();
  });
});
