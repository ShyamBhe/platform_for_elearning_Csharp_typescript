import { useState, type FormEvent } from "react";
import { useNavigate } from "react-router-dom";
import { api } from "../api";
import { useAuth } from "../auth";
import { ErrorNote } from "../components";

interface AccountExport {
  user: { id: number; email: string; full_name: string; role: string; created_at: string };
  enrollments: unknown[];
  lesson_progress: unknown[];
  quiz_attempts: unknown[];
  instructor_courses: unknown[];
}

export default function AccountPrivacyPage() {
  const { logout } = useAuth();
  const navigate = useNavigate();
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function download() {
    setError(null);
    try {
      const data = await api.get<AccountExport>("/account/me/export");
      const url = URL.createObjectURL(new Blob([JSON.stringify(data, null, 2)], { type: "application/json" }));
      const anchor = document.createElement("a");
      anchor.href = url;
      anchor.download = "courseway-account-data.json";
      anchor.click();
      URL.revokeObjectURL(url);
    } catch (e) {
      setError((e as Error).message);
    }
  }

  async function deleteAccount(e: FormEvent) {
    e.preventDefault();
    if (!window.confirm("Permanently delete your account and its enrollments, lesson progress, and quiz attempts?")) return;
    setBusy(true);
    setError(null);
    try {
      await api.del("/account/me", { password });
      logout();
      navigate("/", { replace: true });
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <section className="stack">
      <h1>My data</h1>
      {error && <ErrorNote message={error} />}
      <div className="card stack">
        <h2>Download a copy</h2>
        <p>Export your account details, course enrollments, lesson completion, and quiz attempts as JSON.</p>
        <button className="btn" onClick={download}>Download my data</button>
      </div>
      <form className="card stack" onSubmit={deleteAccount}>
        <h2>Delete your account</h2>
        <p>This permanently removes your account and associated learning records. Instructor accounts must contact an administrator to transfer or remove their courses first. Administrator accounts must be managed by another administrator.</p>
        <div className="field">
          <label htmlFor="delete-password">Confirm your password</label>
          <input id="delete-password" type="password" autoComplete="current-password" required value={password}
            onChange={(e) => setPassword(e.target.value)} />
        </div>
        <button className="btn danger" disabled={busy}>{busy ? "Deleting…" : "Delete my account"}</button>
      </form>
    </section>
  );
}
