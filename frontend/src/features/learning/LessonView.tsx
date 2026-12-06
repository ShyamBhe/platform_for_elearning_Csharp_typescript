import { Link } from "react-router-dom";
import { ErrorNote, VideoPlayer } from "../../components";
import type { Lesson, LessonOutline, Role } from "../../types";

/** Main column of the learning page: the lesson itself plus the "mark as done" controls. */
export function LessonView({ lesson, error, lessonCount, courseId, next, isStudent, isDone, busy, role, onToggleDone }: {
  lesson: Lesson | null;
  error: string | null;
  lessonCount: number;
  courseId: string;
  next: LessonOutline | undefined;
  isStudent: boolean;
  isDone: boolean;
  busy: boolean;
  role: Role | undefined;
  onToggleDone: () => void;
}) {
  return (
    <section className="stack">
      {lessonCount === 0 && <p className="notice">This course has no lessons yet.</p>}
      {error && <ErrorNote message={error} />}
      {lesson && (
        <>
          <h1>{lesson.title}</h1>
          {lesson.video_url && <VideoPlayer url={lesson.video_url} />}
          {lesson.body && <div className="lesson-body">{lesson.body}</div>}
          {lesson.resource_url && (
            <p>
              <a className="btn ghost" href={lesson.resource_url} target="_blank" rel="noreferrer">Open learning material</a>
            </p>
          )}
          {isStudent ? (
            <div className="row">
              <button className="btn" onClick={onToggleDone} disabled={busy}>
                {isDone ? "Mark as not done" : next ? "Mark done and continue" : "Mark done"}
              </button>
              {next && isDone && <Link className="btn ghost" to={`/learn/${courseId}/${next.lesson_id}`}>Next lesson</Link>}
            </div>
          ) : (
            <p className="muted small">You are viewing this course as {role}. Progress is tracked for students only.</p>
          )}
        </>
      )}
    </section>
  );
}
