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
    accept(
      await api.post<TokenResponse>("/auth/register", {
        ...input,
        phone_no: input.phone_no.trim() === "" ? null : input.phone_no.trim(),
      }),
    );
  }, []);
  const logout = useCallback(() => {
    tokenStore.clear();
    setUser(null);
  }, []);

  const value = useMemo(() => ({ user, loading, login, register, logout }), [user, loading, login, register, logout]);
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
