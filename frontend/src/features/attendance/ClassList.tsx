import { useState } from "react";
import { api } from "../../services/api";
import { useAuth } from "../auth/useAuth";
import { Empty, ErrorNote, Feedback, Loading } from "../../components";
import { useLoad, useRun } from "../../hooks";
import type { ClassItem, Offering } from "../../types";
import { fmtDate, fmtTime } from "../../utils";
import { AttendancePanel } from "./AttendancePanel";
import { ClassForm } from "./ClassForm";

/** The classes of one offering: schedule a class, edit or delete it, and open its attendance sheet. */
export function ClassList({ offering }: { offering: Offering }) {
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
