import { useState, type FormEvent } from "react";
import { Link, useNavigate, useSearchParams } from "react-router-dom";
import { useAuth } from "../features/auth/useAuth";
import { ErrorNote } from "../components";

export default function AuthPage({ mode }: { mode: "login" | "register" }) {
  const { login, register, resendVerification } = useAuth();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const [email, setEmail] = useState("");
  const [name, setName] = useState("");
  const [birth, setBirth] = useState("");
  const [phone, setPhone] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [registrationPending, setRegistrationPending] = useState(false);
  const [resendMessage, setResendMessage] = useState<string | null>(null);
  const isLogin = mode === "login";

  async function resend() {
    setBusy(true);
    setError(null);
    setResendMessage(null);
    try {
      await resendVerification(email);
      setResendMessage("If this account needs verification, a new link has been sent.");
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      if (isLogin) {
        await login(email, password);
        navigate("/");
      } else {
        await register({ email, student_name: name, password, birth_date: birth, phone_no: phone });
        setRegistrationPending(true);
      }
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  if (registrationPending) {
    return (
      <section className="card form-narrow">
        <h1>Check your email</h1>
        <p>We sent a verification link to <b>{email}</b>. Open it to verify your account, then sign in.</p>
        {error && <ErrorNote message={error} />}
        {resendMessage && <p role="status">{resendMessage}</p>}
        <p><button className="btn" onClick={resend} disabled={busy}>{busy ? "Sending..." : "Resend verification email"}</button></p>
        <p className="muted small"><Link to="/login">Go to sign in</Link></p>
      </section>
    );
  }

  return (
    <form className="card form-narrow" onSubmit={submit}>
      <h1>{isLogin ? "Sign in" : "Create your student account"}</h1>
      {isLogin && searchParams.get("verified") === "1" && <p role="status">Email verified. You can now sign in.</p>}
      {error && <ErrorNote message={error} />}
      {!isLogin && (
        <>
          <div className="field">
            <label htmlFor="name">Full name</label>
            <input id="name" value={name} onChange={(e) => setName(e.target.value)} required maxLength={100} autoComplete="name" />
          </div>
          <div className="field">
            <label htmlFor="birth">Date of birth</label>
            <input id="birth" type="date" value={birth} onChange={(e) => setBirth(e.target.value)} required max={new Date().toISOString().slice(0, 10)} autoComplete="bday" />
          </div>
          <div className="field">
            <label htmlFor="phone">Phone (optional)</label>
            <input id="phone" type="tel" value={phone} onChange={(e) => setPhone(e.target.value)} maxLength={30} autoComplete="tel" />
          </div>
        </>
      )}
      <div className="field">
        <label htmlFor="email">Email</label>
        <input id="email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required autoComplete="email" />
      </div>
      <div className="field">
        <label htmlFor="password">Password</label>
        <input
          id="password" type="password" value={password} onChange={(e) => setPassword(e.target.value)}
          required minLength={isLogin ? 1 : 8} maxLength={64}
          autoComplete={isLogin ? "current-password" : "new-password"}
        />
        {!isLogin && <span className="muted small">At least 8 characters.</span>}
      </div>
      {isLogin && <p className="muted small"><Link to="/forgot-password">Forgot your password?</Link></p>}
      <p style={{ marginTop: "1.25rem" }}>
        <button className="btn" disabled={busy}>{isLogin ? "Sign in" : "Create account"}</button>
      </p>
      {!isLogin && error && <p><button type="button" onClick={resend} disabled={busy}>Resend verification email</button></p>}
      <p className="muted small">
        {isLogin ? <>New here? <Link to="/register">Create an account</Link></> : <>Already registered? <Link to="/login">Sign in</Link></>}
      </p>
      {!isLogin && <p className="muted small">Teacher accounts are created by an administrator.</p>}
    </form>
  );
}
