import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../api";
import { useAuth } from "../auth";
import { ErrorNote, Loading } from "../components";
import { useLoad } from "../hooks";
import type { AttemptReview, Quiz } from "../types";

export default function QuizPage() {
  const { quizId } = useParams();
  const { user } = useAuth();
  const isStudent = user?.role === "student";
  const { data: quiz, error, loading } = useLoad(() => api.get<Quiz>(`/quizzes/${quizId}`), [quizId]);
  const [answers, setAnswers] = useState<Record<number, number>>({});
  const [review, setReview] = useState<AttemptReview | null>(null);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  if (loading && !quiz) return <Loading />;
  if (error || !quiz) return <ErrorNote message={error ?? "Quiz not found"} />;

  const allAnswered = quiz.questions.every((q) => answers[q.question_id] !== undefined);

  async function submit() {
    setBusy(true);
    setSubmitError(null);
    try {
      setReview(await api.post<AttemptReview>(`/quizzes/${quiz!.quiz_id}/attempts`, { answers }));
    } catch (e) {
      setSubmitError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  function retry() {
    setAnswers({});
    setReview(null);
  }

  return (
    <div className="stack" style={{ maxWidth: 720 }}>
      <p><Link to={`/learn/${quiz.course_id}`}>Back to course</Link></p>
      <h1>{quiz.title}</h1>
      <p className="muted">Pass mark: {quiz.pass_mark}%</p>
      {!isStudent && <p className="notice">Preview: correct answers are highlighted for teachers and admins.</p>}

      {review && (
        <div className={`notice ${review.attempt.passed ? "ok" : "error"}`} role="status">
          You scored {review.attempt.score} of {review.attempt.total} ({review.attempt.percent}%).{" "}
          {review.attempt.passed ? "You passed." : "You did not reach the pass mark yet."}{" "}
          <button className="btn small ghost" onClick={retry}>Try again</button>
        </div>
      )}

      {quiz.questions.map((q, i) => (
        <fieldset key={q.question_id} className="card">
          <legend><b>Question {i + 1}</b></legend>
          <p>{q.text}</p>
          {q.choices.map((c) => {
            const correctId = review?.correct_choice_ids[String(q.question_id)];
            const picked = answers[q.question_id] === c.choice_id;
            let cls = picked ? "picked" : "";
            if (review) cls = c.choice_id === correctId ? "right" : picked ? "wrong" : "";
            if (!isStudent && c.is_correct) cls = "right";
            return (
              <label key={c.choice_id} className={`choice ${cls}`}>
                <input
                  type="radio" name={`q${q.question_id}`} checked={picked} disabled={!!review || !isStudent}
                  onChange={() => setAnswers((a) => ({ ...a, [q.question_id]: c.choice_id }))}
                />
                <span>{c.text}</span>
              </label>
            );
          })}
        </fieldset>
      ))}

      {submitError && <ErrorNote message={submitError} />}
      {isStudent && !review && (
        <div>
          <button className="btn" onClick={submit} disabled={!allAnswered || busy}>Submit answers</button>
          {!allAnswered && <span className="muted small"> Answer every question to submit.</span>}
        </div>
      )}
    </div>
  );
}
