import { useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { ErrorNote } from "../components";
import { api } from "../services/api";

export default function VerifyEmail() {
  const [searchParams] = useSearchParams();
  const token = searchParams.get("token") ?? "";
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [verified, setVerified] = useState(false);

  async function verify(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      await api.post<{ message: string }>("/auth/verify-email", { token });
      setVerified(true);
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="card form-narrow">
      <h1>Verify your email</h1>
      {error && <ErrorNote message={error} />}
      {verified ? (
        <>
          <p role="status">Your email is verified. You can now sign in.</p>
          <Link className="btn" to="/login?verified=1">Go to sign in</Link>
        </>
      ) : (
        <>
          <p>Confirm your email address to activate your student account.</p>
          {!token && <p className="muted">This verification link is missing its token.</p>}
          <form onSubmit={verify}>
            <button className="btn" disabled={busy || !token}>{busy ? "Verifying..." : "Verify email"}</button>
          </form>
        </>
      )}
    </section>
  );
}
