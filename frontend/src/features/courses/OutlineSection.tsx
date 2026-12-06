import type { ModuleT, QuizSummary } from "../../types";

/** Read-only "Course outline" card: modules, their lessons, and the quizzes. */
export function OutlineSection({ modules, quizzes }: { modules: ModuleT[]; quizzes: QuizSummary[] }) {
  return (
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
  );
}
