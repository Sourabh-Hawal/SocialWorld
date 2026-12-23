import { FormEvent, useEffect, useState } from "react";
import { Link, useLocation, useNavigate } from "react-router-dom";
import { getApiErrorMessage, getApiFieldErrors } from "../api/client";
import { sendVerificationEmail } from "../features/auth/api";
import { useAuth } from "../features/auth/useAuth";
import { clearSignInNotice, peekSignInNotice } from "../features/auth/memory";
import { passwordError } from "../features/auth/passwordPolicy";
import styles from "./AuthPage.module.css";

type AuthMode = "login" | "register";
type AuthField = "displayName" | "username" | "email" | "password" | "confirmPassword";
type FieldErrors = Partial<Record<AuthField, string>>;
type FormValues = Record<AuthField, string>;

const emptyValues: FormValues = {
  displayName: "",
  username: "",
  email: "",
  password: "",
  confirmPassword: "",
};

function getFieldErrorId(field: AuthField) {
  return `${field}-error`;
}

function firstApiFieldError(fieldErrors: Record<string, string[]>): FieldErrors {
  return Object.entries(fieldErrors).reduce<FieldErrors>((errors, [field, messages]) => {
    const normalizedField = field.charAt(0).toLowerCase() + field.slice(1);
    if (normalizedField in emptyValues && messages[0]) {
      errors[normalizedField as AuthField] = messages[0];
    }
    return errors;
  }, {});
}

function validate(values: FormValues, isRegister: boolean): FieldErrors {
  const errors: FieldErrors = {};
  const emailPattern = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

  if (isRegister && values.displayName.trim().length < 2) errors.displayName = "Add a display name with at least 2 characters.";
  if (isRegister && values.displayName.trim().length > 80) errors.displayName = "Display names can be 80 characters or fewer.";
  if (isRegister && !/^[A-Za-z0-9_]{3,30}$/.test(values.username)) errors.username = "Use 3-30 letters, numbers, or underscores.";
  if (!emailPattern.test(values.email.trim())) errors.email = "Enter a valid email address.";
  const passwordMessage = passwordError(values.password);
  if (passwordMessage) errors.password = passwordMessage;
  if (isRegister && values.password !== values.confirmPassword) errors.confirmPassword = "Your passwords do not match.";

  return errors;
}

