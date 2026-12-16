import { useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { ErrorNote } from "../components";
import { api } from "../services/api";

export default function ForgotPassword() {
  const [email, setEmail] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [sent, setSent] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await api.post("/auth/request-password-reset", { email });
      setSent(true);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="card form-narrow">
      <h1>Forgot your password?</h1>
      {error && <ErrorNote message={error} />}
      {sent ? (
        <>
          <p role="status">If an active account with that email exists, a password reset link has been sent.</p>
          <p className="muted small">Check your inbox, including the spam folder.</p>
          <Link to="/login">Return to sign in</Link>
        </>
      ) : (
        <form onSubmit={submit}>
          <p>Enter the email address associated with your account and we’ll send a reset link if it exists.</p>
          <div className="field">
            <label htmlFor="email">Email</label>
            <input
              id="email" type="email" value={email} onChange={(e) => setEmail(e.target.value)}
              required maxLength={100} autoComplete="email"
            />
          </div>
          <p style={{ marginTop: "1.25rem" }}>
            <button className="btn" disabled={busy}>{busy ? "Sending..." : "Send reset link"}</button>
          </p>
          <p className="muted small"><Link to="/login">Return to sign in</Link></p>
        </form>
      )}
    </section>
  );
}
