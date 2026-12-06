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
