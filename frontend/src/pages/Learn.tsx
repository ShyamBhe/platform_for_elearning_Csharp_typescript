import { useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { api } from "../api";
import { useAuth } from "../auth";
import { ErrorNote, Loading, ProgressBar, VideoPlayer } from "../components";
import { useLoad } from "../hooks";
import type { CourseDetail, CourseProgress, Lesson } from "../types";

export default function Learn() {
  const { courseId, lessonId } = useParams();
  const { user } = useAuth();
  const navigate = useNavigate();
  const isStudent = user?.role === "student";

  const course = useLoad(() => api.get<CourseDetail>(`/courses/${courseId}`), [courseId]);
  const progress = useLoad(
    () => (isStudent ? api.get<CourseProgress>(`/progress/courses/${courseId}`) : Promise.resolve(null)),
    [courseId, isStudent],
  );
  const [busy, setBusy] = useState(false);

  const lessons = course.data?.modules.flatMap((m) => m.lessons) ?? [];
  const activeId = lessonId ? Number(lessonId) : lessons[0]?.lesson_id;
  const lesson = useLoad(
    () => (activeId ? api.get<Lesson>(`/lessons/${activeId}`) : Promise.resolve(null)),
    [activeId],
  );

  if (course.loading && !course.data) return <Loading />;
  if (course.error || !course.data) return <ErrorNote message={course.error ?? "Course not found"} />;
  const c = course.data;
  const done = new Set(progress.data?.completed_lesson_ids ?? []);
  const index = lessons.findIndex((l) => l.lesson_id === activeId);
  const next = lessons[index + 1];
  const isDone = activeId !== undefined && done.has(activeId);

  async function toggleDone() {
    if (!activeId) return;
    setBusy(true);
    try {
      if (isDone) await api.del(`/lessons/${activeId}/complete`);
      else {
        await api.post(`/lessons/${activeId}/complete`);
        if (next) navigate(`/learn/${c.course.course_id}/${next.lesson_id}`);
      }
      progress.reload();
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="learn">
      <aside className="card outline" aria-label="Course outline">
        <h2 style={{ fontSize: "1.1rem" }}><Link to={`/courses/${c.course.course_id}`}>{c.course.course_description}</Link></h2>
        {isStudent && (
          <>
            <ProgressBar percent={progress.data?.percent ?? 0} />
            <p className="muted small">{progress.data?.completed_lessons ?? 0} of {progress.data?.total_lessons ?? 0} lessons done</p>
          </>
        )}
        {c.modules.map((m) => (
          <div key={m.module_id}>
            <h3>{m.title}</h3>
            <ul>
              {m.lessons.map((l) => (
                <li key={l.lesson_id}>
                  <Link to={`/learn/${c.course.course_id}/${l.lesson_id}`} className={l.lesson_id === activeId ? "current" : ""} aria-current={l.lesson_id === activeId ? "page" : undefined}>
                    <span className={`tick ${done.has(l.lesson_id) ? "done" : ""}`} aria-label={done.has(l.lesson_id) ? "Completed" : "Not completed"} />
                    {l.title}
                  </Link>
                </li>
              ))}
            </ul>
          </div>
        ))}
        {c.quizzes.length > 0 && <h3>Quizzes</h3>}
        <ul>
          {c.quizzes.map((q) => {
            const p = progress.data?.quizzes.find((x) => x.quiz_id === q.quiz_id);
            return (
              <li key={q.quiz_id}>
                <Link to={`/quizzes/${q.quiz_id}`}>
                  <span className={`tick ${p?.passed ? "done" : ""}`} />
                  {q.title} {p && p.best_percent !== null && <span className="muted small">best {p.best_percent}%</span>}
                </Link>
              </li>
            );
          })}
        </ul>
      </aside>

      <section className="stack">
        {lessons.length === 0 && <p className="notice">This course has no lessons yet.</p>}
        {lesson.error && <ErrorNote message={lesson.error} />}
        {lesson.data && (
          <>
            <h1>{lesson.data.title}</h1>
            {lesson.data.video_url && <VideoPlayer url={lesson.data.video_url} />}
            {lesson.data.body && <div className="lesson-body">{lesson.data.body}</div>}
            {lesson.data.resource_url && (
              <p>
                <a className="btn ghost" href={lesson.data.resource_url} target="_blank" rel="noreferrer">Open learning material</a>
              </p>
            )}
            {isStudent ? (
              <div className="row">
                <button className="btn" onClick={toggleDone} disabled={busy}>
                  {isDone ? "Mark as not done" : next ? "Mark done and continue" : "Mark done"}
                </button>
                {next && isDone && <Link className="btn ghost" to={`/learn/${c.course.course_id}/${next.lesson_id}`}>Next lesson</Link>}
              </div>
            ) : (
              <p className="muted small">You are viewing this course as {user?.role}. Progress is tracked for students only.</p>
            )}
          </>
        )}
      </section>
    </div>
  );
}
