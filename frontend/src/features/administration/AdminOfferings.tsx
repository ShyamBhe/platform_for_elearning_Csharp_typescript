import { useEffect, useRef, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { api } from "../../services/api";
import { ErrorNote, Feedback, Loading, PhasePill } from "../../components";
import { useLoad, useRun, type RunFn } from "../../hooks";
import type { CourseListItem, Cycle, Offering, TeacherOut } from "../../types";
import { fmtDate } from "../../utils";

export default function AdminOfferings() {
  const offerings = useLoad(() => api.get<Offering[]>("/offerings"), []);
  const courses = useLoad(() => api.get<CourseListItem[]>("/courses"), []);
  const cycles = useLoad(() => api.get<Cycle[]>("/cycles"), []);
  const teachers = useLoad(() => api.get<TeacherOut[]>("/admin/teachers"), []);
  const { run, error: actionError, message } = useRun(offerings.reload);

  const [courseId, setCourseId] = useState("");
  const [cycleId, setCycleId] = useState("");
  const [start, setStart] = useState("");
  const [end, setEnd] = useState("");

  const cycle = cycles.data?.find((c) => c.cycle_id === cycleId);

  function pickCycle(id: string) {
    setCycleId(id);
    const c = cycles.data?.find((x) => x.cycle_id === id);
    if (c) { setStart(c.cycle_start_date); setEnd(c.cycle_end_date); }
  }

  async function create(e: FormEvent) {
    e.preventDefault();
    if (await run(() => api.post("/offerings", { course_id: courseId, cycle_id: cycleId, course_start_date: start, course_end_date: end }),
      "Offering created. Now assign a teacher.")) {
      setCourseId(""); setCycleId(""); setStart(""); setEnd("");
    }
  }

  return (
    <section className="card stack">
      <h2>Course offerings</h2>
      <p className="muted small">An offering is a course taught in a cycle. Students see and enroll in offerings. Assign teachers so they can schedule classes.</p>
      <Feedback error={actionError} message={message} />
      {offerings.loading && !offerings.data && <Loading />}
      {offerings.error && <ErrorNote message={offerings.error} />}
      {offerings.data && offerings.data.length === 0 && <p className="muted">No offerings yet.</p>}
      {offerings.data && offerings.data.length > 0 && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>Course</th><th>Cycle</th><th>Dates</th><th>Teachers</th><th>Enrolled</th><th /></tr></thead>
            <tbody>
              {offerings.data.map((o) => (
                <tr key={`${o.course_id}-${o.cycle_id}`}>
                  <td><Link to={`/courses/${o.course_id}`}>{o.course_description}</Link></td>
                  <td>{o.cycle_id}</td>
                  <td>{fmtDate(o.course_start_date)} to {fmtDate(o.course_end_date)} <PhasePill start={o.course_start_date} end={o.course_end_date} /></td>
                  <td>
                    {o.teachers.length === 0 ? <span className="pill warn">None</span> : o.teachers.map((t) => t.teacher_name).join(", ")}
                    <AssignTeachers offering={o} teachers={teachers.data ?? []} run={run} />
                  </td>
                  <td>{o.enrolled_count}</td>
                  <td>
                    <div className="actions">
                      <Link className="btn ghost small" to={`/teach/${o.course_id}/${o.cycle_id}`}>Manage</Link>
                      <button className="btn danger small" onClick={() => {
                        if (confirm(`Delete this offering? Its ${o.enrolled_count} enrollments, classes and attendance records are deleted too.`))
                          void run(() => api.del(`/offerings/${o.course_id}/${o.cycle_id}`), "Offering deleted.");
                      }}>Delete</button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}

      <form onSubmit={create}>
        <h3>Offer a course in a cycle</h3>
        <div className="formgrid">
          <div>
            <label htmlFor="oc">Course</label>
            <select id="oc" value={courseId} onChange={(e) => setCourseId(e.target.value)} required>
              <option value="">Choose…</option>
              {courses.data?.map((c) => <option key={c.course_id} value={c.course_id}>{c.course_description}</option>)}
            </select>
          </div>
          <div>
            <label htmlFor="oy">Cycle</label>
            <select id="oy" value={cycleId} onChange={(e) => pickCycle(e.target.value)} required>
              <option value="">Choose…</option>
              {cycles.data?.map((c) => <option key={c.cycle_id} value={c.cycle_id}>{c.cycle_description}</option>)}
            </select>
          </div>
          <div>
            <label htmlFor="os">Course starts</label>
            <input id="os" type="date" value={start} onChange={(e) => setStart(e.target.value)} required min={cycle?.cycle_start_date} max={cycle?.cycle_end_date} />
          </div>
          <div>
            <label htmlFor="oe">Course ends</label>
            <input id="oe" type="date" value={end} onChange={(e) => setEnd(e.target.value)} required min={cycle?.cycle_start_date} max={cycle?.cycle_end_date} />
          </div>
        </div>
        <p><button className="btn">Create offering</button></p>
      </form>
    </section>
  );
}

function AssignTeachers({ offering, teachers, run }: {
  offering: Offering;
  teachers: TeacherOut[];
  run: RunFn;
}) {
  const assignedIds = offering.teachers.map((t) => t.teacher_id).sort();
  const assignedKey = assignedIds.join("|");
  const [selected, setSelected] = useState<string[]>(assignedIds);
  const [savedSelected, setSavedSelected] = useState<string[]>(assignedIds);
  const [saving, setSaving] = useState(false);
  const panel = useRef<HTMLDetailsElement>(null);
  const active = teachers.filter((t) => t.is_active || selected.includes(t.teacher_id));
  const hasChanges = selected.length !== savedSelected.length
    || selected.some((id) => !savedSelected.includes(id));

  useEffect(() => {
    setSelected(assignedIds);
    setSavedSelected(assignedIds);
  // Sync local checkbox state when the server's assigned teachers change.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [assignedKey]);

  const toggle = (id: string) => setSelected((s) => (s.includes(id) ? s.filter((x) => x !== id) : [...s, id]));

  async function saveTeachers() {
    setSaving(true);
    try {
      const saved = await run(
        () => api.put(`/offerings/${offering.course_id}/${offering.cycle_id}/teachers`, { teacher_ids: selected }),
        "Teachers updated.",
      );
      if (saved) {
        setSavedSelected(selected);
        if (panel.current) panel.current.open = false;
      }
    } finally {
      setSaving(false);
    }
  }

  return (
    <details className="panel" ref={panel}>
      <summary>Assign teachers</summary>
      {active.length === 0 ? <p className="muted small">Create teacher accounts first (Teachers and students tab).</p> : (
        <>
          {active.map((t) => (
            <label key={t.teacher_id} style={{ fontWeight: 400 }}>
              <input type="checkbox" checked={selected.includes(t.teacher_id)} onChange={() => toggle(t.teacher_id)} disabled={saving} /> {t.teacher_name} <span className="muted small">{t.teacher_id}</span>
            </label>
          ))}
          {hasChanges && (
            <p>
              <button type="button" className="btn small" disabled={saving} onClick={() => void saveTeachers()}>
                {saving ? "Saving..." : "Save teachers"}
              </button>
            </p>
          )}
        </>
      )}
    </details>
  );
}
