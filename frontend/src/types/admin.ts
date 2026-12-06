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
