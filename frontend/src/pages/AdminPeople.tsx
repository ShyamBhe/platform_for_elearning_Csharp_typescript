import { useState, type FormEvent } from "react";
import { api } from "../api";
import { ErrorNote, Feedback, Loading } from "../components";
import { useLoad, useRun } from "../hooks";
import type { StudentOut, TeacherOut } from "../types";
import { fmtDate } from "../utils";

export default function AdminPeople() {
  return (
    <div className="stack">
      <Teachers />
      <Students />
    </div>
  );
}

function useAccountActions(run: (fn: () => Promise<unknown>, ok?: string) => Promise<boolean>) {
  const setActive = (userId: number, isActive: boolean) =>
    run(() => api.patch(`/admin/users/${userId}`, { is_active: isActive }), isActive ? "Account reactivated." : "Account deactivated.");
  const resetPassword = (userId: number, name: string) => {
    const pw = prompt(`New password for ${name} (8 to 64 characters)`);
    if (pw) void run(() => api.post(`/admin/users/${userId}/password`, { new_password: pw }), `Password changed for ${name}.`);
  };
  return { setActive, resetPassword };
}

function Teachers() {
  const { data, error, loading, reload } = useLoad(() => api.get<TeacherOut[]>("/admin/teachers"), []);
  const { run, error: actionError, message } = useRun(reload);
  const { setActive, resetPassword } = useAccountActions(run);
  const [name, setName] = useState("");
  const [email, setEmail] = useState("");
  const [phone, setPhone] = useState("");
  const [password, setPassword] = useState("");

  async function add(e: FormEvent) {
    e.preventDefault();
    if (await run(() => api.post("/admin/teachers", { teacher_name: name, email, phone_no: phone || null, password }),
      "Teacher created. Share the email and temporary password; they can change it under Account.")) {
      setName(""); setEmail(""); setPhone(""); setPassword("");
    }
  }

  return (
    <section className="card stack">
      <h2>Teachers</h2>
      <Feedback error={actionError} message={message} />
      {loading && !data && <Loading />}
      {error && <ErrorNote message={error} />}
      {data && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>ID</th><th>Name</th><th>Email</th><th>Phone</th><th>Status</th><th /></tr></thead>
            <tbody>
              {data.map((t) => (
                <tr key={t.teacher_id} className={t.is_active ? "" : "dim"}>
                  <td>{t.teacher_id}</td><td>{t.teacher_name}</td><td>{t.email}</td><td>{t.phone_no ?? "–"}</td>
                  <td><span className={`pill ${t.is_active ? "ok" : "bad"}`}>{t.is_active ? "Active" : "Deactivated"}</span></td>
                  <td>
                    <div className="actions">
                      <button className="btn ghost small" onClick={() => resetPassword(t.user_id, t.teacher_name)}>Set password</button>
                      <button className={`btn small ${t.is_active ? "danger" : "ghost"}`} onClick={() => void setActive(t.user_id, !t.is_active)}>
                        {t.is_active ? "Deactivate" : "Reactivate"}
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <form onSubmit={add}>
        <h3>Add a teacher</h3>
        <div className="formgrid">
          <div>
            <label htmlFor="tn">Full name</label>
            <input id="tn" value={name} onChange={(e) => setName(e.target.value)} required maxLength={100} />
          </div>
          <div>
            <label htmlFor="te">Email (also the login)</label>
            <input id="te" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required maxLength={100} />
          </div>
          <div>
            <label htmlFor="tp">Phone (optional)</label>
            <input id="tp" value={phone} onChange={(e) => setPhone(e.target.value)} maxLength={100} />
          </div>
          <div>
            <label htmlFor="tw">Temporary password</label>
            <input id="tw" type="text" value={password} onChange={(e) => setPassword(e.target.value)} required minLength={8} maxLength={64} />
          </div>
        </div>
        <p><button className="btn">Create teacher</button></p>
      </form>
    </section>
  );
}

function Students() {
  const { data, error, loading, reload } = useLoad(() => api.get<StudentOut[]>("/admin/students"), []);
  const { run, error: actionError, message } = useRun(reload);
  const { setActive, resetPassword } = useAccountActions(run);

  return (
    <section className="card stack">
      <h2>Students</h2>
      <Feedback error={actionError} message={message} />
      {loading && !data && <Loading />}
      {error && <ErrorNote message={error} />}
      {data && data.length === 0 && <p className="muted">Nobody has registered yet.</p>}
      {data && data.length > 0 && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>ID</th><th>Name</th><th>Email</th><th>Born</th><th>Phone</th><th>Status</th><th /></tr></thead>
            <tbody>
              {data.map((s) => (
                <tr key={s.student_id} className={s.is_active ? "" : "dim"}>
                  <td>{s.student_id}</td><td>{s.student_name}</td><td>{s.email}</td><td>{fmtDate(s.birth_date)}</td><td>{s.phone_no ?? "–"}</td>
                  <td><span className={`pill ${s.is_active ? "ok" : "bad"}`}>{s.is_active ? "Active" : "Deactivated"}</span></td>
                  <td>
                    <div className="actions">
                      <button className="btn ghost small" onClick={() => resetPassword(s.user_id, s.student_name)}>Set password</button>
                      <button className={`btn small ${s.is_active ? "danger" : "ghost"}`} onClick={() => void setActive(s.user_id, !s.is_active)}>
                        {s.is_active ? "Deactivate" : "Reactivate"}
                      </button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
