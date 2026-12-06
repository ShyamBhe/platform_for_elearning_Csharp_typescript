import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../services/api";
import { ErrorNote, Feedback, Loading } from "../components";
import { ContentEditor } from "../features/courses/ContentEditor";
import { CourseDetailsForm } from "../features/courses/CourseDetailsForm";
import { QuizManager } from "../features/quizzes/QuizManager";
import { useLoad, useRun } from "../hooks";
import type { CourseDetail } from "../types";

type Tab = "details" | "content" | "quizzes";

/** Teachers (assigned to the course) and admins edit the course page, lessons, materials and quizzes here. */
export default function CourseEditor() {
  const { courseId } = useParams();
  const { data: detail, error, loading, reload } = useLoad(() => api.get<CourseDetail>(`/courses/${courseId}`), [courseId]);
  const { run, error: actionError, message } = useRun(reload);
  const [tab, setTab] = useState<Tab>("details");

  if (loading && !detail) return <Loading />;
  if (error || !detail) return <ErrorNote message={error ?? "Course not found"} />;

  return (
    <div className="stack">
      <p><Link to="/teach">Back to Teach</Link> · <Link to={`/courses/${detail.course.course_id}`}>View course page</Link></p>
      <h1>{detail.course.course_description}</h1>
      <Feedback error={actionError} message={message} />

      <div className="tabs" role="tablist">
        {(["details", "content", "quizzes"] as Tab[]).map((t) => (
          <button key={t} role="tab" aria-selected={tab === t} onClick={() => setTab(t)}>
            {t === "details" ? "Course details" : t === "content" ? "Lessons and materials" : "Quizzes"}
          </button>
        ))}
      </div>

      {tab === "details" && <CourseDetailsForm detail={detail} run={run} />}
      {tab === "content" && <ContentEditor detail={detail} run={run} />}
      {tab === "quizzes" && <QuizManager detail={detail} run={run} />}
    </div>
  );
}
