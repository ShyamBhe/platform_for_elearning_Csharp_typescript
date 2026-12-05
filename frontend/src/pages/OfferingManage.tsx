import { useEffect, useState, type FormEvent } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../api";
import { useAuth } from "../auth";
import { Empty, ErrorNote, Feedback, Loading, PhasePill } from "../components";
import { useLoad, useRun } from "../hooks";
import type { AttendanceRow, ClassItem, Offering, RosterRow, TeacherRef } from "../types";
import { fmtDate, fmtTime, toApiTime } from "../utils";

type Tab = "roster" | "classes";

export default function OfferingManage() {
  const { courseId, cycleId } = useParams();
  const offering = useLoad(() => api.get<Offering>(`/offerings/${courseId}/${cycleId}`), [courseId, cycleId]);
  const [tab, setTab] = useState<Tab>("classes");

  if (offering.loading && !offering.data) return <Loading />;
  if (offering.error || !offering.data) return <ErrorNote message={offering.error ?? "Offering not found"} />;
  const o = offering.data;

  return (
    <div className="stack">
      <p><Link to="/teach">All my offerings</Link></p>
      <div>
        <h1>{o.course_description}</h1>
        <div className="meta">
          <span>{o.cycle_description}</span>
          <span>{fmtDate(o.course_start_date)} to {fmtDate(o.course_end_date)}</span>
          <PhasePill start={o.course_start_date} end={o.course_end_date} />
          <span>{o.enrolled_count} enrolled</span>
          <Link to={`/teach/${o.course_id}/content`}>Edit course content</Link>
        </div>
      </div>

      <div className="tabs" role="tablist">
        <button role="tab" aria-selected={tab === "classes"} onClick={() => setTab("classes")}>Classes and attendance</button>
        <button role="tab" aria-selected={tab === "roster"} onClick={() => setTab("roster")}>Roster and progress</button>
      </div>

      {tab === "roster" && <Roster courseId={o.course_id} cycleId={o.cycle_id} />}
      {tab === "classes" && <Classes offering={o} />}
    </div>
  );
}

