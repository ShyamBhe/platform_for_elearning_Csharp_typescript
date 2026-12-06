import { useEffect, useState } from "react";
import { api } from "../../services/api";
import { Empty, ErrorNote, Feedback, Loading } from "../../components";
import { useLoad, useRun } from "../../hooks";
import type { AttendanceRow } from "../../types";
import { toApiTime } from "../../utils";

/** The attendance sheet for a single class: tick who was present and when they arrived and left. */
export function AttendancePanel({ path }: { path: string }) {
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
