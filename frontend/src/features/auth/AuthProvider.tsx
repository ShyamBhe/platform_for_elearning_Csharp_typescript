import { useCallback, useEffect, useMemo, useState, type ReactNode } from "react";
import { api, tokenStore } from "../../services/api";
import type { User } from "../../types";
import { AuthContext, type RegisterInput } from "./AuthContext";

interface TokenResponse {
  access_token: string;
  user: User;
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<User | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!tokenStore.get()) {
      setLoading(false);
      return;
    }
    api
      .get<User>("/auth/me")
      .then(setUser)
      .catch(() => tokenStore.clear())
      .finally(() => setLoading(false));
  }, []);

  const accept = (res: TokenResponse) => {
    tokenStore.set(res.access_token);
    setUser(res.user);
  };

  const login = useCallback(async (email: string, password: string) => {
    accept(await api.post<TokenResponse>("/auth/login", { email, password }));
  }, []);
  const register = useCallback(async (input: RegisterInput) => {
    await api.post<{ message: string }>("/auth/register", {
      ...input,
      phone_no: input.phone_no.trim() === "" ? null : input.phone_no.trim(),
    });
  }, []);
  const resendVerification = useCallback(async (email: string) => {
    await api.post<{ message: string }>("/auth/resend-verification", { email });
  }, []);
  const logout = useCallback(() => {
    tokenStore.clear();
    setUser(null);
  }, []);

  const value = useMemo(
    () => ({ user, loading, login, register, resendVerification, logout }),
    [user, loading, login, register, resendVerification, logout],
  );
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
