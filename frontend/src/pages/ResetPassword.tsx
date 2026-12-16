import { useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { ErrorNote } from "../components";
import { api } from "../services/api";

export default function ResetPassword() {
  const [searchParams] = useSearchParams();
  const token = searchParams.get("token") ?? "";
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [complete, setComplete] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    setError(null);
    if (password !== confirmPassword) {
      setError("The passwords do not match.");
      return;
    }

    setBusy(true);
    try {
      await api.post("/auth/reset-password", { token, new_password: password });
      setComplete(true);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="card form-narrow">
      <h1>Reset your password</h1>
      {error && <ErrorNote message={error} />}
      {complete ? (
        <>
          <p role="status">Your password has been reset. You can now sign in.</p>
          <Link className="btn" to="/login">Go to sign in</Link>
        </>
      ) : !token ? (
        <>
          <p className="muted">This password reset link is missing its token.</p>
          <Link to="/login">Return to sign in</Link>
        </>
      ) : (
        <form onSubmit={submit}>
          <div className="field">
            <label htmlFor="password">New password</label>
            <input
              id="password" type="password" value={password} onChange={(e) => setPassword(e.target.value)}
              required minLength={8} maxLength={64} autoComplete="new-password"
            />
            <span className="muted small">At least 8 characters.</span>
          </div>
          <div className="field">
            <label htmlFor="confirm-password">Confirm new password</label>
            <input
              id="confirm-password" type="password" value={confirmPassword} onChange={(e) => setConfirmPassword(e.target.value)}
              required minLength={8} maxLength={64} autoComplete="new-password"
            />
          </div>
          <p style={{ marginTop: "1.25rem" }}>
            <button className="btn" disabled={busy}>{busy ? "Resetting..." : "Set new password"}</button>
          </p>
        </form>
      )}
    </section>
  );
}
