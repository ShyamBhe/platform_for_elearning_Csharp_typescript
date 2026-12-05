import { Link, useNavigate, useParams } from "react-router-dom";
import { api } from "../api";
import { useAuth } from "../auth";
import { ErrorNote, Feedback, Loading, PhasePill } from "../components";
import { useLoad, useRun } from "../hooks";
import type { CourseDetail } from "../types";
import { fmtDate, phaseOf } from "../utils";

export default function CourseView() {
  const { courseId } = useParams();
  const { user } = useAuth();
  const navigate = useNavigate();
  const { data, error, loading, reload } = useLoad(() => api.get<CourseDetail>(`/courses/${courseId}`), [courseId, user?.id]);
  const { run, error: actionError, message } = useRun(reload);

  if (loading && !data) return <Loading />;
  if (error || !data) return <ErrorNote message={error ?? "Course not found"} />;
  const { course, offerings, modules, quizzes } = data;

  const isAdmin = user?.role === "admin";
  const isAssigned = !!user?.teacher_id && offerings.some((o) => o.teachers.some((t) => t.teacher_id === user.teacher_id));
  const canManage = isAdmin || isAssigned;
  const hasActive = offerings.some((o) => o.enrollment_status === "active");

  function enroll(cycleId: string) {
    if (!user) return navigate("/login");
    return run(() => api.post("/enrollments", { course_id: course.course_id, cycle_id: cycleId }), "You are enrolled.");
  }
  function cancel(cycleId: string) {
    const reason = prompt("Why are you cancelling? (optional)") ?? null;
    if (reason === null) return;
    return run(() => api.post(`/enrollments/${course.course_id}/${cycleId}/cancel`, { reason }), "Your enrollment was cancelled.");
  }

  return (
    <div className="stack">
      <div>
        <span className="pill">{course.category_description}</span>
        <h1 style={{ marginTop: ".5rem" }}>{course.course_description}</h1>
        <p>{course.abstract || <span className="muted">No abstract yet.</span>}</p>
        <div className="actions">
          {hasActive && <Link className="btn" to={`/learn/${course.course_id}`}>Open course</Link>}
          {canManage && <Link className="btn ghost" to={`/teach/${course.course_id}/content`}>Edit course content</Link>}
        </div>
      </div>

      <Feedback error={actionError} message={message} />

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
                            <button className="btn danger small" onClick={() => cancel(o.cycle_id)}>Cancel enrollment</button>
                          )}
                          {user?.role === "student" && o.enrollment_status !== "active" && !finished && (
                            <button className="btn small" onClick={() => enroll(o.cycle_id)}>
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

      <section className="card">
        <h2>Course outline</h2>
        {modules.length === 0 && <p className="muted">No lessons have been added yet.</p>}
        {modules.map((m) => (
          <div key={m.module_id}>
            <h3>{m.title}</h3>
            <ul>
              {m.lessons.map((l) => <li key={l.lesson_id}>{l.title} <span className="muted small">({l.kind})</span></li>)}
            </ul>
          </div>
        ))}
        {quizzes.length > 0 && (
          <>
            <h3>Quizzes</h3>
            <ul>{quizzes.map((q) => <li key={q.quiz_id}>{q.title} <span className="muted small">(pass mark {q.pass_mark}%)</span></li>)}</ul>
          </>
        )}
      </section>

      <section className="card">
        <h2>Reading list</h2>
        <p style={{ whiteSpace: "pre-wrap" }}>{course.bibliography || <span className="muted">No bibliography yet.</span>}</p>
      </section>
    </div>
  );
}
