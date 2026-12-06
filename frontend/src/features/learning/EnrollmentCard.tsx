import { Link } from "react-router-dom";
import { PhasePill, ProgressBar } from "../../components";
import type { MyEnrollment } from "../../types";
import { fmtDate } from "../../utils";

/** One enrollment on the "My learning" page: progress, quiz results and the continue / cancel buttons. */
export function EnrollmentCard({ enrollment: e, onCancel }: { enrollment: MyEnrollment; onCancel: (e: MyEnrollment) => void }) {
  return (
    <article className={`card stack ${e.cancelled ? "dim" : ""}`}>
      <div>
        <h3><Link to={`/courses/${e.course_id}`}>{e.course_description}</Link></h3>
        <div className="meta">
          <span>{e.cycle_description}</span>
          <span>{fmtDate(e.course_start_date)} to {fmtDate(e.course_end_date)}</span>
          <PhasePill start={e.course_start_date} end={e.course_end_date} />
          {e.cancelled && <span className="pill bad">Cancelled{e.cancellation_reason ? `: ${e.cancellation_reason}` : ""}</span>}
        </div>
      </div>
      <div>
        <ProgressBar percent={e.lesson_percent} />
        <p className="muted small" style={{ margin: ".3rem 0 0" }}>
          {e.completed_lessons} of {e.total_lessons} lessons · classes attended {e.classes_attended} of {e.classes_held}
        </p>
      </div>
      {e.quizzes.map((q) => (
        <p key={q.quiz_id} className="small" style={{ margin: 0 }}>
          {q.title}:{" "}
          {q.best_percent === null ? <span className="muted">not attempted</span> : (
            <span className={`pill ${q.passed ? "ok" : "warn"}`}>best {q.best_percent}%{q.passed ? " · passed" : ""}</span>
          )}
        </p>
      ))}
      {!e.cancelled && (
        <div className="actions">
          <Link className="btn" to={`/learn/${e.course_id}`}>{e.lesson_percent === 100 ? "Review" : "Continue"}</Link>
          <button className="btn danger small" onClick={() => onCancel(e)}>Cancel enrollment</button>
        </div>
      )}
    </article>
  );
}
