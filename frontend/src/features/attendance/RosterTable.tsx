import { api } from "../../services/api";
import { Empty, ErrorNote, Loading } from "../../components";
import { useLoad } from "../../hooks";
import type { RosterRow } from "../../types";
import { fmtDate } from "../../utils";

/** Everyone enrolled in an offering, with their lesson, attendance and quiz progress. */
export function RosterTable({ courseId, cycleId }: { courseId: string; cycleId: string }) {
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
