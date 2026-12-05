export type Role = "student" | "teacher" | "admin";

export interface User {
  id: number;
  email: string;
  role: Role;
  name: string;
  student_id: string | null;
  teacher_id: string | null;
}

// ---------- catalog (tables Categories, Cycles, Courses, CoursesPerCycle) ----------
export interface Category {
  category_id: string;
  category_description: string;
  course_count: number;
}
export interface Cycle {
  cycle_id: string;
  cycle_description: string;
  cycle_start_date: string;
  cycle_end_date: string;
  vacation_start_date: string | null;
  vacation_end_date: string | null;
}
export interface CourseT {
  course_id: string;
  course_description: string;
  abstract: string;
  bibliography: string;
  category_id: string;
  category_description: string;
}
export interface CourseListItem {
  course_id: string;
  course_description: string;
  category_id: string;
  category_description: string;
  offering_count: number;
}
export interface TeacherRef {
  teacher_id: string;
  teacher_name: string;
}
export interface Offering {
  course_id: string;
  cycle_id: string;
  course_description: string;
  category_id: string;
  category_description: string;
  cycle_description: string;
  course_start_date: string;
  course_end_date: string;
  teachers: TeacherRef[];
  enrolled_count: number;
  enrollment_status: "active" | "cancelled" | null;
}

// ---------- learning content ----------
export interface LessonOutline {
  lesson_id: number;
  title: string;
  kind: "video" | "reading";
  position: number;
}
export interface ModuleT {
  module_id: number;
  title: string;
  position: number;
  lessons: LessonOutline[];
}
export interface QuizSummary {
  quiz_id: number;
  title: string;
  pass_mark: number;
}
export interface CourseDetail {
  course: CourseT;
  offerings: Offering[];
  modules: ModuleT[];
  quizzes: QuizSummary[];
}
export interface Lesson {
  lesson_id: number;
  module_id: number;
  title: string;
  kind: "video" | "reading";
  video_url: string | null;
  body: string;
  resource_url: string | null;
  position: number;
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

// ---------- classes and attendance (tables Classes, Attendance) ----------
export interface ClassItem {
  course_id: string;
  cycle_id: string;
  class_no: number;
  teacher_id: string;
  teacher_name: string;
  class_title: string;
  class_date: string;
  start_time: string;
  end_time: string;
}
export interface MyClass {
  course_id: string;
  cycle_id: string;
  class_no: number;
  course_description: string;
  teacher_name: string;
  class_title: string;
  class_date: string;
  start_time: string;
  end_time: string;
  attended: boolean;
}
export interface AttendanceRow {
  student_id: string;
  student_name: string;
  present: boolean;
  time_arrive: string | null;
  time_leave: string | null;
}
export interface RosterRow {
  student_id: string;
  student_name: string;
  email: string;
  enrollment_date: string;
  cancelled: boolean;
  cancellation_reason: string | null;
  lesson_percent: number;
  classes_attended: number;
  classes_held: number;
  best_quiz_percent: number | null;
}

// ---------- admin ----------
export interface TeacherOut {
  teacher_id: string;
  teacher_name: string;
  email: string;
  phone_no: string | null;
  user_id: number;
  is_active: boolean;
}
export interface StudentOut {
  student_id: string;
  student_name: string;
  email: string;
  birth_date: string;
  phone_no: string | null;
  user_id: number;
  is_active: boolean;
}
export interface AdminStats {
  students: number;
  teachers: number;
  courses: number;
  cycles: number;
  offerings: number;
  active_enrollments: number;
  cancelled_enrollments: number;
  classes_held: number;
  upcoming_classes: number;
  attendance_rate: number;
  lessons_completed: number;
  quiz_attempts: number;
  quiz_pass_rate: number;
  top_offerings: { course_id: string; cycle_id: string; course_description: string; enrolled: number }[];
  recent_students: StudentOut[];
}
