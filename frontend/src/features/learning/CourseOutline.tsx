import { Link } from "react-router-dom";
import { ProgressBar } from "../../components";
import type { CourseDetail, CourseProgress } from "../../types";

/** Sidebar of the learning page: progress bar, modules with lessons, and quizzes. */
export function CourseOutline({ course: c, progress, done, activeId, isStudent }: {
  course: CourseDetail;
  progress: CourseProgress | null;
  done: Set<number>;
  activeId: number | undefined;
  isStudent: boolean;
}) {
  return (
    <aside className="card outline" aria-label="Course outline">
      <h2 style={{ fontSize: "1.1rem" }}><Link to={`/courses/${c.course.course_id}`}>{c.course.course_description}</Link></h2>
      {isStudent && (
        <>
          <ProgressBar percent={progress?.percent ?? 0} />
          <p className="muted small">{progress?.completed_lessons ?? 0} of {progress?.total_lessons ?? 0} lessons done</p>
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
          const p = progress?.quizzes.find((x) => x.quiz_id === q.quiz_id);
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
  );
}
