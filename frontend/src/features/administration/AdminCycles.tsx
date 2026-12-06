import { useState, type FormEvent } from "react";
import { api } from "../../services/api";
import { ErrorNote, Feedback, Loading } from "../../components";
import { useLoad, useRun } from "../../hooks";
import type { Cycle } from "../../types";
import { fmtDate } from "../../utils";

export default function AdminCycles() {
  const { data, error, loading, reload } = useLoad(() => api.get<Cycle[]>("/cycles"), []);
  const { run, error: actionError, message } = useRun(reload);
  const [editing, setEditing] = useState<string | null>(null);
  const [id, setId] = useState("");
  const [description, setDescription] = useState("");
  const [start, setStart] = useState("");
  const [end, setEnd] = useState("");
  const [vacStart, setVacStart] = useState("");
  const [vacEnd, setVacEnd] = useState("");

  function reset() {
    setEditing(null); setId(""); setDescription(""); setStart(""); setEnd(""); setVacStart(""); setVacEnd("");
  }
  function edit(c: Cycle) {
    setEditing(c.cycle_id); setId(c.cycle_id); setDescription(c.cycle_description);
    setStart(c.cycle_start_date); setEnd(c.cycle_end_date);
    setVacStart(c.vacation_start_date ?? ""); setVacEnd(c.vacation_end_date ?? "");
  }

  async function submit(e: FormEvent) {
    e.preventDefault();
    const body = {
      cycle_id: id, cycle_description: description, cycle_start_date: start, cycle_end_date: end,
      vacation_start_date: vacStart || null, vacation_end_date: vacEnd || null,
    };
    const ok = editing
      ? await run(() => api.put(`/cycles/${editing}`, body), "Cycle saved.")
      : await run(() => api.post("/cycles", body), "Cycle created.");
    if (ok) reset();
  }

  return (
    <section className="card stack">
      <h2>Cycles</h2>
      <p className="muted small">A cycle is a study period, such as a semester. Courses are offered inside a cycle.</p>
      <Feedback error={actionError} message={message} />
      {loading && !data && <Loading />}
      {error && <ErrorNote message={error} />}
      {data && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>Code</th><th>Description</th><th>Dates</th><th>Vacation</th><th /></tr></thead>
            <tbody>
              {data.map((c) => (
                <tr key={c.cycle_id}>
                  <td>{c.cycle_id}</td><td>{c.cycle_description}</td>
                  <td>{fmtDate(c.cycle_start_date)} to {fmtDate(c.cycle_end_date)}</td>
                  <td>{c.vacation_start_date ? `${fmtDate(c.vacation_start_date)} to ${fmtDate(c.vacation_end_date)}` : "–"}</td>
                  <td>
                    <div className="actions">
                      <button className="btn ghost small" onClick={() => edit(c)}>Edit</button>
                      <button className="btn danger small" onClick={() => {
                        if (confirm(`Delete cycle "${c.cycle_description}"?`)) void run(() => api.del(`/cycles/${c.cycle_id}`), "Cycle deleted.");
                      }}>Delete</button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <form onSubmit={submit}>
        <h3>{editing ? `Edit cycle ${editing}` : "New cycle"}</h3>
        <div className="formgrid">
          <div>
            <label htmlFor="yid">Code (max 10)</label>
            <input id="yid" value={id} onChange={(e) => setId(e.target.value)} required maxLength={10} pattern="[A-Za-z0-9_\-]{1,10}" disabled={!!editing} />
          </div>
          <div className="wide">
            <label htmlFor="yd">Description</label>
            <input id="yd" value={description} onChange={(e) => setDescription(e.target.value)} required maxLength={100} />
          </div>
          <div>
            <label htmlFor="ys">Starts</label>
            <input id="ys" type="date" value={start} onChange={(e) => setStart(e.target.value)} required />
          </div>
          <div>
            <label htmlFor="ye">Ends</label>
            <input id="ye" type="date" value={end} onChange={(e) => setEnd(e.target.value)} required />
          </div>
          <div>
            <label htmlFor="yvs">Vacation starts (optional)</label>
            <input id="yvs" type="date" value={vacStart} onChange={(e) => setVacStart(e.target.value)} />
          </div>
          <div>
            <label htmlFor="yve">Vacation ends (optional)</label>
            <input id="yve" type="date" value={vacEnd} onChange={(e) => setVacEnd(e.target.value)} />
          </div>
        </div>
        <div className="actions" style={{ marginTop: "1rem" }}>
          <button className="btn">{editing ? "Save cycle" : "Create cycle"}</button>
          {editing && <button type="button" className="btn ghost" onClick={reset}>Cancel</button>}
        </div>
      </form>
    </section>
  );
}
