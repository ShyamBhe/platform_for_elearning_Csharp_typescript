import { useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { api } from "../api";
import { ErrorNote } from "../components";

export function CheckEmailPage() {
  const [params] = useSearchParams();
  const email = params.get("email") ?? "";
  const [sent, setSent] = useState(false);
  const [error, setError] = useState<string | null>(null);

  async function resend() {
    setError(null);
    try {
      await api.post("/auth/resend-verification", { email });
      setSent(true);
    } catch (e) {
      setError((e as Error).message);
    }
  }

  return (
    <section className="card form-narrow stack">
      <h1>Check your email</h1>
      <p>We sent a verification link to {email || "your email address"}. Verify your address before signing in.</p>
      {error && <ErrorNote message={error} />}
      {sent ? <p className="notice ok">If the account needs verification, a new link will be sent.</p> :
        <button className="btn ghost" onClick={resend} disabled={!email}>Resend verification email</button>}
      <Link to="/login">Return to sign in</Link>
    </section>
  );
}

export function VerifyEmailPage() {
  const [params] = useSearchParams();
  const token = params.get("token") ?? "";
  const [message, setMessage] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function verify() {
    setBusy(true);
    setError(null);
    try {
      const result = await api.post<{ detail: string }>("/auth/verify-email", { token });
      setMessage(result.detail);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="card form-narrow stack">
      <h1>Verify your email</h1>
      {error && <ErrorNote message={error} />}
      {message ? <p className="notice ok">{message}</p> :
        <button className="btn" onClick={verify} disabled={!token || busy}>
          {busy ? "Verifying…" : "Verify email address"}
        </button>}
      {message && <Link to="/login">Continue to sign in</Link>}
    </section>
  );
}

export function ForgotPasswordPage() {
  const [email, setEmail] = useState("");
  const [done, setDone] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await api.post("/auth/request-password-reset", { email });
      setDone(true);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="card form-narrow stack" onSubmit={submit}>
      <h1>Reset your password</h1>
      {error && <ErrorNote message={error} />}
      {done ? <p className="notice ok">If an active account exists for that email, a reset link will be sent.</p> : (
        <>
          <p>Enter your account email. If it belongs to an active, verified account, we will send a reset link.</p>
          <div className="field">
            <label htmlFor="reset-email">Email</label>
            <input id="reset-email" type="email" autoComplete="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
          </div>
          <button className="btn" disabled={busy}>{busy ? "Sending…" : "Send reset link"}</button>
        </>
      )}
      <Link to="/login">Return to sign in</Link>
    </form>
  );
}

export function ResetPasswordPage() {
  const [params] = useSearchParams();
  const token = params.get("token") ?? "";
  const [password, setPassword] = useState("");
  const [done, setDone] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await api.post("/auth/reset-password", { token, password });
      setDone(true);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="card form-narrow stack" onSubmit={submit}>
      <h1>Choose a new password</h1>
      {error && <ErrorNote message={error} />}
      {done ? <p className="notice ok">Your password has been updated.</p> : (
        <>
          <div className="field">
            <label htmlFor="new-password">New password</label>
            <input id="new-password" type="password" autoComplete="new-password" required minLength={8} maxLength={64}
              value={password} onChange={(e) => setPassword(e.target.value)} />
          </div>
          <button className="btn" disabled={!token || busy}>{busy ? "Updating…" : "Update password"}</button>
        </>
      )}
      {done && <Link to="/login">Continue to sign in</Link>}
    </form>
  );
}
