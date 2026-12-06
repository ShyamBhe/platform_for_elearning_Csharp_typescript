import { Link, useNavigate, useParams } from "react-router-dom";
import { api } from "../services/api";
import { useAuth } from "../features/auth/useAuth";
import { ErrorNote, Feedback, Loading } from "../components";
import { OfferingsSection } from "../features/courses/OfferingsSection";
import { OutlineSection } from "../features/courses/OutlineSection";
import { useLoad, useRun } from "../hooks";
import type { CourseDetail } from "../types";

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

      <OfferingsSection offerings={offerings} onEnroll={enroll} onCancel={cancel} />
      <OutlineSection modules={modules} quizzes={quizzes} />

      <section className="card">
        <h2>Reading list</h2>
        <p style={{ whiteSpace: "pre-wrap" }}>{course.bibliography || <span className="muted">No bibliography yet.</span>}</p>
      </section>
    </div>
  );
}