function Roster({ courseId, cycleId }: { courseId: string; cycleId: string }) {
  const { data, error, loading } = useLoad(() => api.get<RosterRow[]>(`/offerings/${courseId}/${cycleId}/roster`), [courseId, cycleId]);
  if (loading && !data) return <Loading />;
  if (error) return <ErrorNote message={error} />;
  if (!data || data.length === 0) return <Empty>Nobody has enrolled yet.</Empty>;

  return (
    <div className="card table-wrap">
      <table>
        <thead>
          <tr><th>Student</th><th>Enrolled</th><th>Status</th><th>Lessons</th><th>Attendance</th><th>Best quiz</th></tr>
        </thead>
        <tbody>
          {data.map((r) => (
            <tr key={r.student_id} className={r.cancelled ? "dim" : ""}>
              <td>{r.student_name}<br /><span className="muted small">{r.student_id} · {r.email}</span></td>
              <td>{fmtDate(r.enrollment_date)}</td>
              <td>{r.cancelled ? <span className="pill bad" title={r.cancellation_reason ?? ""}>Cancelled</span> : <span className="pill ok">Active</span>}</td>
              <td>{r.lesson_percent}%</td>
              <td>{r.classes_attended} of {r.classes_held}</td>
              <td>{r.best_quiz_percent === null ? "–" : `${r.best_quiz_percent}%`}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}

function ClassForm({ initial, teachers, defaultTeacherId, onSave, onCancel }: {
  initial?: ClassItem;
  teachers: TeacherRef[];
  defaultTeacherId: string;
  onSave: (v: { class_title: string; class_date: string; start_time: string; end_time: string; teacher_id: string }) => Promise<boolean>;
  onCancel?: () => void;
}) {
  const [title, setTitle] = useState(initial?.class_title ?? "");
  const [date, setDate] = useState(initial?.class_date ?? "");
  const [start, setStart] = useState(initial?.start_time.slice(0, 5) ?? "09:00");
  const [end, setEnd] = useState(initial?.end_time.slice(0, 5) ?? "10:30");
  const [teacher, setTeacher] = useState(initial?.teacher_id ?? defaultTeacherId);

  async function submit(e: FormEvent) {
    e.preventDefault();
    const ok = await onSave({ class_title: title, class_date: date, start_time: toApiTime(start), end_time: toApiTime(end), teacher_id: teacher });
    if (ok && !initial) setTitle("");
  }

  return (
    <form className="card" onSubmit={submit}>
      <div className="formgrid">
        <div className="wide">
          <label htmlFor="ct">Class title</label>
          <input id="ct" value={title} onChange={(e) => setTitle(e.target.value)} required maxLength={100} />
        </div>
        <div>
          <label htmlFor="cd">Date</label>
          <input id="cd" type="date" value={date} onChange={(e) => setDate(e.target.value)} required />
        </div>
        <div>
          <label htmlFor="cs">Starts</label>
          <input id="cs" type="time" value={start} onChange={(e) => setStart(e.target.value)} required />
        </div>
        <div>
          <label htmlFor="ce">Ends</label>
          <input id="ce" type="time" value={end} onChange={(e) => setEnd(e.target.value)} required />
        </div>
        <div>
          <label htmlFor="cu">Teacher</label>
          <select id="cu" value={teacher} onChange={(e) => setTeacher(e.target.value)} required>
            {teachers.map((t) => <option key={t.teacher_id} value={t.teacher_id}>{t.teacher_name}</option>)}
          </select>
        </div>
      </div>
      <div className="actions" style={{ marginTop: "1rem" }}>
        <button className="btn small">{initial ? "Save class" : "Add class"}</button>
        {onCancel && <button type="button" className="btn ghost small" onClick={onCancel}>Cancel</button>}
      </div>
    </form>
  );
}

function Classes({ offering }: { offering: Offering }) {
  const { user } = useAuth();
  const base = `/offerings/${offering.course_id}/${offering.cycle_id}/classes`;
  const { data, error, loading, reload } = useLoad(() => api.get<ClassItem[]>(base), [base]);
  const { run, error: actionError, message } = useRun(reload);
  const [editing, setEditing] = useState<number | null>(null);
  const [attendance, setAttendance] = useState<number | null>(null);

  if (loading && !data) return <Loading />;
  if (error) return <ErrorNote message={error} />;

  const defaultTeacher = offering.teachers.find((t) => t.teacher_id === user?.teacher_id)?.teacher_id ?? offering.teachers[0]?.teacher_id ?? "";

  return (
    <div className="stack">
      <Feedback error={actionError} message={message} />
      {offering.teachers.length === 0 ? (
        <p className="notice error">No teacher is assigned to this offering yet. An administrator must assign one before classes can be scheduled.</p>
      ) : (
        <details className="panel" open={data?.length === 0}>
          <summary>Schedule a class</summary>
          <ClassForm teachers={offering.teachers} defaultTeacherId={defaultTeacher}
            onSave={(v) => run(() => api.post(base, v), "Class added.")} />
        </details>
      )}

      {data?.length === 0 && <Empty>No classes scheduled yet.</Empty>}
      {data?.map((c) => (
        <div key={c.class_no} className="card stack">
          <div className="row between">
            <div>
              <b>#{c.class_no} · {c.class_title}</b>
              <div className="meta">
                <span>{fmtDate(c.class_date)}, {fmtTime(c.start_time)} to {fmtTime(c.end_time)}</span>
                <span>{c.teacher_name}</span>
              </div>
            </div>
            <div className="actions">
              <button className="btn small" onClick={() => setAttendance(attendance === c.class_no ? null : c.class_no)}>Attendance</button>
              <button className="btn ghost small" onClick={() => setEditing(editing === c.class_no ? null : c.class_no)}>Edit</button>
              <button className="btn danger small" onClick={() => {
                if (confirm(`Delete class "${c.class_title}" and its attendance records?`)) void run(() => api.del(`${base}/${c.class_no}`), "Class deleted.");
              }}>Delete</button>
            </div>
          </div>
          {editing === c.class_no && (
            <ClassForm initial={c} teachers={offering.teachers} defaultTeacherId={defaultTeacher} onCancel={() => setEditing(null)}
              onSave={async (v) => { const ok = await run(() => api.put(`${base}/${c.class_no}`, v), "Class saved."); if (ok) setEditing(null); return ok; }} />
          )}
          {attendance === c.class_no && <AttendancePanel path={`${base}/${c.class_no}/attendance`} />}
        </div>
      ))}
    </div>
  );
}

function AttendancePanel({ path }: { path: string }) {
  const att = useLoad(() => api.get<AttendanceRow[]>(path), [path]);
  const [rows, setRows] = useState<AttendanceRow[]>([]);
  const { run, error, message } = useRun();

  useEffect(() => { if (att.data) setRows(att.data); }, [att.data]);

  if (att.loading && !att.data) return <Loading />;
  if (att.error) return <ErrorNote message={att.error} />;
  if (rows.length === 0) return <Empty>No students are enrolled, so there is nobody to mark.</Empty>;

  const update = (id: string, patch: Partial<AttendanceRow>) =>
    setRows((rs) => rs.map((r) => (r.student_id === id ? { ...r, ...patch } : r)));

  function save() {
    void run(() => api.put(path, {
      entries: rows.map((r) => ({
        student_id: r.student_id,
        present: r.present,
        time_arrive: r.present && r.time_arrive ? toApiTime(r.time_arrive.slice(0, 5)) : null,
        time_leave: r.present && r.time_leave ? toApiTime(r.time_leave.slice(0, 5)) : null,
      })),
    }), "Attendance saved.");
  }

  return (
    <div>
      <Feedback error={error} message={message} />
      <div className="table-wrap">
        <table>
          <thead><tr><th>Student</th><th className="checkcell">Present</th><th>Arrived</th><th>Left</th></tr></thead>
          <tbody>
            {rows.map((r) => (
              <tr key={r.student_id}>
                <td>{r.student_name} <span className="muted small">{r.student_id}</span></td>
                <td className="checkcell">
                  <input type="checkbox" checked={r.present} aria-label={`${r.student_name} present`}
                    onChange={(e) => update(r.student_id, { present: e.target.checked })} />
                </td>
                <td><input type="time" disabled={!r.present} value={r.time_arrive?.slice(0, 5) ?? ""} aria-label={`${r.student_name} arrival time`}
                  onChange={(e) => update(r.student_id, { time_arrive: e.target.value || null })} /></td>
                <td><input type="time" disabled={!r.present} value={r.time_leave?.slice(0, 5) ?? ""} aria-label={`${r.student_name} leaving time`}
                  onChange={(e) => update(r.student_id, { time_leave: e.target.value || null })} /></td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <div className="actions" style={{ marginTop: ".75rem" }}>
        <button className="btn small" onClick={save}>Save attendance</button>
        <button className="btn ghost small" onClick={() => setRows((rs) => rs.map((r) => ({ ...r, present: true })))}>Mark everyone present</button>
      </div>
    </div>
  );
}
