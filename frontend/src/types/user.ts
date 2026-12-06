export type Role = "student" | "teacher" | "admin";

export interface User {
  id: number;
  email: string;
  role: Role;
  name: string;
  student_id: string | null;
  teacher_id: string | null;
}
