import type { ReactNode } from "react";
import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { beforeEach, describe, expect, it, vi } from "vitest";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { AuthPage } from "../pages/AuthPage";
import { ForgotPasswordPage, ResetPasswordPage, VerifyEmailPage } from "../pages/AccountAccessPages";
import { AuthProvider } from "../features/auth/AuthProvider";
import { RequireAuth } from "../features/auth/RouteGuards";
import { forgotPassword, loginAccount, registerAccount, resetPassword, sendVerificationEmail, verifyEmail } from "../features/auth/api";
import { setSession } from "../features/auth/memory";

vi.mock("../features/auth/api", () => ({
  loginAccount: vi.fn(),
  registerAccount: vi.fn(),
  logoutAccount: vi.fn(),
  changePassword: vi.fn(),
  forgotPassword: vi.fn(),
  resetPassword: vi.fn(),
  verifyEmail: vi.fn(),
  sendVerificationEmail: vi.fn(),
  restoreSession: vi.fn(async () => null),
  refreshSession: vi.fn(),
  installAuthInterceptors: vi.fn(),
}));

const password = "A-strong-password1";

function renderAt(path: string, element: ReactNode) {
  return render(<MemoryRouter initialEntries={[path]}><AuthProvider><Routes>
    <Route path="/login" element={<AuthPage mode="login" />} />
    <Route path="/register" element={<AuthPage mode="register" />} />
    <Route path="/forgot-password" element={<ForgotPasswordPage />} />
    <Route path="/reset-password" element={<ResetPasswordPage />} />
    <Route path="/verify-email" element={<VerifyEmailPage />} />
    <Route element={<RequireAuth />}>
      <Route path="/" element={<h1>Make room for meaningful moments.</h1>} />
      <Route path="/profile" element={<h1>Your profile</h1>} />
    </Route>
    <Route path="*" element={element} />
  </Routes></AuthProvider></MemoryRouter>);
}

