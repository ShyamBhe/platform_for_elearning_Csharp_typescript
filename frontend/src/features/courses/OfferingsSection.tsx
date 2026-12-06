import { Link } from "react-router-dom";
import { useAuth } from "../auth/useAuth";
import { PhasePill } from "../../components";
import type { Offering } from "../../types";
import { fmtDate, phaseOf } from "../../utils";

/** "Offered in these cycles" table on the public course page, with the enroll / cancel / manage buttons. */
export function OfferingsSection({ offerings, onEnroll, onCancel }: {
  offerings: Offering[];
  onEnroll: (cycleId: string) => void;
  onCancel: (cycleId: string) => void;
}) {
  const { user } = useAuth();
  const isAdmin = user?.role === "admin";

  return (
    <section className="card">
      <h2>Offered in these cycles</h2>
      {offerings.length === 0 && <p className="muted">This course is not offered in any cycle yet (draft).</p>}
      {offerings.length > 0 && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>Cycle</th><th>Dates</th><th>Teachers</th><th>Enrolled</th><th /></tr></thead>
            <tbody>
              {offerings.map((o) => {
                const finished = phaseOf(o.course_start_date, o.course_end_date) === "finished";
                return (
                  <tr key={o.cycle_id}>
                    <td>{o.cycle_description} <PhasePill start={o.course_start_date} end={o.course_end_date} /></td>
                    <td>{fmtDate(o.course_start_date)} to {fmtDate(o.course_end_date)}</td>
                    <td>{o.teachers.map((t) => t.teacher_name).join(", ") || "–"}</td>
                    <td>{o.enrolled_count}</td>
                    <td>
                      <div className="actions">
                        {user?.role === "student" && o.enrollment_status === "active" && (
                          <button className="btn danger small" onClick={() => onCancel(o.cycle_id)}>Cancel enrollment</button>
                        )}
                        {user?.role === "student" && o.enrollment_status !== "active" && !finished && (
                          <button className="btn small" onClick={() => onEnroll(o.cycle_id)}>
                            {o.enrollment_status === "cancelled" ? "Re-enroll" : "Enroll"}
                          </button>
                        )}
                        {!user && !finished && <Link className="btn small" to="/login">Sign in to enroll</Link>}
                        {(isAdmin || o.teachers.some((t) => t.teacher_id === user?.teacher_id)) && (
                          <Link className="btn ghost small" to={`/teach/${o.course_id}/${o.cycle_id}`}>Classes and roster</Link>
                        )}
                      </div>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}
