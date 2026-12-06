import { useState } from "react";
import { api } from "../../services/api";
import type { RunFn } from "../../hooks";
import type { CourseDetail, Quiz, QuizDraft } from "../../types";
import { QuizBuilder } from "./QuizBuilder";

export function QuizManager({ detail, run }: { detail: CourseDetail; run: RunFn }) {
  const courseId = detail.course.course_id;
  const [mode, setMode] = useState<"list" | "new" | { edit: Quiz }>("list");

  async function startEdit(id: number) {
    await run(async () => setMode({ edit: await api.get<Quiz>(`/quizzes/${id}`) }));
  }

  if (mode !== "list") {
    const editing = mode === "new" ? null : mode.edit;
    return (
      <QuizBuilder
        initial={editing ? {
          title: editing.title, pass_mark: editing.pass_mark,
          questions: editing.questions.map((q) => ({ text: q.text, choices: q.choices.map((ch) => ({ text: ch.text, is_correct: !!ch.is_correct })) })),
        } : undefined}
        onCancel={() => setMode("list")}
        onSave={async (draft: QuizDraft) => {
          if (editing) await api.put(`/quizzes/${editing.quiz_id}`, draft);
          else await api.post(`/courses/${courseId}/quizzes`, draft);
          setMode("list");
          await run(async () => undefined, "Quiz saved.");
        }}
      />
    );
  }

  return (
    <div className="stack">
      {detail.quizzes.length === 0 && <p className="empty">No quizzes yet.</p>}
      {detail.quizzes.map((q) => (
        <div key={q.quiz_id} className="card row between">
          <span>{q.title} <span className="muted small">(pass mark {q.pass_mark}%)</span></span>
          <span className="row">
            <button className="btn ghost small" onClick={() => startEdit(q.quiz_id)}>Edit</button>
            <button className="btn danger small" onClick={() => { if (confirm(`Delete quiz "${q.title}" and all attempts?`)) void run(() => api.del(`/quizzes/${q.quiz_id}`)); }}>Delete</button>
          </span>
        </div>
      ))}
      <button className="btn" onClick={() => setMode("new")}>New quiz</button>
    </div>
  );
}
