export interface QuizSummary {
  quiz_id: number;
  title: string;
  pass_mark: number;
}
export interface Choice {
  choice_id: number;
  text: string;
  is_correct: boolean | null;
}
export interface Question {
  question_id: number;
  text: string;
  choices: Choice[];
}
export interface Quiz {
  quiz_id: number;
  course_id: string;
  title: string;
  pass_mark: number;
  questions: Question[];
}
export interface Attempt {
  attempt_id: number;
  quiz_id: number;
  score: number;
  total: number;
  percent: number;
  passed: boolean;
  created_at: string;
}
export interface AttemptReview {
  attempt: Attempt;
  correct_choice_ids: Record<string, number>;
}
export interface QuizDraft {
  title: string;
  pass_mark: number;
  questions: { text: string; choices: { text: string; is_correct: boolean }[] }[];
}
