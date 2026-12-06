import { useState, type FormEvent } from "react";
import { api } from "../services/api";
import { useAuth } from "../features/auth/useAuth";
import { Feedback } from "../components";
import { useRun } from "../hooks";

export default function Account() {
  const { user } = useAuth();
  const [current, setCurrent] = useState("");
  const [next, setNext] = useState("");
  const { run, error, message } = useRun();

  async function submit(e: FormEvent) {
    e.preventDefault();
    const ok = await run(
      () => api.post("/auth/change-password", { current_password: current, new_password: next }),
      "Your password was changed.",
    );
    if (ok) {
      setCurrent("");
      setNext("");
    }
  }

  return (
    <div className="stack" style={{ maxWidth: 520 }}>
      <h1>Account</h1>
      <section className="card">
        <p><b>{user?.name}</b><br /><span className="muted">{user?.email}</span></p>
        <p className="muted small" style={{ margin: 0 }}>
          Role: {user?.role}
          {user?.student_id && <> · Student ID {user.student_id}</>}
          {user?.teacher_id && <> · Teacher ID {user.teacher_id}</>}
        </p>
      </section>
      <form className="card" onSubmit={submit}>
        <h2>Change password</h2>
        <Feedback error={error} message={message} />
        <div className="field">
          <label htmlFor="cur">Current password</label>
          <input id="cur" type="password" value={current} onChange={(e) => setCurrent(e.target.value)} required autoComplete="current-password" />
        </div>
        <div className="field">
          <label htmlFor="new">New password</label>
          <input id="new" type="password" value={next} onChange={(e) => setNext(e.target.value)} required minLength={8} maxLength={64} autoComplete="new-password" />
          <span className="muted small">At least 8 characters.</span>
        </div>
        <p style={{ marginTop: "1.25rem" }}><button className="btn">Change password</button></p>
      </form>
    </div>
  );
}
