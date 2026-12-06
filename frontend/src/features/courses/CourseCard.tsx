import { Link } from "react-router-dom";
import { PhasePill } from "../../components";
import type { Offering } from "../../types";
import { fmtDate } from "../../utils";

/** One course offering as shown on the catalog grid. */
export function CourseCard({ offering: o }: { offering: Offering }) {
  return (
    <article className="card course-card">
      <div className="row" style={{ gap: ".4rem" }}>
        <span className="pill">{o.category_description}</span>
        <PhasePill start={o.course_start_date} end={o.course_end_date} />
        {o.enrollment_status === "active" && <span className="pill ok">Enrolled</span>}
        {o.enrollment_status === "cancelled" && <span className="pill bad">Cancelled</span>}
      </div>
      <h3><Link to={`/courses/${o.course_id}`}>{o.course_description}</Link></h3>
      <div className="meta">
        <span>{o.cycle_description}</span>
        <span>{fmtDate(o.course_start_date)} to {fmtDate(o.course_end_date)}</span>
      </div>
      <div className="push muted small">
        {o.teachers.length > 0 ? o.teachers.map((t) => t.teacher_name).join(", ") : "Teacher to be announced"} · {o.enrolled_count} enrolled
      </div>
    </article>
  );
}
