import { FormEvent, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { getApiErrorMessage } from "../api/client";
import { forgotPassword, resetPassword, verifyEmail } from "../features/auth/api";
import { useAuth } from "../features/auth/useAuth";
import { passwordError, passwordRules } from "../features/auth/passwordPolicy";
import styles from "./AuthPage.module.css";

function Notice({ kind, message }: { kind: "error" | "notice"; message: string | null }) {
  if (!message) return null;
  return <p className={kind === "notice" ? styles.notice : styles.error} role="status" aria-live="polite">{message}</p>;
}

export function ForgotPasswordPage() {
  const [email, setEmail] = useState("");
  const [message, setMessage] = useState<string | null>(null);
  const [kind, setKind] = useState<"error" | "notice">("error");
  const [isSubmitting, setIsSubmitting] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())) {
      setKind("error");
      setMessage("Enter a valid email address.");
      return;
    }
    setIsSubmitting(true);
    setMessage(null);
    try {
      const result = await forgotPassword(email.trim());
      setKind("notice");
      setMessage(result.message);
    } catch (error) {
      setKind("error");
      setMessage(getApiErrorMessage(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  return <section className={styles.card}>
    <div className={styles.intro}><p className={styles.eyebrow}>Account recovery</p><h1>Reset access to your world.</h1><p>We will send reset instructions if an account exists for that email address.</p></div>
    <form className={styles.form} onSubmit={submit} noValidate aria-busy={isSubmitting}>
      <label htmlFor="recoveryEmail">Email address<input id="recoveryEmail" type="email" value={email} onChange={(event) => setEmail(event.target.value)} autoComplete="email" required /></label>
      <Notice kind={kind} message={message} />
      <button className={styles.submit} type="submit" disabled={isSubmitting}>{isSubmitting ? "Sending..." : "Send reset instructions"}</button>
    </form>
    <p className={styles.legal}><Link to="/login">Return to sign in</Link></p>
  </section>;
}

export function ResetPasswordPage() {
  const [params] = useSearchParams();
  const email = params.get("email") ?? "";
  const token = params.get("token") ?? "";
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [message, setMessage] = useState<string | null>(email && token ? null : "This reset link is incomplete.");
  const [kind, setKind] = useState<"error" | "notice">(email && token ? "notice" : "error");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [completed, setCompleted] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const passwordMessage = passwordError(password);
    if (!email || !token) {
      setKind("error");
      setMessage("This reset link is incomplete.");
      return;
    }
    if (passwordMessage) {
      setKind("error");
      setMessage(passwordMessage);
      return;
    }
    if (password !== confirmPassword) {
      setKind("error");
      setMessage("Your passwords do not match.");
      return;
    }
    setIsSubmitting(true);
    try {
      await resetPassword({ email, token, newPassword: password, confirmPassword });
      setCompleted(true);
      setKind("notice");
      setMessage("Your password was reset. Sign in with the new password.");
    } catch (error) {
      setKind("error");
      setMessage(getApiErrorMessage(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  return <section className={styles.card}>
    <div className={styles.intro}><p className={styles.eyebrow}>Account recovery</p><h1>Choose a new password.</h1><p>{passwordRules}</p></div>
    <form className={styles.form} onSubmit={submit} noValidate aria-busy={isSubmitting}>
      <label htmlFor="newPassword">New password<input id="newPassword" type="password" value={password} onChange={(event) => setPassword(event.target.value)} autoComplete="new-password" required /></label>
      <label htmlFor="confirmNewPassword">Confirm password<input id="confirmNewPassword" type="password" value={confirmPassword} onChange={(event) => setConfirmPassword(event.target.value)} autoComplete="new-password" required /></label>
      <Notice kind={kind} message={message} />
      <button className={styles.submit} type="submit" disabled={isSubmitting || completed || !email || !token}>{isSubmitting ? "Updating..." : "Update password"}</button>
    </form>
    <p className={styles.legal}><Link to="/login">Return to sign in</Link></p>
  </section>;
}

export function VerifyEmailPage() {
  const [params] = useSearchParams();
  const email = params.get("email") ?? "";
  const token = params.get("token") ?? "";
  const [message, setMessage] = useState<string | null>(email && token ? null : "This verification link is incomplete.");
  const [kind, setKind] = useState<"error" | "notice">("error");
  const [isSubmitting, setIsSubmitting] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!email || !token) {
      setMessage("This verification link is incomplete.");
      return;
    }
    setIsSubmitting(true);
    try {
      await verifyEmail({ email, token });
      setKind("notice");
      setMessage("Your email is verified. You can sign in.");
    } catch (error) {
      setKind("error");
      setMessage(getApiErrorMessage(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  return <section className={styles.card}>
    <div className={styles.intro}><p className={styles.eyebrow}>Email verification</p><h1>Confirm your email.</h1><p>Verification uses the link from your SocialWorld message and can be completed once.</p></div>
    <form className={styles.form} onSubmit={submit}>
      <Notice kind={kind} message={message} />
      <button className={styles.submit} type="submit" disabled={isSubmitting || !email || !token}>{isSubmitting ? "Verifying..." : "Verify email"}</button>
    </form>
    <p className={styles.legal}><Link to="/login">Return to sign in</Link></p>
  </section>;
}

export function ChangePasswordPage() {
  const { changePassword } = useAuth();
  const [currentPassword, setCurrentPassword] = useState("");
  const [newPassword, setNewPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [message, setMessage] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const passwordMessage = passwordError(newPassword);
    if (currentPassword.length < 12) {
      setMessage("Enter your current password.");
      return;
    }
    if (passwordMessage) {
      setMessage(passwordMessage);
      return;
    }
    if (newPassword !== confirmPassword) {
      setMessage("Your passwords do not match.");
      return;
    }
    setIsSubmitting(true);
    setMessage(null);
    try {
      await changePassword({ currentPassword, newPassword, confirmPassword });
    } catch (error) {
      setMessage(getApiErrorMessage(error));
      setIsSubmitting(false);
    }
  }

  return <section className={styles.card}>
    <div className={styles.intro}><p className={styles.eyebrow}>Account security</p><h1>Change your password.</h1><p>This signs you out of every current session.</p></div>
    <form className={styles.form} onSubmit={submit} noValidate aria-busy={isSubmitting}>
      <label htmlFor="currentPassword">Current password<input id="currentPassword" type="password" value={currentPassword} onChange={(event) => setCurrentPassword(event.target.value)} autoComplete="current-password" required /></label>
      <label htmlFor="changedPassword">New password<input id="changedPassword" type="password" value={newPassword} onChange={(event) => setNewPassword(event.target.value)} autoComplete="new-password" required /></label>
      <label htmlFor="confirmChangedPassword">Confirm password<input id="confirmChangedPassword" type="password" value={confirmPassword} onChange={(event) => setConfirmPassword(event.target.value)} autoComplete="new-password" required /></label>
      <Notice kind="error" message={message} />
      <button className={styles.submit} type="submit" disabled={isSubmitting}>{isSubmitting ? "Updating..." : "Change password"}</button>
    </form>
  </section>;
}
