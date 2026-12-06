import { useState } from "react";
import { useNavigate, useParams } from "react-router-dom";
import { api } from "../services/api";
import { useAuth } from "../features/auth/useAuth";
import { ErrorNote, Loading } from "../components";
import { CourseOutline } from "../features/learning/CourseOutline";
import { LessonView } from "../features/learning/LessonView";
import { useLoad } from "../hooks";
/*
These are TypeScript types, not actual runtime objects.

They tell TypeScript what kind of data the application expects.
*/
import type { CourseDetail, CourseProgress, Lesson } from "../types";

/*

Each import brings functionality from another file or library.
Import	Where it comes from	Purpose
useState	React	Stores component state
useNavigate	React Router	Navigates programmatically
useParams	React Router	Reads URL parameters
api	services/api.ts	Communicates with backend
useAuth	features/auth/useAuth.ts	Gets logged-in user information
ErrorNote	components/ErrorNote.tsx	Displays errors
Loading	components/Loading.tsx	Displays loading message
CourseOutline	features/learning	The sidebar: progress bar, lessons and quizzes (it now holds Link, ProgressBar)
LessonView	features/learning	The lesson itself and the "mark done" button (it now holds VideoPlayer)
useLoad	hooks/useLoad.ts	Loads asynchronous data
CourseDetail	types/course.ts	Type for course information
CourseProgress	types/progress.ts	Type for progress information
Lesson	types/lesson.ts	Type for lesson information

*/

export default function Learn() {
  const { courseId, lessonId } = useParams();
  const { user } = useAuth();
  const navigate = useNavigate();
  const isStudent = user?.role === "student";

  /*

  Let's break this down:
- export: makes the component available to other files.
- default: this is the default export from this file.
- function: defines a function.
- Learn: the component name.
Why is it called a React component?

Because it returns JSX that React uses to render the user interface.

  */
 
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
      <CourseOutline course={c} progress={progress.data} done={done} activeId={activeId} isStudent={isStudent} />
      <LessonView
        lesson={lesson.data}
        error={lesson.error}
        lessonCount={lessons.length}
        courseId={c.course.course_id}
        next={next}
        isStudent={isStudent}
        isDone={isDone}
        busy={busy}
        role={user?.role}
        onToggleDone={toggleDone}
      />
    </div>
  );
}
