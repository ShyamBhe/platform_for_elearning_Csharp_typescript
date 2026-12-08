import { createContext } from "react";
import type { User } from "../../types";

export interface RegisterInput {
  email: string;
  student_name: string;
  password: string;
  birth_date: string;
  phone_no: string;
}

export interface AuthState {
  user: User | null;
  loading: boolean;
  login: (email: string, password: string) => Promise<void>;
  register: (input: RegisterInput) => Promise<void>;
  resendVerification: (email: string) => Promise<void>;
  logout: () => void;
}

export const AuthContext = createContext<AuthState | null>(null);
