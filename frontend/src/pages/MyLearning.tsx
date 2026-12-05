import { Link } from "react-router-dom";
import { api } from "../api";
import { Empty, ErrorNote, Feedback, Loading, PhasePill, ProgressBar } from "../components";
import { useLoad, useRun } from "../hooks";
import type { MyClass, MyEnrollment } from "../types";
import { fmtDate, fmtTime, todayIso } from "../utils";

export default function MyLearning() {
  const enrollments = useLoad(() => api.get<MyEnrollment[]>("/me/enrollments"), []);
  const classes = useLoad(() => api.get<MyClass[]>("/me/classes"), []);
  const { run, error: actionError, message } = useRun(() => {
    enrollments.reload();
    classes.reload();
  });

  if (enrollments.loading && !enrollments.data) return <Loading />;
  if (enrollments.error) return <ErrorNote message={enrollments.error} />;

  const today = todayIso();
  const upcoming = (classes.data ?? []).filter((c) => c.class_date >= today);
  const past = (classes.data ?? []).filter((c) => c.class_date < today).reverse();

  function cancel(e: MyEnrollment) {
    const reason = prompt(`Cancel "${e.course_description}"? Tell us why (optional)`);
    if (reason === null) return;
    void run(() => api.post(`/enrollments/${e.course_id}/${e.cycle_id}/cancel`, { reason }), "Enrollment cancelled.");
  }

  return (
    <div className="stack">
      <h1>My learning</h1>
      <Feedback error={actionError} message={message} />
      {enrollments.data?.length === 0 && <Empty>You have not enrolled in a course yet. <Link to="/">Browse courses</Link></Empty>}

      <div className="grid">
        {enrollments.data?.map((e) => (
          <article key={`${e.course_id}-${e.cycle_id}`} className={`card stack ${e.cancelled ? "dim" : ""}`}>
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
                <button className="btn danger small" onClick={() => cancel(e)}>Cancel enrollment</button>
              </div>
            )}
          </article>
        ))}
      </div>

      <section className="card">
        <h2>Upcoming classes</h2>
        {upcoming.length === 0 ? <p className="muted">No classes scheduled.</p> : (
          <ul className="sched">
            {upcoming.map((c) => (
              <li key={`${c.course_id}-${c.cycle_id}-${c.class_no}`}>
                <b>{fmtDate(c.class_date)}</b>, {fmtTime(c.start_time)} to {fmtTime(c.end_time)}: {c.class_title}
                <span className="muted small"> · {c.course_description} · {c.teacher_name}</span>
              </li>
            ))}
          </ul>
        )}
        {past.length > 0 && (
          <details className="panel">
            <summary>Past classes and my attendance ({past.length})</summary>
            <ul className="sched">
              {past.map((c) => (
                <li key={`${c.course_id}-${c.cycle_id}-${c.class_no}`}>
                  {fmtDate(c.class_date)}: {c.class_title} <span className="muted small">· {c.course_description}</span>{" "}
                  <span className={`pill ${c.attended ? "ok" : "bad"}`}>{c.attended ? "Present" : "Absent"}</span>
                </li>
              ))}
            </ul>
          </details>
        )}
      </section>
    </div>
  );
}