describe("authentication entry screens", () => {
  beforeEach(() => {
    vi.clearAllMocks();
    setSession(null);
  });

  it("explains invalid registration input before the API handoff", async () => {
    const user = userEvent.setup();
    renderAt("/register", null);

    expect(screen.getByRole("heading", { name: /make a little more room/i })).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: /create my account/i }));

    expect(screen.getByRole("status")).toHaveTextContent(/display name/i);
    expect(registerAccount).not.toHaveBeenCalled();
  });

  it("submits a valid registration request and reports account creation", async () => {
    const user = userEvent.setup();
    vi.mocked(registerAccount).mockResolvedValue({
      id: "2e9f1d3d-8f6f-44f9-ae5e-0c4d46c5f3dc",
      username: "maya_chen",
      email: "maya@example.test",
      displayName: "Maya Chen",
      emailConfirmed: false,
      role: "User",
    });
    renderAt("/register", null);

    await user.type(screen.getByLabelText("Display name"), "Maya Chen");
    await user.type(screen.getByLabelText(/^Username/), "maya_chen");
    await user.type(screen.getByLabelText("Email address"), "maya@example.test");
    await user.type(screen.getByLabelText(/^Password/), password);
    await user.type(screen.getByLabelText("Confirm password"), password);
    await user.click(screen.getByRole("button", { name: /create my account/i }));

    expect(registerAccount).toHaveBeenCalledWith({
      displayName: "Maya Chen",
      username: "maya_chen",
      email: "maya@example.test",
      password,
      confirmPassword: password,
    });
    expect(await screen.findByRole("status")).toHaveTextContent(/account was created/i);
  });

  it("stores the signed-in session and opens the home shell", async () => {
    const user = userEvent.setup();
    vi.mocked(loginAccount).mockResolvedValue({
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
    });
    renderAt("/login", null);

    await user.type(screen.getByLabelText("Email address"), "maya@example.test");
    await user.type(screen.getByLabelText(/^Password/), password);
    await user.click(screen.getByRole("button", { name: /sign in to socialworld/i }));

    expect(loginAccount).toHaveBeenCalledWith({ email: "maya@example.test", password });
    expect(await screen.findByRole("heading", { name: /meaningful moments/i })).toBeInTheDocument();
  });

  it("shows generic login errors returned by the account API", async () => {
    const user = userEvent.setup();
    vi.mocked(loginAccount).mockRejectedValue(Object.assign(new Error("invalid credentials"), {
      isAxiosError: true,
      response: { data: { detail: "The supplied email or password is invalid." } },
    }));
    renderAt("/login", null);

    await user.type(screen.getByLabelText("Email address"), "maya@example.test");
    await user.type(screen.getByLabelText(/^Password/), password);
    await user.click(screen.getByRole("button", { name: /sign in to socialworld/i }));

    expect(await screen.findByRole("status")).toHaveTextContent(/supplied email or password is invalid/i);
  });

  it("rejects a password that does not meet the identity rules", async () => {
    const user = userEvent.setup();
    renderAt("/register", null);
    await user.type(screen.getByLabelText("Display name"), "Maya Chen");
    await user.type(screen.getByLabelText(/^Username/), "maya_chen");
    await user.type(screen.getByLabelText("Email address"), "maya@example.test");
    await user.type(screen.getByLabelText(/^Password/), "a-strong-password");
    await user.type(screen.getByLabelText("Confirm password"), "a-strong-password");
    await user.click(screen.getByRole("button", { name: /create my account/i }));

    expect(await screen.findByRole("status")).toHaveTextContent(/uppercase letter/i);
    expect(registerAccount).not.toHaveBeenCalled();
  });

  it("sends a generic forgot-password request", async () => {
    const user = userEvent.setup();
    vi.mocked(forgotPassword).mockResolvedValue({ message: "If an account exists for that email address, password reset instructions have been sent." });
    renderAt("/forgot-password", null);
    await user.type(screen.getByLabelText("Email address"), "maya@example.test");
    await user.click(screen.getByRole("button", { name: /send reset instructions/i }));
    expect(forgotPassword).toHaveBeenCalledWith("maya@example.test");
    expect(await screen.findByRole("status")).toHaveTextContent(/password reset instructions/i);
  });

  it("submits a reset token from the emailed link", async () => {
    const user = userEvent.setup();
    vi.mocked(resetPassword).mockResolvedValue(undefined);
    render(<MemoryRouter initialEntries={["/reset-password?email=maya@example.test&token=reset-token"]}>
      <AuthProvider><Routes><Route path="/reset-password" element={<ResetPasswordPage />} /></Routes></AuthProvider>
    </MemoryRouter>);
    await user.type(screen.getByLabelText("New password"), password);
    await user.type(screen.getByLabelText("Confirm password"), password);
    await user.click(screen.getByRole("button", { name: /update password/i }));
    expect(resetPassword).toHaveBeenCalledWith({
      email: "maya@example.test",
      token: "reset-token",
      newPassword: password,
      confirmPassword: password,
    });
    expect(await screen.findByRole("status")).toHaveTextContent(/password was reset/i);
  });

  it("confirms an email from the verification link", async () => {
    const user = userEvent.setup();
    vi.mocked(verifyEmail).mockResolvedValue(undefined);
    render(<MemoryRouter initialEntries={["/verify-email?email=maya@example.test&token=verify-token"]}>
      <AuthProvider><Routes><Route path="/verify-email" element={<VerifyEmailPage />} /></Routes></AuthProvider>
    </MemoryRouter>);
    await user.click(screen.getByRole("button", { name: /verify email/i }));
    expect(verifyEmail).toHaveBeenCalledWith({ email: "maya@example.test", token: "verify-token" });
    expect(await screen.findByRole("status")).toHaveTextContent(/email is verified/i);
  });

  it("sends guests from a protected route to sign in", async () => {
    renderAt("/profile", null);
    expect(await screen.findByRole("heading", { name: /come back to the moments/i })).toBeInTheDocument();
  });

  it("can resend verification after registration", async () => {
    const user = userEvent.setup();
    vi.mocked(registerAccount).mockResolvedValue({
      id: "2e9f1d3d-8f6f-44f9-ae5e-0c4d46c5f3dc",
      username: "maya_chen",
      email: "maya@example.test",
      displayName: "Maya Chen",
      emailConfirmed: false,
      role: "User",
    });
    vi.mocked(sendVerificationEmail).mockResolvedValue({ message: "If an account exists for that email address, verification instructions have been sent." });
    renderAt("/register", null);
    await user.type(screen.getByLabelText("Display name"), "Maya Chen");
    await user.type(screen.getByLabelText(/^Username/), "maya_chen");
    await user.type(screen.getByLabelText("Email address"), "maya@example.test");
    await user.type(screen.getByLabelText(/^Password/), password);
    await user.type(screen.getByLabelText("Confirm password"), password);
    await user.click(screen.getByRole("button", { name: /create my account/i }));
    await user.click(await screen.findByRole("button", { name: /resend verification email/i }));
    expect(sendVerificationEmail).toHaveBeenCalledWith("maya@example.test");
  });
});