export function AuthPage({ mode }: { mode: AuthMode }) {
  const isRegister = mode === "register";
  const { signIn, register } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const navigationState = location.state as { from?: string; notice?: string } | null;
  const requestedPath = navigationState?.from;
  const [showPassword, setShowPassword] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [createdEmail, setCreatedEmail] = useState<string | null>(null);
  const [formMessage, setFormMessage] = useState<string | null>(navigationState?.notice ?? peekSignInNotice());
  const [messageKind, setMessageKind] = useState<"error" | "notice">(navigationState?.notice || peekSignInNotice() ? "notice" : "error");

  useEffect(() => {
    const timer = window.setTimeout(() => clearSignInNotice(), 0);
    return () => window.clearTimeout(timer);
  }, []);
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [values, setValues] = useState<FormValues>(emptyValues);

  function update(field: AuthField, value: string) {
    setValues((current) => ({ ...current, [field]: value }));
    setFieldErrors((current) => {
      const next = { ...current };
      delete next[field];
      return next;
    });
    setFormMessage(null);
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const errors = validate(values, isRegister);
    setFieldErrors(errors);
    setMessageKind("error");

    if (Object.keys(errors).length > 0) {
      setFormMessage(Object.values(errors)[0] ?? "Check the highlighted fields.");
      return;
    }

    setIsSubmitting(true);
    setFormMessage(null);
    try {
      if (isRegister) {
        const email = values.email.trim();
        await register({
          displayName: values.displayName.trim(),
          username: values.username.trim(),
          email,
          password: values.password,
          confirmPassword: values.confirmPassword,
        });
        setCreatedEmail(email);
        setMessageKind("notice");
        setFormMessage("Your account was created. Use the verification link in your email, then sign in.");
      } else {
        await signIn({ email: values.email.trim(), password: values.password });
        navigate(requestedPath && requestedPath !== "/login" ? requestedPath : "/", { replace: true });
      }
    } catch (error) {
      const apiErrors = firstApiFieldError(getApiFieldErrors(error));
      setFieldErrors(apiErrors);
      setFormMessage(Object.values(apiErrors)[0] ?? getApiErrorMessage(error));
    } finally {
      setIsSubmitting(false);
    }
  }

  function fieldProps(field: AuthField) {
    const errorId = getFieldErrorId(field);
    return {
      "aria-invalid": Boolean(fieldErrors[field]),
      "aria-describedby": fieldErrors[field] ? errorId : undefined,
    };
  }

  return <section className={styles.card}>
    <div className={styles.intro}><p className={styles.eyebrow}>{isRegister ? "Join the circle" : "Welcome back"}</p><h1>{isRegister ? "Make a little more room for your world." : "Come back to the moments that matter."}</h1><p>{isRegister ? "Create a SocialWorld account and find a calmer way to connect." : "Sign in to pick up where you left off."}</p></div>
    <div className={styles.switcher} role="tablist" aria-label="Account access"><Link role="tab" aria-selected={!isRegister} className={!isRegister ? styles.tabActive : styles.tab} to="/login">Sign in</Link><Link role="tab" aria-selected={isRegister} className={isRegister ? styles.tabActive : styles.tab} to="/register">Create account</Link></div>
    <form className={styles.form} onSubmit={submit} noValidate aria-busy={isSubmitting}>
      {isRegister && <label htmlFor="displayName">Display name<input id="displayName" value={values.displayName} onChange={(event) => update("displayName", event.target.value)} autoComplete="name" placeholder="Maya Chen" required {...fieldProps("displayName")} />{fieldErrors.displayName && <span id={getFieldErrorId("displayName")} className={styles.fieldError}>{fieldErrors.displayName}</span>}</label>}
      {isRegister && <label htmlFor="username">Username<div className={styles.inputPrefix}><span aria-hidden="true">@</span><input id="username" value={values.username} onChange={(event) => update("username", event.target.value)} autoComplete="username" placeholder="yourname" required {...fieldProps("username")} /></div>{fieldErrors.username && <span id={getFieldErrorId("username")} className={styles.fieldError}>{fieldErrors.username}</span>}</label>}
      <label htmlFor="email">Email address<input id="email" type="email" value={values.email} onChange={(event) => update("email", event.target.value)} autoComplete="email" placeholder="you@example.com" required {...fieldProps("email")} />{fieldErrors.email && <span id={getFieldErrorId("email")} className={styles.fieldError}>{fieldErrors.email}</span>}</label>
      <label htmlFor="password">Password<div className={styles.passwordField}><input id="password" type={showPassword ? "text" : "password"} value={values.password} onChange={(event) => update("password", event.target.value)} autoComplete={isRegister ? "new-password" : "current-password"} placeholder="12 characters minimum" required {...fieldProps("password")} /><button type="button" onClick={() => setShowPassword((current) => !current)} aria-label={showPassword ? "Hide password" : "Show password"}>{showPassword ? "Hide" : "Show"}</button></div>{fieldErrors.password && <span id={getFieldErrorId("password")} className={styles.fieldError}>{fieldErrors.password}</span>}</label>
      {isRegister && <label htmlFor="confirmPassword">Confirm password<input id="confirmPassword" type={showPassword ? "text" : "password"} value={values.confirmPassword} onChange={(event) => update("confirmPassword", event.target.value)} autoComplete="new-password" placeholder="Repeat your password" required {...fieldProps("confirmPassword")} />{fieldErrors.confirmPassword && <span id={getFieldErrorId("confirmPassword")} className={styles.fieldError}>{fieldErrors.confirmPassword}</span>}</label>}
      {!isRegister && <div className={styles.formMeta}><Link className={styles.textButton} to="/forgot-password">Forgot password?</Link></div>}
      {formMessage && <p className={messageKind === "notice" ? styles.notice : styles.error} role="status" aria-live="polite">{formMessage}</p>}
      {createdEmail && <button type="button" className={styles.textButton} onClick={() => void sendVerificationEmail(createdEmail).then((result) => { setMessageKind("notice"); setFormMessage(result.message); }).catch((error: unknown) => { setMessageKind("error"); setFormMessage(getApiErrorMessage(error)); })}>Resend verification email</button>}
      <button className={styles.submit} type="submit" disabled={isSubmitting}>{isSubmitting ? isRegister ? "Creating account..." : "Signing in..." : isRegister ? "Create my account" : "Sign in to SocialWorld"}</button>
    </form>
    <p className={styles.legal}>{isRegister ? "By joining, you agree to keep SocialWorld thoughtful and kind." : "Your access stays private and is never shared in the feed."}</p>
  </section>;
}
