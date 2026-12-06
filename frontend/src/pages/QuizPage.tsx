import { Link, useParams } from "react-router-dom";
import { api } from "../services/api";
import { ErrorNote, Loading } from "../components";
import { QuizTaker } from "../features/quizzes/QuizTaker";
import { useLoad } from "../hooks";
import type { Quiz } from "../types";

export default function QuizPage() {
  const { quizId } = useParams();
  const { data: quiz, error, loading } = useLoad(() => api.get<Quiz>(`/quizzes/${quizId}`), [quizId]);

  if (loading && !quiz) return <Loading />;
  if (error || !quiz) return <ErrorNote message={error ?? "Quiz not found"} />;

  return (
    <div className="stack" style={{ maxWidth: 720 }}>
      <p><Link to={`/learn/${quiz.course_id}`}>Back to course</Link></p>
      <h1>{quiz.title}</h1>
      <p className="muted">Pass mark: {quiz.pass_mark}%</p>
      <QuizTaker quiz={quiz} />
    </div>
  );
}
