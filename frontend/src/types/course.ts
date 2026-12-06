import type { ModuleT } from "./lesson";
import type { QuizSummary } from "./quiz";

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
export interface CourseDetail {
  course: CourseT;
  offerings: Offering[];
  modules: ModuleT[];
  quizzes: QuizSummary[];
}
