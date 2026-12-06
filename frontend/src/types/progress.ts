// ---------- progress ----------
export interface QuizProgress {
  quiz_id: number;
  title: string;
  attempts: number;
  best_percent: number | null;
  passed: boolean;
}
export interface CourseProgress {
  course_id: string;
  total_lessons: number;
  completed_lessons: number;
  percent: number;
  completed_lesson_ids: number[];
  quizzes: QuizProgress[];
}
export interface MyEnrollment {
  course_id: string;
  cycle_id: string;
  course_description: string;
  cycle_description: string;
  course_start_date: string;
  course_end_date: string;
  enrollment_date: string;
  cancelled: boolean;
  cancellation_reason: string | null;
  total_lessons: number;
  completed_lessons: number;
  lesson_percent: number;
  classes_held: number;
  classes_attended: number;
  quizzes: QuizProgress[];
}
